namespace Workbench.Contracts.Rag;

/// <summary>A question to ask against the indexed documents.</summary>
public record RagChatRequest(string Question);

/// <summary>A grounded answer plus the retrieved chunks it was grounded in.</summary>
public record RagChatResponse(string Answer, IReadOnlyList<RagCitation> Citations);

/// <summary>One retrieved chunk used as grounding, for display and citation.</summary>
public record RagCitation(string SourceFile, int? Page, string Snippet, double? Score);
