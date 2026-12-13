using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.Invoices;
using Workbench.Infrastructure.Invoices;

namespace Workbench.Api.Features.Invoices;

/// <summary>Lists saved invoices, newest first (max 100).</summary>
[AllowAnonymous]
[HttpGet("/api/invoices")]
public class GetInvoices : EndpointWithoutRequest<InvoiceListResponse>
{
    private readonly IInvoiceStore _store;

    public GetInvoices(IInvoiceStore store) => _store = store;

    public override async Task HandleAsync(CancellationToken ct) =>
        await Send.OkAsync(new InvoiceListResponse(await _store.ListAsync(ct)), ct);
}
