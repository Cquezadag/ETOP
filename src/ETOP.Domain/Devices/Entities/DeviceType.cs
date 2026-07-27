using ETOP.Domain.Common;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Domain.Devices.Entities;

public class DeviceType : Entity
{
    public string DeviceTypeId { get; } = string.Empty;
    public string Name { get; } = string.Empty;
    public string Manufacturer { get; } = string.Empty;
    public string Description { get; } = string.Empty;
    public DeviceCapabilities DefaultCapabilities { get; } = new();
    public IReadOnlyList<CommandDefinition> SupportedCommands { get; } = Array.Empty<CommandDefinition>();
    public IReadOnlyList<TelemetryStreamDefinition> TelemetryStreams { get; } = Array.Empty<TelemetryStreamDefinition>();

    private DeviceType() { }

    public DeviceType(
        string deviceTypeId,
        string name,
        string manufacturer,
        string description = "",
        DeviceCapabilities? defaultCapabilities = null,
        IReadOnlyList<CommandDefinition>? supportedCommands = null,
        IReadOnlyList<TelemetryStreamDefinition>? telemetryStreams = null)
    {
        DeviceTypeId = deviceTypeId;
        Name = name;
        Manufacturer = manufacturer;
        Description = description;
        DefaultCapabilities = defaultCapabilities ?? new DeviceCapabilities();
        SupportedCommands = supportedCommands ?? Array.Empty<CommandDefinition>();
        TelemetryStreams = telemetryStreams ?? Array.Empty<TelemetryStreamDefinition>();
    }
}

public record CommandDefinition
{
    public string CommandType { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public IReadOnlyList<ParameterDefinition> Parameters { get; init; } = Array.Empty<ParameterDefinition>();
    public bool RequiresApproval { get; init; }
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);
    public bool Idempotent { get; init; }
}

public record ParameterDefinition
{
    public string Name { get; init; } = string.Empty;
    public string Type { get; init; } = "string";
    public bool Required { get; init; }
    public object? DefaultValue { get; init; }
    public IReadOnlyList<string> ValidationRules { get; init; } = Array.Empty<string>();
}

public record TelemetryStreamDefinition
{
    public string StreamName { get; init; } = string.Empty;
    public IReadOnlyList<MetricDefinition> Metrics { get; init; } = Array.Empty<MetricDefinition>();
    public TimeSpan Interval { get; init; } = TimeSpan.FromSeconds(30);
}

public record MetricDefinition
{
    public string Name { get; init; } = string.Empty;
    public string Unit { get; init; } = string.Empty;
    public double? MinValue { get; init; }
    public double? MaxValue { get; init; }
}
