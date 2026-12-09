using FinanceProcessor.Domain.Entities;
using FinanceProcessor.Domain.Enums;
using FinanceProcessor.Domain.Repositories;
using FinanceProcessor.Infrastructure.Data.Contexts;
using FinanceProcessor.Tests.Fakes;
using Microsoft.EntityFrameworkCore;

namespace FinanceProcessor.Tests.Unit;

/// <summary>Removing an entity keeps its row, marked as deleted, and hides it from every query.</summary>
[Trait("Category", "Unit")]
public sealed class SoftDeleteTests : IAsyncDisposable
{
    private readonly InMemoryStorageProvider _storage = new();
    private readonly ServiceProvider _services;

    public SoftDeleteTests()
    {
        _services = TestServices.Build(_storage);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RemovedUpload_IsKeptAsDeletedAndHidden()
    {
        var upload = await TestServices.SeedUploadAsync(_services, _storage, CnabSamples.UniqueFile().Content);

        await RemoveAsync<FileUpload>(upload.Id);

        await using var scope = _services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFileUploadRepository>();
        var context = scope.ServiceProvider.GetRequiredService<FinanceProcessorContext>();

        Assert.Null(await repository.GetByIdAsync(upload.Id, Token));
        Assert.Null(await repository.GetByHashAsync(upload.FileHash, Token));
        Assert.Equal(0, await repository.GetCountAsync(Token));

        var row = await context.FileUploads.IgnoreQueryFilters().SingleAsync(x => x.Id == upload.Id, Token);
        Assert.True(row.IsDeleted);
        Assert.NotNull(row.ModifiedAt);
    }

    [Fact]
    public async Task RemovedTransaction_IsKeptAsDeletedAndLeftOutOfTheTotals()
    {
        var upload = await TestServices.SeedUploadAsync(_services, _storage, CnabSamples.UniqueFile().Content);
        var kept = await AddTransactionAsync(upload.Id, 1, 10m);
        var removed = await AddTransactionAsync(upload.Id, 2, 25m);

        await RemoveAsync<Transaction>(removed.Id);

        await using var scope = _services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITransactionRepository>();
        var context = scope.ServiceProvider.GetRequiredService<FinanceProcessorContext>();

        var (items, totalCount) = await repository.GetPagedAsync(upload.Id, 1, 10, Token);
        Assert.Equal(kept.Id, Assert.Single(items).Id);
        Assert.Equal(1, totalCount);
        Assert.Equal(10m, await repository.GetTotalAmountAsync(upload.Id, Token));
        Assert.Equal(1, await repository.GetCountAsync(Token));

        Assert.True((await context.Transactions.IgnoreQueryFilters().SingleAsync(x => x.Id == removed.Id, Token)).IsDeleted);
    }

    private async Task RemoveAsync<TEntity>(Guid id)
        where TEntity : class
    {
        await using var scope = _services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceProcessorContext>();
        var entity = await context.Set<TEntity>().FindAsync([id], Token);
        context.Remove(entity!);
        await context.SaveChangesAsync(Token);
    }

    private async Task<Transaction> AddTransactionAsync(Guid fileUploadId,
        int lineNumber,
        decimal amount)
    {
        var transaction = new Transaction
        {
            Id = Guid.CreateVersion7(),
            FileUploadId = fileUploadId,
            LineNumber = lineNumber,
            Type = TransactionType.Credit,
            Date = new DateOnly(2019, 3, 1),
            Time = new TimeOnly(10, 0),
            Amount = amount,
            Cpf = "09620676017",
            CardNumber = "4753****3153",
            StoreOwnerName = "JOAO MACEDO",
            StoreName = "BAR DO JOAO"
        };

        await using var scope = _services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceProcessorContext>();
        context.Transactions.Add(transaction);
        await context.SaveChangesAsync(Token);

        return transaction;
    }

    public async ValueTask DisposeAsync() => await _services.DisposeAsync();
}
