namespace FinanceProcessor.Application.DTOs;

/// <summary>One invalid field of a CNAB line. It keeps the line for diagnostics; the API never returns it.</summary>
/// <param name="LineNumber">The line of the file, starting at 1.</param>
/// <param name="LineContent">The content of the line.</param>
/// <param name="ErrorMessage">Why the field is invalid.</param>
/// <param name="FailedField">The field that failed.</param>
public sealed record ValidationErrorDetailDto(
    int LineNumber,
    string LineContent,
    string ErrorMessage,
    string FailedField);
