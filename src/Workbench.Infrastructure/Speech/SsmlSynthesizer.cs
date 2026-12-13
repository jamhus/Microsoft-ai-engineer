using System.Net.Http.Headers;
using System.Text;
using Azure.Core;

namespace Workbench.Infrastructure.Speech;

/// <summary>
/// Text-to-speech with Azure Speech (REST) on the AIServices custom subdomain, Entra token (ADR 007).
/// Sends the prepared SSML story (samples/speech/story.ssml.xml) and returns MP3 audio.
/// </summary>
public class SsmlSynthesizer
{
    public const string AudioContentType = "audio/mpeg";
    private const string OutputFormat = "audio-24khz-48kbitrate-mono-mp3";
    private static readonly HttpClient Http = new();

    private readonly TokenCredential _credential;
    private readonly SpeechOptions _options;

    public SsmlSynthesizer(TokenCredential credential, SpeechOptions options)
    {
        _credential = credential;
        _options = options;
    }

    /// <summary>The prepared story. It ships with the API under Assets/speech (ADR 017).</summary>
    public static async Task<string?> ReadStoryAsync(CancellationToken ct)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "speech", "story.ssml.xml");
        return File.Exists(path) ? await File.ReadAllTextAsync(path, ct) : null;
    }

    public async Task<byte[]> SynthesizeAsync(string ssml, CancellationToken ct)
    {
        var token = await _credential.GetTokenAsync(
            new TokenRequestContext(["https://cognitiveservices.azure.com/.default"]), ct);

        var url = $"{_options.Endpoint.TrimEnd('/')}/tts/cognitiveservices/v1";
        var content = new ByteArrayContent(Encoding.UTF8.GetBytes(ssml));
        content.Headers.ContentType = new MediaTypeHeaderValue("application/ssml+xml");
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = content };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        request.Headers.Add("X-Microsoft-OutputFormat", OutputFormat);
        // The TTS REST endpoint rejects requests without a User-Agent (curl sends one, HttpClient does not).
        request.Headers.UserAgent.ParseAdd("ai-workbench");

        using var response = await Http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"Speech synthesis failed ({(int)response.StatusCode}): {body}");
        }
        return await response.Content.ReadAsByteArrayAsync(ct);
    }
}
