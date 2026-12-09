namespace Workbench.Infrastructure.DestinationSearch;

/// <summary>
/// Nonsecret endpoints and names for the destination-search slice, read from the
/// "DestinationSearch" configuration section (set by bootstrap.ps1 into user-secrets).
/// Auth is Entra-only (ADR 007).
/// </summary>
public class DestinationSearchOptions
{
    public string SearchEndpoint { get; set; } = "";
    public string SearchIndexName { get; set; } = "destinations-index";
    public string SemanticConfiguration { get; set; } = "dest-semantic";
    public string VectorField { get; set; } = "content_vector";
    public int TopK { get; set; } = 10;
}
