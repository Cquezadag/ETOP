using ETOP.Domain.Devices.Enums;

namespace ETOP.Application.Devices.Ports;

public interface ILifecycleManager
{
    Task<LifecycleTransitionResult> TransitionAsync(string adapterId, AdapterStatus targetStatus, CancellationToken cancellationToken = default);
    Task<AdapterStatus> GetCurrentStatusAsync(string adapterId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LifecycleTransition>> GetTransitionHistoryAsync(string adapterId, CancellationToken cancellationToken = default);
    Task RegisterAdapterAsync(string adapterId, AdapterStatus initialStatus, CancellationToken cancellationToken = default);
    Task UnregisterAdapterAsync(string adapterId, CancellationToken cancellationToken = default);
}

public record LifecycleTransitionResult
{
    public bool Success { get; init; }
    public string AdapterId { get; init; } = string.Empty;
    public AdapterStatus FromStatus { get; init; }
    public AdapterStatus ToStatus { get; init; }
    public string? ErrorMessage { get; init; }
    public DateTime TransitionedAt { get; init; }
}

public record LifecycleTransition
{
    public string AdapterId { get; init; } = string.Empty;
    public AdapterStatus FromStatus { get; init; }
    public AdapterStatus ToStatus { get; init; }
    public DateTime TransitionedAt { get; init; }
    public string? Reason { get; init; }
}
