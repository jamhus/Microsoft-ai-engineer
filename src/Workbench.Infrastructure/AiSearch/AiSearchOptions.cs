namespace Workbench.Infrastructure.AiSearch;

/// <summary>
/// Nonsecret endpoints and names for the AI Search Lab slice, read from the "AiSearch"
/// configuration section (set by bootstrap.ps1 into user-secrets). Auth is Entra-only (ADR 007).
/// </summary>
public class AiSearchOptions
{
    public string SearchEndpoint { get; set; } = "";
    public string SearchIndexName { get; set; } = "reviews-index";
    public string SemanticConfiguration { get; set; } = "reviews-semantic";
    public string VectorField { get; set; } = "content_vector";
    public int TopK { get; set; } = 10;
}
