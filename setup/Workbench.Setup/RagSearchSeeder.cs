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
    string EmbeddingDeployment);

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
  private readonly HttpClient _http = new();

  public RagSearchSeeder(string endpoint, TokenCredential credential)
  {
    _endpoint = endpoint.TrimEnd('/');
    _credential = credential;
  }

  public async Task CreateAsync(RagConfig c)
  {
    await PutAsync("datasources", c.DataSourceName, DataSourceJson(c));
    await PutAsync("indexes", c.IndexName, IndexJson(c));
    await PutAsync("skillsets", c.SkillsetName, SkillsetJson(c));
    await PutAsync("indexers", c.IndexerName, IndexerJson(c));
    await ResetIndexerAsync(c.IndexerName);
    await RunIndexerAsync(c.IndexerName);
    await WaitForIndexerAsync(c.IndexerName);
  }

  private async Task<string> TokenAsync()
  {
    var token = await _credential.GetTokenAsync(new TokenRequestContext(Scope), default);
    return token.Token;
  }

  private async Task AuthorizeAsync(HttpRequestMessage req) =>
      req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync());

  private async Task PutAsync(string collection, string name, string json)
  {
    Console.WriteLine($"==> PUT {collection}/{name}");
    using var req = new HttpRequestMessage(
        HttpMethod.Put, $"{_endpoint}/{collection}/{name}?api-version={ApiVersion}");
    await AuthorizeAsync(req);
    req.Content = new StringContent(json, Encoding.UTF8, "application/json");
    using var res = await _http.SendAsync(req);
    if (!res.IsSuccessStatusCode)
      throw new InvalidOperationException(
          $"{collection}/{name} failed ({(int)res.StatusCode}): {await res.Content.ReadAsStringAsync()}");
  }

  private async Task ResetIndexerAsync(string name)
  {
    Console.WriteLine($"==> Resetting indexer '{name}' (force full reprocess)");
    using var req = new HttpRequestMessage(
        HttpMethod.Post, $"{_endpoint}/indexers/{name}/reset?api-version={ApiVersion}");
    await AuthorizeAsync(req);
    using var res = await _http.SendAsync(req);
    if (!res.IsSuccessStatusCode)
      Console.WriteLine($"    (reset skipped: {(int)res.StatusCode})");
  }

  private async Task RunIndexerAsync(string name)
  {
    Console.WriteLine($"==> Running indexer '{name}'");
    using var req = new HttpRequestMessage(
        HttpMethod.Post, $"{_endpoint}/indexers/{name}/run?api-version={ApiVersion}");
    await AuthorizeAsync(req);
    using var res = await _http.SendAsync(req);
    // A freshly created indexer auto-runs; an explicit run then returns 409
    // ("already in progress") — that is fine, proceed to poll its status.
    if (res.StatusCode == System.Net.HttpStatusCode.Conflict)
    {
      Console.WriteLine("    (already running — continuing to status poll)");
      return;
    }
    if (!res.IsSuccessStatusCode)
      throw new InvalidOperationException(
          $"Run indexer failed ({(int)res.StatusCode}): {await res.Content.ReadAsStringAsync()}");
  }

  private async Task WaitForIndexerAsync(string name)
  {
    for (var i = 0; i < 180; i++)
    {
      await Task.Delay(TimeSpan.FromSeconds(10));
      using var req = new HttpRequestMessage(
          HttpMethod.Get, $"{_endpoint}/indexers/{name}/status?api-version={ApiVersion}");
      await AuthorizeAsync(req);
      using var res = await _http.SendAsync(req);
      var body = await res.Content.ReadAsStringAsync();
      if (!res.IsSuccessStatusCode)
        throw new InvalidOperationException($"Indexer status failed ({(int)res.StatusCode}): {body}");

      var last = JsonDocument.Parse(body).RootElement.GetProperty("lastResult");
      if (last.ValueKind == JsonValueKind.Null)
      {
        Console.WriteLine("    ...queued");
        continue;
      }

      var state = last.GetProperty("status").GetString();
      Console.WriteLine($"    ...{state}");
      switch (state)
      {
        case "success": return;
        case "inProgress":
        case "transientFailure": continue;
        default:
          throw new InvalidOperationException($"Indexer ended with status '{state}': {body}");
      }
    }
    throw new TimeoutException("Indexer did not complete within the timeout.");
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
