using System.Text.Json.Serialization;

namespace Workbench.Contracts.Invoices;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentAccountType { Bankgiro, Plusgiro }

/// <summary>Ok = every check passed; NeedsReview = a person must look before the invoice is trusted.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum InvoiceOutcome { Ok, NeedsReview }

/// <summary>One invoice line. Amounts exclude VAT. TaxRate is a percentage (25, 12, 6, 0).</summary>
public record InvoiceLine(
    string? Description,
    decimal? Quantity,
    string? Unit,
    decimal? UnitPrice,
    decimal? TaxRate,
    decimal? Amount);

/// <summary>VAT per rate, derived from the lines.</summary>
public record VatSummaryRow(decimal Rate, decimal Base, decimal VatAmount);

/// <summary>
/// The structured invoice — the only thing that is ever persisted (ADR 013).
/// <see cref="Id"/> is derived from payment account + OCR (ADR 014) and is null when that identity
/// is missing or ambiguous. <see cref="PaymentAccount"/> and <see cref="Ocr"/> hold digits only.
/// </summary>
public record Invoice(
    string? Id,
    string? SupplierName,
    string? SupplierOrgNumber,
    string? SupplierVatNumber,
    string? SupplierAddress,
    string? CustomerName,
    string? InvoiceNumber,
    DateOnly? InvoiceDate,
    DateOnly? DueDate,
    string? PaymentTerms,
    PaymentAccountType? PaymentAccountType,
    string? PaymentAccount,
    string? Ocr,
    string Currency,
    decimal? SubTotal,
    decimal? TotalTax,
    decimal? Total,
    IReadOnlyList<VatSummaryRow> VatSummary,
    IReadOnlyList<InvoiceLine> Lines);

/// <summary>Result of analysing an uploaded invoice: the mapped invoice, the outcome and why.</summary>
public record InvoiceAnalysisResult(InvoiceOutcome Outcome, Invoice Invoice, IReadOnlyList<string> Issues);

/// <summary>
/// A saved invoice as stored in Cosmos (the document) and returned by the API. Only structured
/// invoice content is persisted — never the uploaded file (ADR 013). <see cref="Id"/> repeats
/// <see cref="Invoice.Id"/> so it is the Cosmos document id and partition key.
/// </summary>
public record StoredInvoice(string Id, DateTimeOffset SavedAt, Invoice Invoice);

public record InvoiceListResponse(IReadOnlyList<StoredInvoice> Invoices);
