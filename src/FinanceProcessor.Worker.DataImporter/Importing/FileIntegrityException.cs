namespace FinanceProcessor.Worker.DataImporter.Importing;

/// <summary>The stored file does not match the hash recorded at upload. It is never worth retrying.</summary>
public sealed class FileIntegrityException(string message) : Exception(message);
