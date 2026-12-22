using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Infrastructure.ContentUnderstanding;

namespace Workbench.Api.Features.ContentUnderstanding;

/// <summary>Returns the prepared image so the UI can show what is being analysed.</summary>
[AllowAnonymous]
[HttpGet("/api/content/image-safety/sample")]
public class GetImageSafetySample : EndpointWithoutRequest
{
    public override async Task HandleAsync(CancellationToken ct)
    {
        var image = await ImageSafetyAnalyzer.ReadImageAsync(ct);
        if (image is null)
            await Send.NotFoundAsync(ct);
        else
            await Send.BytesAsync(image, contentType: "image/png", cancellation: ct);
    }
}
