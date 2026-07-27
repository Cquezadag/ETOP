using ETOP.Application.RealTime.DTOs;

namespace ETOP.Application.RealTime.Interfaces;

public interface ITelemetryBroadcaster
{
    Task BroadcastTelemetryAsync(TelemetryUpdateDto update, CancellationToken cancellationToken = default);
}
