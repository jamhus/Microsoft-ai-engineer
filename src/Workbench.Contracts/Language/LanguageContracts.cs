namespace Workbench.Contracts.Language;

/// <summary>The prepared Arabic input (ADR 017: prepared input, no free text in the demo).</summary>
public record LanguageSampleResponse(string Text);

/// <summary>
/// One Translator answer: the input, the result text and the service's own JSON response, shown as
/// is so the demo displays real service output (ADR 019).
/// </summary>
public record LanguageResult(string Original, string Result, string RawResponse);
