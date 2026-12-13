using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using Azure.Core;

namespace Workbench.Infrastructure.Images;

/// <summary>
/// Image Studio: edits the prepared car photo with a gpt-image model on Foundry
/// (POST .../openai/deployments/{deployment}/images/edits, Entra token, ADR 007). The prompts are
/// fixed on purpose so the demo gives the same kind of result every time.
/// </summary>
public partial class ImageEditor
{
    public const string ChangeEnvironmentPrompt =
        "Keep the car exactly as it is: same model, colour, wheels, badges, number plate and proportions. " +
        "Replace only the surroundings with a snowy mountain road at sunset, with matching light and " +
        "reflections on the car body.";

    public const string RemoveBackgroundPrompt =
        "Remove the background completely and keep only the car, with clean edges. " +
        "Output a PNG with a transparent background.";

    private const string ApiVersion = "2025-04-01-preview";
    // Same 3:2 shape as the 1920x1280 source photo.
    private const string Size = "1536x1024";
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(4) };

    private readonly TokenCredential _credential;
    private readonly ImageOptions _options;

    public ImageEditor(TokenCredential credential, ImageOptions options)
    {
        _credential = credential;
        _options = options;
    }

    /// <summary>Returns the edited image as PNG bytes. <paramref name="transparent"/> asks for an alpha channel.</summary>
    public async Task<byte[]> EditAsync(byte[] photo, string prompt, bool transparent, CancellationToken ct)
    {
        var token = await _credential.GetTokenAsync(
            new TokenRequestContext(["https://cognitiveservices.azure.com/.default"]), ct);

        var image = new ByteArrayContent(photo);
        image.Headers.ContentType = new MediaTypeHeaderValue(ImageSamples.CarContentType);
        using var form = new MultipartFormDataContent
        {
            { image, "image", ImageSamples.CarFile },
            { new StringContent(prompt), "prompt" },
            { new StringContent(Size), "size" },
            { new StringContent("1"), "n" },
        };
        if (transparent)
        {
            form.Add(new StringContent("transparent"), "background");
            form.Add(new StringContent("png"), "output_format");
        }

        var url = $"{_options.Endpoint.TrimEnd('/')}/openai/deployments/{_options.Deployment}/images/edits?api-version={ApiVersion}";
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        using var response = await Http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
            throw new ImageRateLimitedException(RetryAfter(response, body));
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Image edit failed ({(int)response.StatusCode}): {body}");

        using var doc = JsonDocument.Parse(body);
        var b64 = doc.RootElement.GetProperty("data")[0].GetProperty("b64_json").GetString()
            ?? throw new InvalidOperationException("The image model returned no image.");
        return Convert.FromBase64String(b64);
    }

    private static int RetryAfter(HttpResponseMessage response, string body)
    {
        if (response.Headers.RetryAfter?.Delta is { } delta) return (int)Math.Ceiling(delta.TotalSeconds);
        var match = RetryAfterText().Match(body);
        return match.Success ? int.Parse(match.Groups[1].Value) : 30;
    }

    [GeneratedRegex(@"retry after (\d+) seconds", RegexOptions.IgnoreCase)]
    private static partial Regex RetryAfterText();
}
