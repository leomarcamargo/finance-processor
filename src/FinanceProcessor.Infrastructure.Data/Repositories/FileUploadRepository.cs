using Microsoft.EntityFrameworkCore;
using FinanceProcessor.Domain.Entities;
using FinanceProcessor.Domain.Repositories;
using FinanceProcessor.Infrastructure.Data.Contexts;

namespace FinanceProcessor.Infrastructure.Data.Repositories;

public class FileUploadRepository(FinanceProcessorContext context) 
    : Repository<FileUpload>(context), IFileUploadRepository
{
    private readonly FinanceProcessorContext _context = context;

    public async Task<(List<FileUpload> Items, int TotalCount)> GetPagedAsync(int page, 
        int pageSize, 
        CancellationToken cancellationToken = default)
    {
        var totalCount = await _context.FileUploads.CountAsync(cancellationToken);
        var items = await _context.FileUploads
            .OrderByDescending(x => x.UploadedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<int> GetCountAsync(CancellationToken cancellationToken = default)
    {
        return await _context.FileUploads.CountAsync(cancellationToken);
    }

    public async Task<DateTime?> GetLastUploadDateAsync(CancellationToken cancellationToken = default)
    {
        return await _context.FileUploads
            .OrderByDescending(x => x.UploadedAt)
            .Select(x => (DateTime?)x.UploadedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
