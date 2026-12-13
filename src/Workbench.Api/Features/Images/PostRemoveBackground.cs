using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Infrastructure.Images;

namespace Workbench.Api.Features.Images;

/// <summary>Removes the background of the prepared car photo and returns a PNG with a transparent background. Nothing is stored.</summary>
[AllowAnonymous]
[HttpPost("/api/images/remove-background")]
public class PostRemoveBackground : EndpointWithoutRequest
{
    private readonly ImageEditor _editor;

    public PostRemoveBackground(ImageEditor editor) => _editor = editor;

    public override async Task HandleAsync(CancellationToken ct)
    {
        var photo = await ImageSamples.ReadCarAsync(ct);
        if (photo is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        try
        {
            var png = await _editor.EditAsync(photo, ImageEditor.RemoveBackgroundPrompt, transparent: true, ct);
            await Send.BytesAsync(png, "image.png", "image/png", cancellation: ct);
        }
        catch (ImageRateLimitedException e)
        {
            HttpContext.Response.Headers.RetryAfter = e.RetryAfterSeconds.ToString();
            await Send.ResponseAsync(new { message = e.Message }, 429, ct);
        }
    }
}
