namespace FinanceProcessor.Application.DTOs;

public class PagedTransactionResponseDto : PagedResponseDto<TransactionListDto>
{
    public decimal TotalAmount { get; set; }
}
