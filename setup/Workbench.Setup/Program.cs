using System.Security.Cryptography;
using System.Text.Json;
using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Workbench.Setup;

// Data-plane seed for the AI-103 Workbench. Dispatches on --seed:
//   rag      -> upload the BMW PDFs + build the RAG integrated-vectorization pipeline
//   reviews  -> upload the tourist reviews + build the AI Search Lab pipeline
//   analyzer -> create the custom Content Understanding image analyzer
//   agent    -> create the Developer Assistant agent in Foundry Agent Service
//   all      -> all four
// A normal run is non-destructive: unchanged files are not uploaded again and the indexer
// skips what it has already processed. --rebuild true drops each index and indexer first
// (needed after a schema change). The run fails if the indexer reports failed items or the
// index ends up with the wrong number of documents.
// Entra-only auth via DefaultAzureCredential (ADR 007).

var parsed = ParseArgs(args);
string Get(string key) =>
    parsed.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v)
        ? v
        : throw new ArgumentException($"Missing required argument --{key}");
string GetOpt(string key, string fallback) =>
    parsed.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v : fallback;

var seed = GetOpt("seed", "rag").ToLowerInvariant();
if (seed is not ("rag" or "reviews" or "analyzer" or "agent" or "all"))
    throw new ArgumentException($"Unknown --seed value '{seed}'. Use rag, reviews, analyzer, agent or all.");

var rebuild = GetOpt("rebuild", "false").Equals("true", StringComparison.OrdinalIgnoreCase);
if (rebuild) Console.WriteLine("==> Rebuild requested: indexes and indexers are dropped and recreated.");

// Use the 'az login' identity, the same one bootstrap.ps1 deploys with. Otherwise DefaultAzureCredential
// may pick the Visual Studio account, which can belong to another tenant (401).
if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AZURE_TOKEN_CREDENTIALS")))
    Environment.SetEnvironmentVariable("AZURE_TOKEN_CREDENTIALS", "AzureCliCredential");
var credential = new DefaultAzureCredential();

if (seed is "rag" or "all")
    await SeedRagAsync();

if (seed is "reviews" or "all")
    await SeedReviewsAsync();

if (seed is "analyzer" or "all")
    await ImageAnalyzerSeeder.CreateAsync(Get("foundry-endpoint"), Get("chat-deployment"), credential);

if (seed is "agent" or "all")
    await AgentSeeder.CreateAsync(Get("project-endpoint"), Get("chat-deployment"), credential);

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
        await UploadIfChangedAsync(containerClient, Path.GetFileName(pdf), pdf);

    var seeder = new RagSearchSeeder(searchEndpoint, credential);
    await seeder.CreateAsync(new RagConfig(
        IndexName: indexName,
        DataSourceName: "rag-datasource",
        SkillsetName: "rag-skillset",
        IndexerName: "rag-indexer",
        StorageResourceId: storageResourceId,
        Container: container,
        FoundryEndpoint: foundryEndpoint,
        EmbeddingDeployment: embeddingDeployment,
        ExpectedDocuments: 0), rebuild);
}

// --- Reviews: ai-search-reviews.json -> Blob -> sentiment + vector pipeline (AI Search Lab) ---
async Task SeedReviewsAsync()
{
    var searchEndpoint = Get("search-endpoint");
    var foundryEndpoint = Get("foundry-endpoint");
    var embeddingDeployment = Get("embedding-deployment");
    var blobEndpoint = Get("blob-endpoint");
    var storageResourceId = Get("storage-resource-id");
    var reviewsPath = Get("reviews-path");
    var container = GetOpt("reviews-container", "reviews");
    var indexName = GetOpt("reviews-index", "reviews-index");

    // One search document per array element, so the file tells us how many to expect.
    int expected;
    await using (var json = File.OpenRead(reviewsPath))
        expected = (await JsonDocument.ParseAsync(json)).RootElement.GetArrayLength();

    Console.WriteLine($"==> [Reviews] Uploading reviews.json ({expected} reviews) to container '{container}'");
    var containerClient = new BlobContainerClient(
        new Uri($"{blobEndpoint.TrimEnd('/')}/{container}"), credential);
    await containerClient.CreateIfNotExistsAsync();
    await UploadIfChangedAsync(containerClient, "reviews.json", reviewsPath);

    var seeder = new AiSearchSeeder(searchEndpoint, credential);
    await seeder.CreateAsync(new AiSearchConfig(
        IndexName: indexName,
        DataSourceName: "reviews-datasource",
        SkillsetName: "reviews-skillset",
        IndexerName: "reviews-indexer",
        StorageResourceId: storageResourceId,
        Container: container,
        FoundryEndpoint: foundryEndpoint,
        EmbeddingDeployment: embeddingDeployment,
        ExpectedDocuments: expected), rebuild);
}

// Uploads only when the blob is missing or its MD5 differs. An identical file must not get a
// new last-modified time, because the indexer would then process it all over again.
async Task UploadIfChangedAsync(BlobContainerClient container, string blobName, string path)
{
    byte[] hash;
    await using (var read = File.OpenRead(path))
        hash = await MD5.HashDataAsync(read);

    var blob = container.GetBlobClient(blobName);
    try
    {
        var properties = await blob.GetPropertiesAsync();
        if (properties.Value.ContentHash is { } existing && existing.SequenceEqual(hash))
        {
            Console.WriteLine($"    = {blobName} (unchanged, not uploaded)");
            return;
        }
    }
    catch (RequestFailedException ex) when (ex.Status == 404)
    {
        // Not uploaded yet.
    }

    await using var stream = File.OpenRead(path);
    await blob.UploadAsync(stream, new BlobUploadOptions
    {
        HttpHeaders = new BlobHttpHeaders { ContentHash = hash }
    });
    Console.WriteLine($"    + {blobName} (uploaded)");
}

static Dictionary<string, string> ParseArgs(string[] args)
{
    var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (var i = 0; i < args.Length - 1; i++)
        if (args[i].StartsWith("--", StringComparison.Ordinal))
            d[args[i][2..]] = args[++i];
    return d;
}
