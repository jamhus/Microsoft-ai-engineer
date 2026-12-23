using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Infrastructure.Images;

namespace Workbench.Api.Features.Images;

/// <summary>Changes the surroundings of the prepared car photo (fixed prompt). Streams previews and then the finished image as server-sent events. Nothing is stored.</summary>
[AllowAnonymous]
[HttpPost("/api/images/change-environment")]
public class PostChangeEnvironment : EndpointWithoutRequest
{
    private readonly ImageEditor _editor;

    public PostChangeEnvironment(ImageEditor editor) => _editor = editor;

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
            var frames = await _editor.StreamEditAsync(photo, ImageEditor.ChangeEnvironmentPrompt, ct);
            await Send.EventStreamAsync("image", frames, ct);
        }
        catch (ImageRateLimitedException e)
        {
            HttpContext.Response.Headers.RetryAfter = e.RetryAfterSeconds.ToString();
            await Send.ResponseAsync(new { message = e.Message }, 429, ct);
        }
    }
}
