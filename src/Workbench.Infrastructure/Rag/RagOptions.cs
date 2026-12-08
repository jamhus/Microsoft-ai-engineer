namespace Workbench.Infrastructure.Rag;

/// <summary>
/// Nonsecret RAG endpoints and names, read from the "Rag" configuration section
/// (set by bootstrap.ps1 into user-secrets). Auth is Entra-only (ADR 007).
/// </summary>
public class RagOptions
{
    public string SearchEndpoint { get; set; } = "";
    public string SearchIndexName { get; set; } = "rag-index";
    public string FoundryEndpoint { get; set; } = "";
    public string ChatDeployment { get; set; } = "";
    public string SemanticConfiguration { get; set; } = "rag-semantic";
    public int TopK { get; set; } = 5;
}
