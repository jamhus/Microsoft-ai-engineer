namespace Workbench.Infrastructure.Language;

/// <summary>The prepared inputs (ADR 017).</summary>
public static class LanguageSamples
{
    /// <summary>The prepared Arabic input: "Sweden is a beautiful country".</summary>
    public const string ArabicText = "السويد بلد جميل";

    /// <summary>
    /// A Swedish text with clearly fictional personal data (a made-up name, an example.com address, a phone
    /// number from the range reserved for fiction, a test personnummer) for PII detection.
    /// </summary>
    public const string SwedishPiiText =
        "Hej, jag heter Anna Lindqvist. Du når mig på anna.lindqvist@example.com eller 070-174 12 34. " +
        "Mitt personnummer är 850709-9805 och jag bor på Storgatan 12 i Göteborg.";
}
