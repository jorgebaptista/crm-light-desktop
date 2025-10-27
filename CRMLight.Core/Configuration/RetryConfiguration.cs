namespace CRMLight.Core.Configuration;

/// <summary>
/// Configuration for retry operations with exponential backoff
/// </summary>
public class RetryConfiguration
{
    /// <summary>
    /// Maximum number of retry attempts before giving up
    /// </summary>
    public int MaxAttempts { get; set; } = 3;

    /// <summary>
    /// Initial delay in milliseconds before first retry
    /// </summary>
    public int BaseDelayMs { get; set; } = 1000;

    /// <summary>
    /// Maximum delay in milliseconds between retries (caps exponential growth)
    /// </summary>
    public int MaxDelayMs { get; set; } = 10000;

    /// <summary>
    /// Calculates the delay for a given attempt using exponential backoff
    /// Formula: min(BaseDelayMs * 2^attemptNumber, MaxDelayMs)
    /// </summary>
    /// <param name="attemptNumber">The current attempt number (0-indexed)</param>
    /// <returns>TimeSpan to wait before retry</returns>
    public TimeSpan GetDelay(int attemptNumber)
    {
        var delayMs = Math.Min(
            BaseDelayMs * Math.Pow(2, attemptNumber),
            MaxDelayMs
        );
        return TimeSpan.FromMilliseconds(delayMs);
    }

    /// <summary>
    /// Default retry configuration for file operations
    /// </summary>
    public static RetryConfiguration FileOperations => new()
    {
        MaxAttempts = 3,
        BaseDelayMs = 1000,
        MaxDelayMs = 10000
    };

    /// <summary>
    /// Default retry configuration for network operations
    /// </summary>
    public static RetryConfiguration NetworkOperations => new()
    {
        MaxAttempts = 5,
        BaseDelayMs = 500,
        MaxDelayMs = 30000
    };
}
