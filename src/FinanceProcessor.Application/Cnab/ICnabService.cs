using FinanceProcessor.Application.DTOs;

namespace FinanceProcessor.Application.Cnab;

/// <summary>Validates and parses CNAB files that were already decoded to text (see <see cref="CnabDecoder"/>).</summary>
public interface ICnabService
{
    /// <summary>Validates every line of a file.</summary>
    /// <param name="content">The decoded content of the file.</param>
    /// <returns>The result of the file, with the errors of every invalid line.</returns>
    CnabValidationResultDto ValidateFile(string content);

    /// <summary>Validates every field of one line.</summary>
    /// <param name="line">The content of the line.</param>
    /// <param name="lineNumber">The line of the file, starting at 1.</param>
    /// <returns>The result of the line, with one error per invalid field.</returns>
    CnabLineValidationResultDto ValidateLine(string line,
        int lineNumber);

    /// <summary>Parses every line of a file. The file is all or nothing.</summary>
    /// <param name="content">The decoded content of the file.</param>
    /// <returns>One transaction per line, in the order of the file.</returns>
    /// <exception cref="CnabFormatException">Any line is invalid, or the file has no lines.</exception>
    IReadOnlyList<CnabTransactionDto> Parse(string content);
}
