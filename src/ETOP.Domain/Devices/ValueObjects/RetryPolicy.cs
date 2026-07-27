using ETOP.Domain.Common;

namespace ETOP.Domain.Devices.ValueObjects;

public class RetryPolicy : ValueObject
{
    public int MaxRetries { get; }
    public TimeSpan RetryInterval { get; }
    public double BackoffMultiplier { get; }
    public TimeSpan MaxRetryInterval { get; }

    private RetryPolicy() { }

    public RetryPolicy(
        int maxRetries = 3,
        TimeSpan? retryInterval = null,
        double backoffMultiplier = 2.0,
        TimeSpan? maxRetryInterval = null)
    {
        if (maxRetries < 0 || maxRetries > 10)
            throw new ArgumentOutOfRangeException(nameof(maxRetries), "MaxRetries must be between 0 and 10");
        if (backoffMultiplier < 1.0)
            throw new ArgumentOutOfRangeException(nameof(backoffMultiplier), "BackoffMultiplier must be >= 1.0");

        MaxRetries = maxRetries;
        RetryInterval = retryInterval ?? TimeSpan.FromSeconds(5);
        BackoffMultiplier = backoffMultiplier;
        MaxRetryInterval = maxRetryInterval ?? TimeSpan.FromSeconds(60);
    }

    public TimeSpan GetRetryDelay(int attempt)
    {
        var delay = RetryInterval.TotalSeconds * Math.Pow(BackoffMultiplier, attempt);
        return TimeSpan.FromSeconds(Math.Min(delay, MaxRetryInterval.TotalSeconds));
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return MaxRetries;
        yield return RetryInterval;
        yield return BackoffMultiplier;
        yield return MaxRetryInterval;
    }
}
