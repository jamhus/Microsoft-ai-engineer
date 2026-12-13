using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Azure.Core;
using Workbench.Contracts.Language;

namespace Workbench.Infrastructure.Language;

/// <summary>
/// Azure Translator text API v3 on the AIServices custom subdomain, Entra token (ADR 007):
/// translate (meaning, Arabic to Swedish) and transliterate (script, Arabic to Latin).
/// The result is the service's own response, not a hardcoded string (ADR 019).
/// </summary>
public class TranslatorClient
{
    private static readonly HttpClient Http = new();
    private static readonly JsonSerializerOptions Pretty = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly TokenCredential _credential;
    private readonly LanguageOptions _options;

    public TranslatorClient(TokenCredential credential, LanguageOptions options)
    {
        _credential = credential;
        _options = options;
    }

    public Task<LanguageResult> TranslateAsync(string text, CancellationToken ct) =>
        CallAsync("translate?api-version=3.0&from=ar&to=sv", text, ct, e =>
            e.GetProperty("translations")[0].GetProperty("text").GetString());

    public Task<LanguageResult> TransliterateAsync(string text, CancellationToken ct) =>
        CallAsync("transliterate?api-version=3.0&language=ar&fromScript=Arab&toScript=Latn", text, ct, e =>
            e.GetProperty("text").GetString());

    private async Task<LanguageResult> CallAsync(
        string path, string text, CancellationToken ct, Func<JsonElement, string?> pick)
    {
        var token = await _credential.GetTokenAsync(
            new TokenRequestContext(["https://cognitiveservices.azure.com/.default"]), ct);

        var body = JsonSerializer.Serialize(new[] { new { Text = text } });
        using var request = new HttpRequestMessage(
            HttpMethod.Post, $"{_options.Endpoint.TrimEnd('/')}/translator/text/v3.0/{path}")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new("Bearer", token.Token);

        using var response = await Http.SendAsync(request, ct);
        var json = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Translator failed ({(int)response.StatusCode}): {json}");

        using var doc = JsonDocument.Parse(json);
        var result = pick(doc.RootElement[0]) ?? throw new InvalidOperationException("Translator returned no text.");
        return new LanguageResult(text, result, JsonSerializer.Serialize(doc.RootElement, Pretty));
    }
}
