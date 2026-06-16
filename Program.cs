using EveApiMigration.Options;
using EveApiMigration.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<EsiOptions>(
    builder.Configuration.GetSection(EsiOptions.SectionName));

builder.Services.AddHttpClient<IApiImportService, ApiImportService>();
builder.Services.AddScoped<IApiParsingService, ApiParsingService>();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapPost("/api/import/contracts", async (
    IApiImportService importService,
    CancellationToken cancellationToken) =>
{
    var result = await importService.ImportContractsAsync(cancellationToken);
    return Results.Ok(result);
});

app.MapPost("/api/parse/contracts", async (
    IApiParsingService parsingService,
    CancellationToken cancellationToken) =>
{
    var result = await parsingService.CreateContractsReportAsync(cancellationToken);
    return Results.Ok(result);
});

app.Run();
