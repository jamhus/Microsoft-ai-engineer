using System.Net;
using System.Net.Http.Headers;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Azure.Core;
using Workbench.Contracts.Images;

namespace Workbench.Infrastructure.Images;

/// <summary>
/// Image Studio: edits the prepared car photo with a gpt-image model on Foundry
/// (POST .../openai/deployments/{deployment}/images/edits, Entra token, ADR 007). The prompt is
/// fixed on purpose so the demo gives the same kind of result every time.
/// </summary>
public partial class ImageEditor
{
    public const string ChangeEnvironmentPrompt =
        "Keep the car exactly as it is: same model, colour, wheels, badges, number plate and proportions. " +
        "Replace only the surroundings with a snowy mountain road at sunset, with matching light and " +
        "reflections on the car body.";

    private const string ApiVersion = "2025-04-01-preview";
    // Same 3:2 shape as the 1920x1280 source photo.
    private const string Size = "1536x1024";
    private const string Previews = "3"; // the most the model allows
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(4) };

    private readonly TokenCredential _credential;
    private readonly ImageOptions _options;

    public ImageEditor(TokenCredential credential, ImageOptions options)
    {
        _credential = credential;
        _options = options;
    }

    /// <summary>
    /// Edits the photo and returns previews while the model works, then the finished image. Errors such as the rate limit are thrown
    /// here, before the first image, so the endpoint can still answer with a normal status code.
    /// </summary>
    public async Task<IAsyncEnumerable<ImageFrame>> StreamEditAsync(byte[] photo, string prompt, CancellationToken ct)
    {
        using var form = CreateForm(photo, prompt);
        form.Add(new StringContent("true"), "stream");
        form.Add(new StringContent(Previews), "partial_images");

        var response = await SendAsync(form, ct);
        return ReadFramesAsync(response, ct);
    }

    private static async IAsyncEnumerable<ImageFrame> ReadFramesAsync(
        HttpResponseMessage response, [EnumeratorCancellation] CancellationToken ct)
    {
        using var _ = response;
        await using var stream = await response.Content.ReadAsStreamAsync(ct);

        await foreach (var item in SseParser.Create(stream).EnumerateAsync(ct))
        {
            if (item.Data == "[DONE]") yield break;

            using var doc = JsonDocument.Parse(item.Data);
            var type = doc.RootElement.GetProperty("type").GetString();
            if (type is not ("image_edit.partial_image" or "image_edit.completed"))
                throw new InvalidOperationException($"Image edit failed: {item.Data}");

            int? preview = type == "image_edit.partial_image"
                ? doc.RootElement.GetProperty("partial_image_index").GetInt32() + 1
                : null;
            yield return new ImageFrame(doc.RootElement.GetProperty("b64_json").GetString()!, preview);
        }
    }

    private static MultipartFormDataContent CreateForm(byte[] photo, string prompt)
    {
        var image = new ByteArrayContent(photo);
        image.Headers.ContentType = new MediaTypeHeaderValue(ImageSamples.CarContentType);
        return new MultipartFormDataContent
        {
            { image, "image", ImageSamples.CarFile },
            { new StringContent(prompt), "prompt" },
            { new StringContent(Size), "size" },
            { new StringContent("1"), "n" },
        };
    }

    private async Task<HttpResponseMessage> SendAsync(MultipartFormDataContent form, CancellationToken ct)
    {
        var token = await _credential.GetTokenAsync(
            new TokenRequestContext(["https://cognitiveservices.azure.com/.default"]), ct);

        var url = $"{_options.Endpoint.TrimEnd('/')}/openai/deployments/{_options.Deployment}/images/edits?api-version={ApiVersion}";
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        // Return as soon as the headers are here, so the images can be read as they arrive.
        var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.IsSuccessStatusCode) return response;

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new ImageRateLimitedException(RetryAfter(response, body));
            throw new InvalidOperationException($"Image edit failed ({(int)response.StatusCode}): {body}");
        }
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
