namespace FinanceProcessor.Domain.Exceptions;

/// <summary>Another process changed the same row after it was read.</summary>
public sealed class ConcurrencyConflictException(string message,
    Exception innerException) : Exception(message, innerException);
