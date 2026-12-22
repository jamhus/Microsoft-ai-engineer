namespace Workbench.Setup;

/// <summary>
/// Retries a request when the connection breaks (for example "connection was forcibly closed"),
/// so one network blip does not abort a seed while the indexer keeps running in Azure. HTTP error
/// responses are not retried. Every seeder request is safe to repeat: PUT, GET and DELETE are
/// idempotent, and a repeated indexer run returns 409, which the seeders treat as already running.
/// </summary>
public class NetworkRetryHandler : DelegatingHandler
{
  private const int MaxAttempts = 5;

  public NetworkRetryHandler() : base(new HttpClientHandler()) { }

  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
  {
    for (var attempt = 1; ; attempt++)
    {
      try
      {
        return await base.SendAsync(request, ct);
      }
      catch (HttpRequestException ex) when (attempt < MaxAttempts)
      {
        var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt)); // 2, 4, 8, 16 s
        Console.WriteLine($"    (network error, retry {attempt} of {MaxAttempts - 1} in {delay.TotalSeconds} s: {ex.Message})");
        await Task.Delay(delay, ct);
      }
    }
  }
}
