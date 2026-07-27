using ETOP.Domain.Common;
using ETOP.Domain.Devices.Enums;

namespace ETOP.Domain.Devices.ValueObjects;

public class AdapterHealth : ValueObject
{
    public HealthStatus Status { get; }
    public string Message { get; } = string.Empty;
    public DateTime LastCheckAt { get; }
    public TimeSpan Uptime { get; }
    public int ActiveDevices { get; }
    public int FailedDevices { get; }
    public IReadOnlyDictionary<string, string> Details { get; } = new Dictionary<string, string>();

    private AdapterHealth() { }

    public AdapterHealth(
        HealthStatus status,
        string message = "",
        DateTime lastCheckAt = default,
        TimeSpan uptime = default,
        int activeDevices = 0,
        int failedDevices = 0,
        IReadOnlyDictionary<string, string>? details = null)
    {
        Status = status;
        Message = message;
        LastCheckAt = lastCheckAt == default ? DateTime.UtcNow : lastCheckAt;
        Uptime = uptime;
        ActiveDevices = activeDevices;
        FailedDevices = failedDevices;
        Details = details ?? new Dictionary<string, string>();
    }

    public static AdapterHealth Healthy(int activeDevices = 0, int failedDevices = 0)
        => new(HealthStatus.Healthy, "Healthy", activeDevices: activeDevices, failedDevices: failedDevices);

    public static AdapterHealth Degraded(string message, int activeDevices = 0, int failedDevices = 0)
        => new(HealthStatus.Degraded, message, activeDevices: activeDevices, failedDevices: failedDevices);

    public static AdapterHealth Unhealthy(string message, int activeDevices = 0, int failedDevices = 0)
        => new(HealthStatus.Unhealthy, message, activeDevices: activeDevices, failedDevices: failedDevices);

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Status;
        yield return Message;
        yield return LastCheckAt;
        yield return ActiveDevices;
        yield return FailedDevices;
    }
}
