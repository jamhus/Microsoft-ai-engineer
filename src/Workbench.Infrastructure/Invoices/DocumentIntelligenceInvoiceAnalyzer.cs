using Azure;
using Azure.AI.DocumentIntelligence;
using Azure.Core;
using Workbench.Contracts.Invoices;

namespace Workbench.Infrastructure.Invoices;

/// <summary>
/// Analyses an invoice with the prebuilt-invoice model (ADR 016) and maps the result.
/// Key-value pairs are requested because Bankgiro, Plusgiro and OCR are not prebuilt fields
/// (Slice 5a: the labels come back as key-value pairs 100% of the time on the Swedish samples).
/// </summary>
public class DocumentIntelligenceInvoiceAnalyzer : IInvoiceAnalyzer
{
    private readonly DocumentIntelligenceClient _client;
    private readonly InvoiceOptions _options;

    public DocumentIntelligenceInvoiceAnalyzer(TokenCredential credential, InvoiceOptions options)
    {
        _options = options;
        _client = new DocumentIntelligenceClient(new Uri(options.DocumentIntelligenceEndpoint), credential);
    }

    public async Task<InvoiceAnalysisResult> AnalyzeAsync(BinaryData document, CancellationToken ct)
    {
        var request = new AnalyzeDocumentOptions("prebuilt-invoice", document)
        {
            Locale = _options.Locale,
            Features = { DocumentAnalysisFeature.KeyValuePairs },
        };
        var operation = await _client.AnalyzeDocumentAsync(WaitUntil.Completed, request, ct);
        return InvoiceMapper.Map(operation.Value);
    }
}
