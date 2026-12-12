using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace TruckFlow.Services;

public static class Csv
{
    public static FileContentResult Build(string fileName, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string?>> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(";", headers.Select(Escape)));
        foreach (var row in rows)
            sb.AppendLine(string.Join(";", row.Select(Escape)));

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return new FileContentResult(bytes, "text/csv; charset=utf-8") { FileDownloadName = fileName };
    }

    private static string Escape(string? value)
    {
        var text = value ?? "";
        if (text.Contains(';') || text.Contains('"') || text.Contains('\n') || text.Contains('\r'))
            text = "\"" + text.Replace("\"", "\"\"") + "\"";
        return text;
    }
}
