using Microsoft.EntityFrameworkCore;
using FinanceProcessor.Domain.Entities;
using FinanceProcessor.Infrastructure.Data.Configurations;
using FinanceProcessor.Infrastructure.Data.Interceptors;

namespace FinanceProcessor.Infrastructure.Data.Contexts;

public class FinanceProcessorContext(DbContextOptions<FinanceProcessorContext> options) : DbContext(options)
{
    public DbSet<FileUpload> FileUploads { get; set; }
    public DbSet<Transaction> Transactions { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new FileUploadConfiguration());
        modelBuilder.ApplyConfiguration(new TransactionConfiguration());

        modelBuilder.HasDefaultSchema("domain");
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.AddInterceptors(new AuditSaveChangesInterceptor());
    }
}