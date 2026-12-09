using System.Globalization;
using FinanceProcessor.Application.DTOs;
using FinanceProcessor.Domain.Enums;

namespace FinanceProcessor.Application.Cnab;

/// <summary>
/// Validates and parses the CNAB layout: one transaction per line, fixed-width fields, 81 characters. Trailing spaces
/// of the last field may be omitted. Every numeric field must contain ASCII digits only, so the result never depends
/// on the culture of the server.
/// </summary>
public class CnabService(TimeProvider timeProvider) : ICnabService
{
    public const int LineLength = 81;

    // Fields: (start, length), zero-based.
    private static readonly (int Start, int Length) TypeField = (0, 1);
    private static readonly (int Start, int Length) DateField = (1, 8);
    private static readonly (int Start, int Length) AmountField = (9, 10);
    private static readonly (int Start, int Length) CpfField = (19, 11);
    private static readonly (int Start, int Length) CardField = (30, 12);
    private static readonly (int Start, int Length) TimeField = (42, 6);
    private static readonly (int Start, int Length) StoreOwnerField = (48, 14);
    private static readonly (int Start, int Length) StoreNameField = (62, 19);

    // The store name is the last field: a line must reach at least its first character.
    private const int MinimumLineLength = 63;
    private const int MinimumYear = 1900;

    public CnabValidationResultDto ValidateFile(string content)
    {
        var lines = SplitLines(content);
        var errors = new List<ValidationErrorDetailDto>();
        var validLines = 0;
        var invalidLines = 0;

        for (var index = 0; index < lines.Count; index++)
        {
            var lineResult = ValidateLine(lines[index], index + 1);

            if (lineResult.IsValid)
                validLines++;
            else
            {
                invalidLines++;
                errors.AddRange(lineResult.Errors);
            }
        }

        var isValid = invalidLines == 0 && validLines > 0;

        var message = isValid
            ? $"File validated successfully. {validLines} valid records found."
            : validLines == 0 && invalidLines == 0
                ? "File has no records."
                : $"File has {invalidLines} invalid records out of {lines.Count} total.";

        return new CnabValidationResultDto(isValid, lines.Count, validLines, invalidLines, errors, message);
    }

    public CnabLineValidationResultDto ValidateLine(string line,
        int lineNumber)
    {
        var errors = new List<ValidationErrorDetailDto>();

        CnabLineValidationResultDto Result() => new(lineNumber, line, errors);

        void Error(string field,
            string message) => errors.Add(new ValidationErrorDetailDto(lineNumber, line, message, field));

        if (string.IsNullOrWhiteSpace(line))
        {
            Error("Line", "Line is empty.");
            return Result();
        }

        if (line.Length is < MinimumLineLength or > LineLength)
        {
            Error("LineLength", $"Invalid line length. Expected {LineLength} characters (trailing spaces may be omitted), got {line.Length}.");
            return Result();
        }

        var padded = line.PadRight(LineLength);

        var type = Field(padded, TypeField);
        if (!TryParseType(type, out _))
            Error("Type", $"Invalid type '{type}'. Must be between 1 and 9.");

        var date = Field(padded, DateField);
        if (!TryParseDate(date, out _))
            Error("Date", $"Invalid date '{date}'. Expected YYYYMMDD format, from {MinimumYear} to next year.");

        var amount = Field(padded, AmountField);
        if (!TryParseAmount(amount, out _))
            Error("Amount", $"Invalid amount '{amount}'. Expected 10 digits, in cents, greater than zero.");

        var cpf = Field(padded, CpfField);
        if (!IsDigits(cpf))
            Error("CPF", "Invalid CPF. Must be 11 digits."); // The value is personal data, so it is not repeated.

        if (string.IsNullOrWhiteSpace(Field(padded, CardField)))
            Error("Card", "Card cannot be empty.");

        var time = Field(padded, TimeField);
        if (!TryParseTime(time, out _))
            Error("Time", $"Invalid time '{time}'. Expected HHMMSS format.");

        if (string.IsNullOrWhiteSpace(Field(padded, StoreOwnerField)))
            Error("StoreOwner", "Store owner name cannot be empty.");

        if (string.IsNullOrWhiteSpace(Field(padded, StoreNameField)))
            Error("StoreName", "Store name cannot be empty.");

        return Result();
    }

    public IReadOnlyList<CnabTransactionDto> Parse(string content)
    {
        var validation = ValidateFile(content);
        if (!validation.IsValid)
            throw new CnabFormatException(validation.Errors.Count > 0
                ? validation.Errors
                : [new ValidationErrorDetailDto(0, string.Empty, validation.Message, "File")]);

        var lines = SplitLines(content);
        var transactions = new List<CnabTransactionDto>(lines.Count);

        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index].PadRight(LineLength);

            TryParseType(Field(line, TypeField), out var type);
            TryParseDate(Field(line, DateField), out var date);
            TryParseAmount(Field(line, AmountField), out var amount);
            TryParseTime(Field(line, TimeField), out var time);

            transactions.Add(new CnabTransactionDto(index + 1,
                type,
                date,
                amount,
                Field(line, CpfField),
                Field(line, CardField).Trim(),
                time,
                Field(line, StoreOwnerField).Trim(),
                Field(line, StoreNameField).Trim()));
        }

        return transactions;
    }

    /// <summary>Splits the file into lines. Empty lines at the end of the file are not records; any other empty line is.</summary>
    private static List<string> SplitLines(string content)
    {
        var lines = content.Split(["\r\n", "\r", "\n"], StringSplitOptions.None).ToList();

        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1]))
            lines.RemoveAt(lines.Count - 1);

        return lines;
    }

    private static string Field(string line,
        (int Start, int Length) field) => line.Substring(field.Start, field.Length);

    private static bool IsDigits(string value) => value.Length > 0 && value.All(char.IsAsciiDigit);

    private static bool TryParseType(string value,
        out TransactionType type)
    {
        type = default;
        if (!IsDigits(value))
            return false;

        type = (TransactionType)(value[0] - '0');
        return Enum.IsDefined(type);
    }

    private bool TryParseDate(string value,
        out DateOnly date)
    {
        var maximumYear = timeProvider.GetUtcNow().Year + 1;

        return DateOnly.TryParseExact(value, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
               && IsDigits(value)
               && date.Year >= MinimumYear
               && date.Year <= maximumYear;
    }

    private static bool TryParseAmount(string value,
        out decimal amount)
    {
        amount = 0;
        if (!IsDigits(value) || !long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var cents) || cents == 0)
            return false;

        amount = cents / 100m;
        return true;
    }

    private static bool TryParseTime(string value,
        out TimeOnly time)
    {
        time = default;
        return IsDigits(value)
               && TimeOnly.TryParseExact(value, "HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
    }
}
