namespace FinanceProcessor.Application.DTOs;

/// <summary>The validation of a whole CNAB file.</summary>
/// <param name="IsValid">Whether every line is valid and the file has at least one.</param>
/// <param name="TotalLines">The lines of the file, without the empty lines at the end.</param>
/// <param name="ValidLines">The valid lines.</param>
/// <param name="InvalidLines">The invalid lines.</param>
/// <param name="Errors">The errors of every invalid line, in the order of the file.</param>
/// <param name="Message">A summary for the user.</param>
public sealed record CnabValidationResultDto(
    bool IsValid,
    int TotalLines,
    int ValidLines,
    int InvalidLines,
    IReadOnlyList<ValidationErrorDetailDto> Errors,
    string Message);
