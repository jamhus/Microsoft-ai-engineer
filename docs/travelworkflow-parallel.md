# The parallel travel workflow

Several agents plan a trip together. The graph decides the order, and the workflow **pauses until the user approves the
city**. It is built with Microsoft Agent Framework (MAF) and runs in the API.

```mermaid
flowchart LR
    Place --> Approval{{"Approval (you)"}}
    Approval --> Sights
    Approval --> Weather
    Approval --> Food
    Sights --> Planner
    Weather --> Planner
    Food --> Planner
```

| Node | What it does | Calls the model? |
| --- | --- | --- |
| **Place** | Picks the city from the user's text | Yes |
| **Approval** | A `RequestPort`: sends a question out of the graph and waits for the answer | No |
| **Sights, Weather, Food** | Work at the same time (fan-out). Weather has a tool, `GetForecast` | Yes |
| **Planner** | Waits for all three (fan-in) and writes the plan | Yes |

## Two requests, one stream

```mermaid
sequenceDiagram
    actor User
    participant Page
    participant API
    participant MAF as MAF workflow

    User->>Page: Describes the trip
    Page->>API: POST /travel-plan
    API->>MAF: Start the workflow
    MAF-->>API: Place picked a city
    API-->>Page: Place done (Lisbon, PT)
    MAF-->>API: RequestInfoEvent
    API-->>Page: Approval waiting + runId
    Note over API,MAF: Paused, the stream stays open

    User->>Page: Approves or writes another city
    Page->>API: POST /travel-plan/{runId}/approval
    API-->>Page: 204
    API-->>Page: Approval done (Porto)
    API->>MAF: SendResponseAsync

    par At the same time
        MAF-->>API: Sights done
    and
        MAF-->>API: Weather done
    and
        MAF-->>API: Food done
    end
    API-->>Page: Each agent's answer, as it arrives
    MAF-->>API: Planner output
    API-->>Page: Planner done (the plan)
    Note over Page,API: The stream closes
```

The first response is a stream of server-sent events, so the page never has to poll. The second request only delivers
the answer. Everything that follows arrives in the first stream.

## Step by step

1. **The page sends the text.** `PostTravelPlan` calls `TravelPlanner.PlanAsync`, which builds the graph and starts it.
2. **Place picks a city.** The model answers with a typed object. The step returns a `Trip` with the user's text and the
   city, so later agents get both.
3. **The trip reaches the port.** MAF raises a `RequestInfoEvent`, and the `switch` in `PlanAsync` catches it.
4. **The code gets ready to wait.** It creates a `runId` and a `TaskCompletionSource`, an empty box for the answer, and
   stores them in `_waiting`. Then it sends `waiting` and the `runId` to the page.
5. **The code pauses** at `await WaitForAnswerAsync(...)`. No thread is blocked, so the API can handle other requests.
6. **The user answers.** `PostCityApproval` calls `Approve(runId, city)`, which finds the box and fills it with
   `TrySetResult`.
7. **The code continues** after the `await`. It reports `done` to the page and hands the answer to MAF with
   `SendResponseAsync`.
8. **The three agents start**, and the planner writes the plan when it has all three answers.

There are two pauses, one inside the other: the workflow waits for `SendResponseAsync`, and our code waits for
`TrySetResult`. The user's click releases our code, and our code releases the workflow.

## What can happen while it waits

| The user | Result |
| --- | --- |
| Approves the city | The workflow continues with it |
| Writes another city | The agents are told that this city counts, even if the request names another one |
| Cancels or leaves the page | The stream is closed and the run is cancelled |
| Does not answer | The run ends after five minutes (`expired`) |
| Answers twice | The second answer gets a 404 |

## Good to know

- **Waiting runs are in memory only.** They are lost if the API restarts. With several servers, the state would have to
  be stored outside the API.
- **`TravelPlanner` must be a singleton.** Both requests have to see the same `_waiting`.
- **The pause is in the code, not in a prompt.** A model can be talked out of an instruction, but it cannot skip a node
  in the graph.
- **The graph on the page is written separately**, in `agentWorkflowConstants.ts`. A new agent must be added there too.

## Where the code is

| File | Contains |
| --- | --- |
| `src/Workbench.Infrastructure/Travel/TravelWorkflows.cs` | The graph and its steps |
| `src/Workbench.Infrastructure/Travel/TravelPlanner.cs` | Runs the workflow, reports each step, waits for the answer |
| `src/Workbench.Infrastructure/Travel/TravelAgents.cs` | The agents and their instructions |
| `src/Workbench.Api/Features/Travel/` | The two endpoints |
| `src/Workbench.Client/src/pages/AgentWorkflowPage.tsx` | The page that reads the stream and sends the answer |
