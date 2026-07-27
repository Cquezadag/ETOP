using System.Collections.Concurrent;
using System.Reflection;
using ETOP.Application.Devices.Ports;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Devices;

public class AdapterLoader : IAdapterLoader
{
    private readonly ConcurrentDictionary<string, LoadedAdapter> _loadedAdapters = new();
    private readonly ILogger<AdapterLoader> _logger;

    public AdapterLoader(ILogger<AdapterLoader> logger)
    {
        _logger = logger;
    }

    public async Task<AdapterLoadResult> LoadAdapterAsync(string pluginPath, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!File.Exists(pluginPath))
            {
                return new AdapterLoadResult
                {
                    Success = false,
                    AssemblyPath = pluginPath,
                    ErrorMessage = $"Plugin file not found: {pluginPath}"
                };
            }

            var assembly = Assembly.LoadFrom(pluginPath);
            var adapterType = assembly.GetTypes()
                .FirstOrDefault(t => typeof(IDeviceAdapter).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface);

            if (adapterType == null)
            {
                return new AdapterLoadResult
                {
                    Success = false,
                    AssemblyPath = pluginPath,
                    ErrorMessage = $"No IDeviceAdapter implementation found in {pluginPath}"
                };
            }

            var instance = (IDeviceAdapter)Activator.CreateInstance(adapterType)!;
            var loadedAdapter = new LoadedAdapter
            {
                AdapterId = instance.AdapterId,
                Assembly = assembly,
                Instance = instance,
                LoadedAt = DateTime.UtcNow,
                AssemblyPath = pluginPath
            };

            _loadedAdapters.AddOrUpdate(instance.AdapterId, loadedAdapter, (_, _) => loadedAdapter);

            _logger.LogInformation("Loaded adapter {AdapterId} v{Version} from {Path}",
                instance.AdapterId, instance.Version, pluginPath);

            return await Task.FromResult(new AdapterLoadResult
            {
                Success = true,
                AdapterId = instance.AdapterId,
                AssemblyPath = pluginPath
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load adapter from {Path}", pluginPath);
            return new AdapterLoadResult
            {
                Success = false,
                AssemblyPath = pluginPath,
                ErrorMessage = ex.Message,
                Exception = ex
            };
        }
    }

    public async Task<IReadOnlyList<AdapterLoadResult>> LoadAllAdaptersAsync(string pluginsDirectory, CancellationToken cancellationToken = default)
    {
        var results = new List<AdapterLoadResult>();

        if (!Directory.Exists(pluginsDirectory))
        {
            _logger.LogWarning("Plugins directory not found: {Directory}", pluginsDirectory);
            return results;
        }

        var pluginFiles = Directory.GetFiles(pluginsDirectory, "*.dll", SearchOption.AllDirectories);

        foreach (var pluginFile in pluginFiles)
        {
            var result = await LoadAdapterAsync(pluginFile, cancellationToken);
            results.Add(result);
        }

        return results;
    }

    public Task UnloadAdapterAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        if (_loadedAdapters.TryRemove(adapterId, out var loaded))
        {
            _logger.LogInformation("Unloaded adapter {AdapterId}", adapterId);
        }
        return Task.CompletedTask;
    }

    public IReadOnlyList<string> GetLoadedAdapterIds()
    {
        return _loadedAdapters.Keys.ToList();
    }

    private class LoadedAdapter
    {
        public string AdapterId { get; init; } = string.Empty;
        public Assembly Assembly { get; init; } = null!;
        public IDeviceAdapter Instance { get; init; } = null!;
        public DateTime LoadedAt { get; init; }
        public string AssemblyPath { get; init; } = string.Empty;
    }
}
