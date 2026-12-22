using Azure;
using Azure.AI.ContentUnderstanding;
using Azure.Core;

namespace Workbench.Setup;

/// <summary>
/// Creates (or replaces) the custom Content Understanding image analyzer defined in
/// image-safety-analyzer.json, and maps the model it names to our chat deployment.
/// </summary>
public static class ImageAnalyzerSeeder
{
  public const string AnalyzerId = "workbench_image_safety";
  private const string Model = "gpt-5-mini"; // the model name used in the JSON definition

  public static async Task CreateAsync(string endpoint, string chatDeployment, TokenCredential credential)
  {
    var client = new ContentUnderstandingClient(new Uri(endpoint), credential);

    Console.WriteLine($"==> [Analyzer] Mapping model '{Model}' to deployment '{chatDeployment}'");
    await client.UpdateDefaultsAsync(new Dictionary<string, string> { [Model] = chatDeployment });

    Console.WriteLine($"==> [Analyzer] Creating '{AnalyzerId}'");
    var definition = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "image-safety-analyzer.json"));
    await client.CreateAnalyzerAsync(WaitUntil.Completed, AnalyzerId, RequestContent.Create(BinaryData.FromString(definition)), allowReplace: true);
    Console.WriteLine($"==> Verified: '{AnalyzerId}' is ready");
  }
}
