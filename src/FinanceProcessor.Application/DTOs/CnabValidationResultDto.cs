namespace FinanceProcessor.Application.DTOs;

public class CnabValidationResultDto
{
    public bool IsValid { get; set; }
    public int TotalLines { get; set; }
    public int ValidLines { get; set; }
    public int InvalidLines { get; set; }
    public List<ValidationErrorDetailDto> Errors { get; set; } = [];
    public string Message { get; set; } = string.Empty;
}
