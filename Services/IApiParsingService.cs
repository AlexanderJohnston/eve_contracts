using EveApiMigration.Models;

namespace EveApiMigration.Services;

public interface IApiParsingService
{
    Task<ParseResult> CreateContractsReportAsync(CancellationToken cancellationToken);
}
