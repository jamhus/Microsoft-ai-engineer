using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.Logging;
using OpenAI.Chat;
using Workbench.Contracts.Travel;

namespace Workbench.Infrastructure.Travel;

/// <summary>Runs one of the travel workflows and reports each step as it starts and finishes.</summary>
public class TravelPlanner(ChatClient chat, OpenWeather weather, ILogger<TravelPlanner> logger)
{
    public async IAsyncEnumerable<TravelStep> PlanAsync(
        string request, bool parallel, [EnumeratorCancellation] CancellationToken ct)
    {
        var agents = new TravelAgents(chat, weather);
        var workflow = parallel ? TravelWorkflows.Parallel(agents) : TravelWorkflows.Sequential(agents);

        var clock = Stopwatch.StartNew();
        var started = new HashSet<string>();
        TravelStep Report(string step, string status, string? text = null) =>
            new(step, status, Math.Round(clock.Elapsed.TotalSeconds, 1), text);

        await using var run = await InProcessExecution.RunStreamingAsync(workflow, request, cancellationToken: ct);
        await foreach (var evt in run.WatchStreamAsync(ct))
        {
            switch (evt)
            {
                // The planner is invoked once per note, but it is reported only once.
                case ExecutorInvokedEvent invoked when started.Add(invoked.ExecutorId):
                    yield return Report(invoked.ExecutorId, "started");
                    break;
                case ExecutorCompletedEvent { Data: Trip trip } completed:
                    yield return Report(completed.ExecutorId, "done", $"{trip.Place.City}, {trip.Place.CountryCode}");
                    break;
                case ExecutorCompletedEvent { Data: Note note } completed:
                    yield return Report(completed.ExecutorId, "done", note.Text);
                    break;
                case WorkflowOutputEvent output:
                    yield return Report(output.ExecutorId, "done", output.As<string>());
                    break;
                case ExecutorFailedEvent failed:
                    logger.LogError(failed.Data, "The travel step {Step} failed", failed.ExecutorId);
                    yield return Report(failed.ExecutorId, "failed");
                    yield break;
            }
        }
    }
}
