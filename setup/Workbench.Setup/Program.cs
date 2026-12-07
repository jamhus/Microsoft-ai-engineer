using Azure.Identity;
using Azure.Storage.Blobs;
using Workbench.Setup;

// Idempotent RAG seed: upload the source PDFs to Blob, then create the Azure AI
// Search integrated-vectorization pipeline (data source -> index -> skillset ->
// indexer) and run the indexer. Entra-only auth via DefaultAzureCredential (ADR 007).

var parsed = ParseArgs(args);
string Get(string key) =>
    parsed.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v)
        ? v
        : throw new ArgumentException($"Missing required argument --{key}");

var searchEndpoint = Get("search-endpoint");
var foundryEndpoint = Get("foundry-endpoint");
var embeddingDeployment = Get("embedding-deployment");
var blobEndpoint = Get("blob-endpoint");
var storageResourceId = Get("storage-resource-id");
var container = Get("container");
var indexName = Get("index-name");
var ragDocsPath = Get("rag-docs-path");

var credential = new DefaultAzureCredential();

// --- 1. Upload the source PDFs to Blob (exercises Storage Blob Data Contributor) ---
Console.WriteLine($"==> Uploading PDFs from '{ragDocsPath}' to container '{container}'");
var containerClient = new BlobContainerClient(
    new Uri($"{blobEndpoint.TrimEnd('/')}/{container}"), credential);
await containerClient.CreateIfNotExistsAsync();

var pdfs = Directory.GetFiles(ragDocsPath, "*.pdf");
if (pdfs.Length == 0) throw new InvalidOperationException($"No PDFs found in '{ragDocsPath}'.");
foreach (var pdf in pdfs)
{
    var name = Path.GetFileName(pdf);
    Console.WriteLine($"    - {name}");
    await using var stream = File.OpenRead(pdf);
    await containerClient.GetBlobClient(name).UploadAsync(stream, overwrite: true);
}

// --- 2+3. Create the Search objects and run the indexer ---
var seeder = new SearchSeeder(searchEndpoint, credential);
await seeder.CreateAsync(new RagConfig(
    IndexName: indexName,
    DataSourceName: "rag-datasource",
    SkillsetName: "rag-skillset",
    IndexerName: "rag-indexer",
    StorageResourceId: storageResourceId,
    Container: container,
    FoundryEndpoint: foundryEndpoint,
    EmbeddingDeployment: embeddingDeployment));

Console.WriteLine("Seed complete.");

static Dictionary<string, string> ParseArgs(string[] args)
{
    var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (var i = 0; i < args.Length - 1; i++)
        if (args[i].StartsWith("--", StringComparison.Ordinal))
            d[args[i][2..]] = args[++i];
    return d;
}
