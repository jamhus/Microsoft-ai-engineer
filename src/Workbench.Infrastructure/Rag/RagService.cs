using System.Text;
using Azure.AI.OpenAI;
using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using OpenAI.Chat;
using Workbench.Contracts.Rag;

namespace Workbench.Infrastructure.Rag;

/// <summary>
/// Runtime RAG orchestration: hybrid (BM25 + vector) + semantic retrieval from Azure AI
/// Search — the question is embedded server-side by the index vectorizer — then a grounded
/// answer from the Azure AI Foundry chat model. Entra-only auth (ADR 007).
/// </summary>
public class RagService
{
    private const string SystemPrompt =
        "You are a precise assistant answering questions about the BMW Group reports. " +
        "Use ONLY the provided context. If the answer is not in the context, say you don't know. " +
        "Keep the answer concise and cite the sources you used by their [number].";

    private readonly SearchClient _search;
    private readonly AzureOpenAIClient _openai;
    private readonly RagOptions _options;

    public RagService(SearchClient search, AzureOpenAIClient openai, RagOptions options)
    {
        _search = search;
        _openai = openai;
        _options = options;
    }

    public async Task<RagChatResponse> AskAsync(string question, CancellationToken ct = default)
    {
        // 1. Hybrid + semantic retrieval. The question is sent as both the BM25 search
        //    text and a vectorizable vector query; the index vectorizer embeds it.
        var options = new SearchOptions
        {
            Size = _options.TopK,
            QueryType = SearchQueryType.Semantic,
            SemanticSearch = new SemanticSearchOptions
            {
                SemanticConfigurationName = _options.SemanticConfiguration,
                // Ask the semantic ranker for an extractive caption: the most relevant
                // passage of each chunk, so citations show where the answer actually is
                // instead of the page header at the chunk's start (AI-103 semantic captions).
                QueryCaption = new(QueryCaptionType.Extractive)
            },
            VectorSearch = new VectorSearchOptions
            {
                Queries =
                {
                    new VectorizableTextQuery(question)
                    {
                        KNearestNeighborsCount = _options.TopK,
                        Fields = { "text_vector" }
                    }
                }
            }
        };
        options.Select.Add("chunk");
        options.Select.Add("title");
        options.Select.Add("page");

        var response = await _search.SearchAsync<SearchDocument>(question, options, ct);

        var citations = new List<RagCitation>();
        var context = new StringBuilder();
        var n = 1;
        await foreach (var result in response.Value.GetResultsAsync())
        {
            var doc = result.Document;
            var chunk = doc.TryGetValue("chunk", out var c) ? c?.ToString() ?? "" : "";
            var title = doc.TryGetValue("title", out var t) ? t?.ToString() ?? "" : "";
            int? page = doc.TryGetValue("page", out var p) && p is not null ? Convert.ToInt32(p) : null;
            double? score = result.SemanticSearch?.RerankerScore ?? result.Score;

            // Prefer the semantic ranker's extractive caption (the relevant passage) for the
            // displayed snippet; fall back to the chunk's start only if no caption came back.
            var caption = result.SemanticSearch?.Captions?.FirstOrDefault()?.Text;
            var snippet = !string.IsNullOrWhiteSpace(caption) ? caption! : Snippet(chunk);

            context.AppendLine($"[{n}] (source: {title}, page: {page?.ToString() ?? "n/a"})");
            context.AppendLine(chunk);
            context.AppendLine();
            citations.Add(new RagCitation(title, page, snippet, score));
            n++;
        }

        if (citations.Count == 0)
        {
            return new RagChatResponse(
                "I couldn't find anything relevant in the indexed documents.", citations);
        }

        // 2. Grounded answer from the Foundry chat model. gpt-5-mini is a reasoning model:
        //    send no max-tokens or temperature params. (This SDK serializes
        //    MaxOutputTokenCount as the legacy `max_tokens`, which gpt-5-mini rejects;
        //    omitting it lets the model use its default and leaves room for reasoning.)
        var chat = _openai.GetChatClient(_options.ChatDeployment);
        var messages = new ChatMessage[]
        {
            new SystemChatMessage(SystemPrompt),
            new UserChatMessage($"Context:\n{context}\nQuestion: {question}")
        };
        var completion = await chat.CompleteChatAsync(
            messages, cancellationToken: ct);

        var answer = completion.Value.Content.Count > 0
            ? completion.Value.Content[0].Text
            : "";

        return new RagChatResponse(answer, citations);
    }

    private static string Snippet(string text) =>
        text.Length <= 240 ? text : text[..240] + "…";
}
