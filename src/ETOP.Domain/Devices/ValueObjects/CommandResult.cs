using ETOP.Domain.Common;

namespace ETOP.Domain.Devices.ValueObjects;

public class CommandResult : ValueObject
{
    public bool Success { get; }
    public string Output { get; } = string.Empty;
    public string? Error { get; }
    public string? ErrorCode { get; }
    public TimeSpan Duration { get; }
    public IReadOnlyDictionary<string, object> Metadata { get; } = new Dictionary<string, object>();
    public DateTime Timestamp { get; }

    private CommandResult() { }

    public CommandResult(
        bool success,
        string output = "",
        string? error = null,
        string? errorCode = null,
        TimeSpan duration = default,
        IReadOnlyDictionary<string, object>? metadata = null,
        DateTime timestamp = default)
    {
        Success = success;
        Output = output;
        Error = error;
        ErrorCode = errorCode;
        Duration = duration;
        Metadata = metadata ?? new Dictionary<string, object>();
        Timestamp = timestamp == default ? DateTime.UtcNow : timestamp;
    }

    public static CommandResult Succeeded(string output, TimeSpan duration = default, IReadOnlyDictionary<string, object>? metadata = null)
        => new(true, output, duration: duration, metadata: metadata);

    public static CommandResult Failed(string error, string? errorCode = null, TimeSpan duration = default)
        => new(false, error: error, errorCode: errorCode, duration: duration);

    public static CommandResult TimedOut(TimeSpan timeout)
        => new(false, error: $"Command timed out after {timeout.TotalSeconds}s", errorCode: "TIMEOUT", duration: timeout);

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Success;
        yield return Output;
        yield return Error ?? string.Empty;
        yield return ErrorCode ?? string.Empty;
        yield return Duration;
        yield return Timestamp;
    }
}
