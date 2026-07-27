using ETOP.Domain.Common;

namespace ETOP.Domain.Devices.ValueObjects;

public class AdapterCapabilities : ValueObject
{
    public bool SupportsRealTimeTelemetry { get; }
    public bool SupportsCommandExecution { get; }
    public bool SupportsFirmwareUpdate { get; }
    public bool SupportsRemoteConfig { get; }
    public bool SupportsDeviceDiscovery { get; }
    public bool SupportsBulkOps { get; }
    public IReadOnlyList<string> Protocols { get; } = Array.Empty<string>();

    private AdapterCapabilities() { }

    public AdapterCapabilities(
        bool supportsRealTimeTelemetry = true,
        bool supportsCommandExecution = true,
        bool supportsFirmwareUpdate = false,
        bool supportsRemoteConfig = false,
        bool supportsDeviceDiscovery = false,
        bool supportsBulkOps = false,
        IReadOnlyList<string>? protocols = null)
    {
        SupportsRealTimeTelemetry = supportsRealTimeTelemetry;
        SupportsCommandExecution = supportsCommandExecution;
        SupportsFirmwareUpdate = supportsFirmwareUpdate;
        SupportsRemoteConfig = supportsRemoteConfig;
        SupportsDeviceDiscovery = supportsDeviceDiscovery;
        SupportsBulkOps = supportsBulkOps;
        Protocols = protocols ?? Array.Empty<string>();
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return SupportsRealTimeTelemetry;
        yield return SupportsCommandExecution;
        yield return SupportsFirmwareUpdate;
        yield return SupportsRemoteConfig;
        yield return SupportsDeviceDiscovery;
        yield return SupportsBulkOps;
        foreach (var protocol in Protocols)
            yield return protocol;
    }
}
