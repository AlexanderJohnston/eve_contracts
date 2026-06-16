using System.Globalization;
using System.Net;
using EveApiMigration.Models;
using EveApiMigration.Options;
using Microsoft.Extensions.Options;

namespace EveApiMigration.Services;

public sealed class ApiImportService : IApiImportService
{
    private const string ErrorLimitRemainHeader = "X-ESI-Error-Limit-Remain";
    private const string ErrorLimitResetHeader = "X-ESI-Error-Limit-Reset";

    private readonly HttpClient _httpClient;
    private readonly EsiOptions _options;
    private readonly ILogger<ApiImportService> _logger;

    public ApiImportService(
        HttpClient httpClient,
        IOptions<EsiOptions> options,
        ILogger<ApiImportService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<ImportResult> ImportContractsAsync(CancellationToken cancellationToken)
    {
        ValidateOptions();

        var responseDirectory = GetResponseDirectory();
        Directory.CreateDirectory(responseDirectory);

        var pages = new List<ImportedPageResult>();

        for (var page = 1; page <= _options.MaxPages; page++)
        {
            using var response = await SendWithThrottleRetriesAsync(page, cancellationToken);
            var content = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"ESI request for page {page} failed with {(int)response.StatusCode} {response.ReasonPhrase}: {content}",
                    inner: null,
                    response.StatusCode);
            }

            var responseFile = Path.Combine(responseDirectory, $"responses{page}.json");
            await File.WriteAllTextAsync(responseFile, content, cancellationToken);

            var remaining = GetIntHeader(response, ErrorLimitRemainHeader);
            var resetSeconds = GetIntHeader(response, ErrorLimitResetHeader);

            pages.Add(new ImportedPageResult(
                Page: page,
                ResponseFilePath: responseFile,
                StatusCode: (int)response.StatusCode,
                ErrorLimitRemaining: remaining,
                ErrorLimitResetSeconds: resetSeconds,
                ImportedAtUtc: DateTimeOffset.UtcNow));

            if (ShouldPauseForErrorLimit(response))
            {
                var delay = GetRateLimitDelay(response);
                _logger.LogInformation(
                    "ESI error limit remaining is {Remaining}; delaying {Delay} before the next page.",
                    remaining,
                    delay);

                await Task.Delay(delay, cancellationToken);
            }
        }

        return new ImportResult(
            RegionId: _options.RegionId,
            PagesRequested: _options.MaxPages,
            PagesImported: pages.Count,
            ResponseDirectory: responseDirectory,
            Pages: pages);
    }

    private async Task<HttpResponseMessage> SendWithThrottleRetriesAsync(
        int page,
        CancellationToken cancellationToken)
    {
        const int maxThrottleRetries = 5;

        for (var attempt = 1; attempt <= maxThrottleRetries; attempt++)
        {
            var response = await SendAsync(page, cancellationToken);

            if (!IsThrottleStatus(response.StatusCode))
            {
                return response;
            }

            var delay = GetRateLimitDelay(response);
            _logger.LogWarning(
                "ESI throttled page {Page} with status {StatusCode}. Retrying in {Delay}. Attempt {Attempt}/{MaxAttempts}.",
                page,
                (int)response.StatusCode,
                delay,
                attempt,
                maxThrottleRetries);

            response.Dispose();
            await Task.Delay(delay, cancellationToken);
        }

        return await SendAsync(page, cancellationToken);
    }

    private Task<HttpResponseMessage> SendAsync(int page, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, BuildContractsUrl(page));
        request.Headers.TryAddWithoutValidation("User-Agent", _options.UserAgent);
        request.Headers.Accept.ParseAdd("application/json");

        return _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
    }

    private string BuildContractsUrl(int page)
    {
        var baseUrl = _options.BaseUrl.TrimEnd('/');
        var datasource = Uri.EscapeDataString(_options.Datasource);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{baseUrl}/contracts/public/{_options.RegionId}/?datasource={datasource}&page={page}");
    }

    private string GetResponseDirectory()
    {
        return Path.Combine(
            AppContext.BaseDirectory,
            _options.DataDirectory,
            _options.ResponsesDirectory);
    }

    private void ValidateOptions()
    {
        if (string.IsNullOrWhiteSpace(_options.BaseUrl))
        {
            throw new InvalidOperationException("Esi:BaseUrl must be configured.");
        }

        if (string.IsNullOrWhiteSpace(_options.UserAgent))
        {
            throw new InvalidOperationException("Esi:UserAgent must be configured.");
        }

        if (_options.MaxPages <= 0)
        {
            throw new InvalidOperationException("Esi:MaxPages must be greater than zero.");
        }

        if (_options.ErrorLimitThreshold < 0)
        {
            throw new InvalidOperationException("Esi:ErrorLimitThreshold must not be negative.");
        }
    }

    private bool ShouldPauseForErrorLimit(HttpResponseMessage response)
    {
        var remaining = GetIntHeader(response, ErrorLimitRemainHeader);
        return remaining.HasValue && remaining.Value <= _options.ErrorLimitThreshold;
    }

    private TimeSpan GetRateLimitDelay(HttpResponseMessage response)
    {
        if (response.Headers.RetryAfter?.Delta is { } retryAfterDelta)
        {
            return retryAfterDelta;
        }

        if (response.Headers.RetryAfter?.Date is { } retryAfterDate)
        {
            var delay = retryAfterDate - DateTimeOffset.UtcNow;
            return delay > TimeSpan.Zero ? delay : TimeSpan.FromSeconds(1);
        }

        var resetSeconds = GetIntHeader(response, ErrorLimitResetHeader);
        return TimeSpan.FromSeconds(Math.Max(resetSeconds ?? 1, 1));
    }

    private static bool IsThrottleStatus(HttpStatusCode statusCode)
    {
        return statusCode == HttpStatusCode.TooManyRequests || (int)statusCode == 420;
    }

    private static int? GetIntHeader(HttpResponseMessage response, string headerName)
    {
        if (!response.Headers.TryGetValues(headerName, out var values))
        {
            return null;
        }

        var value = values.FirstOrDefault();
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }
}
