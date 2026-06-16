namespace EveApiMigration.Options;

public sealed class EsiOptions
{
    public const string SectionName = "Esi";

    public string BaseUrl { get; set; } = "https://esi.evetech.net/latest";

    public string Datasource { get; set; } = "tranquility";

    public int RegionId { get; set; } = 10000002;

    public int MaxPages { get; set; } = 30;

    public string UserAgent { get; set; } =
        "price those blueprints!/0.1 (nom.nom.git@gmail.com; discord:nom712; eve:kiith hraal)";

    public int ErrorLimitThreshold { get; set; } = 10;

    public string DataDirectory { get; set; } = "Data";

    public string ResponsesDirectory { get; set; } = "api";

    public string ReportsDirectory { get; set; } = "reports";

    public string ContractsReportFileName { get; set; } = "contracts-report.csv";
}
