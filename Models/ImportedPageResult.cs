namespace EveApiMigration.Models;

public sealed record ImportedPageResult(
    int Page,
    string ResponseFilePath,
    int StatusCode,
    int? ErrorLimitRemaining,
    int? ErrorLimitResetSeconds,
    DateTimeOffset ImportedAtUtc);
