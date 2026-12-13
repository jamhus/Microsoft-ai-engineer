using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.Language;
using Workbench.Infrastructure.Language;

namespace Workbench.Api.Features.Language;

/// <summary>
/// Transliterates the prepared Arabic text into Latin characters with Azure Translator. This changes
/// the script, not the meaning. Nothing is stored.
/// </summary>
[AllowAnonymous]
[HttpPost("/api/language/transliterate")]
public class PostTransliterate : EndpointWithoutRequest<LanguageResult>
{
    private readonly TranslatorClient _translator;

    public PostTransliterate(TranslatorClient translator) => _translator = translator;

    public override async Task HandleAsync(CancellationToken ct) =>
        await Send.OkAsync(await _translator.TransliterateAsync(LanguageSamples.ArabicText, ct), ct);
}
