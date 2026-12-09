using FinanceProcessor.Application.DTOs;

namespace FinanceProcessor.Application.Cnab;

/// <summary>The content is not a valid CNAB file. It is never worth retrying.</summary>
public sealed class CnabFormatException(IReadOnlyList<ValidationErrorDetailDto> errors)
    : Exception($"The CNAB file has {errors.Count} validation errors. First: line {errors[0].LineNumber}, {errors[0].FailedField}: {errors[0].ErrorMessage}")
{
    public IReadOnlyList<ValidationErrorDetailDto> Errors { get; } = errors;
}
