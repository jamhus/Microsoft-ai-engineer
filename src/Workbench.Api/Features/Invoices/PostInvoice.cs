using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.Invoices;
using Workbench.Infrastructure.Invoices;

namespace Workbench.Api.Features.Invoices;

/// <summary>
/// Saves an analysed invoice (the structured object returned by POST /api/invoices/analyze).
/// The id must be the deterministic one built from payment account + OCR (ADR 014). Only an invoice
/// that passes every check (outcome Ok) can be saved; an existing id returns 409 (no duplicates).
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
        {
            await RejectAsync("Fakturan saknar betalkonto eller OCR och kan inte sparas.", 400, ct);
            return;
        }

        // The id is derived server-side from the identity fields, so a client cannot choose it.
        var expectedId = InvoiceIdentity.BuildId(req.PaymentAccountType.Value, req.PaymentAccount, req.Ocr);
        if (req.Id != expectedId || !InvoiceIdentity.HasValidOcrChecksum(req.Ocr))
        {
            await RejectAsync("Fakturans id stämmer inte med betalkonto och OCR.", 400, ct);
            return;
        }

        var issues = InvoiceValidator.Validate(req);
        if (issues.Count > 0)
        {
            await RejectAsync("Bara godkända fakturor kan sparas: " + string.Join(" ", issues), 400, ct);
            return;
        }

        var stored = await _store.CreateAsync(req, ct);
        if (stored is null)
        {
            // Expected outcome, not an error: answered with 409 Conflict.
            await RejectAsync($"Fakturan finns redan sparad ({req.Id}).", 409, ct);
            return;
        }

        await Send.ResponseAsync(stored, 201, ct);
    }

    // Replies with a status code without throwing, so expected rejections do not raise exceptions
    // (which would also trip the debugger). The body has the same shape as before.
    private async Task RejectAsync(string message, int statusCode, CancellationToken ct)
    {
        AddError(message);
        await Send.ErrorsAsync(statusCode, ct);
    }
}
