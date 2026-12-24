using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.Travel;
using Workbench.Infrastructure.Travel;

namespace Workbench.Api.Features.Travel;

/// <summary>Approves the city, or picks another one, so that a waiting travel plan continues. The result arrives in the plan's own stream.</summary>
[AllowAnonymous]
[HttpPost("/api/agent-workflow/travel-plan/{runId}/approval")]
public class PostCityApproval : Endpoint<ApproveCityRequest>
{
    private readonly TravelPlanner _planner;

    public PostCityApproval(TravelPlanner planner) => _planner = planner;

    public override async Task HandleAsync(ApproveCityRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.City) || req.City.Length > 100)
            ThrowError("Ange en stad med högst 100 tecken.", 400);

        if (_planner.Approve(Route<Guid>("runId"), req.City.Trim()))
            await Send.NoContentAsync(ct);
        else
            await Send.ResponseAsync(new { message = "Körningen väntar inte längre på ett svar. Starta om planeringen." }, 404, ct);
    }
}
