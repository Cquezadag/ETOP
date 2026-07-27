namespace ETOP.Application.Devices.DTOs;

public class DeviceDetailsPageDto
{
    public DeviceDetailDto Device { get; set; } = new();
    public List<TelemetryStreamDto> RecentTelemetry { get; set; } = new();
    public List<CommandDto> RecentCommands { get; set; } = new();
    public List<IncidentDto> ActiveIncidents { get; set; } = new();
    public DeviceSummaryStatsDto Stats { get; set; } = new();
}

public class TelemetryStreamDto
{
    public Guid Id { get; set; }
    public Guid DeviceId { get; set; }
    public string StreamName { get; set; } = string.Empty;
    public string MetricName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public double Value { get; set; }
    public DateTime Timestamp { get; set; }
    public string ValidationStatus { get; set; } = string.Empty;
}

public class IncidentDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid DeviceId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}

public class DeviceSummaryStatsDto
{
    public int TotalCommands { get; set; }
    public int CommandsLast24h { get; set; }
    public int SuccessfulCommands { get; set; }
    public int FailedCommands { get; set; }
    public int TotalTelemetryPoints { get; set; }
    public int TelemetryPointsLast24h { get; set; }
    public int ActiveIncidents { get; set; }
    public DateTime? LastTelemetryAt { get; set; }
    public DateTime? LastCommandAt { get; set; }
}
