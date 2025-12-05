using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FinanceProcessor.Domain.Entities;

namespace FinanceProcessor.Infrastructure.Data.Configurations;

public class FileUploadConfiguration : EntityConfiguration<FileUpload>
{
    public override void Configure(EntityTypeBuilder<FileUpload> builder)
    {
        base.Configure(builder);

        builder.Property(e => e.FileName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(e => e.BlobPath)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(e => e.FileSizeBytes)
            .IsRequired();

        builder.Property(e => e.FileHash)
            .HasMaxLength(128);

        builder.Property(e => e.UploadedAt)
            .IsRequired();
    }
}
