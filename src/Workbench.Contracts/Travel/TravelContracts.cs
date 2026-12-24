namespace Workbench.Contracts.Travel;

/// <summary>Parallel uses five agents (fan-out and fan-in) and waits for approval of the city; otherwise three agents run one after the other.</summary>
public record TravelPlanRequest(string Request, bool Parallel);

/// <summary>
/// One step in the workflow and when, in seconds from the start (the time the user takes is not counted).
/// <c>Status</c> is started, done or failed for an agent, and waiting, done or expired for the user's approval.
/// <c>Text</c> is the agent's answer when it is done, or the city to approve. The Planner's answer is the finished plan.
/// <c>RunId</c> is set only while the workflow waits; it is needed to approve the city.
/// </summary>
public record TravelStep(string Step, string Status, double Seconds, string? Text, Guid? RunId = null);

/// <summary>The city to continue with: the suggested one, or another one that the user wrote.</summary>
public record ApproveCityRequest(string City);
