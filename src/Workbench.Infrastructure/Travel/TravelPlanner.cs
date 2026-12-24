using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.Logging;
using OpenAI.Chat;
using Workbench.Contracts.Travel;

namespace Workbench.Infrastructure.Travel;

/// <summary>Runs one of the travel workflows, reports each step, and waits for the user when the workflow asks for approval.</summary>
public class TravelPlanner(ChatClient chat, OpenWeather weather, ILogger<TravelPlanner> logger)
{
    private static readonly TimeSpan ApprovalTimeout = TimeSpan.FromMinutes(5);

    // Runs that are waiting for the user, by run id. In memory only: a restart of the API ends them.
    private readonly ConcurrentDictionary<Guid, TaskCompletionSource<string>> _waiting = new();

    /// <summary>Lets a waiting run continue with this city. False if no run with this id is waiting.</summary>
    public bool Approve(Guid runId, string city) =>
        _waiting.TryGetValue(runId, out var answer) && answer.TrySetResult(city);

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
                case RequestInfoEvent { Request: var question } when question.TryGetDataAs<Trip>(out var trip):
                    var runId = Guid.NewGuid();
                    var answer = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                    _waiting[runId] = answer;
                    clock.Stop(); // the times show how long the agents work, not how long the user thinks
                    string? city;
                    try
                    {
                        yield return Report(TravelWorkflows.Approval, "waiting", trip.City) with { RunId = runId };
                        city = await WaitForAnswerAsync(answer.Task, ct);
                    }
                    finally
                    {
                        _waiting.TryRemove(runId, out _);
                    }
                    clock.Start();

                    if (city is null)
                    {
                        yield return Report(TravelWorkflows.Approval, "expired");
                        yield break;
                    }
                    yield return Report(TravelWorkflows.Approval, "done", city);
                    await run.SendResponseAsync(question.CreateResponse(trip with { City = city }));
                    break;

                // The port is reported above, so its own start and finish are skipped.
                case ExecutorEvent { ExecutorId: TravelWorkflows.Approval }:
                    break;
                // The planner is invoked once per note, but it is reported only once.
                case ExecutorInvokedEvent invoked when started.Add(invoked.ExecutorId):
                    yield return Report(invoked.ExecutorId, "started");
                    break;
                case ExecutorCompletedEvent { Data: Trip trip } completed:
                    yield return Report(completed.ExecutorId, "done", trip.City);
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

    private static async Task<string?> WaitForAnswerAsync(Task<string> answer, CancellationToken ct)
    {
        try
        {
            return await answer.WaitAsync(ApprovalTimeout, ct);
        }
        catch (TimeoutException)
        {
            return null;
        }
    }
}
