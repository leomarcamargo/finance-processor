using FinanceProcessor.Domain.Entities;
using FinanceProcessor.Domain.Enums;

namespace FinanceProcessor.Tests.Unit;

[Trait("Category", "Unit")]
public sealed class DomainTests
{
    [Theory]
    [InlineData(TransactionType.Debit, 10.5, 10.5)]
    [InlineData(TransactionType.BankSlip, 10.5, -10.5)]
    [InlineData(TransactionType.Financing, 10.5, -10.5)]
    [InlineData(TransactionType.Credit, 10.5, 10.5)]
    [InlineData(TransactionType.LoanReceipt, 10.5, 10.5)]
    [InlineData(TransactionType.Sales, 10.5, 10.5)]
    [InlineData(TransactionType.TedReceipt, 10.5, 10.5)]
    [InlineData(TransactionType.DocReceipt, 10.5, 10.5)]
    [InlineData(TransactionType.Rent, 10.5, -10.5)]
    public void ApplySign_GivesExpensesANegativeAmount(TransactionType type,
        double amount,
        double expected)
    {
        Assert.Equal((decimal)expected, type.ApplySign((decimal)amount));
    }

    [Fact]
    public void ApplySign_RejectsANegativeAmount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TransactionType.Credit.ApplySign(-1m));
    }

    [Fact]
    public void FileUpload_FollowsItsLifeCycle()
    {
        var upload = NewUpload();
        Assert.Equal(FileUploadStatus.Pending, upload.Status);
        Assert.Null(upload.PublishedAt);

        var publishedAt = new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);
        upload.MarkPublished(publishedAt);
        upload.MarkPublished(publishedAt.AddMinutes(1));
        Assert.Equal(publishedAt, upload.PublishedAt);

        upload.StartProcessing();
        upload.StartProcessing();
        Assert.Equal(FileUploadStatus.Processing, upload.Status);

        upload.CompleteImport(3, -12.34m, publishedAt.AddMinutes(2));
        Assert.Equal(FileUploadStatus.Imported, upload.Status);
        Assert.Equal(3, upload.TransactionCount);
        Assert.Equal(-12.34m, upload.NetAmount);
        Assert.True(upload.IsFinal);
    }

    [Fact]
    public void FileUpload_CannotBeProcessedOrFailedAfterAFinalStatus()
    {
        var upload = NewUpload();
        upload.StartProcessing();
        upload.CompleteImport(1, 1m, DateTimeOffset.UtcNow);

        Assert.Throws<InvalidOperationException>(upload.StartProcessing);
        Assert.Throws<InvalidOperationException>(() => upload.Fail("late failure", DateTimeOffset.UtcNow));
    }

    [Fact]
    public void FileUpload_CannotCompleteWithoutProcessing()
    {
        Assert.Throws<InvalidOperationException>(() => NewUpload().CompleteImport(1, 1m, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void FileUpload_FailureKeepsAShortReason()
    {
        var upload = NewUpload();

        upload.Fail(new string('x', 5000), DateTimeOffset.UtcNow);

        Assert.Equal(FileUploadStatus.Failed, upload.Status);
        Assert.Equal(FileUpload.MaxFailureReasonLength, upload.FailureReason!.Length);
    }

    [Fact]
    public void FileUpload_RejectsANameLongerThanTheColumn()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FileUpload.Create(Guid.NewGuid(),
            new string('a', FileUpload.MaxFileNameLength + 1),
            "uploads/x.txt",
            10,
            "hash",
            null,
            DateTimeOffset.UtcNow));
    }

    private static FileUpload NewUpload() =>
        FileUpload.Create(Guid.NewGuid(), "file.txt", "uploads/x.txt", 10, "hash", "correlation", DateTimeOffset.UtcNow);
}
