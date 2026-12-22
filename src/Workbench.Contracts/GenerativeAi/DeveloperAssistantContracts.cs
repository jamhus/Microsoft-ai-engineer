namespace Workbench.Contracts.GenerativeAi;

public record DeveloperAssistantRequest(string Question);

/// <summary>
/// What the model requested (name and arguments) and what .NET did: the result it sent back, or
/// <c>Executed = false</c> if the tool does not exist.
/// </summary>
public record ToolExecution(string Name, string Arguments, bool Executed, string Result);

/// <summary>The final answer and the tool calls in order.</summary>
public record DeveloperAssistantResponse(string Answer, IReadOnlyList<ToolExecution> ToolExecutions);
