using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Azure.Core;

namespace Workbench.Setup;

public record RagConfig(
    string IndexName,
    string DataSourceName,
    string SkillsetName,
    string IndexerName,
    string StorageResourceId,
    string Container,
    string FoundryEndpoint,
    string EmbeddingDeployment,
    int ExpectedDocuments); // 0 = just check that the index is not empty

/// <summary>
/// Creates the Azure AI Search integrated-vectorization objects via the REST API
/// (explicit api-version, matches the AI-103 material) and runs the indexer.
/// All calls authenticate with the signed-in Entra identity — no admin keys (ADR 007).
/// </summary>
public class RagSearchSeeder
{
  // Preview version is required for the Document Layout skill + index projections.
  private const string ApiVersion = "2026-11-01-preview";
  private static readonly string[] Scope = ["https://search.azure.com/.default"];

  private readonly string _endpoint;
  private readonly TokenCredential _credential;
  private readonly HttpClient _http = new(new NetworkRetryHandler());

  public RagSearchSeeder(string endpoint, TokenCredential credential)
  {
    _endpoint = endpoint.TrimEnd('/');
    _credential = credential;
  }

  /// <summary>
  /// Creates or updates the four objects, then runs the indexer and verifies the result.
  /// The default run is non-destructive: the indexer's change tracking skips blobs that did not
  /// change. <paramref name="rebuild"/> drops the indexer and index first, for schema changes.
  /// Throws if the run fails, any item fails, or the index has the wrong document count.
  /// </summary>
  public async Task CreateAsync(RagConfig c, bool rebuild)
  {
    await PutAsync("datasources", c.DataSourceName, DataSourceJson(c));
    if (rebuild)
    {
      // Deleting the indexer also stops any execution still in flight.
      await DeleteAsync("indexers", c.IndexerName);
      await DeleteAsync("indexes", c.IndexName);
    }
    await PutAsync("indexes", c.IndexName, IndexJson(c),
        hint: "If you changed the index fields, re-run with -Rebuild (Azure cannot change existing fields in place).");
    await PutAsync("skillsets", c.SkillsetName, SkillsetJson(c));
    await PutAsync("indexers", c.IndexerName, IndexerJson(c));

    var previousEnd = EndTime(await GetStatusAsync(c.IndexerName));
    await RunIndexerAsync(c.IndexerName);
    await WaitForRunAsync(c.IndexerName, previousEnd);
    await VerifyDocumentCountAsync(c.IndexName, c.ExpectedDocuments);
  }

  private async Task<string> TokenAsync()
  {
    var token = await _credential.GetTokenAsync(new TokenRequestContext(Scope), default);
    return token.Token;
  }

