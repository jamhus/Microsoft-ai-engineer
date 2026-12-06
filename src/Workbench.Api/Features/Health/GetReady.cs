using Azure.Core;
using FastEndpoints;
using Microsoft.AspNetCore.Authorization;

namespace Workbench.Api.Features.Health;

[AllowAnonymous]
[HttpGet("/ready")]
public class GetReady : EndpointWithoutRequest<ReadyResponse>
{
    private static readonly string[] ArmScope = ["https://management.azure.com/.default"];

    private readonly TokenCredential _credential;

    public GetReady(TokenCredential credential) => _credential = credential;

    public override async Task HandleAsync(CancellationToken ct = default)
    {
        try
        {
            var token = await _credential.GetTokenAsync(new TokenRequestContext(ArmScope), ct);
            await Send.OkAsync(new ReadyResponse(true, token.ExpiresOn), ct);
        }
        catch (Exception ex)
        {
            await Send.ResponseAsync(new ReadyResponse(false, null, ex.GetType().Name), 503, ct);
        }
    }
}

public record ReadyResponse(
    bool CredentialReady,
    DateTimeOffset? TokenExpiresOn,
    string? Error = null
);
