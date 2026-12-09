using System.Text.RegularExpressions;

namespace FinanceProcessor.Infrastructure.Core.Correlation;

/// <summary>
/// The correlation id follows one user action through the whole system: the web application sends it to the API in
/// the <c>x-correlation-id</c> header, the API stores it with the upload and sends it with the import request, and
/// every log line written on the way carries it.
/// </summary>
public static partial class CorrelationId
{
    public const string HeaderName = "x-correlation-id";

    public const int MaxLength = 100;

    // Only a short, simple value is accepted from outside, so it is safe to write to logs, headers, and the database.
    [GeneratedRegex("^[A-Za-z0-9._:-]{1,100}$")]
    private static partial Regex Pattern();

    public static bool IsValid(string? value) => value is not null && Pattern().IsMatch(value);

    public static string New() => Guid.NewGuid().ToString("N");
}
