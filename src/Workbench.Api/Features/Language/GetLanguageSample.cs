using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.Language;
using Workbench.Infrastructure.Language;

namespace Workbench.Api.Features.Language;

/// <summary>Returns the prepared Arabic input so the UI shows what is being translated.</summary>
[AllowAnonymous]
[HttpGet("/api/language/sample")]
public class GetLanguageSample : EndpointWithoutRequest<LanguageSampleResponse>
{
    public override Task HandleAsync(CancellationToken ct) =>
        Send.OkAsync(new LanguageSampleResponse(LanguageSamples.ArabicText), ct);
}
