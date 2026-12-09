namespace FinanceProcessor.Application.Paging;

/// <summary>The limits of every paged list.</summary>
public static class PageRequest
{
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;

    // Keeps (page - 1) * pageSize far from an integer overflow.
    public const int MaxPage = 1_000_000;

    /// <summary>Checks a page and a page size against the limits.</summary>
    /// <param name="page">The page number, starting at 1.</param>
    /// <param name="pageSize">The number of items of a page.</param>
    /// <returns>The errors by parameter name; empty when both values are valid.</returns>
    public static IReadOnlyDictionary<string, string[]> Validate(int page,
        int pageSize)
    {
        var errors = new Dictionary<string, string[]>();

        if (page is < 1 or > MaxPage)
            errors["page"] = [$"The page must be between 1 and {MaxPage}."];

        if (pageSize is < 1 or > MaxPageSize)
            errors["pageSize"] = [$"The page size must be between 1 and {MaxPageSize}."];

        return errors;
    }
}
