using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.Rag;
using Workbench.Infrastructure.Rag;

namespace Workbench.Api.Features.Rag;

[AllowAnonymous]
[HttpPost("/api/rag/chat")]
public class PostRagChat : Endpoint<RagChatRequest, RagChatResponse>
{
    private readonly RagService _rag;

    public PostRagChat(RagService rag) => _rag = rag;

    public override async Task HandleAsync(RagChatRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Question))
        {
            await Send.ResponseAsync(new RagChatResponse("Please provide a question.", []), 400, ct);
            return;
        }

        var result = await _rag.AskAsync(req.Question, ct);
        await Send.OkAsync(result, ct);
    }
}
