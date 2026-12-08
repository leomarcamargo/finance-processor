namespace FinanceProcessor.Web.Formatting;

/// <summary>Names and nature of the CNAB transaction types.</summary>
public static class TransactionTypes
{
    public static string Name(int type) => type switch
    {
        1 => "Debit",
        2 => "Bank slip",
        3 => "Financing",
        4 => "Credit",
        5 => "Loan receipt",
        6 => "Sales",
        7 => "TED receipt",
        8 => "DOC receipt",
        9 => "Rent",
        _ => $"Type {type}"
    };

    /// <summary>Bank slip (2), financing (3), and rent (9) are expenses; the other types are income.</summary>
    public static bool IsIncome(int type) => type is not (2 or 3 or 9);
}
