using FinanceProcessor.Application.DTOs;

namespace FinanceProcessor.Application.Services;

public class CnabService : ICnabService
{
    private const int TypeStart = 0;
    private const int TypeLength = 1;

    private const int DateStart = 1;
    private const int DateLength = 8;

    private const int ValueStart = 9;
    private const int ValueLength = 10;

    private const int CpfStart = 19;
    private const int CpfLength = 11;

    private const int CardStart = 30;
    private const int CardLength = 12;

    private const int TimeStart = 42;
    private const int TimeLength = 6;

    private const int StoreOwnerStart = 48;
    private const int StoreOwnerLength = 14;

    private const int StoreNameStart = 62;
    private const int StoreNameLength = 19;

    private const int ExpectedLineLength = 81;

    public CnabValidationResultDto ValidateFile(string fileContent)
    {
        var result = new CnabValidationResultDto();
        var lines = fileContent.Split(["\r\n", "\r", "\n"], StringSplitOptions.None);


        var validLines = 0;
        var invalidLines = 0;

        foreach (var (line, index) in lines.Select((line, i) => (line, i)))
        {
            if (string.IsNullOrWhiteSpace(line) && index == lines.Length - 1)
                continue;

            var lineValidation = ValidateLine(line, index + 1);

            if (lineValidation.IsValid)
            {
                validLines++;
            }
            else
            {
                invalidLines++;
                foreach (var error in lineValidation.Errors)
                {
                    result.Errors.Add(new ValidationErrorDetailDto
                    {
                        LineNumber = index + 1,
                        LineContent = line,
                        ErrorMessage = error,
                        FailedField = ExtractFailedField(error)
                    });
                }
            }
        }

        result.TotalLines = validLines + invalidLines;
        result.ValidLines = validLines;
        result.InvalidLines = invalidLines;
        result.IsValid = invalidLines == 0 && validLines > 0;

        result.Message = result.IsValid
            ? $"File validated successfully. {validLines} valid records found."
            : validLines == 0
                ? "File has no valid records."
                : $"File has {invalidLines} invalid records out of {result.TotalLines} total.";

        return result;
    }

    public CnabLineValidationResultDto ValidateLine(string line, int lineNumber)
    {
        var result = new CnabLineValidationResultDto
        {
            LineNumber = lineNumber,
            LineContent = line
        };

        if (string.IsNullOrWhiteSpace(line))
        {
            result.IsValid = false;
            result.Errors.Add("Line is empty.");
            return result;
        }

        if (line.Length < 80)
        {
            result.IsValid = false;
            result.Errors.Add($"Invalid line length. Expected at least 80 characters, got {line.Length}.");
            return result;
        }

        var normalizedLine = line.PadRight(ExpectedLineLength, ' ');

        ValidateType(normalizedLine, result);
        ValidateDate(normalizedLine, result);
        ValidateValue(normalizedLine, result);
        ValidateCpf(normalizedLine, result);
        ValidateCard(normalizedLine, result);
        ValidateTime(normalizedLine, result);
        ValidateStoreOwner(normalizedLine, result);
        ValidateStoreName(normalizedLine, result);

        result.IsValid = result.Errors.Count == 0;
        return result;
    }

    private static void ValidateType(string line, CnabLineValidationResultDto resultDto)
    {
        var typeStr = line.Substring(TypeStart, TypeLength);
        if (!int.TryParse(typeStr, out var type) || type < 1 || type > 9)
        {
            resultDto.Errors.Add($"Invalid type '{typeStr}'. Must be between 1 and 9.");
        }
    }

    private static void ValidateDate(string line, CnabLineValidationResultDto resultDto)
    {
        var dateStr = line.Substring(DateStart, DateLength);
        if (!IsValidDate(dateStr))
        {
            resultDto.Errors.Add($"Invalid date '{dateStr}'. Expected YYYYMMDD format.");
        }
    }

    private static void ValidateValue(string line, CnabLineValidationResultDto resultDto)
    {
        var valueStr = line.Substring(ValueStart, ValueLength);
        if (!long.TryParse(valueStr, out var value) || value < 0)
        {
            resultDto.Errors.Add($"Invalid value '{valueStr}'. Must be a positive number.");
        }
    }

    private static void ValidateCpf(string line, CnabLineValidationResultDto resultDto)
    {
        var cpfStr = line.Substring(CpfStart, CpfLength).Trim();
        if (!IsValidCpf(cpfStr))
        {
            resultDto.Errors.Add($"Invalid CPF '{cpfStr}'. Must be 11 digits.");
        }
    }

    private static void ValidateCard(string line, CnabLineValidationResultDto resultDto)
    {
        var cardStr = line.Substring(CardStart, CardLength).Trim();
        if (string.IsNullOrWhiteSpace(cardStr) || cardStr.Length == 0)
        {
            resultDto.Errors.Add("Card cannot be empty.");
        }
    }

    private static void ValidateTime(string line, CnabLineValidationResultDto resultDto)
    {
        var timeStr = line.Substring(TimeStart, TimeLength);
        if (!IsValidTime(timeStr))
        {
            resultDto.Errors.Add($"Invalid time '{timeStr}'. Expected HHMMSS format.");
        }
    }

