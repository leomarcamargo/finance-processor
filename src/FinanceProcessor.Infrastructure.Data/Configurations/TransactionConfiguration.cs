using FinanceProcessor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinanceProcessor.Infrastructure.Data.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.HasKey(x => x.Id);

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

        builder.HasIndex(x => x.FileUploadId);
    }
}
