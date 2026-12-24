using System.ClientModel.Primitives;
using Azure.AI.Projects;
using Azure.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using OpenAI;
using OpenAI.Chat;
using Workbench.AgentEval;
using Workbench.Infrastructure;
using Workbench.Infrastructure.Travel;

// Lab 4: do the agents get better or worse when something changes? (docs/lab-plan.md)
//   dotnet run --project setup/Workbench.AgentEval -- assistant    does Developer Assistant choose the right tools?
//   dotnet run --project setup/Workbench.AgentEval -- travel       does every travel agent follow its instructions?
// The exit code is 1 if something fails.

Console.OutputEncoding = System.Text.Encoding.UTF8;

if (args is not ["assistant" or "travel"])
{
    Console.WriteLine("Usage: assistant | travel");
    return 1;
}

// Use the 'az login' identity, like the setup program.
if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AZURE_TOKEN_CREDENTIALS")))
    Environment.SetEnvironmentVariable("AZURE_TOKEN_CREDENTIALS", "AzureCliCredential");

var config = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
var credential = new CachedTokenCredential(new DefaultAzureCredential());
var project = new AIProjectClient(new Uri(config["GenerativeAi:ProjectEndpoint"]!), credential);
var deployment = config["Rag:ChatDeployment"]!; // answers for the travel agents, and judges in both evaluations

if (args[0] == "assistant") return await AssistantEvaluation.RunAsync(project, deployment) ? 0 : 1;

if (string.IsNullOrWhiteSpace(config["OpenWeather:ApiKey"]))
{
    Console.WriteLine("The OpenWeather key is missing, so the weather agent cannot be tested. See docs/setup.md.");
    return 1;
}

var chat = new ChatClient(deployment,
    new BearerTokenPolicy(credential, "https://cognitiveservices.azure.com/.default"),
    new OpenAIClientOptions { Endpoint = new Uri(new Uri(config["Rag:FoundryEndpoint"]!), "openai/v1/") });
var weather = new OpenWeather(new HttpClient(), config["OpenWeather:ApiKey"], NullLogger<OpenWeather>.Instance);
return await TravelEvaluation.RunAsync(project, deployment, chat, weather) ? 0 : 1;
