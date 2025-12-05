namespace FinanceProcessor.Application.DTOs;

public class ValidationErrorDetailDto
{
    public int LineNumber { get; set; }
    public string LineContent { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public string FailedField { get; set; } = string.Empty;
}
