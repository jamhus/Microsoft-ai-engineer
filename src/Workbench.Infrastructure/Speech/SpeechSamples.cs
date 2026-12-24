namespace Workbench.Infrastructure.Speech;

/// <summary>
/// The prepared recording (ADR 017). It ships with the API under Assets/speech (copied from
/// samples/speech at build time), so the runtime needs no extra storage.
/// </summary>
public static class SpeechSamples
{
    public const string SttSampleFile = "stt-sample.wav";

    public static async Task<byte[]?> ReadSttSampleAsync(CancellationToken ct)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "speech", SttSampleFile);
        return File.Exists(path) ? await File.ReadAllBytesAsync(path, ct) : null;
    }
}
