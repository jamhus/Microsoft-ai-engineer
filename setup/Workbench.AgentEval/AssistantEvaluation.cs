using System.Text.Json;
using Azure.AI.Projects;
using Workbench.Contracts.GenerativeAi;
using Workbench.Infrastructure.GenerativeAi;

namespace Workbench.AgentEval;

/// <summary>
/// Does Developer Assistant choose the right tools? Asks the agent every question in questions.json and judges the
/// tools it chose against the expected ones (exact) and with Foundry's Tool Selection evaluator (a model).
/// </summary>
public static class AssistantEvaluation
{
    private const string None = "none";

    private record Question(string Text, string[] ExpectedTools);

    public static async Task<bool> RunAsync(AIProjectClient project, string judgeDeployment)
    {
        var assistant = new DeveloperAssistant(project);
        var questions = Files.Read<List<Question>>("questions.json");
        var tools = Files.Read<JsonElement>("developer-assistant-agent.json").GetProperty("tools");

        // Every question gets its own conversation, and three run at a time (more gives 429).
        var version = (await assistant.GetInfoAsync(CancellationToken.None)).Version;
        Console.WriteLine($"Asking developer-assistant v{version} {questions.Count} questions...");
        var answers = new DeveloperAssistantResponse[questions.Count];
        await Parallel.ForAsync(0, questions.Count, new ParallelOptions { MaxDegreeOfParallelism = 3 },
            async (i, ct) => answers[i] = await assistant.AskAsync(questions[i].Text, null, ct));

        Console.WriteLine("Foundry is judging the answers. This can take a few minutes...");
        var evaluation = new FoundryEvaluation(project.ProjectOpenAIClient.GetEvaluationClient(), judgeDeployment,
            "developer-assistant tool selection", "tool_selection");
        var (verdicts, reportUrl) = await evaluation.RunAsync($"v{version} {DateTime.Now:yyyy-MM-dd HH:mm}",
            questions.Select((q, i) => new EvaluationItem(q.Text, ToMessages(answers[i]), tools)).ToList());

        var failed = 0;
        for (var i = 0; i < questions.Count; i++)
        {
            var chosen = Names(answers[i].ToolExecutions.Select(t => t.Name));
            var expected = Names(questions[i].ExpectedTools);
            // Foundry judges only answers with tool calls. If none were expected and none were made, that is right.
            var passed = chosen == expected && (verdicts[i].Passed ?? chosen == None);
            if (!passed) failed++;

            Console.WriteLine($"\n{(passed ? "✅" : "❌")} {questions[i].Text}");
            Console.WriteLine($"   Chosen:   {chosen}");
            if (chosen != expected) Console.WriteLine($"   Expected: {expected}");
            Console.WriteLine($"   Foundry:  {verdicts[i].Passed switch { true => "passed", false => "failed", null => "not judged" }}");
        }

        Console.WriteLine($"\n{questions.Count - failed} of {questions.Count} passed");
        Console.WriteLine($"See the run, with the reasons, in the portal: {reportUrl}");
        return failed == 0;
    }

    // Sorted, so that the order does not matter. A tool that was called twice is listed twice.
    private static string Names(IEnumerable<string> tools) => string.Join(", ", tools.DefaultIfEmpty(None).Order());

    private static List<object> ToMessages(DeveloperAssistantResponse answer) =>
    [
        .. answer.ToolExecutions.SelectMany((tool, i) => new[]
        {
            Messages.ToolCall($"call_{i + 1}", tool.Name, new { }),
            Messages.ToolResult($"call_{i + 1}", tool.Result),
        }),
        Messages.Text("assistant", answer.Answer),
    ];
}
