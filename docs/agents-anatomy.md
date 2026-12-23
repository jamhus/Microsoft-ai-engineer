# The Anatomy of an Agent

An agent is a model with **instructions**, **tools** and often **memory**, that chooses its own next step until the task
is done.

## The parts

| Part | What it does | Example: a travel assistant |
| --- | --- | --- |
| **Model** | Reasons and chooses the next step | A chat model |
| **Instructions** | Role, goal and limits | "Help the user plan trips. Never book without asking." |
| **Tools** | Fetch information or do something | Get the weather, search for flights |
| **Loop** | Reads the result and decides if another step is needed | Checks the weather, then searches for flights |
| **Memory** | Remembers the conversation | "Make it a day later" works as a follow-up |

Memory is optional. **Short-term memory** is the history of the conversation. **Long-term memory** is kept between
conversations, for example that the user prefers window seats.

## From model to agent

| You have | You get |
| --- | --- |
| A model call | A model that answers |
| + conversation | A chat with memory |
| + instructions | A chat with a role |
| **+ tools and a loop** | **An agent** |

## The loop

```text
1. App → model:   the question + conversation + list of tools
2. Model → app:   "call get_weather for Lisbon"     ← it asks, but runs nothing
3. App:           runs the function and sends the result back
4. Model → app:   "It will be sunny, 24 degrees"    ← or asks for another tool
```

Steps 2 and 3 repeat until the model is done. **The model asks, your code executes.** That is why limits and approvals
belong in code, not in the prompt.

Some tools are built in and run by the service, such as web search. For those, the service handles steps 2 and 3.

## Three ways to build one

They are layers, not competitors:

```text
Microsoft Agent Framework (MAF)  →  how your code runs the agent
Foundry Agent Service            →  where the agent is stored
Responses API                    →  how you talk to the model
```

| | Responses API directly | MAF | Agent Service |
| --- | --- | --- | --- |
| **What it is** | API calls | A library for .NET and Python | A service in Azure |
| **The agent is defined in** | Your code | Your code | Foundry, with a name and version |
| **Your own functions run in** | Your app | Your app | Your app |
| **The loop for them** | You write it | MAF handles it | You write it, or use MAF |
| **Tools are described with** | JSON schema | Ordinary functions | JSON schema in the definition |
| **Conversation memory** | Conversation id | A session | Conversation id |
| **Workflows** | Build your own | Built in | Combine with MAF |
| **Fits when** | You want full control or to learn the basics | You want less code, or workflows | Several apps share the agent |

Agent Service does not make the agent smarter. It is the same model and the same tools, with versions and one place to
manage them.

The word "agent" is used in two ways: as a **concept** (everything above) and as a **resource in Foundry** (a stored
definition, called an agent even if it has no tools).

## Agent or workflow?

| | Agent | Workflow |
| --- | --- | --- |
| Who chooses the next step? | The model | You, through a graph of steps and edges |
| Good for | Open questions | Fixed steps, rules and approvals |
| Weakness | May take an unexpected path | Only handles the paths you built |
| Example | A travel assistant | Handling an expense report |

They combine well: some of the steps in a workflow can be agents.
