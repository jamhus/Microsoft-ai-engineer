using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.Invoices;
using Workbench.Infrastructure.Invoices;

namespace Workbench.Api.Features.Invoices;

/// <summary>Returns one saved invoice with all fields and lines.</summary>
[AllowAnonymous]
[HttpGet("/api/invoices/{id}")]
public class GetInvoice : EndpointWithoutRequest<StoredInvoice>
{
    private readonly IInvoiceStore _store;

    public GetInvoice(IInvoiceStore store) => _store = store;

    public override async Task HandleAsync(CancellationToken ct)
    {
        var stored = await _store.GetAsync(Route<string>("id")!, ct);
        if (stored is null)
            await Send.NotFoundAsync(ct);
        else
            await Send.OkAsync(stored, ct);
    }
}
