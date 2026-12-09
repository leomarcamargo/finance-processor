using System.Globalization;
using FinanceProcessor.Application.Cnab;
using FinanceProcessor.Domain.Enums;

namespace FinanceProcessor.Tests.Unit;

[Trait("Category", "Unit")]
public sealed class CnabServiceTests
{
    private readonly CnabService _service = new(TimeProvider.System);

    private static IEnumerable<string> Messages(FinanceProcessor.Application.DTOs.CnabLineValidationResultDto result) =>
        result.Errors.Select(error => error.ErrorMessage);

    [Fact]
    public void SampleLine_HasTheExpectedLength()
    {
        Assert.Equal(CnabService.LineLength, CnabSamples.ValidLine.Length);
    }

    [Fact]
    public void ValidateLine_WithValidLine_IsValid()
    {
        var result = _service.ValidateLine(CnabSamples.ValidLine, 1);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void ValidateLine_WithTrailingSpacesOmitted_IsValid()
    {
        var result = _service.ValidateLine(CnabSamples.ValidLine.TrimEnd(), 1);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidateLine_WithEmptyLine_IsInvalid()
    {
        var result = _service.ValidateLine("   ", 1);

        Assert.False(result.IsValid);
        Assert.Contains("Line is empty.", Messages(result));
    }

    [Theory]
    [InlineData("3201903010000014200")]
    [InlineData("3201903010000014200096206760174753****3153153453JOAO MACEDO   BAR DO JOAO        EXTRA")]
    public void ValidateLine_WithWrongLength_ReportsTheLength(string line)
    {
        var result = _service.ValidateLine(line, 1);

        var error = Assert.Single(result.Errors);
        Assert.Equal("LineLength", error.FailedField);
        Assert.Contains("Invalid line length", error.ErrorMessage);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("A")]
    public void ValidateLine_WithInvalidType_IsInvalid(string type)
    {
        var result = _service.ValidateLine(CnabSamples.Line(type: type), 1);

        Assert.Contains(result.Errors, error => error.FailedField == "Type");
    }

    [Theory]
    [InlineData("20191301")]
    [InlineData("20190230")]
    [InlineData("1899XXXX")]
    [InlineData("18991231")]
    public void ValidateLine_WithInvalidDate_IsInvalid(string date)
    {
        var result = _service.ValidateLine(CnabSamples.Line(date: date), 1);

        Assert.Contains(result.Errors, error => error.FailedField == "Date");
    }

    [Theory]
    [InlineData("00000ABC00")]
    [InlineData("+000014200")]
    [InlineData("   1420000")]
    [InlineData("-000014200")]
    [InlineData("0000000000")]
    public void ValidateLine_WithAmountThatIsNotPositiveDigits_IsInvalid(string amount)
    {
        var result = _service.ValidateLine(CnabSamples.Line(amount: amount), 1);

        Assert.Contains(result.Errors, error => error.FailedField == "Amount");
    }

    [Theory]
    [InlineData("123456789  ")]
    [InlineData("096.206.760")]
    public void ValidateLine_WithCpfThatIsNotElevenDigits_IsInvalid(string cpf)
    {
        var result = _service.ValidateLine(CnabSamples.Line(cpf: cpf), 1);

        Assert.Contains(result.Errors, error => error.FailedField == "CPF");
    }

    [Theory]
    [InlineData("246060")]
    [InlineData("126160")]
    [InlineData("12AB00")]
    public void ValidateLine_WithInvalidTime_IsInvalid(string time)
    {
        var result = _service.ValidateLine(CnabSamples.Line(time: time), 1);

        Assert.Contains(result.Errors, error => error.FailedField == "Time");
    }

    [Fact]
    public void ValidateLine_WithoutStoreOwnerAndName_ReportsBothFields()
    {
        var result = _service.ValidateLine(CnabSamples.Line(storeOwner: "", storeName: "").PadRight(CnabService.LineLength), 1);

        Assert.Contains(result.Errors, error => error.FailedField == "StoreOwner");
        Assert.Contains(result.Errors, error => error.FailedField == "StoreName");
    }

    [Fact]
    public void ValidateLine_DateRule_DoesNotDependOnTheCultureOfTheServer()
    {
        var original = CultureInfo.CurrentCulture;

        try
        {
            // Thai uses the Buddhist calendar: 2019 there is not 2019 in the file.
            CultureInfo.CurrentCulture = new CultureInfo("th-TH");

            Assert.True(_service.ValidateLine(CnabSamples.ValidLine, 1).IsValid);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void ValidateLine_WithDateAfterNextYear_IsInvalid()
    {
        var service = new CnabService(new FixedTimeProvider(new DateTimeOffset(2020, 6, 1, 0, 0, 0, TimeSpan.Zero)));

        Assert.True(service.ValidateLine(CnabSamples.Line(date: "20211231"), 1).IsValid);
        Assert.False(service.ValidateLine(CnabSamples.Line(date: "20220101"), 1).IsValid);
    }

    [Fact]
    public void ValidateFile_WithOnlyValidLines_IsValid()
    {
        var content = string.Join("\n", CnabSamples.Line(type: "1"), CnabSamples.Line(type: "2")) + "\n";

        var result = _service.ValidateFile(content);

        Assert.True(result.IsValid);
        Assert.Equal(2, result.ValidLines);
        Assert.Equal(0, result.InvalidLines);
    }

    [Fact]
    public void ValidateFile_WithAnInvalidLine_ReportsTheLineAndTheField()
    {
        var content = string.Join("\r\n", CnabSamples.ValidLine, CnabSamples.Line(time: "999999"));

        var result = _service.ValidateFile(content);

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal(2, error.LineNumber);
        Assert.Equal("Time", error.FailedField);
    }

    [Fact]
    public void ValidateFile_WithBlankLineInTheMiddle_IsInvalid()
    {
        var result = _service.ValidateFile(CnabSamples.ValidLine + "\n\n" + CnabSamples.ValidLine);

        Assert.False(result.IsValid);
        Assert.Equal(2, Assert.Single(result.Errors).LineNumber);
    }

    [Fact]
    public void ValidateFile_DoesNotCountTrailingNewLinesAsRecords()
    {
        var content = string.Join("\n", CnabSamples.ValidLine, "invalid line") + "\n\n\n";

        var result = _service.ValidateFile(content);

        Assert.Equal(2, result.TotalLines);
        Assert.Equal("File has 1 invalid records out of 2 total.", result.Message);
    }

    [Fact]
    public void ValidateFile_WithoutRecords_IsInvalid()
    {
        var result = _service.ValidateFile(string.Empty);

        Assert.False(result.IsValid);
        Assert.Equal("File has no records.", result.Message);
    }

    [Fact]
    public void Parse_MapsEveryFieldAndTheLineNumber()
    {
        var transactions = _service.Parse(CnabSamples.Line(type: "1") + "\n" + CnabSamples.ValidLine);

        Assert.Equal(2, transactions.Count);
        var transaction = transactions[1];
        Assert.Equal(2, transaction.LineNumber);
        Assert.Equal(TransactionType.Financing, transaction.Type);
        Assert.Equal(new DateOnly(2019, 3, 1), transaction.Date);
        Assert.Equal(142.00m, transaction.Amount);
        Assert.Equal("09620676017", transaction.Cpf);
        Assert.Equal("4753****3153", transaction.CardNumber);
        Assert.Equal(new TimeOnly(15, 34, 53), transaction.Time);
        Assert.Equal("JOAO MACEDO", transaction.StoreOwnerName);
        Assert.Equal("BAR DO JOAO", transaction.StoreName);
    }

    [Fact]
    public void Parse_WithAnyInvalidLine_RejectsTheWholeFile()
    {
        var exception = Assert.Throws<CnabFormatException>(() => _service.Parse(CnabSamples.ValidLine + "\ninvalid line"));

        Assert.Equal(2, Assert.Single(exception.Errors).LineNumber);
    }

    [Fact]
    public void Parse_WithEmptyFile_Throws()
    {
        Assert.Throws<CnabFormatException>(() => _service.Parse(string.Empty));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
