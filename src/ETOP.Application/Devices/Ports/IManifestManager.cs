using ETOP.Domain.Devices.Entities;

namespace ETOP.Application.Devices.Ports;

public interface IManifestManager
{
    Task<ManifestLoadResult> LoadManifestAsync(string manifestPath, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ManifestLoadResult>> LoadAllManifestsAsync(string pluginsDirectory, CancellationToken cancellationToken = default);
    Task<IAdapterManifest?> GetManifestAsync(string adapterId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<IAdapterManifest>> GetAllManifestsAsync(CancellationToken cancellationToken = default);
    Task RefreshManifestsAsync(string pluginsDirectory, CancellationToken cancellationToken = default);
    Task<bool> ValidateManifestAsync(string adapterId, CancellationToken cancellationToken = default);
}

public record ManifestLoadResult
{
    public bool Success { get; init; }
    public string AdapterId { get; init; } = string.Empty;
    public string ManifestPath { get; init; } = string.Empty;
    public string? ErrorMessage { get; init; }
    public DateTime LoadedAt { get; init; }
}
