using Azure.AI.Projects;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI.Chat;
using Workbench.Infrastructure.Travel;

namespace Workbench.AgentEval;

/// <summary>
/// Does every travel agent do its own part, and only that? Runs the five agents one by one on the trips in trips.json,
/// with the same messages as in the workflow, and judges each answer with a few exact rules and with Foundry's Task
/// Adherence evaluator (a model that compares the answer with the agent's instructions). The city from Place has one
/// right answer, so only the exact rule judges it.
/// </summary>
public static class TravelEvaluation
{
    private record TripCase(string Request, string SuggestedCity, string ApprovedCity, bool HasForecast);

    /// <summary>One agent's answer. <c>BrokenRule</c> is null if the exact rules are followed.</summary>
    private record Answer(TripCase Trip, AIAgent Agent, string Input, AgentResponse Response, string? BrokenRule);

    public static async Task<bool> RunAsync(AIProjectClient project, string judgeDeployment, ChatClient chat, OpenWeather weather)
    {
        var trips = Files.Read<List<TripCase>>("trips.json");
        var agents = new TravelAgents(chat, weather);
        var forecastTool = AIFunctionFactory.Create(weather.GetForecast); // only to describe it for the evaluator

        Console.WriteLine($"Running five agents on {trips.Count} trips...");
        var answers = new List<Answer>();
        foreach (var trip in trips) answers.AddRange(await RunAgentsAsync(agents, trip));

        Console.WriteLine("Foundry is judging the answers. This can take a few minutes...");
        var evaluation = new FoundryEvaluation(project.ProjectOpenAIClient.GetEvaluationClient(), judgeDeployment,
            "travel agents task adherence", "task_adherence");
        var judged = answers.Where(a => a.Agent != agents.Place).ToList();
        var (verdicts, reportUrl) = await evaluation.RunAsync($"{DateTime.Now:yyyy-MM-dd HH:mm}", 
            judged.Select(a => ToItem(a, a.Agent == agents.Weather ? [forecastTool] : [])).ToList());
        var verdictOf = judged.Zip(verdicts).ToDictionary(pair => pair.First, pair => pair.Second);

        var failed = 0;
        for (var i = 0; i < answers.Count; i++)
        {
            var (trip, agent, _, _, brokenRule) = answers[i];
            if (i == 0 || answers[i - 1].Trip != trip) Console.WriteLine($"\n{trip.Request} → {trip.ApprovedCity}");

            var verdict = verdictOf.GetValueOrDefault(answers[i]); // null for Place
            var passed = brokenRule is null && (verdict is null || verdict.Passed == true);
            if (!passed) failed++;
            Console.WriteLine($"  {(passed ? "✅" : "❌")} {agent.Name}");
            if (brokenRule is not null) Console.WriteLine($"     Rule:    {brokenRule}");
            if (verdict is not null && verdict.Passed != true)
                Console.WriteLine($"     Foundry: {(verdict.Passed is null ? "not judged" : "failed")}. {verdict.Reason}");
        }

        Console.WriteLine($"\n{answers.Count - failed} of {answers.Count} passed");
        Console.WriteLine($"See the run in the portal: {reportUrl}");
        return failed == 0;
    }

    // The same order as in the parallel workflow, with the approved city from the file instead of a person.
    private static async Task<List<Answer>> RunAgentsAsync(TravelAgents agents, TripCase trip)
    {
        var place = await agents.Place.RunAsync<Place>(trip.Request);
        var approved = new Trip(trip.Request, trip.ApprovedCity);

        var notes = await Task.WhenAll(new[] { agents.Sights, agents.Weather, agents.Food }.Select(async agent =>
            new Answer(trip, agent, approved.Describe(), await agent.RunAsync(approved.Describe()), null)));

        var prompt = PlannerStep.Prompt(approved, notes.Select(n => new Note(approved, n.Agent.Name!, n.Response.Text)));
        var plan = await agents.Planner.RunAsync(prompt);

        var wrongCity = place.Result.City == trip.SuggestedCity ? null : $"picked {place.Result.City}, not {trip.SuggestedCity}";
        return
        [
            new Answer(trip, agents.Place, trip.Request, place, wrongCity),
            .. notes.Select(n => n with { BrokenRule = FindBrokenRule(n.Response.Text, maxWords: 120) }),
            new Answer(trip, agents.Planner, prompt, plan, FindBrokenRule(plan.Text, maxWords: 200)
                ?? (!trip.HasForecast && plan.Text.Contains('°') ? "gives a temperature without a forecast" : null)),
        ];
    }

    // What the instructions say that code can check: nobody asks questions, and nobody writes more than their part.
    private static string? FindBrokenRule(string text, int maxWords)
    {
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        if (words > maxWords) return $"{words} words, at most {maxWords} expected";
        return text.Contains('?') ? "asks a question" : null;
    }

    // The evaluator gets the instructions, the input and what the weather tool returned as background. Only what the
    // agent wrote itself is the answer: if the tool result is part of it, the judge mistakes it for the agent's text.
    private static EvaluationItem ToItem(Answer answer, AIFunction[] tools) => new(
        new[]
        {
            Messages.Text("system", ((ChatClientAgent)answer.Agent).Instructions!),
            Messages.Text("user", answer.Input),
        }.Concat(answer.Response.Messages.SelectMany(m => m.Contents).Select(ToToolMessage).OfType<object>()),
        [Messages.Text("assistant", answer.Response.Text)],
        tools.Select(t => new { type = "function", name = t.Name, description = t.Description, parameters = t.JsonSchema }));

    private static object? ToToolMessage(AIContent content) => content switch
    {
        FunctionCallContent call => Messages.ToolCall(call.CallId, call.Name, call.Arguments ?? new Dictionary<string, object?>()),
        FunctionResultContent result => Messages.ToolResult(result.CallId, new { forecast = result.Result }),
        _ => null,
    };
}
