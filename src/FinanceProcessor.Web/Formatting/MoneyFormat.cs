using System.Globalization;

namespace FinanceProcessor.Web.Formatting;

/// <summary>Formats amounts in Brazilian reais with an invariant number format, such as <c>R$ 1,234.50</c> and <c>-R$ 240.00</c>.</summary>
public static class MoneyFormat
{
    public static string Format(decimal amount) =>
        (amount < 0 ? "-" : string.Empty) + "R$ " + Math.Abs(amount).ToString("N2", CultureInfo.InvariantCulture);

    /// <summary>Signed form for a list of entries: <c>+R$ 142.00</c> and <c>−R$ 112.00</c>.</summary>
    public static string Signed(decimal amount) =>
        (amount < 0 ? "−" : "+") + "R$ " + Math.Abs(amount).ToString("N2", CultureInfo.InvariantCulture);

    public static string AmountClass(decimal amount) =>
        amount > 0 ? "amount-credit" : amount < 0 ? "amount-debit" : string.Empty;
}
