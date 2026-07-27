using System.Collections.Concurrent;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.ValueObjects;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Devices;

public class AdapterFactory : IAdapterFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IAdapterRegistry _registry;
    private readonly ILogger<AdapterFactory> _logger;
    private readonly ConcurrentDictionary<string, Type> _adapterTypes = new();

    public AdapterFactory(
        IServiceProvider serviceProvider,
        IAdapterRegistry registry,
        ILogger<AdapterFactory> logger)
    {
        _serviceProvider = serviceProvider;
        _registry = registry;
        _logger = logger;
    }

    public IDeviceAdapter CreateAdapter(string adapterId)
    {
        if (_adapterTypes.TryGetValue(adapterId, out var adapterType))
        {
            var adapter = (IDeviceAdapter)ActivatorUtilities.CreateInstance(_serviceProvider, adapterType);
            _logger.LogDebug("Created adapter {AdapterId} from registered type", adapterId);
            return adapter;
        }

        _logger.LogWarning("No registered type for adapter {AdapterId}, returning null", adapterId);
        throw new InvalidOperationException($"No adapter type registered for '{adapterId}'");
    }

    public IReadOnlyList<string> GetSupportedAdapterIds()
    {
        return _adapterTypes.Keys.ToList();
    }

    public bool SupportsAdapter(string adapterId)
    {
        return _adapterTypes.ContainsKey(adapterId);
    }

    public async Task<IReadOnlyList<AdapterManifestInfo>> GetAvailableAdaptersAsync(CancellationToken cancellationToken = default)
    {
        var adapters = await _registry.GetAllAdaptersAsync(cancellationToken);
        return adapters.Select(a => new AdapterManifestInfo
        {
            AdapterId = a.AdapterId,
            DisplayName = a.DisplayName,
            Version = a.Version,
            Manufacturer = a.Manufacturer,
            SupportedDeviceTypes = a.SupportedDeviceTypes.ToList(),
            Capabilities = a.Capabilities
        }).ToList();
    }

    public void RegisterAdapterType(string adapterId, Type adapterType)
    {
        _adapterTypes.AddOrUpdate(adapterId, adapterType, (_, _) => adapterType);
        _logger.LogInformation("Registered adapter type {AdapterId} -> {Type}", adapterId, adapterType.Name);
    }
}
