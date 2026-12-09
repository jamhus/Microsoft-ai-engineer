namespace Workbench.Contracts.DestinationSearch;

/// <summary>
/// A destination-review search. <paramref name="Query"/> is the free-text concept;
/// destination, category, sentiment and minimum rating are filters (not part of the text query).
/// </summary>
/// <param name="Query">Natural-language concept to search for.</param>
/// <param name="Mode">Retrieval mode: "text" (BM25), "vector", or "hybrid".</param>
/// <param name="Semantic">Apply semantic reranking (only meaningful for text/hybrid).</param>
/// <param name="Destination">Optional destination filter (e.g. "Barcelona").</param>
/// <param name="Category">Optional category filter (e.g. "Hotel", "Food", "Nightlife").</param>
/// <param name="Sentiment">Optional sentiment filter (positive/negative/neutral/mixed).</param>
/// <param name="MinRating">Optional minimum star rating (1-5).</param>
public record DestinationSearchRequest(
    string Query,
    string Mode = "hybrid",
    bool Semantic = true,
    string? Destination = null,
    string? Category = null,
    string? Sentiment = null,
    int? MinRating = null);

/// <summary>The matched reviews for a destination search.</summary>
public record DestinationSearchResponse(IReadOnlyList<DestinationResult> Results);

/// <summary>One matched review, for display as a result card.</summary>
public record DestinationResult(
    string Id,
    string Destination,
    string Category,
    int Rating,
    string TravelType,
    string Title,
    string Review,
    string? Sentiment,
    double? Score,
    double? RerankerScore);
