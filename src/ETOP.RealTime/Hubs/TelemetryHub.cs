using System.Security.Claims;
using ETOP.Application.RealTime.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace ETOP.RealTime.Hubs;

[Authorize]
public class TelemetryHub : Hub
{
    private readonly IDeviceAccessValidator _accessValidator;
    private readonly ILogger<TelemetryHub> _logger;

    public TelemetryHub(IDeviceAccessValidator accessValidator, ILogger<TelemetryHub> logger)
    {
        _accessValidator = accessValidator;
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        var tenantId = GetTenantId();
        var userId = GetUserId();

        _logger.LogInformation(
            "SignalR ClientConnected: ConnectionId={ConnectionId}, TenantId={TenantId}, UserId={UserId}",
            Context.ConnectionId, tenantId, userId);

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var tenantId = GetTenantId();
        var userId = GetUserId();

        _logger.LogInformation(
            "SignalR ClientDisconnected: ConnectionId={ConnectionId}, TenantId={TenantId}, UserId={UserId}, Error={Error}",
            Context.ConnectionId, tenantId, userId, exception?.Message);

        await base.OnDisconnectedAsync(exception);
    }

    public async Task SubscribeDevice(Guid deviceId)
    {
        var tenantId = GetTenantId();
        var userId = GetUserId();

        if (tenantId == Guid.Empty)
        {
            _logger.LogWarning(
                "UnauthorizedSubscription: No tenant claim. ConnectionId={ConnectionId}, UserId={UserId}, DeviceId={deviceId}",
                Context.ConnectionId, userId, deviceId);
            throw new UnauthorizedAccessException("Missing tenant claim in JWT.");
        }

        var hasAccess = await _accessValidator.ValidateAccessAsync(tenantId, deviceId, Context.ConnectionAborted);
        if (!hasAccess)
        {
            _logger.LogWarning(
                "UnauthorizedSubscription: Access denied. ConnectionId={ConnectionId}, TenantId={TenantId}, UserId={UserId}, DeviceId={DeviceId}",
                Context.ConnectionId, tenantId, userId, deviceId);
            throw new UnauthorizedAccessException(
                $"Access denied: Device {deviceId} does not belong to tenant {tenantId}.");
        }

        var groupName = GetDeviceGroupName(tenantId, deviceId);
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName, Context.ConnectionAborted);

        _logger.LogInformation(
            "DeviceSubscribed: ConnectionId={ConnectionId}, TenantId={TenantId}, UserId={UserId}, DeviceId={DeviceId}, Group={Group}",
            Context.ConnectionId, tenantId, userId, deviceId, groupName);
    }

    public async Task UnsubscribeDevice(Guid deviceId)
    {
        var tenantId = GetTenantId();
        var userId = GetUserId();

        var groupName = GetDeviceGroupName(tenantId, deviceId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName, Context.ConnectionAborted);

        _logger.LogInformation(
            "DeviceUnsubscribed: ConnectionId={ConnectionId}, TenantId={TenantId}, UserId={UserId}, DeviceId={DeviceId}",
            Context.ConnectionId, tenantId, userId, deviceId);
    }

    private Guid GetTenantId()
    {
        var claim = Context.User?.FindFirst("tenant_id");
        return claim is not null ? Guid.Parse(claim.Value) : Guid.Empty;
    }

    private Guid GetUserId()
    {
        var claim = Context.User?.FindFirst(ClaimTypes.NameIdentifier);
        return claim is not null ? Guid.Parse(claim.Value) : Guid.Empty;
    }

    internal static string GetDeviceGroupName(Guid tenantId, Guid deviceId)
    {
        return $"tenant-{tenantId}-device-{deviceId}";
    }
}
