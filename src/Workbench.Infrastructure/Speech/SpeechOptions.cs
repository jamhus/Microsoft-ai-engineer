namespace Workbench.Infrastructure.Speech;

/// <summary>
/// Nonsecret config for Speech. The endpoint falls back to the Foundry endpoint
/// ("Rag:FoundryEndpoint") because Speech runs on the same AIServices resource (custom
/// subdomain, so Entra tokens work). The chat deployment is the existing Foundry chat model.
/// </summary>
public class SpeechOptions
{
    public string Endpoint { get; set; } = "";
    public string ChatDeployment { get; set; } = "";
    public string Locale { get; set; } = "en-US";
}
