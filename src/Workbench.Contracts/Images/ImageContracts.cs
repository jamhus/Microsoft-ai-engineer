namespace Workbench.Contracts.Images;

/// <summary>One image in the stream (base64 PNG). <paramref name="Preview"/> is 1, 2, 3 for previews and null for the finished image.</summary>
public record ImageFrame(string Image, int? Preview);
