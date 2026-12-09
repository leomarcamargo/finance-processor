using FinanceProcessor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinanceProcessor.Infrastructure.Data.Configurations;

public class TransactionConfiguration : EntityConfiguration<Transaction>
{
    public override void Configure(EntityTypeBuilder<Transaction> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.LineNumber)
            .IsRequired();

        builder.Property(x => x.Type)
            .IsRequired();

        builder.Property(x => x.Date)
            .IsRequired();

        builder.Property(x => x.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.Cpf)
            .HasMaxLength(11)
            .IsRequired();

        builder.Property(x => x.CardNumber)
            .HasMaxLength(12)
            .IsRequired();

        builder.Property(x => x.Time)
            .IsRequired();

        builder.Property(x => x.StoreOwnerName)
            .HasMaxLength(14)
            .IsRequired();

        builder.Property(x => x.StoreName)
            .HasMaxLength(19)
            .IsRequired();

        builder.Property(x => x.FileUploadId)
            .IsRequired();

        builder.HasOne(x => x.FileUpload)
            .WithMany()
            .HasForeignKey(x => x.FileUploadId)
            .OnDelete(DeleteBehavior.Cascade);

        // A line of a file is imported only once, even when the import request is delivered twice. Deleted rows do not
        // count, so the same file can be imported again after it was deleted.
        builder.HasIndex(x => new { x.FileUploadId, x.LineNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        // Matches the order of the transaction list, so a page is read from the index.
        builder.HasIndex(x => new { x.Date, x.Time, x.Id })
            .IsDescending(true, true, true);
    }
}
