using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Infrastructure.Speech;

namespace Workbench.Api.Features.Speech;

/// <summary>Returns the prepared call recording so the UI can play what is being transcribed.</summary>
[AllowAnonymous]
[HttpGet("/api/speech/call-sample")]
public class GetCallSample : EndpointWithoutRequest
{
    public override async Task HandleAsync(CancellationToken ct)
    {
        var wav = await SpeechSamples.ReadWarrantyCallAsync(ct);
        if (wav is null)
            await Send.NotFoundAsync(ct);
        else
            await Send.BytesAsync(wav, contentType: "audio/wav", cancellation: ct);
    }
}
