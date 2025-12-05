using FinanceProcessor.Application.DTOs;

namespace FinanceProcessor.Application.Services;

public interface ICnabService
{
    CnabValidationResultDto ValidateFile(string fileContent);

    List<CnabTransactionDto> ParseValidLines(string fileContent);
}
