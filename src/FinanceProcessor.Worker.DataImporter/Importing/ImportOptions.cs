using System.ComponentModel.DataAnnotations;

namespace FinanceProcessor.Worker.DataImporter.Importing;

public class ImportOptions
{
    public const string SectionName = "Import";

    /// <summary>Attempts for a transient failure (database, storage) before the file is marked as failed.</summary>
    [Range(1, 20)]
    public int MaxAttempts { get; set; } = 4;

    [Range(typeof(TimeSpan), "00:00:00.010", "00:10:00")]
    public TimeSpan InitialDelay { get; set; } = TimeSpan.FromSeconds(1);

    [Range(typeof(TimeSpan), "00:00:00.010", "00:10:00")]
    public TimeSpan MaxDelay { get; set; } = TimeSpan.FromSeconds(30);
}
