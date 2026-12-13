using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Infrastructure.ContentUnderstanding;

namespace Workbench.Api.Features.ContentUnderstanding;

/// <summary>Returns a prepared handwriting image so the UI can show what is being read.</summary>
[AllowAnonymous]
[HttpGet("/api/content/handwriting/samples/{id}")]
public class GetHandwritingSample : EndpointWithoutRequest
{
    public override async Task HandleAsync(CancellationToken ct)
    {
        var image = await HandwritingSamples.ReadAsync(Route<string>("id")!, ct);
        if (image is null)
            await Send.NotFoundAsync(ct);
        else
            await Send.BytesAsync(image, contentType: HandwritingSamples.ContentType, cancellation: ct);
    }
}
