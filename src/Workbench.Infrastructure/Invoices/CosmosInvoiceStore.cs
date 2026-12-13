using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.Core;
using Microsoft.Azure.Cosmos;
using Workbench.Contracts.Invoices;

namespace Workbench.Infrastructure.Invoices;

/// <summary>
/// Stores one document per invoice. Partition key is /id, the deterministic id from payment
/// account + OCR (ADR 014), so creating an existing id fails with 409 — duplicate prevention is
/// enforced by Cosmos, not by a read-then-write race. Entra-only (ADR 007); only structured
/// invoice content is stored, never the uploaded file (ADR 013).
/// </summary>
public class CosmosInvoiceStore : IInvoiceStore
{
    private readonly Lazy<Container> _container;

    public CosmosInvoiceStore(TokenCredential credential, InvoiceOptions options)
    {
        _container = new Lazy<Container>(() =>
        {
            var client = new CosmosClient(options.CosmosEndpoint, credential, new CosmosClientOptions
            {
                UseSystemTextJsonSerializerWithOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
                {
                    Converters = { new JsonStringEnumConverter() },
                },
            });
            return client.GetContainer(options.CosmosDatabase, options.CosmosContainer);
        });
    }

    public async Task<StoredInvoice?> CreateAsync(Invoice invoice, CancellationToken ct)
    {
        var id = invoice.Id ?? throw new ArgumentException("An invoice needs an id before it can be saved.");
        var document = new StoredInvoice(id, DateTimeOffset.UtcNow, invoice);
        try
        {
            var response = await _container.Value.CreateItemAsync(document, new PartitionKey(id), cancellationToken: ct);
            return response.Resource;
        }
        catch (CosmosException e) when (e.StatusCode == HttpStatusCode.Conflict)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<StoredInvoice>> ListAsync(CancellationToken ct)
    {
        // Cross-partition query: fine at demo scale.
        var query = new QueryDefinition("SELECT TOP 100 * FROM c ORDER BY c.savedAt DESC");
        var results = new List<StoredInvoice>();
        using var iterator = _container.Value.GetItemQueryIterator<StoredInvoice>(query);
        while (iterator.HasMoreResults)
            results.AddRange(await iterator.ReadNextAsync(ct));
        return results;
    }

    public async Task<StoredInvoice?> GetAsync(string id, CancellationToken ct)
    {
        try
        {
            var response = await _container.Value.ReadItemAsync<StoredInvoice>(id, new PartitionKey(id), cancellationToken: ct);
            return response.Resource;
        }
        catch (CosmosException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }
}
