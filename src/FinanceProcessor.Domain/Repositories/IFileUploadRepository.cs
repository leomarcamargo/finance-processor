using FinanceProcessor.Domain.Abstractions;
using FinanceProcessor.Domain.Entities;

namespace FinanceProcessor.Domain.Repositories;

public interface IFileUploadRepository : IRepository<FileUpload>
{
    Task<(List<FileUpload> Items, int TotalCount)> GetPagedAsync(int page, 
        int pageSize, 
        CancellationToken cancellationToken = default);

    Task<int> GetCountAsync(CancellationToken cancellationToken = default);

    Task<DateTime?> GetLastUploadDateAsync(CancellationToken cancellationToken = default);
}
