using System.ClientModel;
using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.GenerativeAi;
using Workbench.Infrastructure.GenerativeAi;

namespace Workbench.Api.Features.GenerativeAi;

/// <summary>Asks the Developer Assistant agent about builds, deployments and incidents (demo data).</summary>
[AllowAnonymous]
[HttpPost("/api/generative-ai/developer-assistant")]
public class PostDeveloperAssistant : Endpoint<DeveloperAssistantRequest, DeveloperAssistantResponse>
{
    private readonly DeveloperAssistant _assistant;

    public PostDeveloperAssistant(DeveloperAssistant assistant) => _assistant = assistant;

    public override async Task HandleAsync(DeveloperAssistantRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Question))
            ThrowError("Skriv en fråga.", 400);

        try
        {
            await Send.OkAsync(await _assistant.AskAsync(req.Question, req.ConversationId, ct), ct);
        }
        catch (ClientResultException ex) when (req.ConversationId is not null && ex.Status is 400 or 404)
        {
            // Foundry deletes conversations after 60 days, and an interrupted tool call also blocks the conversation.
            Logger.LogWarning(ex, "The conversation cannot be continued");
            ThrowError("Samtalet kan inte fortsätta. Starta ett nytt samtal.", 409);
        }
        catch (ClientResultException ex)
        {
            Logger.LogError(ex, "The agent request failed");
            ThrowError("Agenten kunde inte svara just nu. Försök igen om en stund.", 502);
        }
    }
}
