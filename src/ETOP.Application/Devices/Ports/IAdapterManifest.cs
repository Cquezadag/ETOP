using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Application.Devices.Ports;

public interface IAdapterManifest
{
    string AdapterId { get; }
    string DisplayName { get; }
    string Version { get; }
    string Manufacturer { get; }
    IReadOnlyList<string> SupportedDeviceTypes { get; }
    AdapterCapabilities Capabilities { get; }
    IReadOnlyList<CommandDefinition> SupportedCommands { get; }
    IReadOnlyList<TelemetryStreamDefinition> TelemetryStreams { get; }
    string? ManifestFilePath { get; }
    DateTime LoadedAt { get; }

    Task<bool> ValidateAsync(CancellationToken cancellationToken = default);
    Task<DeviceType> ToDeviceTypeAsync(CancellationToken cancellationToken = default);
}
