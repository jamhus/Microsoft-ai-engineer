namespace Workbench.Infrastructure.Language;

/// <summary>
/// Nonsecret config for AI Language (Azure Translator). The endpoint falls back to the Foundry endpoint
/// ("Rag:FoundryEndpoint") because Translator runs on the same AIServices resource (custom subdomain,
/// so Entra tokens work, ADR 007).
/// </summary>
public class LanguageOptions
{
    public string Endpoint { get; set; } = "";
}
