using FinanceProcessor.Application.DTOs;
using FinanceProcessor.Domain.Repositories;
using Asp.Versioning;

namespace FinanceProcessor.API.Endpoints;

public static class TransactionEndpoints
{
    public static void MapTransactionEndpoints(this WebApplication app)
    {
        var versionSet = app.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1, 0))
            .ReportApiVersions()
            .Build();

        var group = app.MapGroup("/api/v{version:apiVersion}/transactions")
            .WithApiVersionSet(versionSet)
            .WithName("Transactions")
            .WithTags("Transactions");

        group.MapGet("/", GetTransactions)
            .WithName("GetTransactions")
            .WithDescription("Get paginated list of all transactions ordered by date and time in descending order. Includes total amount sum of all transactions regardless of page.")
            .WithSummary("Get transactions")
            .Produces<PagedTransactionResponseDto>(StatusCodes.Status200OK, contentType: "application/json");
    }

    private static async Task<IResult> GetTransactions(
        ITransactionRepository transactionRepository,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 100) pageSize = 100;

        var (transactions, totalCount) = await transactionRepository.GetPagedAsync(page, pageSize, cancellationToken);
        var totalAmount = await transactionRepository.GetTotalAmountAsync(cancellationToken);

        var items = transactions.Select(t => new TransactionListDto
        {
            Type = (int)t.Type,
            Date = t.Date,
            Amount = t.Amount,
            Cpf = t.Cpf,
            CardNumber = t.CardNumber,
            Time = t.Time,
            StoreOwnerName = t.StoreOwnerName,
            StoreName = t.StoreName
        }).ToList();

        var response = new PagedTransactionResponseDto
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalCount,
            TotalAmount = totalAmount
        };

        return Results.Ok(response);
    }
}

