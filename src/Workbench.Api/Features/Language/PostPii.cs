using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.Language;
using Workbench.Infrastructure.Language;

namespace Workbench.Api.Features.Language;

/// <summary>
/// Finds personal data in the prepared Swedish text with Azure AI Language PII detection. The text only
/// holds fictional data. Nothing is stored.
/// </summary>
[AllowAnonymous]
[HttpPost("/api/language/pii")]
public class PostPii : EndpointWithoutRequest<PiiResult>
{
    private readonly PiiClient _pii;

    public PostPii(PiiClient pii) => _pii = pii;

    public override async Task HandleAsync(CancellationToken ct) =>
        await Send.OkAsync(await _pii.DetectAsync(LanguageSamples.SwedishPiiText, "sv", ct), ct);
}
