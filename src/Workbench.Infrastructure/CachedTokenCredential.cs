using System.Collections.Concurrent;
using Azure.Core;

namespace Workbench.Infrastructure;

/// <summary>
/// Keeps each Entra token until five minutes before it expires. The OpenAI and Foundry agent packages ask for a
/// token on every call, and a developer sign-in (Azure CLI) takes about a second each time.
/// </summary>
public class CachedTokenCredential(TokenCredential inner) : TokenCredential
{
    private readonly ConcurrentDictionary<string, AccessToken> _tokens = new();

    public override AccessToken GetToken(TokenRequestContext context, CancellationToken ct) =>
        TryGetCached(context, out var token) ? token : Store(context, inner.GetToken(context, ct));

    public override async ValueTask<AccessToken> GetTokenAsync(TokenRequestContext context, CancellationToken ct) =>
        TryGetCached(context, out var token) ? token : Store(context, await inner.GetTokenAsync(context, ct));

    // Claims mean that Entra rejected the last token, so a new one is needed.
    private bool TryGetCached(TokenRequestContext context, out AccessToken token) =>
        _tokens.TryGetValue(Key(context), out token)
        && context.Claims is null
        && token.ExpiresOn > DateTimeOffset.UtcNow.AddMinutes(5);

    private AccessToken Store(TokenRequestContext context, AccessToken token) => _tokens[Key(context)] = token;

    private static string Key(TokenRequestContext context) => $"{context.TenantId} {string.Join(' ', context.Scopes)}";
}
