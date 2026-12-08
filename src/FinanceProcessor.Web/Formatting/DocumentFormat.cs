namespace FinanceProcessor.Web.Formatting;

/// <summary>Formats the personal data of a CNAB transaction for display.</summary>
public static class DocumentFormat
{
    /// <summary>Formats a CPF as <c>000.000.000-00</c>; any other value is returned unchanged.</summary>
    public static string Cpf(string cpf) =>
        cpf.Length == 11 && cpf.All(char.IsDigit)
            ? $"{cpf[..3]}.{cpf[3..6]}.{cpf[6..9]}-{cpf[9..]}"
            : cpf;

    /// <summary>Shows only the last four digits of a card, such as <c>•••• 3153</c>.</summary>
    public static string Card(string card) =>
        card.Length < 4 ? card : $"•••• {card[^4..]}";
}
