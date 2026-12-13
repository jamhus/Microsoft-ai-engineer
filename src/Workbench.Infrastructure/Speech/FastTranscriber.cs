using System.Net.Http.Headers;
using System.Text.Json;
using Azure.Core;

namespace Workbench.Infrastructure.Speech;

public record Transcript(string Text, double? Confidence);

/// <summary>
/// Speech-to-text with Azure Speech fast transcription (synchronous REST, no SDK package).
/// Entra token against the AIServices custom subdomain (ADR 007).
/// </summary>
public class FastTranscriber
{
    private const string ApiVersion = "2025-10-15";
    private static readonly HttpClient Http = new();

    private readonly TokenCredential _credential;
    private readonly SpeechOptions _options;

    public FastTranscriber(TokenCredential credential, SpeechOptions options)
    {
        _credential = credential;
        _options = options;
    }

    public async Task<Transcript> TranscribeAsync(byte[] wav, string fileName, CancellationToken ct)
    {
        var token = await _credential.GetTokenAsync(
            new TokenRequestContext(["https://cognitiveservices.azure.com/.default"]), ct);

        var audio = new ByteArrayContent(wav);
        audio.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
        using var form = new MultipartFormDataContent
        {
            { audio, "audio", fileName },
            { new StringContent($$"""{"locales":["{{_options.Locale}}"]}"""), "definition" },
        };

        var url = $"{_options.Endpoint.TrimEnd('/')}/speechtotext/transcriptions:transcribe?api-version={ApiVersion}";
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        using var response = await Http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Speech transcription failed ({(int)response.StatusCode}): {body}");

        using var doc = JsonDocument.Parse(body);
        var text = doc.RootElement.GetProperty("combinedPhrases")
            .EnumerateArray().Select(p => p.GetProperty("text").GetString()).FirstOrDefault() ?? "";

        var confidences = doc.RootElement.TryGetProperty("phrases", out var phrases)
            ? phrases.EnumerateArray()
                .Where(p => p.TryGetProperty("confidence", out _))
                .Select(p => p.GetProperty("confidence").GetDouble()).ToList()
            : [];

        return new Transcript(text, confidences.Count > 0 ? Math.Round(confidences.Average(), 3) : null);
    }
}
