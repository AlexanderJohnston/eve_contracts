using System.Globalization;
using System.Text;
using System.Text.Json;
using EveApiMigration.Models;
using EveApiMigration.Options;
using Microsoft.Extensions.Options;

namespace EveApiMigration.Services;

public sealed class ApiParsingService : IApiParsingService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly EsiOptions _options;

    public ApiParsingService(IOptions<EsiOptions> options)
    {
        _options = options.Value;
    }

    public async Task<ParseResult> CreateContractsReportAsync(CancellationToken cancellationToken)
    {
        var responseDirectory = GetResponseDirectory();
        if (!Directory.Exists(responseDirectory))
        {
            throw new DirectoryNotFoundException(
                $"Response directory does not exist. Run /api/import/contracts first: {responseDirectory}");
        }

        var responseFiles = Directory
            .GetFiles(responseDirectory, "responses*.json")
            .OrderBy(GetPageNumber)
            .ToArray();

        if (responseFiles.Length == 0)
        {
            throw new FileNotFoundException(
                $"No response files were found in {responseDirectory}. Run /api/import/contracts first.");
        }

        var reportDirectory = GetReportDirectory();
        Directory.CreateDirectory(reportDirectory);

        var reportPath = Path.Combine(reportDirectory, _options.ContractsReportFileName);
        var contractsParsed = 0;

        await using var stream = File.Create(reportPath);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        await writer.WriteLineAsync(
            "source_file,contract_id,issuer_id,issuer_corporation_id,start_location_id,end_location_id,type,status,title,for_corporation,availability,date_issued,date_expired,num_days,price,reward,collateral,buyout,volume");

        foreach (var responseFile in responseFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var json = await File.ReadAllTextAsync(responseFile, cancellationToken);
            var contracts = JsonSerializer.Deserialize<List<ContractDto>>(json, JsonOptions)
                ?? throw new InvalidOperationException($"Unable to parse contracts from {responseFile}.");

            foreach (var contract in contracts)
            {
                await writer.WriteLineAsync(ToCsvRow(Path.GetFileName(responseFile), contract));
                contractsParsed++;
            }
        }

        return new ParseResult(
            ReportPath: reportPath,
            FilesParsed: responseFiles.Length,
            ContractsParsed: contractsParsed,
            GeneratedAtUtc: DateTimeOffset.UtcNow);
    }

    private string GetResponseDirectory()
    {
        return Path.Combine(
            AppContext.BaseDirectory,
            _options.DataDirectory,
            _options.ResponsesDirectory);
    }

    private string GetReportDirectory()
    {
        return Path.Combine(
            AppContext.BaseDirectory,
            _options.DataDirectory,
            _options.ReportsDirectory);
    }

    private static int GetPageNumber(string path)
    {
        var fileName = Path.GetFileNameWithoutExtension(path);
        var digits = new string(fileName.Where(char.IsDigit).ToArray());

        return int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out var page)
            ? page
            : int.MaxValue;
    }

    private static string ToCsvRow(string sourceFile, ContractDto contract)
    {
        var values = new[]
        {
            sourceFile,
            contract.ContractId.ToString(CultureInfo.InvariantCulture),
            contract.IssuerId?.ToString(CultureInfo.InvariantCulture),
            contract.IssuerCorporationId?.ToString(CultureInfo.InvariantCulture),
            contract.StartLocationId?.ToString(CultureInfo.InvariantCulture),
            contract.EndLocationId?.ToString(CultureInfo.InvariantCulture),
            contract.Type,
            contract.Status,
            contract.Title,
            contract.ForCorporation?.ToString(CultureInfo.InvariantCulture),
            contract.Availability,
            contract.DateIssued?.ToString("O", CultureInfo.InvariantCulture),
            contract.DateExpired?.ToString("O", CultureInfo.InvariantCulture),
            contract.NumDays?.ToString(CultureInfo.InvariantCulture),
            contract.Price?.ToString(CultureInfo.InvariantCulture),
            contract.Reward?.ToString(CultureInfo.InvariantCulture),
            contract.Collateral?.ToString(CultureInfo.InvariantCulture),
            contract.Buyout?.ToString(CultureInfo.InvariantCulture),
            contract.Volume?.ToString(CultureInfo.InvariantCulture)
        };

        return string.Join(",", values.Select(EscapeCsv));
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Contains('"') || value.Contains(',') || value.Contains('\r') || value.Contains('\n')
            ? $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\""
            : value;
    }
}
