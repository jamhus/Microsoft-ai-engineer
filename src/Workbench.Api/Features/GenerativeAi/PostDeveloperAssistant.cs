using System.ClientModel;
using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.GenerativeAi;
using Workbench.Infrastructure.GenerativeAi;

namespace Workbench.Api.Features.GenerativeAi;

/// <summary>Answers a question about builds, deployments and incidents with tool calling over demo data.</summary>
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
            await Send.OkAsync(await _assistant.AskAsync(req.Question, ct), ct);
        }
        catch (ClientResultException ex)
        {
            Logger.LogError(ex, "The chat model request failed");
            ThrowError("Modellen kunde inte svara just nu. Försök igen om en stund.", 502);
        }
    }
}
