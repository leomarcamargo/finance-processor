namespace FinanceProcessor.Domain.Exceptions;

/// <summary>A unique index rejected a row, for example the same file uploaded twice at the same time.</summary>
public sealed class DuplicateKeyException(string message,
    Exception innerException) : Exception(message, innerException);
