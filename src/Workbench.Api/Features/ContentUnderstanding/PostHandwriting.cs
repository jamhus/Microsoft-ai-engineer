using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.ContentUnderstanding;
using Workbench.Infrastructure.ContentUnderstanding;

namespace Workbench.Api.Features.ContentUnderstanding;

/// <summary>
/// Reads the text from one of the prepared handwriting images with Content Understanding
/// (prebuilt-read). Nothing is stored (plan: no persistence for this mode).
/// </summary>
[AllowAnonymous]
[HttpPost("/api/content/handwriting")]
public class PostHandwriting : Endpoint<HandwritingRequest, HandwritingResult>
{
    private readonly IHandwritingAnalyzer _analyzer;

    public PostHandwriting(IHandwritingAnalyzer analyzer) => _analyzer = analyzer;

    public override async Task HandleAsync(HandwritingRequest req, CancellationToken ct)
    {
        var image = await HandwritingSamples.ReadAsync(req.SampleId, ct);
        if (image is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        await Send.OkAsync(await _analyzer.AnalyzeAsync(req.SampleId, image, ct), ct);
    }
}
