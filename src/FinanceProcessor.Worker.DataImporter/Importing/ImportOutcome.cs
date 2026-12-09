namespace FinanceProcessor.Worker.DataImporter.Importing;

public enum ImportOutcome
{
    Imported,

    /// <summary>The file was already imported or failed: a duplicated import request.</summary>
    AlreadyFinal,

    /// <summary>The upload does not exist.</summary>
    NotFound
}
