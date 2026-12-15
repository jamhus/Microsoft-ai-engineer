using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Azure.Core;
using Workbench.Contracts.Language;

namespace Workbench.Infrastructure.Language;

/// <summary>
/// PII detection with Azure AI Language (analyze-text, PiiEntityRecognition) on the AIServices custom
/// subdomain, Entra token (ADR 007). The result is the service's own response (ADR 019).
/// </summary>
public class PiiClient
{
    private static readonly HttpClient Http = new();
    private static readonly JsonSerializerOptions Pretty = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly TokenCredential _credential;
    private readonly LanguageOptions _options;

    public PiiClient(TokenCredential credential, LanguageOptions options)
    {
        _credential = credential;
        _options = options;
    }

    public async Task<PiiResult> DetectAsync(string text, string language, CancellationToken ct)
    {
        var token = await _credential.GetTokenAsync(
            new TokenRequestContext(["https://cognitiveservices.azure.com/.default"]), ct);

        var body = JsonSerializer.Serialize(new
        {
            kind = "PiiEntityRecognition",
            // Utf16CodeUnit: offsets then index a JavaScript string directly (the UI highlights by offset).
            parameters = new { modelVersion = "latest", stringIndexType = "Utf16CodeUnit" },
            analysisInput = new { documents = new[] { new { id = "1", language, text } } },
        });
        using var request = new HttpRequestMessage(
            HttpMethod.Post, $"{_options.Endpoint.TrimEnd('/')}/language/:analyze-text?api-version=2023-04-01")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new("Bearer", token.Token);

        using var response = await Http.SendAsync(request, ct);
        var json = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"PII detection failed ({(int)response.StatusCode}): {json}");

        using var doc = JsonDocument.Parse(json);
        var document = doc.RootElement.GetProperty("results").GetProperty("documents")[0];
        var entities = document.GetProperty("entities").EnumerateArray()
            .Select(e => new PiiEntity(
                e.GetProperty("text").GetString() ?? "",
                e.GetProperty("category").GetString() ?? "",
                e.GetProperty("offset").GetInt32(),
                e.GetProperty("length").GetInt32(),
                e.GetProperty("confidenceScore").GetDouble()))
            .OrderBy(e => e.Offset)
            .ToList();

        return new PiiResult(
            text,
            document.GetProperty("redactedText").GetString() ?? "",
            entities,
            JsonSerializer.Serialize(doc.RootElement, Pretty));
    }
}
