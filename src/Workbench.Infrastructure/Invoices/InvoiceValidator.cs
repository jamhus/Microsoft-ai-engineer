using Workbench.Contracts.Invoices;

namespace Workbench.Infrastructure.Invoices;

/// <summary>
/// Checks an <see cref="Invoice"/> on its own content (required fields, VAT rate on every line and
/// the arithmetic). Used both when an uploaded invoice is analysed and when it is saved, so only
/// an invoice without issues (outcome Ok) can ever be stored. Identity problems (missing or
/// ambiguous account/OCR) are found earlier, while the candidates are still known.
/// </summary>
public static class InvoiceValidator
{
    private const decimal Tolerance = 0.05m; // öresavrundning

    public static List<string> Validate(Invoice invoice)
    {
        var issues = new List<string>();

        if (string.IsNullOrWhiteSpace(invoice.InvoiceNumber)) issues.Add("Fakturanummer saknas.");
        if (string.IsNullOrWhiteSpace(invoice.SupplierName)) issues.Add("Leverantörens namn saknas.");
        if (invoice.Total is null) issues.Add("Totalbelopp saknas.");
        if (invoice.Lines.Count == 0) issues.Add("Inga fakturarader kunde läsas ut.");

        if (invoice.Lines.Any(l => l.Amount is not null && l.TaxRate is null))
            issues.Add("Momssats saknas på en eller flera rader, så momssammanställningen är ofullständig.");

        var lineSum = invoice.Lines.Where(l => l.Amount is not null).Sum(l => l.Amount!.Value);
        if (invoice.SubTotal is not null && invoice.Lines.Count > 0
            && Math.Abs(lineSum - invoice.SubTotal.Value) > Tolerance)
            issues.Add($"Radsumman ({lineSum:0.00}) stämmer inte med delsumman ({invoice.SubTotal.Value:0.00}).");

        var vatSum = invoice.VatSummary.Sum(v => v.VatAmount);
        if (invoice.TotalTax is not null && invoice.VatSummary.Count > 0
            && Math.Abs(vatSum - invoice.TotalTax.Value) > Tolerance)
            issues.Add($"Beräknad moms ({vatSum:0.00}) stämmer inte med utläst moms ({invoice.TotalTax.Value:0.00}).");

        if (invoice.SubTotal is not null && invoice.Total is not null && invoice.VatSummary.Count > 0
            && Math.Abs(invoice.SubTotal.Value + vatSum - invoice.Total.Value) > Tolerance)
            issues.Add($"Delsumma + moms ({invoice.SubTotal.Value + vatSum:0.00}) stämmer inte med totalen ({invoice.Total.Value:0.00}).");

        return issues;
    }
}
