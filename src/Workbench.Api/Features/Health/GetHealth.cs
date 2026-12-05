using FastEndpoints;
using Microsoft.AspNetCore.Authorization;

namespace Workbench.Api.Features.Health;

[AllowAnonymous]
[HttpGet("/health")]
public class GetHealth : EndpointWithoutRequest<HealthResponse>
{
    public override Task HandleAsync(CancellationToken ct = default)
        => Send.OkAsync(new HealthResponse("ok", DateTimeOffset.UtcNow), cancellation: ct);
}

public record HealthResponse(
    string Status,
    DateTimeOffset Timestamp
);
