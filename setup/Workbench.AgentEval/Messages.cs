namespace Workbench.AgentEval;

/// <summary>The message format that Foundry's evaluators read.</summary>
public static class Messages
{
    public static object Text(string role, string text) =>
        new { role, content = new[] { new { type = "text", text } } };

    public static object ToolCall(string id, string name, object arguments) =>
        new { role = "assistant", content = new[] { new { type = "tool_call", tool_call_id = id, name, arguments } } };

    public static object ToolResult(string id, object? result) =>
        new { role = "tool", tool_call_id = id, content = new[] { new { type = "tool_result", tool_result = result } } };
}
