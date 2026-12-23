using System.ClientModel.Primitives;
using Azure.AI.Projects.Agents;
using Azure.Core;

namespace Workbench.Setup;

/// <summary>
/// Creates the Developer Assistant agent in Foundry Agent Service from developer-assistant-agent.json: model,
/// instructions and tool descriptions. The tools themselves run in the API.
/// </summary>
public static class AgentSeeder
{
  public const string AgentName = "developer-assistant";

  public static async Task CreateAsync(string projectEndpoint, string chatDeployment, TokenCredential credential)
  {
    Console.WriteLine($"==> [Agent] Creating '{AgentName}'");
    var json = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "developer-assistant-agent.json"));
    var definition = (DeclarativeAgentDefinition)ModelReaderWriter.Read<ProjectsAgentDefinition>(
      BinaryData.FromBytes(json), ModelReaderWriterOptions.Json, AzureAIProjectsAgentsContext.Default)!;
    definition.Model = chatDeployment;

    var client = new AgentAdministrationClient(new Uri(projectEndpoint), credential);
    var agent = await client.CreateAgentVersionAsync(AgentName, new ProjectsAgentVersionCreationOptions(definition));
    Console.WriteLine($"==> Verified: '{AgentName}' is ready, version {agent.Value.Version}");
  }
}
