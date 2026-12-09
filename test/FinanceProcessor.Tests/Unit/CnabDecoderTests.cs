using System.Text;
using FinanceProcessor.Application.Cnab;

namespace FinanceProcessor.Tests.Unit;

[Trait("Category", "Unit")]
public sealed class CnabDecoderTests
{
    [Fact]
    public void Decode_RemovesTheUtf8ByteOrderMark()
    {
        var content = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(CnabSamples.ValidLine)).ToArray();

        var text = CnabDecoder.Decode(content);

        Assert.Equal(CnabSamples.ValidLine, text);
        Assert.True(new CnabService(TimeProvider.System).ValidateFile(text).IsValid);
    }

    [Fact]
    public void Decode_ReadsUtf8Accents()
    {
        var line = CnabSamples.Line(storeOwner: "JOÃO MACEDO");

        Assert.Equal(line, CnabDecoder.Decode(Encoding.UTF8.GetBytes(line)));
    }

    [Fact]
    public void Decode_ReadsIso88591WhenTheContentIsNotUtf8()
    {
        var line = CnabSamples.Line(storeOwner: "JOÃO MACEDO");

        var text = CnabDecoder.Decode(Encoding.Latin1.GetBytes(line));

        Assert.Equal(line, text);
        Assert.DoesNotContain('\uFFFD', text);
        Assert.Equal("JOÃO MACEDO", new CnabService(TimeProvider.System).Parse(text).Single().StoreOwnerName);
    }
}
