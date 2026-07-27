using ETOP.Application.RealTime.DTOs;
using ETOP.Application.RealTime.Interfaces;
using ETOP.RealTime.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace ETOP.RealTime.Services;

public class TelemetryBroadcaster : ITelemetryBroadcaster
{
    private readonly IHubContext<TelemetryHub> _hubContext;
    private readonly ILogger<TelemetryBroadcaster> _logger;

    public TelemetryBroadcaster(IHubContext<TelemetryHub> hubContext, ILogger<TelemetryBroadcaster> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task BroadcastTelemetryAsync(TelemetryUpdateDto update, CancellationToken cancellationToken = default)
    {
        var groupName = TelemetryHub.GetDeviceGroupName(update.TenantId, update.DeviceId);

        _logger.LogDebug(
            "Broadcasting telemetry: TenantId={TenantId}, DeviceId={DeviceId}, Group={Group}, Metrics={MetricCount}",
            update.TenantId, update.DeviceId, groupName, update.Metrics.Count);

        await _hubContext.Clients.Group(groupName).SendAsync(
            "TelemetryUpdate",
            update,
            cancellationToken);
    }
}
