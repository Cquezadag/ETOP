namespace ETOP.Application.RealTime.DTOs;

public class TelemetryUpdateDto
{
    public Guid TenantId { get; init; }
    public Guid DeviceId { get; init; }
    public DateTime Timestamp { get; init; }
    public Dictionary<string, object> Metrics { get; init; } = new();
}
