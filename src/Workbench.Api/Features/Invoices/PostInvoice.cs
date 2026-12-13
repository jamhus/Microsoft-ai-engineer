using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.Invoices;
using Workbench.Infrastructure.Invoices;

namespace Workbench.Api.Features.Invoices;

/// <summary>
/// Saves an analysed invoice (the structured object returned by POST /api/invoices/analyze).
/// The id must be the deterministic one built from payment account + OCR (ADR 014); an invoice
/// without a resolved identity cannot be saved, and an existing id returns 409 (no duplicates).
/// </summary>
[AllowAnonymous]
[HttpPost("/api/invoices")]
public class PostInvoice : Endpoint<Invoice, StoredInvoice>
{
    private readonly IInvoiceStore _store;

    public PostInvoice(IInvoiceStore store) => _store = store;

    public override async Task HandleAsync(Invoice req, CancellationToken ct)
    {
        if (req.Id is null || req.PaymentAccountType is null
            || string.IsNullOrEmpty(req.PaymentAccount) || string.IsNullOrEmpty(req.Ocr))
            ThrowError("Fakturan saknar betalkonto eller OCR och kan inte sparas.");

        // The id is derived server-side from the identity fields, so a client cannot choose it.
        var expectedId = InvoiceIdentity.BuildId(req.PaymentAccountType.Value, req.PaymentAccount, req.Ocr);
        if (req.Id != expectedId || !InvoiceIdentity.HasValidOcrChecksum(req.Ocr))
            ThrowError("Fakturans id stämmer inte med betalkonto och OCR.");

        var stored = await _store.CreateAsync(req, ct);
        if (stored is null)
            ThrowError($"Fakturan finns redan sparad ({req.Id}).", 409);

        await Send.ResponseAsync(stored, 201, ct);
    }
}
