namespace FinanceProcessor.Application.DTOs;

public class TransactionListDto
{
    public int Type { get; set; }
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
    public string Cpf { get; set; } = string.Empty;
    public string CardNumber { get; set; } = string.Empty;
    public TimeOnly Time { get; set; }
    public string StoreOwnerName { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
}