    private static void ValidateStoreOwner(string line, CnabLineValidationResultDto resultDto)
    {
        var storeOwner = line.Substring(StoreOwnerStart, StoreOwnerLength).Trim();
        if (string.IsNullOrWhiteSpace(storeOwner))
        {
            resultDto.Errors.Add("Store owner name cannot be empty.");
        }
    }

    private static void ValidateStoreName(string line, CnabLineValidationResultDto resultDto)
    {
        var storeName = line.Substring(StoreNameStart, StoreNameLength).Trim();
        if (string.IsNullOrWhiteSpace(storeName))
        {
            resultDto.Errors.Add("Store name cannot be empty.");
        }
    }

    private static bool IsValidDate(string dateStr)
    {
        return DateTime.TryParseExact(
                   dateStr,
                   "yyyyMMdd",
                   null,
                   System.Globalization.DateTimeStyles.None,
                   out var date)
               && date.Year >= 1900
               && date.Year <= DateTime.UtcNow.Year + 1;
    }

    private static bool IsValidTime(string timeStr)
    {
        if (timeStr.Length != 6 || !timeStr.All(char.IsDigit))
            return false;

        if (!int.TryParse(timeStr.Substring(0, 2), out var hour) ||
            !int.TryParse(timeStr.Substring(2, 2), out var minute) ||
            !int.TryParse(timeStr.Substring(4, 2), out var second))
            return false;

        return hour is >= 0 and < 24 && minute is >= 0 and < 60 && second is >= 0 and < 60;
    }

    private static bool IsValidCpf(string cpfStr)
    {
        if (string.IsNullOrWhiteSpace(cpfStr))
            return false;

        var digitsOnly = new string(cpfStr.Where(char.IsDigit).ToArray());
        return digitsOnly.Length == 11;
    }

    private static string ExtractFailedField(string errorMessage)
    {
        return errorMessage switch
        {
            _ when errorMessage.Contains("type", StringComparison.OrdinalIgnoreCase) => "Type",
            _ when errorMessage.Contains("date", StringComparison.OrdinalIgnoreCase) => "Date",
            _ when errorMessage.Contains("value", StringComparison.OrdinalIgnoreCase) => "Value",
            _ when errorMessage.Contains("CPF", StringComparison.OrdinalIgnoreCase) => "CPF",
            _ when errorMessage.Contains("card", StringComparison.OrdinalIgnoreCase) => "Card",
            _ when errorMessage.Contains("time", StringComparison.OrdinalIgnoreCase) => "Time",
            _ when errorMessage.Contains("owner", StringComparison.OrdinalIgnoreCase) => "StoreOwner",
            _ when errorMessage.Contains("store name", StringComparison.OrdinalIgnoreCase) => "StoreName",
            _ when errorMessage.Contains("length", StringComparison.OrdinalIgnoreCase) => "LineLength",
            _ when errorMessage.Contains("empty", StringComparison.OrdinalIgnoreCase) => "Field",
            _ => "Unknown"
        };
    }

    public List<CnabTransactionDto> ParseValidLines(string fileContent)
    {
        var transactions = new List<CnabTransactionDto>();
        var lines = fileContent.Split(["\r\n", "\r", "\n"], StringSplitOptions.None);

        foreach (var (line, index) in lines.Select((line, i) => (line, i)))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var lineValidation = ValidateLine(line, index + 1);
            if (!lineValidation.IsValid)
                continue;

            var transaction = ParseLine(line);
            if (transaction != null)
                transactions.Add(transaction);
        }

        return transactions;
    }

    private static CnabTransactionDto? ParseLine(string line)
    {
        try
        {
            var normalizedLine = line.PadRight(ExpectedLineLength, ' ');

            var typeStr = normalizedLine.Substring(TypeStart, TypeLength);
            var dateStr = normalizedLine.Substring(DateStart, DateLength);
            var valueStr = normalizedLine.Substring(ValueStart, ValueLength);
            var cpfStr = normalizedLine.Substring(CpfStart, CpfLength).Trim();
            var cardStr = normalizedLine.Substring(CardStart, CardLength).Trim();
            var timeStr = normalizedLine.Substring(TimeStart, TimeLength);
            var storeOwnerStr = normalizedLine.Substring(StoreOwnerStart, StoreOwnerLength).Trim();
            var storeNameStr = normalizedLine.Substring(StoreNameStart, StoreNameLength).Trim();

            if (!int.TryParse(typeStr, out var type))
                return null;

            var year = int.Parse(dateStr.Substring(0, 4));
            var month = int.Parse(dateStr.Substring(4, 2));
            var day = int.Parse(dateStr.Substring(6, 2));
            var date = new DateOnly(year, month, day);

            if (!decimal.TryParse(valueStr, out var amount))
                return null;

            var hour = int.Parse(timeStr.Substring(0, 2));
            var minute = int.Parse(timeStr.Substring(2, 2));
            var second = int.Parse(timeStr.Substring(4, 2));
            var time = new TimeOnly(hour, minute, second);

            return new CnabTransactionDto
            {
                Type = type,
                Date = date,
                Amount = amount / 100m,
                Cpf = cpfStr,
                CardNumber = cardStr,
                Time = time,
                StoreOwnerName = storeOwnerStr,
                StoreName = storeNameStr
            };
        }
        catch
        {
            return null;
        }
    }
}