using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.Speech;
using Workbench.Infrastructure.Speech;

namespace Workbench.Api.Features.Speech;

/// <summary>
/// Transcribes the prepared recording with Azure Speech fast transcription: audio in, text out.
/// Nothing is stored (ADR 017: prepared audio).
/// </summary>
[AllowAnonymous]
[HttpPost("/api/speech/transcribe")]
public class PostTranscribe : EndpointWithoutRequest<TranscriptionResult>
{
    private readonly FastTranscriber _transcriber;

    public PostTranscribe(FastTranscriber transcriber) => _transcriber = transcriber;

    public override async Task HandleAsync(CancellationToken ct)
    {
        var wav = await SpeechSamples.ReadWarrantyCallAsync(ct);
        if (wav is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        await Send.OkAsync(await _transcriber.TranscribeAsync(wav, SpeechSamples.WarrantyCallFile, ct), ct);
    }
}
