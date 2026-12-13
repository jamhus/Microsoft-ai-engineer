using FastEndpoints;
using Microsoft.AspNetCore.Authorization;
using Workbench.Contracts.Language;
using Workbench.Infrastructure.Language;

namespace Workbench.Api.Features.Language;

/// <summary>Translates the prepared Arabic text into Swedish with Azure Translator. Nothing is stored.</summary>
[AllowAnonymous]
[HttpPost("/api/language/translate")]
public class PostTranslate : EndpointWithoutRequest<LanguageResult>
{
    private readonly TranslatorClient _translator;

    public PostTranslate(TranslatorClient translator) => _translator = translator;

    public override async Task HandleAsync(CancellationToken ct) =>
        await Send.OkAsync(await _translator.TranslateAsync(LanguageSamples.ArabicText, ct), ct);
}
