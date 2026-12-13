using Workbench.Contracts.Invoices;

namespace Workbench.Infrastructure.Invoices;

/// <summary>Persistence boundary for structured invoices (Cosmos DB for NoSQL).</summary>
public interface IInvoiceStore
{
    /// <summary>Saves a new invoice. Returns null when an invoice with the same id already exists.</summary>
    Task<StoredInvoice?> CreateAsync(Invoice invoice, CancellationToken ct);

    Task<IReadOnlyList<StoredInvoice>> ListAsync(CancellationToken ct);

    Task<StoredInvoice?> GetAsync(string id, CancellationToken ct);
}
