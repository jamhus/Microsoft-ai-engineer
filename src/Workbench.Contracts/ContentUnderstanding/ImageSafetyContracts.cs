namespace Workbench.Contracts.ContentUnderstanding;

/// <summary>The four fields of the custom image analyzer: what is visible and what might be hazardous.</summary>
public record ImageSafetyResult(
    string SceneDescription,
    IReadOnlyList<string> Equipment,
    IReadOnlyList<string> ObservedFacts,
    IReadOnlyList<string> PotentialHazards);
