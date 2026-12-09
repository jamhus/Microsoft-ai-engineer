using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.DestinationSearch;
using Workbench.Infrastructure.DestinationSearch;

namespace Workbench.Api.Features.DestinationSearch;

/// <summary>
/// Runs a destination-review search in the requested retrieval mode (text / vector /
/// hybrid) with optional semantic reranking and filters, and returns review cards.
/// </summary>
[AllowAnonymous]
[HttpPost("/api/search/destinations")]
public class PostDestinationSearch : Endpoint<DestinationSearchRequest, DestinationSearchResponse>
{
    private readonly DestinationSearchService _service;

    public PostDestinationSearch(DestinationSearchService service) => _service = service;

    public override async Task HandleAsync(DestinationSearchRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Query))
        {
            await Send.ResponseAsync(new DestinationSearchResponse([]), 400, ct);
            return;
        }

        var result = await _service.SearchAsync(req, ct);
        await Send.OkAsync(result, ct);
    }
}
