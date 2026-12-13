using Azure;
using Azure.AI.ContentUnderstanding;
using Azure.Core;
using Workbench.Contracts.ContentUnderstanding;

namespace Workbench.Infrastructure.ContentUnderstanding;

/// <summary>Reads handwriting with the prebuilt-read analyzer and maps lines and word confidence.</summary>
public class ContentUnderstandingHandwritingAnalyzer : IHandwritingAnalyzer
{
    private readonly ContentUnderstandingClient _client;
    private readonly ContentOptions _options;

    public ContentUnderstandingHandwritingAnalyzer(TokenCredential credential, ContentOptions options)
    {
        _options = options;
        _client = new ContentUnderstandingClient(new Uri(options.Endpoint), credential);
    }

    public async Task<HandwritingResult> AnalyzeAsync(string sampleId, byte[] image, CancellationToken ct)
    {
        var operation = await _client.AnalyzeBinaryAsync(
            WaitUntil.Completed,
            _options.HandwritingAnalyzerId,
            BinaryData.FromBytes(image),
            contentType: HandwritingSamples.ContentType,
            cancellationToken: ct);

        var document = operation.Value.Contents.OfType<DocumentContent>().FirstOrDefault();
        if (document is null)
            return new HandwritingResult(sampleId, "", [], null);

        var lines = new List<HandwritingLine>();
        var allConfidences = new List<double>();
        foreach (var page in document.Pages)
        {
            foreach (var line in page.Lines)
            {
                var start = line.Span.Offset;
                var end = start + line.Span.Length;
                var confidences = page.Words
                    .Where(w => w.Confidence is not null && w.Span.Offset >= start && w.Span.Offset < end)
                    .Select(w => (double)w.Confidence!.Value)
                    .ToList();
                allConfidences.AddRange(confidences);
                lines.Add(new HandwritingLine(line.Content, confidences.Count > 0 ? confidences.Average() : null));
            }
        }

        return new HandwritingResult(
            sampleId,
            string.Join("\n", lines.Select(l => l.Text)),
            lines,
            allConfidences.Count > 0 ? allConfidences.Average() : null);
    }
}
