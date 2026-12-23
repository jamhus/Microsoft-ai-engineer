using System.ClientModel;
using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.GenerativeAi;
using Workbench.Infrastructure.GenerativeAi;

namespace Workbench.Api.Features.GenerativeAi;

/// <summary>Returns the agent's name and latest version, so the page can show them before the first question.</summary>
[AllowAnonymous]
[HttpGet("/api/generative-ai/developer-assistant")]
public class GetDeveloperAssistant : EndpointWithoutRequest<AgentInfo>
{
    private readonly DeveloperAssistant _assistant;

    public GetDeveloperAssistant(DeveloperAssistant assistant) => _assistant = assistant;

    public override async Task HandleAsync(CancellationToken ct)
    {
        try
        {
            await Send.OkAsync(await _assistant.GetInfoAsync(ct), ct);
        }
        catch (ClientResultException ex)
        {
            Logger.LogError(ex, "The agent could not be read");
            ThrowError("Agenten kunde inte hämtas.", 502);
        }
    }
}
