using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Infrastructure.Speech;

namespace Workbench.Api.Features.Speech;

/// <summary>
/// Speaks the prepared SSML story with Azure Speech and returns MP3 audio. Nothing is stored; the
/// SSML always comes from the shipped file, never from the request.
/// </summary>
[AllowAnonymous]
[HttpPost("/api/speech/synthesize")]
public class PostSynthesize : EndpointWithoutRequest
{
    private readonly SsmlSynthesizer _synthesizer;

    public PostSynthesize(SsmlSynthesizer synthesizer) => _synthesizer = synthesizer;

    public override async Task HandleAsync(CancellationToken ct)
    {
        var ssml = await SsmlSynthesizer.ReadStoryAsync(ct);
        if (ssml is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        var audio = await _synthesizer.SynthesizeAsync(ssml, ct);
        await Send.BytesAsync(audio, "story.mp3", SsmlSynthesizer.AudioContentType, cancellation: ct);
    }
}
