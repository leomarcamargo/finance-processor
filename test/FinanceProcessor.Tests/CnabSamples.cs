namespace FinanceProcessor.Tests;

/// <summary>
/// CNAB lines used by the tests. Each field has a fixed width; see the CNAB file format section of the README.
/// </summary>
internal static class CnabSamples
{
    public static string Line(
        string type = "3",
        string date = "20190301",
        string amount = "0000014200",
        string cpf = "09620676017",
        string card = "4753****3153",
        string time = "153453",
        string storeOwner = "JOAO MACEDO",
        string storeName = "BAR DO JOAO") =>
        type + date + amount + cpf + card + time + storeOwner.PadRight(14) + storeName.PadRight(19);

    public static readonly string ValidLine = Line();
}
