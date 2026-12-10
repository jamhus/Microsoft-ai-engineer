using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.AiSearch;
using Workbench.Infrastructure.AiSearch;

namespace Workbench.Api.Features.AiSearch;

/// <summary>
/// Runs an AI Search Lab query in the requested retrieval mode (text / vector / hybrid)
/// with optional semantic reranking and filters, and returns review cards.
/// </summary>
[AllowAnonymous]
[HttpPost("/api/search/reviews")]
public class PostAiSearch : Endpoint<AiSearchRequest, AiSearchResponse>
{
    private readonly AiSearchService _service;

    public PostAiSearch(AiSearchService service) => _service = service;

    public override async Task HandleAsync(AiSearchRequest req, CancellationToken ct)
    {
        // A query is optional when at least one filter is set (filter-only browse); reject
        // only when there is nothing at all to search on.
        var hasFilter = !string.IsNullOrWhiteSpace(req.City)
            || !string.IsNullOrWhiteSpace(req.Category)
            || !string.IsNullOrWhiteSpace(req.Cuisine)
            || !string.IsNullOrWhiteSpace(req.Sentiment)
            || req.MinRating is > 0
            || req.MaxRating is > 0;
        if (string.IsNullOrWhiteSpace(req.Query) && !hasFilter)
        {
            await Send.ResponseAsync(new AiSearchResponse([]), 400, ct);
            return;
        }

        var result = await _service.SearchAsync(req, ct);
        await Send.OkAsync(result, ct);
    }
}
