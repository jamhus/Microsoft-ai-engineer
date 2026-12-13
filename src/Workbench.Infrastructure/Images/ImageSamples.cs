namespace Workbench.Infrastructure.Images;

/// <summary>
/// The prepared car photo (ADR 017). It ships with the API under Assets/images (copied from
/// samples/image studio at build time), so the runtime needs no extra storage.
/// </summary>
public static class ImageSamples
{
    public const string CarFile = "deffy.jpg";
    public const string CarContentType = "image/jpeg";

    public static async Task<byte[]?> ReadCarAsync(CancellationToken ct)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "images", CarFile);
        return File.Exists(path) ? await File.ReadAllBytesAsync(path, ct) : null;
    }
}
