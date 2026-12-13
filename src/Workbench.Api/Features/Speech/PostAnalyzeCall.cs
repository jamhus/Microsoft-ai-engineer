using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.Speech;
using Workbench.Infrastructure.Speech;

namespace Workbench.Api.Features.Speech;

/// <summary>
/// Analyses the prepared warranty call: Speech fast transcription → structured extraction → model
/// tool request → local CheckWarranty → final JSON. Nothing is stored (ADR 017: prepared audio).
/// </summary>
[AllowAnonymous]
[HttpPost("/api/speech/analyze-call")]
public class PostAnalyzeCall : EndpointWithoutRequest<CallAnalysisResult>
{
    private readonly CallAnalyzer _analyzer;

    public PostAnalyzeCall(CallAnalyzer analyzer) => _analyzer = analyzer;

    public override async Task HandleAsync(CancellationToken ct)
    {
        var wav = await SpeechSamples.ReadWarrantyCallAsync(ct);
        if (wav is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        await Send.OkAsync(await _analyzer.AnalyzeAsync(wav, SpeechSamples.WarrantyCallFile, ct), ct);
    }
}
