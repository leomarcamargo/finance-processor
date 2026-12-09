namespace FinanceProcessor.Contracts.FileUploads;

/// <summary>
/// One invalid field of an uploaded file. The content of the line is not returned, because it holds personal data
/// (CPF and card).
/// </summary>
/// <param name="LineNumber">The line of the file, starting at 1.</param>
/// <param name="Field">The field that failed, such as <c>Date</c> or <c>Amount</c>.</param>
/// <param name="Message">Why the field is invalid.</param>
public sealed record ValidationErrorDto(
    int LineNumber,
    string Field,
    string Message);
