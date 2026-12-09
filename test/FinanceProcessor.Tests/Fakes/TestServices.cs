using FinanceProcessor.Application;
using FinanceProcessor.Domain.Abstractions;
using FinanceProcessor.Domain.Entities;
using FinanceProcessor.Domain.Repositories;
using FinanceProcessor.Infrastructure.Core.Storage;
using FinanceProcessor.Infrastructure.Data;
using FinanceProcessor.Infrastructure.Data.Contexts;
using FinanceProcessor.Infrastructure.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceProcessor.Tests.Fakes;

/// <summary>
/// The services of the API and the worker over an EF Core in-memory database shared by every scope. It checks the
/// service lifetimes the same way the applications do.
/// </summary>
internal static class TestServices
{
    public static ServiceProvider Build(InMemoryStorageProvider storage,
        Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        var databaseName = Guid.NewGuid().ToString();

        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddApplicationServices();
        services.AddDbContext<FinanceProcessorContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IFileUploadRepository, FileUploadRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddSingleton<IStorageProvider>(storage);

        configure?.Invoke(services);

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    /// <summary>Stores a file and its upload row, as the upload endpoint does.</summary>
    public static async Task<FileUpload> SeedUploadAsync(IServiceProvider services,
        InMemoryStorageProvider storage,
        byte[] content,
        string? correlationId = null)
    {
        var id = Guid.CreateVersion7();
        var blobName = $"uploads/{id:N}.txt";
        await storage.UploadFileAsync(content, blobName, StorageContainers.CnabFiles, CancellationToken.None);

        var upload = FileUpload.Create(id,
            "file.txt",
            blobName,
            content.Length,
            Application.Files.FileHash.Compute(content),
            correlationId,
            DateTimeOffset.UtcNow.AddMinutes(-5));

        await using var scope = services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IFileUploadRepository>().Add(upload);
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken.None);

        return upload;
    }

    public static async Task<FileUpload> ReloadAsync(IServiceProvider services,
        Guid id)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceProcessorContext>();
        return await context.FileUploads.AsNoTracking().SingleAsync(x => x.Id == id);
    }

    public static async Task<List<Transaction>> TransactionsOfAsync(IServiceProvider services,
        Guid fileUploadId)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceProcessorContext>();
        return await context.Transactions.AsNoTracking().Where(x => x.FileUploadId == fileUploadId).OrderBy(x => x.LineNumber).ToListAsync();
    }
}
