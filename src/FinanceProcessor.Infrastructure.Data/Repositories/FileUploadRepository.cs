using FinanceProcessor.Domain.Entities;
using FinanceProcessor.Domain.Repositories;
using FinanceProcessor.Infrastructure.Data.Contexts;
using Microsoft.EntityFrameworkCore;

namespace FinanceProcessor.Infrastructure.Data.Repositories;

public class FileUploadRepository(FinanceProcessorContext context)
    : Repository<FileUpload>(context), IFileUploadRepository
{
    public Task<FileUpload?> GetByHashAsync(string fileHash,
        CancellationToken cancellationToken) =>
        Context.FileUploads.AsNoTracking().FirstOrDefaultAsync(x => x.FileHash == fileHash, cancellationToken);

    public async Task<IReadOnlyList<FileUpload>> GetUnpublishedAsync(DateTimeOffset uploadedBefore,
        int maxCount,
        CancellationToken cancellationToken) =>
        await Context.FileUploads
            .Where(x => x.PublishedAt == null && x.UploadedAt < uploadedBefore)
            .OrderBy(x => x.UploadedAt)
            .Take(maxCount)
            .ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<FileUpload> Items, int TotalCount)> GetPagedAsync(int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var totalCount = await Context.FileUploads.CountAsync(cancellationToken);
        var items = await Context.FileUploads
            .AsNoTracking()
            .OrderByDescending(x => x.UploadedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<int> GetCountAsync(CancellationToken cancellationToken) =>
        Context.FileUploads.CountAsync(cancellationToken);

    public Task<DateTimeOffset?> GetLastUploadDateAsync(CancellationToken cancellationToken) =>
        Context.FileUploads
            .OrderByDescending(x => x.UploadedAt)
            .Select(x => (DateTimeOffset?)x.UploadedAt)
            .FirstOrDefaultAsync(cancellationToken);
}
