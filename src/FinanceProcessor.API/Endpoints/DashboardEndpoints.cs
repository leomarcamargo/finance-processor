using FinanceProcessor.Application.DTOs;
using FinanceProcessor.Domain.Repositories;
using Asp.Versioning;

namespace FinanceProcessor.API.Endpoints;

public static class DashboardEndpoints
{
    public static void MapDashboardEndpoints(this WebApplication app)
    {
        var versionSet = app.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1, 0))
            .ReportApiVersions()
            .Build();

        var group = app.MapGroup("/api/v{version:apiVersion}/dashboard")
            .WithApiVersionSet(versionSet)
            .WithName("Dashboard")
            .WithTags("Dashboard");

        group.MapGet("/stats", GetDashboardStatsAsync)
            .WithName("GetDashboardStats")
            .WithDescription("Get aggregated dashboard statistics including total files, total transactions, sum of all transaction amounts and date of last upload.")
            .WithSummary("Get dashboard stats")
            .Produces<DashboardStatsDto>(StatusCodes.Status200OK, contentType: "application/json");
    }

    private static async Task<IResult> GetDashboardStatsAsync(
        IFileUploadRepository fileUploadRepository,
        ITransactionRepository transactionRepository,
        CancellationToken cancellationToken = default)
    {
        var totalFiles = await fileUploadRepository.GetCountAsync(cancellationToken);
        var totalTransactions = await transactionRepository.GetCountAsync(cancellationToken);
        var totalAmount = await transactionRepository.GetTotalAmountAsync(cancellationToken);
        var lastUploadDate = await fileUploadRepository.GetLastUploadDateAsync(cancellationToken);

        var response = new DashboardStatsDto
        {
            TotalFiles = totalFiles,
            TotalTransactions = totalTransactions,
            TotalAmount = totalAmount,
            LastUploadDate = lastUploadDate 
        };

        return Results.Ok(response);
    }
}
