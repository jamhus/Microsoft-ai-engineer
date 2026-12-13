namespace Workbench.Contracts.ContentUnderstanding;

/// <summary>Which prepared handwriting image to read (ADR 017: prepared images, no upload).</summary>
public record HandwritingRequest(string SampleId);

/// <summary>One recognised line of text. Confidence is the mean word confidence (0–1), when available.</summary>
public record HandwritingLine(string Text, double? Confidence);

/// <summary>The text read from a handwriting image, as one string and line by line.</summary>
public record HandwritingResult(
    string SampleId,
    string Text,
    IReadOnlyList<HandwritingLine> Lines,
    double? AverageConfidence);
