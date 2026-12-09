using System.Security.Cryptography;

namespace FinanceProcessor.Application.Files;

public static class FileHash
{
    /// <summary>SHA-256 of the content, in lowercase hexadecimal: the identity of a file for duplicate detection.</summary>
    public static string Compute(ReadOnlySpan<byte> content) => Convert.ToHexStringLower(SHA256.HashData(content));
}
