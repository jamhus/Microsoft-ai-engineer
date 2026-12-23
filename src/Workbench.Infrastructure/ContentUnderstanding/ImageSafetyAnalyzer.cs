using Azure;
using Azure.AI.ContentUnderstanding;
using Azure.Core;
using Workbench.Contracts.ContentUnderstanding;

namespace Workbench.Infrastructure.ContentUnderstanding;

/// <summary>
/// Sends the prepared image to our custom image analyzer and maps its fields. The analyzer itself (the
/// schema) is created by setup: see setup/Workbench.Setup/image-safety-analyzer.json.
/// </summary>
public class ImageSafetyAnalyzer
{
    private const string AnalyzerId = "workbench_image_safety";

    private readonly ContentUnderstandingClient _client;

    public ImageSafetyAnalyzer(TokenCredential credential, string endpoint) =>
        _client = new ContentUnderstandingClient(new Uri(endpoint), credential);

    /// <summary>The prepared image. It ships with the API under Assets/image-safety (ADR 017).</summary>
    public static async Task<byte[]?> ReadImageAsync(CancellationToken ct)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "image-safety", "electrician.png");
        return File.Exists(path) ? await File.ReadAllBytesAsync(path, ct) : null;
    }

    public async Task<ImageSafetyResult> AnalyzeAsync(byte[] image, CancellationToken ct)
    {
        var operation = await _client.AnalyzeBinaryAsync(
            WaitUntil.Completed,
            AnalyzerId,
            BinaryData.FromBytes(image),
            contentType: "image/png",
            cancellationToken: ct);

        var fields = operation.Value.Contents[0].Fields;

        return new ImageSafetyResult(
            Text("SceneDescription"),
            List("Equipment"),
            List("ObservedFacts"),
            List("PotentialHazards"));

        ContentField? Field(string name) => fields.TryGetValue(name, out var field) ? field : null;

        string Text(string name) => (Field(name) as ContentStringField)?.Value ?? "";

        List<string> List(string name) =>
            (Field(name) as ContentArrayField)?.Value?
                .OfType<ContentStringField>().Select(item => item.Value ?? "").ToList() ?? [];
    }
}
