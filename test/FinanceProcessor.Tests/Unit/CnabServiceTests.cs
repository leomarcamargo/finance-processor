using FinanceProcessor.Application.Services;

namespace FinanceProcessor.Tests.Unit;

[Trait("Category", "Unit")]
public sealed class CnabServiceTests
{
    private readonly CnabService _service = new();

    [Fact]
    public void SampleLine_HasTheExpectedLength()
    {
        Assert.Equal(81, CnabSamples.ValidLine.Length);
    }

    [Fact]
    public void ValidateLine_WithValidLine_IsValid()
    {
        var result = _service.ValidateLine(CnabSamples.ValidLine, 1);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void ValidateLine_WithEmptyLine_IsInvalid()
    {
        var result = _service.ValidateLine("   ", 1);

        Assert.False(result.IsValid);
        Assert.Contains("Line is empty.", result.Errors);
    }

    [Fact]
    public void ValidateLine_WithShortLine_ReportsTheLength()
    {
        var result = _service.ValidateLine("3201903010000014200", 1);

        Assert.False(result.IsValid);
        Assert.Single(result.Errors);
        Assert.Contains("Invalid line length", result.Errors[0]);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("A")]
    public void ValidateLine_WithInvalidType_IsInvalid(string type)
    {
        var result = _service.ValidateLine(CnabSamples.Line(type: type), 1);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.StartsWith("Invalid type"));
    }

    [Theory]
    [InlineData("20191301")]
    [InlineData("20190230")]
    [InlineData("1899XXXX")]
    public void ValidateLine_WithInvalidDate_IsInvalid(string date)
    {
        var result = _service.ValidateLine(CnabSamples.Line(date: date), 1);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.StartsWith("Invalid date"));
    }

    [Fact]
    public void ValidateLine_WithNonNumericAmount_IsInvalid()
    {
        var result = _service.ValidateLine(CnabSamples.Line(amount: "00000ABC00"), 1);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.StartsWith("Invalid value"));
    }

    [Fact]
    public void ValidateLine_WithShortCpf_IsInvalid()
    {
        var result = _service.ValidateLine(CnabSamples.Line(cpf: "123456789  "), 1);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.StartsWith("Invalid CPF"));
    }

    [Theory]
    [InlineData("246060")]
    [InlineData("126160")]
    [InlineData("12AB00")]
    public void ValidateLine_WithInvalidTime_IsInvalid(string time)
    {
        var result = _service.ValidateLine(CnabSamples.Line(time: time), 1);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.StartsWith("Invalid time"));
    }

    [Fact]
    public void ValidateLine_WithoutStoreOwnerAndName_ReportsBothFields()
    {
        var result = _service.ValidateLine(CnabSamples.Line(storeOwner: "", storeName: ""), 1);

        Assert.False(result.IsValid);
        Assert.Contains("Store owner name cannot be empty.", result.Errors);
        Assert.Contains("Store name cannot be empty.", result.Errors);
    }

    [Fact]
    public void ValidateFile_WithOnlyValidLines_IsValid()
    {
        var content = string.Join("\n", CnabSamples.Line(type: "1"), CnabSamples.Line(type: "2")) + "\n";

        var result = _service.ValidateFile(content);

        Assert.True(result.IsValid);
        Assert.Equal(2, result.ValidLines);
        Assert.Equal(0, result.InvalidLines);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void ValidateFile_WithAnInvalidLine_ReportsTheLineAndTheField()
    {
        var content = string.Join("\r\n", CnabSamples.ValidLine, CnabSamples.Line(time: "999999"));

        var result = _service.ValidateFile(content);

        Assert.False(result.IsValid);
        Assert.Equal(1, result.ValidLines);
        Assert.Equal(1, result.InvalidLines);

        var error = Assert.Single(result.Errors);
        Assert.Equal(2, error.LineNumber);
        Assert.Equal("Time", error.FailedField);
    }

    [Fact]
    public void ValidateFile_DoesNotCountTheTrailingNewLineAsARecord()
    {
        var content = string.Join("\n", CnabSamples.ValidLine, "invalid line") + "\n";

        var result = _service.ValidateFile(content);

        Assert.Equal(2, result.TotalLines);
        Assert.Equal("File has 1 invalid records out of 2 total.", result.Message);
    }

    [Fact]
    public void ValidateFile_WithoutValidLines_IsInvalid()
    {
        var result = _service.ValidateFile(string.Empty);

        Assert.False(result.IsValid);
        Assert.Equal("File has no valid records.", result.Message);
    }

    [Fact]
    public void ParseValidLines_MapsEveryField()
    {
        var transaction = Assert.Single(_service.ParseValidLines(CnabSamples.ValidLine));

        Assert.Equal(3, transaction.Type);
        Assert.Equal(new DateOnly(2019, 3, 1), transaction.Date);
        Assert.Equal(142.00m, transaction.Amount);
        Assert.Equal("09620676017", transaction.Cpf);
        Assert.Equal("4753****3153", transaction.CardNumber);
        Assert.Equal(new TimeOnly(15, 34, 53), transaction.Time);
        Assert.Equal("JOAO MACEDO", transaction.StoreOwnerName);
        Assert.Equal("BAR DO JOAO", transaction.StoreName);
    }

    [Fact]
    public void ParseValidLines_SkipsInvalidAndBlankLines()
    {
        var content = string.Join("\n", CnabSamples.ValidLine, "", "invalid line", CnabSamples.Line(type: "9"));

        var transactions = _service.ParseValidLines(content);

        Assert.Equal(2, transactions.Count);
        Assert.Equal([3, 9], transactions.Select(t => t.Type));
    }
}
