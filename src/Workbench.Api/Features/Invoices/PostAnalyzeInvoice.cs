using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.Invoices;
using Workbench.Infrastructure.Invoices;

namespace Workbench.Api.Features.Invoices;

/// <summary>
/// Analyses an uploaded Swedish invoice (PDF or image) and returns the mapped invoice with an
/// Ok / NeedsReview outcome. Nothing is stored: the upload is read into memory only (ADR 013).
/// Saving is a separate step (POST /api/invoices, Slice 5c).
/// </summary>
[AllowAnonymous]
[HttpPost("/api/invoices/analyze")]
[AllowFileUploads]
public class PostAnalyzeInvoice : EndpointWithoutRequest<InvoiceAnalysisResult>
{
    private const long MaxBytes = 10 * 1024 * 1024;
    private static readonly string[] AllowedTypes = ["application/pdf", "image/png", "image/jpeg"];

    private readonly IInvoiceAnalyzer _analyzer;

    public PostAnalyzeInvoice(IInvoiceAnalyzer analyzer) => _analyzer = analyzer;

    public override async Task HandleAsync(CancellationToken ct)
    {
        var file = Files.Count > 0 ? Files[0] : null;
        if (file is null || file.Length == 0)
        {
            await RejectAsync("Ladda upp en faktura som PDF, PNG eller JPG.", ct);
            return;
        }
        if (file.Length > MaxBytes)
        {
            await RejectAsync("Filen är för stor (max 10 MB).", ct);
            return;
        }
        if (!AllowedTypes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
        {
            await RejectAsync("Filtypen stöds inte. Använd PDF, PNG eller JPG.", ct);
            return;
        }

        await using var stream = file.OpenReadStream();
        var document = await BinaryData.FromStreamAsync(stream, ct);

        var result = await _analyzer.AnalyzeAsync(document, ct);
        await Send.OkAsync(result, ct);
    }

    // Replies 400 without throwing, so an expected rejection raises no exception.
    private async Task RejectAsync(string message, CancellationToken ct)
    {
        AddError(message);
        await Send.ErrorsAsync(400, ct);
    }
}
