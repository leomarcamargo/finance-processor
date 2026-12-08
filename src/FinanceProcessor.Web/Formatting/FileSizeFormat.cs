using System.Globalization;

namespace FinanceProcessor.Web.Formatting;

/// <summary>Formats a size in bytes with the largest unit that keeps it above one, such as <c>512 B</c> and <c>1.5 MB</c>.</summary>
public static class FileSizeFormat
{
    private static readonly string[] Units = ["B", "KB", "MB", "GB"];

    public static string Format(long bytes)
    {
        double size = bytes;
        var unit = 0;

        while (size >= 1024 && unit < Units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return $"{size.ToString(unit == 0 ? "0" : "0.##", CultureInfo.InvariantCulture)} {Units[unit]}";
    }
}