  private async Task AuthorizeAsync(HttpRequestMessage req) =>
      req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync());

  private async Task PutAsync(string collection, string name, string json, string? hint = null)
  {
    Console.WriteLine($"==> PUT {collection}/{name}");
    using var req = new HttpRequestMessage(
        HttpMethod.Put, $"{_endpoint}/{collection}/{name}?api-version={ApiVersion}");
    await AuthorizeAsync(req);
    req.Content = new StringContent(json, Encoding.UTF8, "application/json");
    using var res = await _http.SendAsync(req);
    if (!res.IsSuccessStatusCode)
      throw new InvalidOperationException(
          $"{collection}/{name} failed ({(int)res.StatusCode}): {await res.Content.ReadAsStringAsync()}"
          + (hint is null ? "" : $"\n  {hint}"));
  }

  private async Task DeleteAsync(string collection, string name)
  {
    Console.WriteLine($"==> Deleting {collection}/{name} if it exists");
    using var req = new HttpRequestMessage(
        HttpMethod.Delete, $"{_endpoint}/{collection}/{name}?api-version={ApiVersion}");
    await AuthorizeAsync(req);
    using var res = await _http.SendAsync(req);
    if (!res.IsSuccessStatusCode && res.StatusCode != System.Net.HttpStatusCode.NotFound)
      throw new InvalidOperationException(
          $"Delete {collection}/{name} failed ({(int)res.StatusCode}): {await res.Content.ReadAsStringAsync()}");
  }

  private async Task RunIndexerAsync(string name)
  {
    Console.WriteLine($"==> Running indexer '{name}'");
    using var req = new HttpRequestMessage(
        HttpMethod.Post, $"{_endpoint}/indexers/{name}/run?api-version={ApiVersion}");
    await AuthorizeAsync(req);
    using var res = await _http.SendAsync(req);
    // A freshly created indexer auto-runs; an explicit run then returns 409
    // ("already in progress"). That is fine: we wait for that run instead.
    if (res.StatusCode == System.Net.HttpStatusCode.Conflict)
    {
      Console.WriteLine("    (already running, waiting for it)");
      return;
    }
    if (!res.IsSuccessStatusCode)
      throw new InvalidOperationException(
          $"Run indexer failed ({(int)res.StatusCode}): {await res.Content.ReadAsStringAsync()}");
  }

  private async Task<JsonElement> GetStatusAsync(string name)
  {
    using var req = new HttpRequestMessage(
        HttpMethod.Get, $"{_endpoint}/indexers/{name}/status?api-version={ApiVersion}");
    await AuthorizeAsync(req);
    using var res = await _http.SendAsync(req);
    var body = await res.Content.ReadAsStringAsync();
    if (!res.IsSuccessStatusCode)
      throw new InvalidOperationException($"Indexer status failed ({(int)res.StatusCode}): {body}");
    return JsonDocument.Parse(body).RootElement.Clone();
  }

  // Waits for the run that ends after `previousEnd` and fails on anything but a clean success.
  // (A run that ends in transientFailure is final for a manual run: it does not resume by itself.)
  private async Task WaitForRunAsync(string name, string? previousEnd)
  {
    var deadline = DateTime.UtcNow.AddMinutes(30);
    string? lastLine = null;
    while (DateTime.UtcNow < deadline)
    {
      await Task.Delay(TimeSpan.FromSeconds(5));
      var status = await GetStatusAsync(name);
      if (!status.TryGetProperty("lastResult", out var last) || last.ValueKind != JsonValueKind.Object)
      {
        if (lastLine != "queued") Console.WriteLine("    ...queued");
        lastLine = "queued";
        continue;
      }

      var state = Text(last, "status");
      var failed = Number(last, "itemsFailed");
      var line = $"{state}, processed {Number(last, "itemsProcessed")}, failed {failed}";
      if (line != lastLine) Console.WriteLine($"    ...{line}");
      lastLine = line;

      var end = Text(last, "endTime");
      if (state == "inProgress" || end is null || end == previousEnd) continue;

      if (state == "success" && failed == 0) return;
      PrintProblems(last);
      throw new InvalidOperationException($"Indexer run ended with status '{state}' and {failed} failed item(s).");
    }
    throw new TimeoutException("Indexer did not finish within 30 minutes.");
  }

  private async Task VerifyDocumentCountAsync(string indexName, int expected)
  {
    long count = -1;
    for (var i = 0; i < 12; i++)
    {
      using var req = new HttpRequestMessage(
          HttpMethod.Get, $"{_endpoint}/indexes/{indexName}/docs/$count?api-version={ApiVersion}");
      await AuthorizeAsync(req);
      using var res = await _http.SendAsync(req);
      if (!res.IsSuccessStatusCode)
        throw new InvalidOperationException($"Document count failed ({(int)res.StatusCode}): {await res.Content.ReadAsStringAsync()}");
      count = long.Parse((await res.Content.ReadAsStringAsync()).Trim().TrimStart('\uFEFF'));

      if (expected > 0 ? count == expected : count > 0)
      {
        Console.WriteLine($"==> Verified: {count} documents in '{indexName}'");
        return;
      }
      await Task.Delay(TimeSpan.FromSeconds(5)); // the count can lag a little behind the run
    }
    throw new InvalidOperationException(
        $"Index '{indexName}' has {count} documents, expected {(expected > 0 ? expected.ToString() : "at least 1")}.");
  }

  private static string? EndTime(JsonElement status) =>
      status.TryGetProperty("lastResult", out var last) && last.ValueKind == JsonValueKind.Object
          ? Text(last, "endTime")
          : null;

  private static string? Text(JsonElement e, string name) =>
      e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

  private static int Number(JsonElement e, string name) =>
      e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : 0;

  private static void PrintProblems(JsonElement last)
  {
    var message = Text(last, "errorMessage");
    if (message is not null) Console.WriteLine($"    ERROR: {message}");
    if (last.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array)
      foreach (var e in errors.EnumerateArray().Take(5))
        Console.WriteLine($"    ERROR {Text(e, "key") ?? Text(e, "name")}: {Text(e, "errorMessage")}");
    if (last.TryGetProperty("warnings", out var warnings) && warnings.ValueKind == JsonValueKind.Array
        && warnings.GetArrayLength() > 0)
      Console.WriteLine($"    ({warnings.GetArrayLength()} warning(s), see the indexer status)");
  }

  // --- JSON definitions (REST payloads) ---

  private static string DataSourceJson(RagConfig c) => $$"""
    {
      "name": "{{c.DataSourceName}}",
      "type": "azureblob",
      "credentials": { "connectionString": "ResourceId={{c.StorageResourceId}};" },
      "container": { "name": "{{c.Container}}" }
    }
    """;

  private static string IndexJson(RagConfig c) => $$"""
    {
      "name": "{{c.IndexName}}",
      "fields": [
        { "name": "chunk_id", "type": "Edm.String", "key": true, "filterable": true, "sortable": true, "analyzer": "keyword" },
        { "name": "parent_id", "type": "Edm.String", "filterable": true },
        { "name": "title", "type": "Edm.String", "searchable": true, "filterable": true },
        { "name": "page", "type": "Edm.Int32", "filterable": true, "sortable": true },
        { "name": "chunk", "type": "Edm.String", "searchable": true },
        { "name": "text_vector", "type": "Collection(Edm.Single)", "searchable": true, "dimensions": 1536, "vectorSearchProfile": "rag-profile" }
      ],
      "vectorSearch": {
        "algorithms": [ { "name": "rag-hnsw", "kind": "hnsw" } ],
        "vectorizers": [ {
          "name": "rag-vectorizer",
          "kind": "azureOpenAI",
          "azureOpenAIParameters": {
            "resourceUri": "{{c.FoundryEndpoint}}",
            "deploymentId": "{{c.EmbeddingDeployment}}",
            "modelName": "text-embedding-3-small"
          }
        } ],
        "profiles": [ { "name": "rag-profile", "algorithm": "rag-hnsw", "vectorizer": "rag-vectorizer" } ]
      },
      "semantic": {
        "configurations": [ {
          "name": "rag-semantic",
          "prioritizedFields": {
            "titleField": { "fieldName": "title" },
            "prioritizedContentFields": [ { "fieldName": "chunk" } ]
          }
        } ]
      }
    }
    """;

  private static string SkillsetJson(RagConfig c) => $$"""
    {
      "name": "{{c.SkillsetName}}",
      "skills": [
        {
          "@odata.type": "#Microsoft.Skills.Util.DocumentIntelligenceLayoutSkill",
          "name": "layout",
          "context": "/document",
          "outputMode": "oneToMany",
          "outputFormat": "text",
          "extractionOptions": [ "locationMetadata" ],
          "chunkingProperties": { "unit": "characters", "maximumLength": 8000, "overlapLength": 1000 },
          "inputs": [ { "name": "file_data", "source": "/document/file_data" } ],
          "outputs": [ { "name": "text_sections", "targetName": "text_sections" } ]
        },
        {
          "@odata.type": "#Microsoft.Skills.Text.AzureOpenAIEmbeddingSkill",
          "name": "embedding",
          "context": "/document/text_sections/*",
          "resourceUri": "{{c.FoundryEndpoint}}",
          "deploymentId": "{{c.EmbeddingDeployment}}",
          "modelName": "text-embedding-3-small",
          "dimensions": 1536,
          "inputs": [ { "name": "text", "source": "/document/text_sections/*/content" } ],
          "outputs": [ { "name": "embedding", "targetName": "text_vector" } ]
        }
      ],
      "cognitiveServices": {
        "@odata.type": "#Microsoft.Azure.Search.AIServicesByIdentity",
        "subdomainUrl": "{{c.FoundryEndpoint}}"
      },
      "indexProjections": {
        "selectors": [ {
          "targetIndexName": "{{c.IndexName}}",
          "parentKeyFieldName": "parent_id",
          "sourceContext": "/document/text_sections/*",
          "mappings": [
            { "name": "chunk", "source": "/document/text_sections/*/content" },
            { "name": "text_vector", "source": "/document/text_sections/*/text_vector" },
            { "name": "title", "source": "/document/metadata_storage_name" },
            { "name": "page", "source": "/document/text_sections/*/locationMetadata/pageNumber" }
          ]
        } ],
        "parameters": { "projectionMode": "skipIndexingParentDocuments" }
      }
    }
    """;

  private static string IndexerJson(RagConfig c) => $$"""
    {
      "name": "{{c.IndexerName}}",
      "dataSourceName": "{{c.DataSourceName}}",
      "skillsetName": "{{c.SkillsetName}}",
      "targetIndexName": "{{c.IndexName}}",
      "parameters": {
        "configuration": {
          "dataToExtract": "contentAndMetadata",
          "allowSkillsetToReadFileData": true
        }
      }
    }
    """;
}
