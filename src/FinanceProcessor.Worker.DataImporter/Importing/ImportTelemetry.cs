using System.Diagnostics;

namespace FinanceProcessor.Worker.DataImporter.Importing;

public static class ImportTelemetry
{
    public const string ActivitySourceName = "FinanceProcessor.Worker.DataImporter";

    public static readonly ActivitySource ActivitySource = new(ActivitySourceName);
}
