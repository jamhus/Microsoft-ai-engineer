using System.Globalization;
using System.Text.RegularExpressions;
using Azure.AI.DocumentIntelligence;
using Workbench.Contracts.Invoices;

namespace Workbench.Infrastructure.Invoices;

/// <summary>
/// Maps a Document Intelligence prebuilt-invoice result to the typed <see cref="Invoice"/>,
/// derives the VAT summary from the lines, validates, and decides Ok / NeedsReview.
/// Any validation issue means NeedsReview; an identity is only built when it is unambiguous.
/// </summary>
public static partial class InvoiceMapper
{
    private const decimal Tolerance = 0.05m; // öresavrundning

    public static InvoiceAnalysisResult Map(AnalyzeResult result)
    {
        var issues = new List<string>();
        var doc = result.Documents.FirstOrDefault();
        if (doc is null)
        {
            return new InvoiceAnalysisResult(InvoiceOutcome.NeedsReview, Empty(),
                ["Ingen faktura kunde läsas ut ur dokumentet."]);
        }

        var f = doc.Fields;
        var vatNumber = Text(f, "VendorTaxId");
        var orgNumber = OrgNumberFrom(vatNumber) ?? OrgNumberFrom(result.Content);

        var lines = MapLines(f);
        var vatSummary = BuildVatSummary(lines, issues);

        var subTotal = Money(f, "SubTotal");
        var totalTax = Money(f, "TotalTax");
        var total = Money(f, "InvoiceTotal") ?? Money(f, "AmountDue");
        var currency = (f.TryGetValue("InvoiceTotal", out var t) ? t.ValueCurrency?.CurrencyCode : null) ?? "SEK";

        // Payment identity (ADR 014): Bankgiro or Plusgiro, plus OCR. Never invent an id.
        var pairs = result.KeyValuePairs.Select(k => (k.Key.Content, k.Value?.Content));
        var candidates = InvoiceIdentity.Extract(pairs, result.Content);
        var (accountType, account) = ResolveAccount(candidates, issues);
        var ocr = ResolveOcr(candidates, issues);
        string? id = accountType is not null && account is not null && ocr is not null
            ? InvoiceIdentity.BuildId(accountType.Value, account, ocr)
            : null;

        // Required fields and arithmetic checks.
        var invoiceNumber = Text(f, "InvoiceId");
        if (invoiceNumber is null) issues.Add("Fakturanummer saknas.");
        if (Text(f, "VendorName") is null) issues.Add("Leverantörens namn saknas.");
        if (total is null) issues.Add("Totalbelopp saknas.");
        if (lines.Count == 0) issues.Add("Inga fakturarader kunde läsas ut.");

        var lineSum = lines.Where(l => l.Amount is not null).Sum(l => l.Amount!.Value);
        if (subTotal is not null && lines.Count > 0 && Math.Abs(lineSum - subTotal.Value) > Tolerance)
            issues.Add($"Radsumman ({lineSum:0.00}) stämmer inte med delsumman ({subTotal.Value:0.00}).");

        var vatSum = vatSummary.Sum(v => v.VatAmount);
        if (totalTax is not null && vatSummary.Count > 0 && Math.Abs(vatSum - totalTax.Value) > Tolerance)
            issues.Add($"Beräknad moms ({vatSum:0.00}) stämmer inte med utläst moms ({totalTax.Value:0.00}).");

        if (subTotal is not null && total is not null && vatSummary.Count > 0
            && Math.Abs(subTotal.Value + vatSum - total.Value) > Tolerance)
            issues.Add($"Delsumma + moms ({subTotal.Value + vatSum:0.00}) stämmer inte med totalen ({total.Value:0.00}).");

        var invoice = new Invoice(
            id,
            Text(f, "VendorName"),
            orgNumber,
            vatNumber,
            Text(f, "VendorAddress"),
            Text(f, "CustomerName"),
            invoiceNumber,
            Date(f, "InvoiceDate"),
            Date(f, "DueDate"),
            Text(f, "PaymentTerm"),
            accountType,
            account,
            ocr,
            currency,
            subTotal,
            totalTax ?? (vatSummary.Count > 0 ? vatSum : null),
            total,
            vatSummary,
            lines);

        return new InvoiceAnalysisResult(
            issues.Count == 0 ? InvoiceOutcome.Ok : InvoiceOutcome.NeedsReview, invoice, issues);
    }

