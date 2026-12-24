using System.Globalization;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI.Chat;

namespace Workbench.Infrastructure.Travel;

/// <summary>The five agents: the same model, but each with its own instructions. Only the weather agent has a tool.</summary>
public class TravelAgents(ChatClient chat, OpenWeather weather)
{
    private static string Today =>
        $"Today is {DateTime.Today.ToString("dddd yyyy-MM-dd", CultureInfo.InvariantCulture)}. ";

    // Without this, an agent that sees "plan a trip" writes the whole plan itself.
    private const string OnlyYourPart = " Another agent writes the travel plan: return only your part, and ask no questions.";

    public AIAgent Place { get; } = Create(chat, "Place",
        "Pick the one city that best fits the user's trip. If the user names a city, use it. " +
        "Give the city name in English and the two-letter country code.");

    public AIAgent Sights { get; } = Create(chat, "Sights",
        "Suggest three sights in the city that fit the user's request, with one sentence each." + OnlyYourPart);

    public AIAgent Food { get; } = Create(chat, "Food",
        "Suggest three local dishes to try in the city that fit the user's request, with one sentence each." + OnlyYourPart);

    public AIAgent Weather { get; } = Create(chat, "Weather",
        Today + "Get the forecast with the tool and summarize it in at most three sentences. " +
        "Use only what the tool returns. If the tool gives no forecast, or the trip is outside the dates it returns, " +
        "say that there is no forecast for the trip. Never guess the weather." + OnlyYourPart,
        AIFunctionFactory.Create(weather.GetForecast));

    public AIAgent Planner { get; } = Create(chat, "Planner",
        Today + "Write a short day-by-day travel plan from the user's request and the notes from the other agents. " +
        "Use only the notes for weather. If they say that there is no forecast, say so in the plan. " +
        "Do not ask questions. Answer in the language of the request, in at most 200 words.");

    private static AIAgent Create(ChatClient chat, string name, string instructions, params AITool[] tools) =>
        chat.AsAIAgent(new ChatClientAgentOptions
        {
            Name = name,
            ChatOptions = new ChatOptions
            {
                Instructions = instructions,
                Tools = tools,
                Reasoning = new ReasoningOptions { Effort = ReasoningEffort.Low },
            },
        });
}
