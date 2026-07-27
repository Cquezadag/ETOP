using ETOP.Application.Alerting;
using ETOP.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ETOP.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class AlertsController : ControllerBase
{
    private readonly IAlertService _alertService;
    private readonly ICurrentUserService _currentUser;

    public AlertsController(IAlertService alertService, ICurrentUserService currentUser)
    {
        _alertService = alertService;
        _currentUser = currentUser;
    }

    private Guid GetTenantId() => _currentUser.TenantId ?? throw new UnauthorizedAccessException("Tenant not found in token");

    [HttpGet]
    public async Task<IActionResult> GetActiveAlerts(CancellationToken cancellationToken = default)
    {
        var alerts = await _alertService.GetActiveAlertsAsync(GetTenantId(), cancellationToken);
        return Ok(alerts);
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetAlertStats(CancellationToken cancellationToken = default)
    {
        var stats = await _alertService.GetAlertStatsAsync(GetTenantId(), cancellationToken);
        return Ok(stats);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetAlert(Guid id, CancellationToken cancellationToken = default)
    {
        var alert = await _alertService.GetAlertAsync(GetTenantId(), id, cancellationToken);
        if (alert == null) return NotFound();
        return Ok(alert);
    }

    [HttpGet("device/{deviceId:guid}")]
    public async Task<IActionResult> GetAlertsByDevice(Guid deviceId, CancellationToken cancellationToken = default)
    {
        var alerts = await _alertService.GetAlertsByDeviceAsync(GetTenantId(), deviceId, cancellationToken);
        return Ok(alerts);
    }

    [HttpPut("{id:guid}/acknowledge")]
    public async Task<IActionResult> AcknowledgeAlert(Guid id, CancellationToken cancellationToken = default)
    {
        await _alertService.AcknowledgeAlertAsync(GetTenantId(), id, cancellationToken);
        return Ok();
    }

    [HttpPut("{id:guid}/resolve")]
    public async Task<IActionResult> ResolveAlert(Guid id, [FromBody] ResolveAlertRequest? request = null, CancellationToken cancellationToken = default)
    {
        await _alertService.ResolveAlertAsync(GetTenantId(), id, request?.Resolution, cancellationToken);
        return Ok();
    }
}

public class ResolveAlertRequest
{
    public string? Resolution { get; set; }
}
