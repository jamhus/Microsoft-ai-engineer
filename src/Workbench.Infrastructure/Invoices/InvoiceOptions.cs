namespace Workbench.Infrastructure.Invoices;

/// <summary>
/// Nonsecret Document Intelligence endpoint for the invoice slice. Falls back to the Foundry
/// endpoint ("Rag:FoundryEndpoint") because Document Intelligence runs on the same AIServices
/// resource. Auth is Entra-only (ADR 007).
/// </summary>
public class InvoiceOptions
{
    public string DocumentIntelligenceEndpoint { get; set; } = "";
    public string Locale { get; set; } = "sv-SE";

    // Cosmos DB for NoSQL (nonsecret; Entra-only data-plane access via SQL RBAC, ADR 007).
    public string CosmosEndpoint { get; set; } = "";
    public string CosmosDatabase { get; set; } = "workbench";
    public string CosmosContainer { get; set; } = "invoices";
}
