namespace Workbench.Infrastructure.ContentUnderstanding;

/// <summary>
/// Nonsecret config for Content Understanding. The endpoint falls back to the Foundry endpoint
/// ("Rag:FoundryEndpoint") because Content Understanding runs on the same AIServices resource.
/// prebuilt-read is plain OCR, so it needs no model deployments. Auth is Entra-only (ADR 007).
/// </summary>
public class ContentOptions
{
    public string Endpoint { get; set; } = "";
    public string HandwritingAnalyzerId { get; set; } = "prebuilt-read";
}
