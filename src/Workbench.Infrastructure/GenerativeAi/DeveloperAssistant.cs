using System.ClientModel;
using Azure.AI.Extensions.OpenAI;
using Azure.AI.Projects;
using OpenAI.Responses;
using Workbench.Contracts.GenerativeAi;

namespace Workbench.Infrastructure.GenerativeAi;

/// <summary>
/// Talks to the agent in Foundry Agent Service. Foundry has the instructions, the tool descriptions and the
/// conversation. The agent requests tools, .NET runs them and sends the results back.
/// </summary>
public class DeveloperAssistant
{
    /// <summary>The agent is created by setup code (bootstrap.ps1 -Seed agent).</summary>
    private const string AgentName = "developer-assistant";
    private const int MaxRounds = 5;

    private readonly AIProjectClient _project;
    private readonly ProjectOpenAIClient _foundry;

    public DeveloperAssistant(AIProjectClient project)
    {
        _project = project;
        _foundry = project.ProjectOpenAIClient;
    }

    public async Task<AgentInfo> GetInfoAsync(CancellationToken ct)
    {
        var agent = await _project.AgentAdministrationClient.GetAgentAsync(AgentName, ct);
        return new AgentInfo(agent.Value.Name, agent.Value.GetLatestVersion().Version);
    }

    public async Task<DeveloperAssistantResponse> AskAsync(string question, string? conversationId, CancellationToken ct)
    {
        conversationId ??= await StartConversationAsync(ct);
        var agent = _foundry.GetProjectResponsesClientForAgent(AgentName, conversationId);

        var log = new List<ToolExecution>();
        // Only the new question is sent: Foundry adds the earlier turns itself.
        List<ResponseItem> input = [ResponseItem.CreateUserMessageItem(question)];

        for (var round = 1; round <= MaxRounds; round++)
        {
            ResponseResult response = await agent.CreateResponseAsync(input, cancellationToken: ct);
            var calls = response.OutputItems.OfType<FunctionCallResponseItem>().ToList();

            // No tool requests: this is the final answer.
            if (calls.Count == 0)
                return new DeveloperAssistantResponse(
                    response.GetOutputText() ?? "Agenten gav inget svar.", log, conversationId, response.Agent?.Version);

            // Run the requested tools. The results are the input of the next round.
            input = [];
            foreach (var call in calls)
            {
                var result = DeveloperTools.Run(call.FunctionName);
                log.Add(new ToolExecution(
                    call.FunctionName, call.FunctionArguments.ToString(), result is not null, result ?? "Unknown tool"));
                input.Add(ResponseItem.CreateFunctionCallOutputItem(call.CallId, result ?? "Unknown tool"));
            }
        }

        // The conversation now ends with unanswered tool requests, so it cannot be continued.
        return new DeveloperAssistantResponse("Agenten kom inte fram till något svar.", log, null, null);
    }

    private async Task<string> StartConversationAsync(CancellationToken ct)
    {
        var conversation = await _foundry.GetProjectConversationsClient()
            .CreateProjectConversationAsync(cancellationToken: ct);
        return conversation.Value.Id;
    }
}
