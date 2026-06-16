namespace EveApiMigration.Models;

public sealed record ImportResult(
    int RegionId,
    int PagesRequested,
    int PagesImported,
    string ResponseDirectory,
    IReadOnlyList<ImportedPageResult> Pages);