    private static (PaymentAccountType?, string?) ResolveAccount(InvoiceIdentity.Candidates c, List<string> issues)
    {
        var accounts = c.Bankgiro.Select(a => (Type: PaymentAccountType.Bankgiro, Account: a))
            .Concat(c.Plusgiro.Select(a => (Type: PaymentAccountType.Plusgiro, Account: a)))
            .ToList();
        switch (accounts.Count)
        {
            case 0:
                issues.Add("Varken Bankgiro eller Plusgiro hittades.");
                return (null, null);
            case 1:
                return (accounts[0].Type, accounts[0].Account);
            default:
                issues.Add("Flera betalkonton hittades (" +
                    string.Join(", ", accounts.Select(a => $"{a.Type} {a.Account}")) +
                    "), så mottagaren är tvetydig.");
                return (null, null);
        }
    }

    private static string? ResolveOcr(InvoiceIdentity.Candidates c, List<string> issues)
    {
        if (c.Ocr.Count == 0) { issues.Add("OCR-nummer saknas."); return null; }
        if (c.Ocr.Count > 1)
        {
            issues.Add("Flera OCR-nummer hittades (" + string.Join(", ", c.Ocr) + "), så referensen är tvetydig.");
            return null;
        }
        if (!InvoiceIdentity.HasValidOcrChecksum(c.Ocr[0]))
        {
            issues.Add($"OCR-numret {c.Ocr[0]} har ogiltig kontrollsiffra och kan vara felläst.");
            return null;
        }
        return c.Ocr[0];
    }

    private static List<InvoiceLine> MapLines(IReadOnlyDictionary<string, DocumentField> f)
    {
        var lines = new List<InvoiceLine>();
        if (!f.TryGetValue("Items", out var items) || items.ValueList is not { } list) return lines;
        foreach (var item in list)
        {
            if (item.ValueDictionary is not { } o) continue;
            lines.Add(new InvoiceLine(
                Text(o, "Description"),
                o.TryGetValue("Quantity", out var q) && q.ValueDouble is { } qd ? (decimal)qd : null,
                Text(o, "Unit"),
                Money(o, "UnitPrice"),
                Rate(Text(o, "TaxRate")),
                Money(o, "Amount")));
        }
        return lines;
    }

    private static List<VatSummaryRow> BuildVatSummary(List<InvoiceLine> lines, List<string> issues)
    {
        if (lines.Any(l => l.Amount is not null && l.TaxRate is null))
            issues.Add("Momssats saknas på en eller flera rader, så momssammanställningen är ofullständig.");
        return lines
            .Where(l => l.Amount is not null && l.TaxRate is not null)
            .GroupBy(l => l.TaxRate!.Value)
            .OrderByDescending(g => g.Key)
            .Select(g =>
            {
                var b = g.Sum(l => l.Amount!.Value);
                return new VatSummaryRow(g.Key, b, Math.Round(b * g.Key / 100m, 2, MidpointRounding.AwayFromZero));
            })
            .ToList();
    }

    private static Invoice Empty() => new(null, null, null, null, null, null, null, null, null, null, null, null,
        null, "SEK", null, null, null, [], []);

    private static string? Text(IReadOnlyDictionary<string, DocumentField> f, string name) =>
        f.TryGetValue(name, out var v) && !string.IsNullOrWhiteSpace(v.Content)
            ? Regex.Replace(v.Content.Trim(), @"\s*\n\s*", " ")
            : null;

    private static decimal? Money(IReadOnlyDictionary<string, DocumentField> f, string name) =>
        f.TryGetValue(name, out var v) && v.ValueCurrency is { } c
            ? Math.Round((decimal)c.Amount, 2, MidpointRounding.AwayFromZero)
            : null;

    private static DateOnly? Date(IReadOnlyDictionary<string, DocumentField> f, string name) =>
        f.TryGetValue(name, out var v) && v.ValueDate is { } d ? DateOnly.FromDateTime(d.DateTime) : null;

    private static decimal? Rate(string? raw)
    {
        if (raw is null) return null;
        var cleaned = new string(raw.Where(c => char.IsDigit(c) || c is ',' or '.').ToArray()).Replace(',', '.');
        return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out var r) ? r : null;
    }

    /// <summary>"SE556712348901" or "Org.nr 556712-3489" → "556712-3489".</summary>
    private static string? OrgNumberFrom(string? s)
    {
        if (s is null) return null;
        var vat = VatNumber().Match(s);
        if (vat.Success) return $"{vat.Groups[1].Value[..6]}-{vat.Groups[1].Value[6..]}";
        var org = OrgNr().Match(s);
        return org.Success ? $"{org.Groups[1].Value}-{org.Groups[2].Value}" : null;
    }

    [GeneratedRegex(@"\bSE(\d{10})01\b")]
    private static partial Regex VatNumber();

    [GeneratedRegex(@"org\.?\s*(?:nr|nummer)\.?\s*:?\s*(\d{6})-?(\d{4})", RegexOptions.IgnoreCase)]
    private static partial Regex OrgNr();
}
