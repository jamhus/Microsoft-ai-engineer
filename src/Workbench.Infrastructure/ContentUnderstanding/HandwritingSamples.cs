namespace Workbench.Infrastructure.ContentUnderstanding;

/// <summary>
/// The prepared handwriting images (ADR 017). They ship with the API under Assets/handwriting
/// (copied from samples/handwriting at build time), so the runtime needs no extra storage.
/// </summary>
public static class HandwritingSamples
{
    private static readonly Dictionary<string, string> Files = new(StringComparer.OrdinalIgnoreCase)
    {
        ["simply-noted"] = "simply-noted.png",
        ["longhand"] = "longhand.png",
    };

    public const string ContentType = "image/png";

    public static async Task<byte[]?> ReadAsync(string id, CancellationToken ct)
    {
        if (!Files.TryGetValue(id, out var file)) return null;
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "handwriting", file);
        return File.Exists(path) ? await File.ReadAllBytesAsync(path, ct) : null;
    }
}
