using System.Text;

namespace FinanceProcessor.Application.Cnab;

/// <summary>
/// Turns the bytes of a CNAB file into text. Banks write these files in UTF-8 (sometimes with a byte order mark) or
/// in ISO-8859-1. The content is read as strict UTF-8 first and, when it is not valid UTF-8, as ISO-8859-1, so an
/// accented name is never replaced by a placeholder character.
/// </summary>
public static class CnabDecoder
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static string Decode(ReadOnlySpan<byte> content)
    {
        var preamble = Encoding.UTF8.Preamble;
        if (content.StartsWith(preamble))
            content = content[preamble.Length..];

        try
        {
            return StrictUtf8.GetString(content);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(content);
        }
    }
}
