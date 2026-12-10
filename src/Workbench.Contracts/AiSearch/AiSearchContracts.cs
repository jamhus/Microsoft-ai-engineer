namespace Workbench.Contracts.AiSearch;

/// <summary>
/// An AI Search Lab query over the tourist reviews index. <paramref name="Query"/> is the
/// free-text concept; city, category, cuisine, sentiment and rating are OData filters
/// (not part of the text query).
/// </summary>
/// <param name="Query">Natural-language concept to search for.</param>
/// <param name="Mode">Retrieval mode: "text" (BM25), "vector", or "hybrid".</param>
/// <param name="Semantic">Apply semantic reranking (only meaningful for text/hybrid).</param>
/// <param name="City">Optional city filter (exact, e.g. "Barcelona").</param>
/// <param name="Category">Optional category filter (e.g. "Restaurants", "Bars").</param>
/// <param name="Cuisine">Optional restaurant cuisine filter (e.g. "Turkish").</param>
/// <param name="Sentiment">Optional sentiment filter (positive/negative/neutral/mixed).</param>
/// <param name="MinRating">Optional minimum star rating (1-5).</param>
/// <param name="MaxRating">Optional maximum star rating (1-5).</param>
public record AiSearchRequest(
    string Query,
    string Mode = "hybrid",
    bool Semantic = true,
    string? City = null,
    string? Category = null,
    string? Cuisine = null,
    string? Sentiment = null,
    int? MinRating = null,
    int? MaxRating = null);

/// <summary>The matched reviews for an AI Search Lab query.</summary>
public record AiSearchResponse(IReadOnlyList<AiSearchResult> Results);

/// <summary>One matched review, for display as a result card.</summary>
public record AiSearchResult(
    string Id,
    string BusinessName,
    string City,
    IReadOnlyList<string> Categories,
    int Rating,
    int Useful,
    string Date,
    string Review,
    string? Sentiment,
    double? Score,
    double? RerankerScore);
