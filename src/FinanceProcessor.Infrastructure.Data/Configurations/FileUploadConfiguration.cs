using FinanceProcessor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinanceProcessor.Infrastructure.Data.Configurations;

public class FileUploadConfiguration : EntityConfiguration<FileUpload>
{
    public override void Configure(EntityTypeBuilder<FileUpload> builder)
    {
        base.Configure(builder);

        builder.Property(e => e.FileName)
            .IsRequired()
            .HasMaxLength(FileUpload.MaxFileNameLength);

        builder.Property(e => e.BlobPath)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(e => e.FileSizeBytes)
            .IsRequired();

        builder.Property(e => e.FileHash)
            .IsRequired()
            .HasMaxLength(64)
            .IsFixedLength()
            .IsUnicode(false);

        builder.Property(e => e.UploadedAt)
            .IsRequired();

        builder.Property(e => e.CorrelationId)
            .HasMaxLength(100)
            .IsUnicode(false);

        builder.Property(e => e.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(e => e.NetAmount)
            .HasPrecision(18, 2);

        builder.Property(e => e.FailureReason)
            .HasMaxLength(FileUpload.MaxFailureReasonLength);

        builder.Property(e => e.RowVersion)
            .IsRowVersion();

        // The same content is imported only once, even when two uploads of it arrive at the same time. A deleted upload
        // does not count, so its file can be uploaded again.
        builder.HasIndex(e => e.FileHash)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        // Small index for the outbox publisher, which looks only for the uploads still to be published.
        builder.HasIndex(e => e.UploadedAt)
            .HasDatabaseName("IX_FileUploads_Unpublished")
            .HasFilter("[PublishedAt] IS NULL");
    }
}
