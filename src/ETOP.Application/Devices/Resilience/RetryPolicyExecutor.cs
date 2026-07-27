using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Application.Devices.Resilience;

public class RetryPolicyExecutor
{
    private readonly RetryPolicy _policy;

    public RetryPolicyExecutor(RetryPolicy policy)
    {
        _policy = policy;
    }

    public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        Exception? lastException = null;

        for (int attempt = 0; attempt <= _policy.MaxRetries; attempt++)
        {
            try
            {
                return await action(cancellationToken);
            }
            catch (Exception ex) when (attempt < _policy.MaxRetries)
            {
                lastException = ex;
                var delay = _policy.GetRetryDelay(attempt);
                await Task.Delay(delay, cancellationToken);
            }
        }

        throw lastException ?? new InvalidOperationException("Retry policy exhausted");
    }

    public async Task ExecuteAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        await ExecuteAsync<object?>(async ct =>
        {
            await action(ct);
            return null;
        }, cancellationToken);
    }
}
