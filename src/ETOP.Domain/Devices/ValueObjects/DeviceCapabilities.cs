using ETOP.Domain.Common;

namespace ETOP.Domain.Devices.ValueObjects;

public class DeviceCapabilities : ValueObject
{
    public bool SupportsAT { get; }
    public bool SupportsSSH { get; }
    public bool SupportsAudio { get; }
    public bool SupportsGPS { get; }
    public bool SupportsSMS { get; }
    public bool SupportsVoice { get; }
    public bool SupportsRecording { get; }
    public bool SupportsTelemetry { get; }
    public bool SupportsFirmwareUpdate { get; }
    public bool SupportsRemoteConfig { get; }
    public bool SupportsDeviceDiscovery { get; }
    public bool SupportsBulkOps { get; }

    private DeviceCapabilities() { }

    public DeviceCapabilities(
        bool supportsAT = false,
        bool supportsSSH = false,
        bool supportsAudio = false,
        bool supportsGPS = false,
        bool supportsSMS = false,
        bool supportsVoice = false,
        bool supportsRecording = false,
        bool supportsTelemetry = true,
        bool supportsFirmwareUpdate = false,
        bool supportsRemoteConfig = false,
        bool supportsDeviceDiscovery = false,
        bool supportsBulkOps = false)
    {
        SupportsAT = supportsAT;
        SupportsSSH = supportsSSH;
        SupportsAudio = supportsAudio;
        SupportsGPS = supportsGPS;
        SupportsSMS = supportsSMS;
        SupportsVoice = supportsVoice;
        SupportsRecording = supportsRecording;
        SupportsTelemetry = supportsTelemetry;
        SupportsFirmwareUpdate = supportsFirmwareUpdate;
        SupportsRemoteConfig = supportsRemoteConfig;
        SupportsDeviceDiscovery = supportsDeviceDiscovery;
        SupportsBulkOps = supportsBulkOps;
    }

    public bool SupportsCapability(string capability)
    {
        return capability.ToLowerInvariant() switch
        {
            "at" => SupportsAT,
            "ssh" => SupportsSSH,
            "audio" => SupportsAudio,
            "gps" => SupportsGPS,
            "sms" => SupportsSMS,
            "voice" => SupportsVoice,
            "recording" => SupportsRecording,
            "telemetry" => SupportsTelemetry,
            "firmware-update" => SupportsFirmwareUpdate,
            "remote-config" => SupportsRemoteConfig,
            "device-discovery" => SupportsDeviceDiscovery,
            "bulk-ops" => SupportsBulkOps,
            _ => false
        };
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return SupportsAT;
        yield return SupportsSSH;
        yield return SupportsAudio;
        yield return SupportsGPS;
        yield return SupportsSMS;
        yield return SupportsVoice;
        yield return SupportsRecording;
        yield return SupportsTelemetry;
        yield return SupportsFirmwareUpdate;
        yield return SupportsRemoteConfig;
        yield return SupportsDeviceDiscovery;
        yield return SupportsBulkOps;
    }
}
