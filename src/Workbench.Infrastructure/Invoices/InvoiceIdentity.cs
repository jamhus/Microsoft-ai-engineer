using System.Text.RegularExpressions;
using Workbench.Contracts.Invoices;

namespace Workbench.Infrastructure.Invoices;

/// <summary>
/// Pure payment-identity logic (ADR 014): find Bankgiro / Plusgiro / OCR candidates, normalise
/// them to digits, and build the deterministic invoice id. No Azure types, so it is easy to test.
/// </summary>
public static partial class InvoiceIdentity
{
    public record Candidates(
        IReadOnlyList<string> Bankgiro,
        IReadOnlyList<string> Plusgiro,
        IReadOnlyList<string> Ocr);

    /// <summary>Bankgiro has 7 or 8 digits.</summary>
    public static string? NormalizeBankgiro(string? raw)
    {
        var d = Digits(raw);
        return d.Length is 7 or 8 ? d : null;
    }

    /// <summary>Plusgiro has 2 to 8 digits.</summary>
    public static string? NormalizePlusgiro(string? raw)
    {
        var d = Digits(raw);
        return d.Length is >= 2 and <= 8 ? d : null;
    }

    /// <summary>An OCR reference has 2 to 25 digits.</summary>
    public static string? NormalizeOcr(string? raw)
    {
        var d = Digits(raw);
        return d.Length is >= 2 and <= 25 ? d : null;
    }

    /// <summary>OCR numbers carry a Luhn (mod 10) check digit.</summary>
    public static bool HasValidOcrChecksum(string ocr)
    {
        var sum = 0;
        for (var i = 0; i < ocr.Length; i++)
        {
            var n = ocr[ocr.Length - 1 - i] - '0';
            if (i % 2 == 1) { n *= 2; if (n > 9) n -= 9; }
            sum += n;
        }
        return sum % 10 == 0;
    }

    public static string BuildId(PaymentAccountType type, string account, string ocr) =>
        $"{(type == PaymentAccountType.Bankgiro ? "BG" : "PG")}-{account}_{ocr}";

    /// <summary>
    /// Collects candidates from key-value pairs (labels such as "Bankgiro", "OCR-nummer") first,
    /// then from inline "Label: value" text as a fallback. Values are normalised and de-duplicated.
    /// </summary>
    public static Candidates Extract(IEnumerable<(string Key, string? Value)> pairs, string content)
    {
        var bg = new List<string>();
        var pg = new List<string>();
        var ocr = new List<string>();

        void Add(List<string> list, string? v) { if (v is not null && !list.Contains(v)) list.Add(v); }

        foreach (var (key, value) in pairs)
        {
            var k = key.ToLowerInvariant();
            if (k.Contains("bankgiro")) Add(bg, NormalizeBankgiro(value));
            else if (k.Contains("plusgiro")) Add(pg, NormalizePlusgiro(value));
            else if (OcrKey().IsMatch(k)) Add(ocr, NormalizeOcr(value));
        }

        foreach (Match m in InlineBankgiro().Matches(content)) Add(bg, NormalizeBankgiro(m.Groups[1].Value));
        foreach (Match m in InlinePlusgiro().Matches(content)) Add(pg, NormalizePlusgiro(m.Groups[1].Value));
        foreach (Match m in InlineOcr().Matches(content)) Add(ocr, NormalizeOcr(m.Groups[1].Value));

        return new Candidates(bg, pg, ocr);
    }

    private static string Digits(string? s) => new((s ?? "").Where(char.IsDigit).ToArray());

    [GeneratedRegex(@"\bocr\b")]
    private static partial Regex OcrKey();

    [GeneratedRegex(@"bankgiro(?:nummer|nr)?\.?[ \t]*:?[ \t]*(\d{3,4}[ \t]?-[ \t]?\d{4}|\d{7,8})\b", RegexOptions.IgnoreCase)]
    private static partial Regex InlineBankgiro();

    [GeneratedRegex(@"plusgiro(?:nummer|nr)?\.?[ \t]*:?[ \t]*(\d[\d ]{0,8}-[ \t]?\d)\b", RegexOptions.IgnoreCase)]
    private static partial Regex InlinePlusgiro();

    [GeneratedRegex(@"\bocr(?:[- ]?(?:nummer|nr))?\.?[ \t]*:?[ \t]*(\d[\d ]{0,23}\d)\b", RegexOptions.IgnoreCase)]
    private static partial Regex InlineOcr();
}
