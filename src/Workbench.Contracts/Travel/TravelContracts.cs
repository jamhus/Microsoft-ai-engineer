namespace Workbench.Contracts.Travel;

/// <summary>Parallel uses five agents (fan-out and fan-in); otherwise three agents run one after the other.</summary>
public record TravelPlanRequest(string Request, bool Parallel);

/// <summary>
/// One agent in the workflow started, is done or failed (<c>Status</c>), and when, in seconds from the start.
/// <c>Text</c> is the agent's answer when it is done. The Planner's answer is the finished plan.
/// </summary>
public record TravelStep(string Step, string Status, double Seconds, string? Text);
