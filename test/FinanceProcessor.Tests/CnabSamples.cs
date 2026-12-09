using System.Globalization;
using System.Text;
using FinanceProcessor.Domain.Enums;

namespace FinanceProcessor.Tests;

/// <summary>
/// CNAB lines and files used by the tests. Each field has a fixed width; see the CNAB file format section of the README.
/// </summary>
internal static class CnabSamples
{
    public static string Line(string type = "3",
        string date = "20190301",
        string amount = "0000014200",
        string cpf = "09620676017",
        string card = "4753****3153",
        string time = "153453",
        string storeOwner = "JOAO MACEDO",
        string storeName = "BAR DO JOAO") =>
        type + date + amount + cpf + card + time + storeOwner.PadRight(14) + storeName.PadRight(19);

    public static readonly string ValidLine = Line();

    /// <summary>
    /// A valid file whose content is unique (a random store name), so it is never rejected as a duplicate, with the
    /// signed total it must produce once imported.
    /// </summary>
    public static (byte[] Content, int LineCount, decimal NetAmount) UniqueFile(int lineCount = 9)
    {
        var storeName = "STORE " + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
        var builder = new StringBuilder();
        var netAmount = 0m;

        for (var i = 0; i < lineCount; i++)
        {
            var type = (TransactionType)(i % 9 + 1);
            var cents = 1000 + i * 137;
            netAmount += type.ApplySign(cents / 100m);

            builder.Append(Line(type: ((int)type).ToString(CultureInfo.InvariantCulture),
                amount: cents.ToString("D10", CultureInfo.InvariantCulture),
                storeName: storeName));
            builder.Append("\r\n");
        }

        return (Encoding.UTF8.GetBytes(builder.ToString()), lineCount, netAmount);
    }
}
