using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.Speech;
using Workbench.Infrastructure.Speech;

namespace Workbench.Api.Features.Speech;

/// <summary>Returns the prepared SSML story so the UI shows exactly what is sent to Speech.</summary>
[AllowAnonymous]
[HttpGet("/api/speech/ssml")]
public class GetSsml : EndpointWithoutRequest<SsmlResponse>
{
    public override async Task HandleAsync(CancellationToken ct)
    {
        var ssml = await SsmlSynthesizer.ReadStoryAsync(ct);
        if (ssml is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }
        await Send.OkAsync(new SsmlResponse(ssml), ct);
    }
}
