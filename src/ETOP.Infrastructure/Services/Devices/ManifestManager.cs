using System.Collections.Concurrent;
using ETOP.Application.Devices.Ports;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Devices;

public class ManifestManager : IManifestManager
{
    private readonly ConcurrentDictionary<string, IAdapterManifest> _manifests = new();
    private readonly ILogger<ManifestManager> _logger;

    public ManifestManager(ILogger<ManifestManager> logger)
    {
        _logger = logger;
    }

    public async Task<ManifestLoadResult> LoadManifestAsync(string manifestPath, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!File.Exists(manifestPath))
            {
                return new ManifestLoadResult
                {
                    Success = false,
                    ManifestPath = manifestPath,
                    ErrorMessage = $"Manifest file not found: {manifestPath}"
                };
            }

            var manifest = AdapterManifest.LoadFromFile(manifestPath);
            var isValid = await manifest.ValidateAsync(cancellationToken);

            if (!isValid)
            {
                return new ManifestLoadResult
                {
                    Success = false,
                    ManifestPath = manifestPath,
                    ErrorMessage = $"Invalid manifest: {manifestPath}"
                };
            }

            _manifests.AddOrUpdate(manifest.AdapterId, manifest, (_, _) => manifest);

            _logger.LogInformation("Loaded manifest for adapter {AdapterId} from {Path}",
                manifest.AdapterId, manifestPath);

            return new ManifestLoadResult
            {
                Success = true,
                AdapterId = manifest.AdapterId,
                ManifestPath = manifestPath,
                LoadedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load manifest from {Path}", manifestPath);
            return new ManifestLoadResult
            {
                Success = false,
                ManifestPath = manifestPath,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<IReadOnlyList<ManifestLoadResult>> LoadAllManifestsAsync(string pluginsDirectory, CancellationToken cancellationToken = default)
    {
        var results = new List<ManifestLoadResult>();

        if (!Directory.Exists(pluginsDirectory))
        {
            _logger.LogWarning("Plugins directory not found: {Directory}", pluginsDirectory);
            return results;
        }

        var manifestFiles = Directory.GetFiles(pluginsDirectory, "adapter.json", SearchOption.AllDirectories);

        foreach (var manifestFile in manifestFiles)
        {
            var result = await LoadManifestAsync(manifestFile, cancellationToken);
            results.Add(result);
        }

        return results;
    }

    public Task<IAdapterManifest?> GetManifestAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        _manifests.TryGetValue(adapterId, out var manifest);
        return Task.FromResult(manifest);
    }

    public Task<IReadOnlyList<IAdapterManifest>> GetAllManifestsAsync(CancellationToken cancellationToken = default)
    {
        var manifests = _manifests.Values.ToList();
        return Task.FromResult<IReadOnlyList<IAdapterManifest>>(manifests);
    }

    public async Task RefreshManifestsAsync(string pluginsDirectory, CancellationToken cancellationToken = default)
    {
        _manifests.Clear();
        await LoadAllManifestsAsync(pluginsDirectory, cancellationToken);
    }

    public async Task<bool> ValidateManifestAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        if (!_manifests.TryGetValue(adapterId, out var manifest))
        {
            return false;
        }

        return await manifest.ValidateAsync(cancellationToken);
    }
}
