using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;

namespace Workbench.Infrastructure.Travel;

// The messages that travel along the edges. The user's request is part of every message, so no agent loses it.
public record Place(string City, string CountryCode);
public record Trip(string Request, Place Place);
public record Note(Trip Trip, string Topic, string Text);

/// <summary>Two workflows built from the same steps. Only the edges differ.</summary>
public static class TravelWorkflows
{
    /// <summary>One step at a time: place, weather, plan.</summary>
    public static Workflow Sequential(TravelAgents agents)
    {
        var place = new PlaceStep(agents.Place);
        var weather = new NoteStep(agents.Weather);
        var planner = new PlannerStep(agents.Planner, expectedNotes: 1);

        return new WorkflowBuilder(place)
            .AddEdge(place, weather)
            .AddEdge(weather, planner)
            .WithOutputFrom(planner)
            .Build();
    }

    /// <summary>Three agents work at the same time (fan-out), and the planner waits for all of them (fan-in).</summary>
    public static Workflow Parallel(TravelAgents agents)
    {
        var place = new PlaceStep(agents.Place);
        var sights = new NoteStep(agents.Sights);
        var weather = new NoteStep(agents.Weather);
        var food = new NoteStep(agents.Food);
        var planner = new PlannerStep(agents.Planner, expectedNotes: 3);

        return new WorkflowBuilder(place)
            .AddFanOutEdge(place, [sights, weather, food])
            .AddFanInBarrierEdge([sights, weather, food], planner)
            .WithOutputFrom(planner)
            .Build();
    }
}

/// <summary>Request in, city out. The agent answers with a typed object instead of free text.</summary>
public class PlaceStep(AIAgent agent) : Executor<string, Trip>(agent.Name!)
{
    public override async ValueTask<Trip> HandleAsync(string request, IWorkflowContext context, CancellationToken ct)
    {
        var response = await agent.RunAsync<Place>(request, cancellationToken: ct);
        return new Trip(request, response.Result);
    }
}

/// <summary>Trip in, note out. Used by the sights, weather and food agents.</summary>
public class NoteStep(AIAgent agent) : Executor<Trip, Note>(agent.Name!)
{
    public override async ValueTask<Note> HandleAsync(Trip trip, IWorkflowContext context, CancellationToken ct)
    {
        var response = await agent.RunAsync(
            $"City: {trip.Place.City}, {trip.Place.CountryCode}\nThe user's request: {trip.Request}", cancellationToken: ct);
        return new Note(trip, agent.Name!, response.Text);
    }
}

/// <summary>Collects the notes, which arrive one at a time, and writes the plan when all of them are here.</summary>
[YieldsOutput(typeof(string))]
public class PlannerStep(AIAgent agent, int expectedNotes) : Executor<Note>(agent.Name!)
{
    private readonly List<Note> _notes = [];

    public override async ValueTask HandleAsync(Note note, IWorkflowContext context, CancellationToken ct)
    {
        _notes.Add(note);
        if (_notes.Count < expectedNotes) return;

        var notes = string.Join("\n\n", _notes.Select(n => $"{n.Topic}:\n{n.Text}"));
        var response = await agent.RunAsync(
            $"The user's request: {note.Trip.Request}\nCity: {note.Trip.Place.City}\n\n{notes}", cancellationToken: ct);
        await context.YieldOutputAsync(response.Text, ct);
    }
}
