using FinanceProcessor.Application.Paging;
using FinanceProcessor.Application.Mappings;
using FinanceProcessor.Contracts.Transactions;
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
            .WithDescription("Gets a page of the transactions, the most recent first, with the file and line each one came from, and their total amount. Pass fileId to get only the transactions of one file.")
            .WithSummary("Get transactions")
            .Produces<PagedTransactionResponseDto>(StatusCodes.Status200OK, contentType: "application/json")
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }

    private static async Task<IResult> GetTransactions(ITransactionRepository transactionRepository,
        Guid? fileId = null,
        int page = 1,
        int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var pagingErrors = PageRequest.Validate(page, pageSize);
        if (pagingErrors.Count > 0)
            return Results.ValidationProblem(pagingErrors);

        var (transactions, totalCount) = await transactionRepository.GetPagedAsync(fileId, page, pageSize, cancellationToken);
        var totalAmount = await transactionRepository.GetTotalAmountAsync(fileId, cancellationToken);

        var items = transactions.Select(transaction => transaction.ToListDto()).ToList();

        var response = new PagedTransactionResponseDto(items, page, pageSize, totalCount, totalAmount);

        return Results.Ok(response);
    }
}

