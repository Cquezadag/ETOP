using System.Collections.Concurrent;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Enums;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Devices;

public class AdapterLifecycleManager : ILifecycleManager
{
    private readonly ConcurrentDictionary<string, LifecycleState> _adapterStates = new();
    private readonly IAdapterDiagnostics _diagnostics;
    private readonly ILogger<AdapterLifecycleManager> _logger;

    private static readonly Dictionary<AdapterStatus, HashSet<AdapterStatus>> ValidTransitions = new()
    {
        [AdapterStatus.Discovered] = new() { AdapterStatus.Registered },
        [AdapterStatus.Registered] = new() { AdapterStatus.Initializing, AdapterStatus.Disabled },
        [AdapterStatus.Initializing] = new() { AdapterStatus.Connected, AdapterStatus.Error, AdapterStatus.Disabled },
        [AdapterStatus.Connected] = new() { AdapterStatus.Active, AdapterStatus.Error, AdapterStatus.Disabled },
        [AdapterStatus.Active] = new() { AdapterStatus.Degraded, AdapterStatus.Disabled, AdapterStatus.Error, AdapterStatus.Disconnected },
        [AdapterStatus.Degraded] = new() { AdapterStatus.Active, AdapterStatus.Disabled, AdapterStatus.Error, AdapterStatus.Disconnected },
        [AdapterStatus.Disabled] = new() { AdapterStatus.Registered, AdapterStatus.Discovered },
        [AdapterStatus.Disconnected] = new() { AdapterStatus.Connected, AdapterStatus.Disabled, AdapterStatus.Error },
        [AdapterStatus.Error] = new() { AdapterStatus.Registered, AdapterStatus.Disabled, AdapterStatus.Disconnected }
    };

    public AdapterLifecycleManager(IAdapterDiagnostics diagnostics, ILogger<AdapterLifecycleManager> logger)
    {
        _diagnostics = diagnostics;
        _logger = logger;
    }

    public Task RegisterAdapterAsync(string adapterId, AdapterStatus initialStatus, CancellationToken cancellationToken = default)
    {
        var state = new LifecycleState
        {
            CurrentStatus = initialStatus,
            Transitions = new List<LifecycleTransition>()
        };

        _adapterStates.AddOrUpdate(adapterId, state, (_, _) => state);

        _logger.LogInformation("Registered adapter {AdapterId} with initial status {Status}",
            adapterId, initialStatus);

        return Task.CompletedTask;
    }

    public Task UnregisterAdapterAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        _adapterStates.TryRemove(adapterId, out _);
        _logger.LogInformation("Unregistered adapter {AdapterId}", adapterId);
        return Task.CompletedTask;
    }

    public Task<LifecycleTransitionResult> TransitionAsync(string adapterId, AdapterStatus targetStatus, CancellationToken cancellationToken = default)
    {
        if (!_adapterStates.TryGetValue(adapterId, out var state))
        {
            return Task.FromResult(new LifecycleTransitionResult
            {
                Success = false,
                AdapterId = adapterId,
                ToStatus = targetStatus,
                ErrorMessage = $"Adapter {adapterId} not registered in lifecycle manager"
            });
        }

        var currentStatus = state.CurrentStatus;

        if (!ValidTransitions.TryGetValue(currentStatus, out var validTargets) || !validTargets.Contains(targetStatus))
        {
            var errorMessage = $"Invalid transition from {currentStatus} to {targetStatus}";
            _logger.LogWarning("Invalid lifecycle transition for {AdapterId}: {Error}",
                adapterId, errorMessage);

            return Task.FromResult(new LifecycleTransitionResult
            {
                Success = false,
                AdapterId = adapterId,
                FromStatus = currentStatus,
                ToStatus = targetStatus,
                ErrorMessage = errorMessage
            });
        }

        var transition = new LifecycleTransition
        {
            AdapterId = adapterId,
            FromStatus = currentStatus,
            ToStatus = targetStatus,
            TransitionedAt = DateTime.UtcNow
        };

        state.CurrentStatus = targetStatus;
        state.Transitions.Add(transition);

        _logger.LogInformation("Adapter {AdapterId} transitioned from {From} to {To}",
            adapterId, currentStatus, targetStatus);

        return Task.FromResult(new LifecycleTransitionResult
        {
            Success = true,
            AdapterId = adapterId,
            FromStatus = currentStatus,
            ToStatus = targetStatus,
            TransitionedAt = DateTime.UtcNow
        });
    }

    public Task<AdapterStatus> GetCurrentStatusAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        if (_adapterStates.TryGetValue(adapterId, out var state))
        {
            return Task.FromResult(state.CurrentStatus);
        }
        return Task.FromResult(AdapterStatus.Discovered);
    }

    public Task<IReadOnlyList<LifecycleTransition>> GetTransitionHistoryAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        if (_adapterStates.TryGetValue(adapterId, out var state))
        {
            return Task.FromResult<IReadOnlyList<LifecycleTransition>>(state.Transitions.ToList());
        }
        return Task.FromResult<IReadOnlyList<LifecycleTransition>>(Array.Empty<LifecycleTransition>());
    }

    private class LifecycleState
    {
        public AdapterStatus CurrentStatus { get; set; }
        public List<LifecycleTransition> Transitions { get; init; } = new();
    }
}
