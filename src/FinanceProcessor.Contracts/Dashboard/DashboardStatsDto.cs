namespace FinanceProcessor.Contracts.Dashboard;

/// <summary>Totals of the whole system, for the dashboard.</summary>
/// <param name="TotalFiles">The number of uploads.</param>
/// <param name="TotalTransactions">The number of imported transactions.</param>
/// <param name="TotalAmount">Sum of the signed amounts of every transaction.</param>
/// <param name="LastUploadDate">When the last file was uploaded (UTC), if any was.</param>
public sealed record DashboardStatsDto(
    int TotalFiles,
    int TotalTransactions,
    decimal TotalAmount,
    DateTimeOffset? LastUploadDate);
