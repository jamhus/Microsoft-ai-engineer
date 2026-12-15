namespace Workbench.Contracts.Language;

/// <summary>
/// The prepared inputs (ADR 017: prepared input, no free text in the demo): the Arabic text for
/// translate/transliterate and a Swedish text with fictional personal data for PII detection.
/// </summary>
public record LanguageSampleResponse(string Text, string PiiText);

/// <summary>
/// One Translator answer: the input, the result text and the service's own JSON response, shown as
/// is so the demo displays real service output (ADR 019).
/// </summary>
public record LanguageResult(string Original, string Result, string RawResponse);

/// <summary>
/// One piece of personal data found by Azure AI Language. <paramref name="Offset"/> and
/// <paramref name="Length"/> are UTF-16 code units, so they index a JavaScript string directly.
/// </summary>
public record PiiEntity(string Text, string Category, int Offset, int Length, double ConfidenceScore);

/// <summary>PII detection result: what was found, the service's redacted text and its raw JSON.</summary>
public record PiiResult(string Original, string RedactedText, IReadOnlyList<PiiEntity> Entities, string RawResponse);
