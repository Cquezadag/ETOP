using System.Text.Json;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Infrastructure.Services.Devices;

public class AdapterManifest : IAdapterManifest
{
    public string AdapterId { get; } = string.Empty;
    public string DisplayName { get; } = string.Empty;
    public string Version { get; } = string.Empty;
    public string Manufacturer { get; } = string.Empty;
    public IReadOnlyList<string> SupportedDeviceTypes { get; } = Array.Empty<string>();
    public AdapterCapabilities Capabilities { get; } = new();
    public IReadOnlyList<CommandDefinition> SupportedCommands { get; } = Array.Empty<CommandDefinition>();
    public IReadOnlyList<TelemetryStreamDefinition> TelemetryStreams { get; } = Array.Empty<TelemetryStreamDefinition>();
    public string? ManifestFilePath { get; }
    public DateTime LoadedAt { get; }

    private AdapterManifest() { }

    public AdapterManifest(
        string adapterId,
        string displayName,
        string version,
        string manufacturer,
        IReadOnlyList<string>? supportedDeviceTypes = null,
        AdapterCapabilities? capabilities = null,
        IReadOnlyList<CommandDefinition>? supportedCommands = null,
        IReadOnlyList<TelemetryStreamDefinition>? telemetryStreams = null,
        string? manifestFilePath = null)
    {
        AdapterId = adapterId;
        DisplayName = displayName;
        Version = version;
        Manufacturer = manufacturer;
        SupportedDeviceTypes = supportedDeviceTypes ?? Array.Empty<string>();
        Capabilities = capabilities ?? new AdapterCapabilities();
        SupportedCommands = supportedCommands ?? Array.Empty<CommandDefinition>();
        TelemetryStreams = telemetryStreams ?? Array.Empty<TelemetryStreamDefinition>();
        ManifestFilePath = manifestFilePath;
        LoadedAt = DateTime.UtcNow;
    }

    public static AdapterManifest LoadFromFile(string filePath)
    {
        var json = File.ReadAllText(filePath);
        var manifestData = JsonSerializer.Deserialize<AdapterManifestData>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (manifestData == null)
            throw new InvalidOperationException($"Failed to deserialize manifest from {filePath}");

        return new AdapterManifest(
            manifestData.AdapterId,
            manifestData.DisplayName,
            manifestData.Version,
            manifestData.Manufacturer,
            manifestData.SupportedDeviceTypes,
            manifestData.Capabilities,
            manifestData.SupportedCommands,
            manifestData.TelemetryStreams,
            filePath);
    }

    public Task<bool> ValidateAsync(CancellationToken cancellationToken = default)
    {
        var isValid = !string.IsNullOrWhiteSpace(AdapterId) &&
                      !string.IsNullOrWhiteSpace(DisplayName) &&
                      !string.IsNullOrWhiteSpace(Version) &&
                      !string.IsNullOrWhiteSpace(Manufacturer);

        return Task.FromResult(isValid);
    }

    public Task<DeviceType> ToDeviceTypeAsync(CancellationToken cancellationToken = default)
    {
        var deviceCapabilities = new DeviceCapabilities(
            supportsAT: Capabilities.SupportsCommandExecution,
            supportsSSH: Capabilities.Protocols.Contains("SSH"),
            supportsAudio: false,
            supportsGPS: Capabilities.Protocols.Contains("GPS"),
            supportsSMS: Capabilities.Protocols.Contains("SMS"),
            supportsVoice: Capabilities.Protocols.Contains("SIP"),
            supportsRecording: false,
            supportsTelemetry: Capabilities.SupportsRealTimeTelemetry,
            supportsFirmwareUpdate: Capabilities.SupportsFirmwareUpdate,
            supportsRemoteConfig: Capabilities.SupportsRemoteConfig,
            supportsDeviceDiscovery: Capabilities.SupportsDeviceDiscovery,
            supportsBulkOps: Capabilities.SupportsBulkOps);

        var deviceType = new DeviceType(
            AdapterId,
            DisplayName,
            Manufacturer,
            $"Device type for {DisplayName} adapter",
            deviceCapabilities,
            SupportedCommands,
            TelemetryStreams);

        return Task.FromResult(deviceType);
    }

    private class AdapterManifestData
    {
        public string AdapterId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string Manufacturer { get; set; } = string.Empty;
        public IReadOnlyList<string> SupportedDeviceTypes { get; set; } = Array.Empty<string>();
        public AdapterCapabilities? Capabilities { get; set; }
        public IReadOnlyList<CommandDefinition> SupportedCommands { get; set; } = Array.Empty<CommandDefinition>();
        public IReadOnlyList<TelemetryStreamDefinition> TelemetryStreams { get; set; } = Array.Empty<TelemetryStreamDefinition>();
    }
}
