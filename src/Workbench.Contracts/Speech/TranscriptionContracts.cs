namespace Workbench.Contracts.Speech;

/// <summary>The transcribed text and the service's average confidence (0–1), if it reports one.</summary>
public record TranscriptionResult(string Text, double? Confidence);
