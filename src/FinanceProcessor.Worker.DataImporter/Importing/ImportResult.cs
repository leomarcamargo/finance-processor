namespace FinanceProcessor.Worker.DataImporter.Importing;

/// <summary>The result of an import request.</summary>
/// <param name="Outcome">What happened to the request.</param>
/// <param name="TransactionCount">Transactions saved; zero unless the file was imported.</param>
public sealed record ImportResult(
    ImportOutcome Outcome,
    int TransactionCount = 0);
