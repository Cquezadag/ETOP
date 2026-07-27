using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Application.Devices.Ports;

public interface IAdapterFactory
{
    IDeviceAdapter CreateAdapter(string adapterId);
    IReadOnlyList<string> GetSupportedAdapterIds();
    bool SupportsAdapter(string adapterId);
    Task<IReadOnlyList<AdapterManifestInfo>> GetAvailableAdaptersAsync(CancellationToken cancellationToken = default);
}

public record AdapterManifestInfo
{
    public string AdapterId { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Version { get; init; } = string.Empty;
    public string Manufacturer { get; init; } = string.Empty;
    public IReadOnlyList<string> SupportedDeviceTypes { get; init; } = Array.Empty<string>();
    public AdapterCapabilities Capabilities { get; init; } = new();
}
