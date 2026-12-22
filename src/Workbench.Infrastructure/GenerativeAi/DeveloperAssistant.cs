using OpenAI.Chat;
using Workbench.Contracts.GenerativeAi;

namespace Workbench.Infrastructure.GenerativeAi;

/// <summary>
/// Tool calling: the model requests tools, .NET runs them and sends the results back, and the model
/// writes the answer. Each question starts a new conversation.
/// </summary>
public class DeveloperAssistant
{
    private const int MaxRounds = 5;

    private const string SystemPrompt =
        "You help a development team understand their builds, deployments and incidents. " +
        "Get every fact from the tools and use all tools that are relevant. If the tools do not say it, it is unknown. " +
        "A successful build does not mean that production is healthy. " +
        "Do not recommend whether to deploy, wait or roll back: the team decides. " +
        "Answer in the language of the question, in at most four short sentences of plain text, without timestamps.";

    private readonly ChatClient _chat;

    public DeveloperAssistant(ChatClient chat) => _chat = chat;

    public async Task<DeveloperAssistantResponse> AskAsync(string question, CancellationToken ct)
    {
        var messages = new List<ChatMessage> { new SystemChatMessage(SystemPrompt), new UserChatMessage(question) };
        var log = new List<ToolExecution>();

        var options = new ChatCompletionOptions();
        foreach (var tool in DeveloperTools.Definitions) options.Tools.Add(tool);

        for (var round = 1; round <= MaxRounds; round++)
        {
            ChatCompletion completion = await _chat.CompleteChatAsync(messages, options, ct);

            // No tool requests: this is the final answer.
            if (completion.ToolCalls.Count == 0)
                return new DeveloperAssistantResponse(completion.Content.FirstOrDefault()?.Text ?? "Modellen gav inget svar.", log);

            // Run the requested tools and add the results, so the model sees them in the next round.
            messages.Add(new AssistantChatMessage(completion));
            foreach (var call in completion.ToolCalls)
            {
                var result = DeveloperTools.Run(call.FunctionName);
                log.Add(new ToolExecution(
                    call.FunctionName, call.FunctionArguments.ToString(), result is not null, result ?? "Unknown tool"));
                messages.Add(new ToolChatMessage(call.Id, result ?? "Unknown tool"));
            }
        }

        return new DeveloperAssistantResponse("Modellen kom inte fram till något svar.", log);
    }
}
