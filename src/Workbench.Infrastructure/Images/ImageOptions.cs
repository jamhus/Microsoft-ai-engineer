namespace Workbench.Infrastructure.Images;

/// <summary>
/// Nonsecret config for Image Studio. The endpoint falls back to the Foundry endpoint
/// ("Rag:FoundryEndpoint"); the deployment is the gpt-image model from Bicep. Entra-only (ADR 007).
/// </summary>
public class ImageOptions
{
    public string Endpoint { get; set; } = "";
    public string Deployment { get; set; } = "";
}
