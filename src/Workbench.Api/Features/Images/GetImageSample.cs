using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Infrastructure.Images;

namespace Workbench.Api.Features.Images;

/// <summary>Returns the prepared car photo so the UI can show what is being edited.</summary>
[AllowAnonymous]
[HttpGet("/api/images/sample")]
public class GetImageSample : EndpointWithoutRequest
{
    public override async Task HandleAsync(CancellationToken ct)
    {
        var photo = await ImageSamples.ReadCarAsync(ct);
        if (photo is null)
            await Send.NotFoundAsync(ct);
        else
            await Send.BytesAsync(photo, contentType: ImageSamples.CarContentType, cancellation: ct);
    }
}
