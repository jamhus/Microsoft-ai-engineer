using Workbench.Contracts.ContentUnderstanding;

namespace Workbench.Infrastructure.ContentUnderstanding;

/// <summary>Boundary to Azure Content Understanding. The image is analysed in memory only.</summary>
public interface IHandwritingAnalyzer
{
    Task<HandwritingResult> AnalyzeAsync(string sampleId, byte[] image, CancellationToken ct);
}
