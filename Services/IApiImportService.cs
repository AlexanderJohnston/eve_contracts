using EveApiMigration.Models;

namespace EveApiMigration.Services;

public interface IApiImportService
{
    Task<ImportResult> ImportContractsAsync(CancellationToken cancellationToken);
}
