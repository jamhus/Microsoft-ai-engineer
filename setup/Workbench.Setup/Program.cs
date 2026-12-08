using Azure.Identity;
using Azure.Storage.Blobs;
using Workbench.Setup;

// Idempotent data-plane seed for the AI-103 Workbench. Dispatches on --seed:
//   rag           -> upload the BMW PDFs + build the RAG integrated-vectorization pipeline
//   destinations  -> upload the synthetic reviews + build the destination-search pipeline
//   all           -> both
// Entra-only auth via DefaultAzureCredential (ADR 007).

var parsed = ParseArgs(args);
string Get(string key) =>
    parsed.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v)
        ? v
        : throw new ArgumentException($"Missing required argument --{key}");
string GetOpt(string key, string fallback) =>
    parsed.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v : fallback;

var seed = GetOpt("seed", "rag").ToLowerInvariant();
if (seed is not ("rag" or "destinations" or "all"))
    throw new ArgumentException($"Unknown --seed value '{seed}'. Use rag, destinations or all.");

var credential = new DefaultAzureCredential();

if (seed is "rag" or "all")
    await SeedRagAsync();

if (seed is "destinations" or "all")
    await SeedDestinationsAsync();

Console.WriteLine("Seed complete.");

// --- RAG: BMW PDFs -> Blob -> integrated-vectorization pipeline ---
async Task SeedRagAsync()
{
    var searchEndpoint = Get("search-endpoint");
    var foundryEndpoint = Get("foundry-endpoint");
    var embeddingDeployment = Get("embedding-deployment");
    var blobEndpoint = Get("blob-endpoint");
    var storageResourceId = Get("storage-resource-id");
    var container = Get("container");
    var indexName = Get("index-name");
    var ragDocsPath = Get("rag-docs-path");

    Console.WriteLine($"==> [RAG] Uploading PDFs from '{ragDocsPath}' to container '{container}'");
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
}

// --- Destinations: synthetic reviews.json -> Blob -> sentiment + vector pipeline ---
async Task SeedDestinationsAsync()
{
    var searchEndpoint = Get("search-endpoint");
    var foundryEndpoint = Get("foundry-endpoint");
    var embeddingDeployment = Get("embedding-deployment");
    var blobEndpoint = Get("blob-endpoint");
    var storageResourceId = Get("storage-resource-id");
    var reviewsPath = Get("reviews-path");
    var container = GetOpt("destinations-container", "destinations");
    var indexName = GetOpt("destinations-index", "destinations-index");

    Console.WriteLine($"==> [Destinations] Uploading reviews.json to container '{container}'");
    var containerClient = new BlobContainerClient(
        new Uri($"{blobEndpoint.TrimEnd('/')}/{container}"), credential);
    await containerClient.CreateIfNotExistsAsync();
    await using (var stream = File.OpenRead(reviewsPath))
        await containerClient.GetBlobClient("reviews.json").UploadAsync(stream, overwrite: true);

    var seeder = new DestinationSeeder(searchEndpoint, credential);
    await seeder.CreateAsync(new DestinationConfig(
        IndexName: indexName,
        DataSourceName: "destinations-datasource",
        SkillsetName: "destinations-skillset",
        IndexerName: "destinations-indexer",
        StorageResourceId: storageResourceId,
        Container: container,
        FoundryEndpoint: foundryEndpoint,
        EmbeddingDeployment: embeddingDeployment));
}

static Dictionary<string, string> ParseArgs(string[] args)
{
    var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (var i = 0; i < args.Length - 1; i++)
        if (args[i].StartsWith("--", StringComparison.Ordinal))
            d[args[i][2..]] = args[++i];
    return d;
}
