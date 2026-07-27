namespace ETOP.Application.Devices.Ports;

public interface IAdapterLoader
{
    Task<AdapterLoadResult> LoadAdapterAsync(string pluginPath, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdapterLoadResult>> LoadAllAdaptersAsync(string pluginsDirectory, CancellationToken cancellationToken = default);
    Task UnloadAdapterAsync(string adapterId, CancellationToken cancellationToken = default);
    IReadOnlyList<string> GetLoadedAdapterIds();
}

public record AdapterLoadResult
{
    public bool Success { get; init; }
    public string AdapterId { get; init; } = string.Empty;
    public string? AssemblyPath { get; init; }
    public string? ErrorMessage { get; init; }
    public Exception? Exception { get; init; }
}
