using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.Travel;
using Workbench.Infrastructure.Travel;

namespace Workbench.Api.Features.Travel;

/// <summary>Plans a trip with several agents in a workflow. Streams each step as server-sent events. Nothing is stored.</summary>
[AllowAnonymous]
[HttpPost("/api/agent-workflow/travel-plan")]
public class PostTravelPlan : Endpoint<TravelPlanRequest>
{
    private readonly TravelPlanner _planner;

    public PostTravelPlan(TravelPlanner planner) => _planner = planner;

    public override async Task HandleAsync(TravelPlanRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Request))
            ThrowError("Beskriv resan.", 400);

        await Send.EventStreamAsync("step", _planner.PlanAsync(req.Request, req.Parallel, ct), ct);
    }
}
