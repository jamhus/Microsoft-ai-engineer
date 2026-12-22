using Azure;
using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.ContentUnderstanding;
using Workbench.Infrastructure.ContentUnderstanding;

namespace Workbench.Api.Features.ContentUnderstanding;

/// <summary>Analyses the prepared image with the custom image analyzer. Nothing is stored.</summary>
[AllowAnonymous]
[HttpPost("/api/content/image-safety")]
public class PostImageSafety : EndpointWithoutRequest<ImageSafetyResult>
{
    private readonly ImageSafetyAnalyzer _analyzer;

    public PostImageSafety(ImageSafetyAnalyzer analyzer) => _analyzer = analyzer;

    public override async Task HandleAsync(CancellationToken ct)
    {
        var image = await ImageSafetyAnalyzer.ReadImageAsync(ct);
        if (image is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        try
        {
            await Send.OkAsync(await _analyzer.AnalyzeAsync(image, ct), ct);
        }
        catch (RequestFailedException ex)
        {
            Logger.LogError(ex, "The image analysis failed");
            ThrowError(ex.Status == 404
                ? "Bildanalyzern finns inte i Azure. Kör bootstrap.ps1 -Seed analyzer."
                : "Bilden kunde inte analyseras just nu. Försök igen.", 502);
        }
    }
}
