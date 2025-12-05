namespace FinanceProcessor.Application.DTOs;

public class DashboardStatsDto
{
    public int TotalFiles { get; set; }
    public int TotalTransactions { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime? LastUploadDate { get; set; }
}
