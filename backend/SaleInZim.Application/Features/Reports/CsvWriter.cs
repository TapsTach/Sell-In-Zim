using System.Globalization;
using System.Text;

namespace SaleInZim.Application.Features.Reports;

/// <summary>
/// Minimal RFC-4180 CSV builder shared by the Reports export slices. Lives in the Reports feature
/// folder because it is used only by report exports; promote to a shared location if a third area
/// ever needs CSV generation.
/// </summary>
internal sealed class CsvWriter
{
    private readonly StringBuilder _sb = new();

    public CsvWriter Row(params object?[] cells)
    {
        for (var i = 0; i < cells.Length; i++)
        {
            if (i > 0)
            {
                _sb.Append(',');
            }

            _sb.Append(Escape(cells[i]));
        }

        _sb.Append("\r\n");
        return this;
    }

    /// <summary>UTF-8 bytes of the accumulated CSV, with a BOM so Excel renders accents correctly.</summary>
    public byte[] ToBytes()
    {
        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(_sb.ToString());
        var result = new byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, result, preamble.Length, body.Length);
        return result;
    }

    private static string Escape(object? cell)
    {
        var text = cell switch
        {
            null => string.Empty,
            decimal d => d.ToString("0.00", CultureInfo.InvariantCulture),
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => cell.ToString() ?? string.Empty,
        };

        // Formula-injection hardening: product names/SKUs are user-controlled, so a cell beginning
        // with =, +, -, or @ could be interpreted as a formula when opened in Excel/Sheets. Prefix
        // a single quote to force the spreadsheet to treat the value as text.
        if (text.Length > 0 && text[0] is '=' or '+' or '-' or '@')
        {
            text = "'" + text;
        }

        if (text.Contains('"') || text.Contains(',') || text.Contains('\n') || text.Contains('\r'))
        {
            return $"\"{text.Replace("\"", "\"\"")}\"";
        }

        return text;
    }
}
