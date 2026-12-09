using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Azure.Core;

namespace Workbench.Setup;

public record DestinationConfig(
    string IndexName,
    string DataSourceName,
    string SkillsetName,
    string IndexerName,
    string StorageResourceId,
    string Container,
    string FoundryEndpoint,
    string EmbeddingDeployment);

/// <summary>
/// Creates the Azure AI Search objects for the destination-reviews slice (Slice 4):
/// a JSON-array blob data source (one review per array element), an index with a
/// query-time vectorizer + semantic configuration, a skillset that computes sentiment
/// (built-in V3 Sentiment skill) and embeds each review (AzureOpenAIEmbedding), and an
/// indexer. All calls use the signed-in Entra identity — no admin keys (ADR 007).
/// </summary>
public class DestinationSeeder
{
  // Preview version required for AIServicesByIdentity (identity-based Cognitive Services
  // auth); also supports the vectorizer, V3 Sentiment skill and AzureOpenAIEmbeddingSkill.
  // Matches the RAG seeder's version, which is verified against this search service.
  private const string ApiVersion = "2026-11-01-preview";
  private static readonly string[] Scope = ["https://search.azure.com/.default"];

  private readonly string _endpoint;
  private readonly TokenCredential _credential;
  private readonly HttpClient _http = new();

  public DestinationSeeder(string endpoint, TokenCredential credential)
  {
    _endpoint = endpoint.TrimEnd('/');
    _credential = credential;
  }

  public async Task CreateAsync(DestinationConfig c)
  {
    await PutAsync("datasources", c.DataSourceName, DataSourceJson(c));
    // The reviews index is rebuilt from scratch each seed (synthetic data), so drop it
    // first: Azure AI Search rejects a PUT that changes/removes existing fields, so a
    // schema change (e.g. new review fields) only applies cleanly on a fresh index.
    await DeleteIndexAsync(c.IndexName);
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

  private async Task DeleteIndexAsync(string name)
  {
    Console.WriteLine($"==> Deleting index '{name}' if it exists (rebuilt fresh each seed)");
    using var req = new HttpRequestMessage(
        HttpMethod.Delete, $"{_endpoint}/indexes/{name}?api-version={ApiVersion}");
    await AuthorizeAsync(req);
    using var res = await _http.SendAsync(req);
    if (!res.IsSuccessStatusCode && res.StatusCode != System.Net.HttpStatusCode.NotFound)
      Console.WriteLine($"    (delete skipped: {(int)res.StatusCode})");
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
    for (var i = 0; i < 60; i++)
    {
      await Task.Delay(TimeSpan.FromSeconds(5));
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

  private static string DataSourceJson(DestinationConfig c) => $$"""
    {
      "name": "{{c.DataSourceName}}",
      "type": "azureblob",
      "credentials": { "connectionString": "ResourceId={{c.StorageResourceId}};" },
      "container": { "name": "{{c.Container}}" }
    }
    """;

  private static string IndexJson(DestinationConfig c) => $$"""
    {
      "name": "{{c.IndexName}}",
      "fields": [
        { "name": "id", "type": "Edm.String", "key": true, "filterable": true },
        { "name": "destination", "type": "Edm.String", "searchable": true, "filterable": true, "facetable": true, "sortable": true },
        { "name": "category", "type": "Edm.String", "searchable": true, "filterable": true, "facetable": true, "sortable": true },
        { "name": "rating", "type": "Edm.Int32", "filterable": true, "sortable": true, "facetable": true },
        { "name": "travelType", "type": "Edm.String", "searchable": true, "filterable": true, "facetable": true },
        { "name": "title", "type": "Edm.String", "searchable": true },
        { "name": "review", "type": "Edm.String", "searchable": true },
        { "name": "sentiment", "type": "Edm.String", "filterable": true, "facetable": true, "sortable": true },
        { "name": "content_vector", "type": "Collection(Edm.Single)", "searchable": true, "dimensions": 1536, "vectorSearchProfile": "dest-profile" }
      ],
      "vectorSearch": {
        "algorithms": [ { "name": "dest-hnsw", "kind": "hnsw" } ],
        "vectorizers": [ {
          "name": "dest-vectorizer",
          "kind": "azureOpenAI",
          "azureOpenAIParameters": {
            "resourceUri": "{{c.FoundryEndpoint}}",
            "deploymentId": "{{c.EmbeddingDeployment}}",
            "modelName": "text-embedding-3-small"
          }
        } ],
        "profiles": [ { "name": "dest-profile", "algorithm": "dest-hnsw", "vectorizer": "dest-vectorizer" } ]
      },
      "semantic": {
        "configurations": [ {
          "name": "dest-semantic",
          "prioritizedFields": {
            "titleField": { "fieldName": "title" },
            "prioritizedContentFields": [ { "fieldName": "review" } ],
            "prioritizedKeywordsFields": [ { "fieldName": "category" } ]
          }
        } ]
      }
    }
    """;

  private static string SkillsetJson(DestinationConfig c) => $$"""
    {
      "name": "{{c.SkillsetName}}",
      "skills": [
        {
          "@odata.type": "#Microsoft.Skills.Text.V3.SentimentSkill",
          "name": "sentiment",
          "context": "/document",
          "defaultLanguageCode": "en",
          "includeOpinionMining": false,
          "inputs": [ { "name": "text", "source": "/document/review" } ],
          "outputs": [ { "name": "sentiment", "targetName": "sentiment" } ]
        },
        {
          "@odata.type": "#Microsoft.Skills.Text.AzureOpenAIEmbeddingSkill",
          "name": "embedding",
          "context": "/document",
          "resourceUri": "{{c.FoundryEndpoint}}",
          "deploymentId": "{{c.EmbeddingDeployment}}",
          "modelName": "text-embedding-3-small",
          "dimensions": 1536,
          "inputs": [ { "name": "text", "source": "/document/review" } ],
          "outputs": [ { "name": "embedding", "targetName": "content_vector" } ]
        }
      ],
      "cognitiveServices": {
        "@odata.type": "#Microsoft.Azure.Search.AIServicesByIdentity",
        "subdomainUrl": "{{c.FoundryEndpoint}}"
      }
    }
    """;

  private static string IndexerJson(DestinationConfig c) => $$"""
    {
      "name": "{{c.IndexerName}}",
      "dataSourceName": "{{c.DataSourceName}}",
      "skillsetName": "{{c.SkillsetName}}",
      "targetIndexName": "{{c.IndexName}}",
      "parameters": {
        "configuration": {
          "parsingMode": "jsonArray",
          "dataToExtract": "contentAndMetadata"
        }
      },
      "outputFieldMappings": [
        { "sourceFieldName": "/document/sentiment", "targetFieldName": "sentiment" },
        { "sourceFieldName": "/document/content_vector", "targetFieldName": "content_vector" }
      ]
    }
    """;
}
