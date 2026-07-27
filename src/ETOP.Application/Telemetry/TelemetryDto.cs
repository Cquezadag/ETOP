namespace ETOP.Application.Telemetry;

public class TelemetryDto
{
    public Guid Id { get; init; }
    public Guid DeviceId { get; init; }
    public string StreamName { get; init; } = string.Empty;
    public string MetricName { get; init; } = string.Empty;
    public string Unit { get; init; } = string.Empty;
    public double Value { get; init; }
    public DateTime Timestamp { get; init; }
    public string ValidationStatus { get; init; } = string.Empty;
}

public class TelemetrySummaryDto
{
    public Guid DeviceId { get; init; }
    public string StreamName { get; init; } = string.Empty;
    public string MetricName { get; init; } = string.Empty;
    public double LatestValue { get; init; }
    public double MinValue { get; init; }
    public double MaxValue { get; init; }
    public double AverageValue { get; init; }
    public DateTime LastUpdated { get; init; }
    public int DataPointCount { get; init; }
}

public class DashboardSummaryDto
{
    public int TotalDevices { get; init; }
    public int OnlineDevices { get; init; }
    public int OfflineDevices { get; init; }
    public int ActiveIncidents { get; init; }
    public IReadOnlyList<TelemetrySummaryDto> LatestTelemetry { get; init; } = Array.Empty<TelemetrySummaryDto>();
    public IReadOnlyList<RecentEventDto> RecentEvents { get; init; } = Array.Empty<RecentEventDto>();
}

public class RecentEventDto
{
    public Guid Id { get; init; }
    public string EventType { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public DateTime OccurredAt { get; init; }
    public string Severity { get; init; } = string.Empty;
}
