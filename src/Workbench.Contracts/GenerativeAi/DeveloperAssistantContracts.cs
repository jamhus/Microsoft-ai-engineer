namespace Workbench.Contracts.GenerativeAi;

/// <summary>The agent in Foundry and its latest version.</summary>
public record AgentInfo(string Name, string Version);

/// <summary>Leave out the conversation id to start a new conversation.</summary>
public record DeveloperAssistantRequest(string Question, string? ConversationId = null);

/// <summary>
/// What the model requested (name and arguments) and what .NET did: the result it sent back, or
/// <c>Executed = false</c> if the tool does not exist.
/// </summary>
public record ToolExecution(string Name, string Arguments, bool Executed, string Result);

/// <summary>
/// The final answer and the tool calls in order. Send the conversation id with the next question to continue. It is
/// null if the conversation cannot be continued.
/// </summary>
public record DeveloperAssistantResponse(
    string Answer, IReadOnlyList<ToolExecution> ToolExecutions, string? ConversationId, string? AgentVersion);
