namespace FinanceProcessor.Infrastructure.Core.Correlation;

/// <summary>The correlation id of the request or message being handled in the current scope.</summary>
public interface ICorrelationContext
{
    /// <summary>The correlation id, or <see langword="null"/> before the request sets it.</summary>
    string? CorrelationId { get; set; }
}

public sealed class CorrelationContext : ICorrelationContext
{
    public string? CorrelationId { get; set; }
}
