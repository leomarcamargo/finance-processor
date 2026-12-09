namespace FinanceProcessor.Application.DTOs;

/// <summary>The validation of one line of a CNAB file.</summary>
/// <param name="LineNumber">The line of the file, starting at 1.</param>
/// <param name="LineContent">The content of the line.</param>
/// <param name="Errors">One error per invalid field; empty when the line is valid.</param>
public sealed record CnabLineValidationResultDto(
    int LineNumber,
    string LineContent,
    IReadOnlyList<ValidationErrorDetailDto> Errors)
{
    public bool IsValid => Errors.Count == 0;
}
