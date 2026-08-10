namespace ETOP.Application.Devices.DTOs;

public class DeviceDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string FirmwareVersion { get; set; } = string.Empty;
    public string Manufacturer { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string DeviceTypeId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string DeviceLocation { get; set; } = string.Empty;
    public GeoLocationDto? Location { get; set; }
    public string? AdapterId { get; set; }
    public DateTime? LastSeenAt { get; set; }
    public DateTime CreatedAt { get; set; }
    // Auto-detected device identity
    public string? PhoneImei { get; set; }
    public string? PhoneImsi { get; set; }
    public string? NetworkOperator { get; set; }
    public string? DeviceModel { get; set; }
    public string? DeviceManufacturer { get; set; }
}

public class DeviceDetailDto : DeviceDto
{
    public DeviceCapabilitiesDto? Capabilities { get; set; }
    public DeviceConfigurationDto? Configuration { get; set; }
    public List<string> ConnectedAdapters { get; set; } = new();
}

public class DeviceCapabilitiesDto
{
    public bool SupportsAT { get; set; }
    public bool SupportsSSH { get; set; }
    public bool SupportsAudio { get; set; }
    public bool SupportsGPS { get; set; }
    public bool SupportsSMS { get; set; }
    public bool SupportsVoice { get; set; }
    public bool SupportsRecording { get; set; }
    public bool SupportsTelemetry { get; set; }
    public bool SupportsFirmwareUpdate { get; set; }
    public bool SupportsRemoteConfig { get; set; }
    public bool SupportsDeviceDiscovery { get; set; }
    public bool SupportsBulkOps { get; set; }
}

public class GeoLocationDto
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? Altitude { get; set; }
    public double? Accuracy { get; set; }
}

public class DeviceConfigurationDto
{
    public int SchemaVersion { get; set; }
    public DateTime LastUpdated { get; set; }
    public Dictionary<string, string> Settings { get; set; } = new();
}

public class CommandDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid DeviceId { get; set; }
    public string CommandType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ResultOutput { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ErrorCode { get; set; }
    public TimeSpan? ExecutionTime { get; set; }
}
