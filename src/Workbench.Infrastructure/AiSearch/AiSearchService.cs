using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using Workbench.Contracts.AiSearch;

namespace Workbench.Infrastructure.AiSearch;

/// <summary>
/// Runtime retrieval for the AI Search Lab: the same query run as Text (BM25), Vector
/// (the index vectorizer embeds the query) or Hybrid, with optional semantic reranking,
/// over the tourist reviews index. City / category / cuisine / sentiment / rating are OData
/// filters. Entra-only auth (ADR 007).
/// </summary>
public class AiSearchService
{
    private readonly SearchClient _search;
    private readonly AiSearchOptions _options;

    public AiSearchService(SearchClient search, AiSearchOptions options)
    {
        _search = search;
        _options = options;
    }

    public async Task<AiSearchResponse> SearchAsync(
        AiSearchRequest request, CancellationToken ct = default)
    {
        var options = new SearchOptions { Size = _options.TopK };
        var query = (request.Query ?? "").Trim();
        string? searchText;

        if (query.Length == 0)
        {
            // Filter-only browse: no free-text query, so match everything and let the filters
            // narrow it; show the best-rated first. No vector or semantic (there is no query).
            searchText = "*";
            options.OrderBy.Add("rating desc");
        }
        else
        {
            // Each mode sets up its retrieval legs explicitly:
            //   text   -> BM25 text query only
            //   vector -> vector query only (the index vectorizer embeds the query text)
            //   hybrid -> both legs, fused by the service (RRF)
            // searchText stays null for pure vector.
            searchText = null;
            switch ((request.Mode ?? "hybrid").Trim().ToLowerInvariant())
            {
                case "text":
                    searchText = query;
                    break;
                case "vector":
                    AddVectorQuery(options, query);
                    break;
                default: // "hybrid"
                    searchText = query;
                    AddVectorQuery(options, query);
                    break;
            }

            // Semantic reranking re-scores the top candidates and works in every mode. A pure
            // vector search has no text query (searchText == null), so the semantic ranker is
            // given the query text explicitly through SemanticQuery.
            if (request.Semantic)
            {
                options.QueryType = SearchQueryType.Semantic;
                options.SemanticSearch = new SemanticSearchOptions
                {
                    SemanticConfigurationName = _options.SemanticConfiguration
                };
                if (searchText is null)
                    options.SemanticSearch.SemanticQuery = query;
            }
        }

        var filter = BuildFilter(request);
        if (filter is not null) options.Filter = filter;

        foreach (var field in new[] { "id", "businessName", "city", "categories", "rating", "useful", "date", "review", "sentiment" })
            options.Select.Add(field);

        var response = await _search.SearchAsync<SearchDocument>(searchText, options, ct);

        var results = new List<AiSearchResult>();
        await foreach (var r in response.Value.GetResultsAsync())
        {
            var d = r.Document;
            results.Add(new AiSearchResult(
                Id: Str(d, "id"),
                BusinessName: Str(d, "businessName"),
                City: Str(d, "city"),
                Categories: StrList(d, "categories"),
                Rating: Int(d, "rating"),
                Useful: Int(d, "useful"),
                Date: Str(d, "date"),
                Review: Str(d, "review"),
                Sentiment: d.TryGetValue("sentiment", out var se) ? se?.ToString() : null,
                Score: r.Score,
                RerankerScore: r.SemanticSearch?.RerankerScore));
        }

        return new AiSearchResponse(results);
    }

    // Adds a vectorizable-text query on the content vector field; the index's vectorizer
    // embeds the query text at search time (same model as indexing), so no client-side
    // embedding call is needed.
    private void AddVectorQuery(SearchOptions options, string query) =>
        options.VectorSearch = new VectorSearchOptions
        {
            Queries =
            {
                new VectorizableTextQuery(query)
                {
                    KNearestNeighborsCount = _options.TopK,
                    Fields = { _options.VectorField }
                }
            }
        };

    private static string Str(SearchDocument d, string key) =>
        d.TryGetValue(key, out var v) ? v?.ToString() ?? "" : "";

    private static int Int(SearchDocument d, string key) =>
        d.TryGetValue(key, out var v) && v is not null ? Convert.ToInt32(v) : 0;

    private static IReadOnlyList<string> StrList(SearchDocument d, string key) =>
        d.TryGetValue(key, out var v) && v is IEnumerable<object> items
            ? items.Select(i => i?.ToString() ?? "").Where(s => s.Length > 0).ToList()
            : [];

    private static string? BuildFilter(AiSearchRequest r)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(r.City))
            parts.Add($"city eq '{Escape(r.City)}'");
        if (!string.IsNullOrWhiteSpace(r.Category))
            // categories is a collection, so match any element equal to the chosen category.
            parts.Add($"categories/any(c: c eq '{Escape(r.Category)}')");
        if (!string.IsNullOrWhiteSpace(r.Cuisine))
            parts.Add($"categories/any(c: c eq '{Escape(r.Cuisine)}')");
        if (!string.IsNullOrWhiteSpace(r.Sentiment))
            parts.Add($"sentiment eq '{Escape(r.Sentiment)}'");
        if (r.MinRating is int min)
            parts.Add($"rating ge {min}");
        if (r.MaxRating is int max)
            parts.Add($"rating le {max}");
        return parts.Count == 0 ? null : string.Join(" and ", parts);
    }

    // OData string literals escape a single quote by doubling it.
    private static string Escape(string s) => s.Replace("'", "''");
}
