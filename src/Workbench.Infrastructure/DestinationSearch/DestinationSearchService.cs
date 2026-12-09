using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using Workbench.Contracts.DestinationSearch;

namespace Workbench.Infrastructure.DestinationSearch;

/// <summary>
/// Runtime retrieval for the AI Search Lab: the same query run as Text (BM25), Vector
/// (the index vectorizer embeds the query) or Hybrid, with optional semantic reranking,
/// over the destination-reviews index. Destination / sentiment / rating are OData filters.
/// Entra-only auth (ADR 007).
/// </summary>
public class DestinationSearchService
{
    private readonly SearchClient _search;
    private readonly DestinationSearchOptions _options;

    public DestinationSearchService(SearchClient search, DestinationSearchOptions options)
    {
        _search = search;
        _options = options;
    }

    public async Task<DestinationSearchResponse> SearchAsync(
        DestinationSearchRequest request, CancellationToken ct = default)
    {
        var options = new SearchOptions { Size = _options.TopK };

        // Each mode sets up its retrieval legs explicitly:
        //   text   -> BM25 text query only
        //   vector -> vector query only (the index vectorizer embeds the query text)
        //   hybrid -> both legs, fused by the service (RRF)
        // searchText stays null for pure vector, which is also how we know semantic can't run.
        string? searchText = null;
        switch ((request.Mode ?? "hybrid").Trim().ToLowerInvariant())
        {
            case "text":
                searchText = request.Query;
                break;
            case "vector":
                AddVectorQuery(options, request.Query);
                break;
            default: // "hybrid"
                searchText = request.Query;
                AddVectorQuery(options, request.Query);
                break;
        }

        // Semantic reranking re-scores the top candidates against the TEXT query, so it needs
        // a text query to work. A pure vector search has none (searchText == null), so semantic
        // is skipped there (the UI greys the toggle out in vector-only mode to match).
        if (request.Semantic && searchText is not null)
        {
            options.QueryType = SearchQueryType.Semantic;
            options.SemanticSearch = new SemanticSearchOptions
            {
                SemanticConfigurationName = _options.SemanticConfiguration
            };
        }

        var filter = BuildFilter(request);
        if (filter is not null) options.Filter = filter;

        foreach (var field in new[] { "id", "destination", "category", "rating", "travelType", "title", "review", "sentiment" })
            options.Select.Add(field);

        var response = await _search.SearchAsync<SearchDocument>(searchText, options, ct);

        var results = new List<DestinationResult>();
        await foreach (var r in response.Value.GetResultsAsync())
        {
            var d = r.Document;
            results.Add(new DestinationResult(
                Id: Str(d, "id"),
                Destination: Str(d, "destination"),
                Category: Str(d, "category"),
                Rating: d.TryGetValue("rating", out var rt) && rt is not null ? Convert.ToInt32(rt) : 0,
                TravelType: Str(d, "travelType"),
                Title: Str(d, "title"),
                Review: Str(d, "review"),
                Sentiment: d.TryGetValue("sentiment", out var se) ? se?.ToString() : null,
                Score: r.Score,
                RerankerScore: r.SemanticSearch?.RerankerScore));
        }

        return new DestinationSearchResponse(results);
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

    private static string? BuildFilter(DestinationSearchRequest r)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(r.Destination))
            parts.Add($"destination eq '{Escape(r.Destination)}'");
        if (!string.IsNullOrWhiteSpace(r.Category))
            parts.Add($"category eq '{Escape(r.Category)}'");
        if (!string.IsNullOrWhiteSpace(r.Sentiment))
            parts.Add($"sentiment eq '{Escape(r.Sentiment)}'");
        if (r.MinRating is int min)
            parts.Add($"rating ge {min}");
        return parts.Count == 0 ? null : string.Join(" and ", parts);
    }

    // OData string literals escape a single quote by doubling it.
    private static string Escape(string s) => s.Replace("'", "''");
}
