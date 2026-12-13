namespace Workbench.Infrastructure.Images;

/// <summary>The image model's call rate limit was hit; try again after <see cref="RetryAfterSeconds"/>.</summary>
public class ImageRateLimitedException : Exception
{
    public int RetryAfterSeconds { get; }

    public ImageRateLimitedException(int retryAfterSeconds)
        : base($"The image model is rate limited. Try again in {retryAfterSeconds} seconds.")
        => RetryAfterSeconds = retryAfterSeconds;
}
