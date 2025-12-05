namespace FinanceProcessor.Application.DTOs;

public class CnabLineValidationResultDto
{
    public bool IsValid { get; set; }

    public int LineNumber { get; set; }

    public string LineContent { get; set; } = string.Empty;

    public List<string> Errors { get; set; } = [];
}
