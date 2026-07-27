namespace ETOP.Application.Devices.Resilience;

public enum CircuitBreakerState
{
    Closed,
    Open,
    HalfOpen
}

public class CircuitBreaker
{
    private CircuitBreakerState _state = CircuitBreakerState.Closed;
    private int _failureCount;
    private DateTime? _lastFailureTime;
    private readonly int _failureThreshold;
    private readonly TimeSpan _recoveryTime;
    private readonly object _lock = new();

    public CircuitBreakerState State => _state;
    public int FailureCount => _failureCount;

    public CircuitBreaker(int failureThreshold = 5, TimeSpan? recoveryTime = null)
    {
        _failureThreshold = failureThreshold;
        _recoveryTime = recoveryTime ?? TimeSpan.FromSeconds(30);
    }

    public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        if (_state == CircuitBreakerState.Open)
        {
            if (_lastFailureTime.HasValue && DateTime.UtcNow - _lastFailureTime.Value >= _recoveryTime)
            {
                lock (_lock)
                {
                    _state = CircuitBreakerState.HalfOpen;
                }
            }
            else
            {
                throw new CircuitBreakerOpenException($"Circuit breaker is open. Recovery in {_recoveryTime.TotalSeconds}s");
            }
        }

        try
        {
            var result = await action(cancellationToken);
            OnSuccess();
            return result;
        }
        catch (Exception ex)
        {
            OnFailure(ex);
            throw;
        }
    }

    public async Task ExecuteAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        await ExecuteAsync<object?>(async ct =>
        {
            await action(ct);
            return null;
        }, cancellationToken);
    }

    private void OnSuccess()
    {
        lock (_lock)
        {
            _failureCount = 0;
            _state = CircuitBreakerState.Closed;
        }
    }

    private void OnFailure(Exception ex)
    {
        lock (_lock)
        {
            _failureCount++;
            _lastFailureTime = DateTime.UtcNow;

            if (_failureCount >= _failureThreshold)
            {
                _state = CircuitBreakerState.Open;
            }
        }
    }

    public void Reset()
    {
        lock (_lock)
        {
            _failureCount = 0;
            _state = CircuitBreakerState.Closed;
            _lastFailureTime = null;
        }
    }
}

public class CircuitBreakerOpenException : Exception
{
    public CircuitBreakerOpenException(string message) : base(message) { }
    public CircuitBreakerOpenException(string message, Exception innerException) : base(message, innerException) { }
}
