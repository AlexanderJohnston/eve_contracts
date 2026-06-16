namespace EveApiMigration.Models;

public sealed record ParseResult(
    string ReportPath,
    int FilesParsed,
    int ContractsParsed,
    DateTimeOffset GeneratedAtUtc);
