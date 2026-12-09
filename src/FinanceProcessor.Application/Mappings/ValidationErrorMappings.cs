using FinanceProcessor.Application.DTOs;
using FinanceProcessor.Contracts.FileUploads;

namespace FinanceProcessor.Application.Mappings;

public static class ValidationErrorMappings
{
    extension(ValidationErrorDetailDto error)
    {
        /// <summary>The error without the content of the line, which holds personal data.</summary>
        public ValidationErrorDto ToContract() => new(
            error.LineNumber,
            error.FailedField,
            error.ErrorMessage);
    }
}
