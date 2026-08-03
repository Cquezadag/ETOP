using ETOP.Application.Common.Interfaces;
using ETOP.Application.Telemetry;
using ETOP.Application.Incidents;
using ETOP.Domain.Incidents.Entities;
using ETOP.Domain.Incidents.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ETOP.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardQueryService _dashboardQueryService;
    private readonly IIncidentService _incidentService;
    private readonly ICurrentUserService _currentUser;

    public DashboardController(
        IDashboardQueryService dashboardQueryService,
        IIncidentService incidentService,
        ICurrentUserService currentUser)
    {
        _dashboardQueryService = dashboardQueryService;
        _incidentService = incidentService;
        _currentUser = currentUser;
    }

    private Guid GetTenantId() => _currentUser.TenantId ?? throw new UnauthorizedAccessException("Tenant not found in token");

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(
        CancellationToken cancellationToken = default)
    {
        Guid? tenantId = User.IsInRole("Admin") || User.HasClaim("permission", "platform:admin") ? null : GetTenantId();
        var summary = await _dashboardQueryService.GetSummaryAsync(tenantId, cancellationToken);
        return Ok(summary);
    }

    [HttpGet("telemetry/{deviceId}")]
    public async Task<ActionResult<IReadOnlyList<TelemetrySummaryDto>>> GetTelemetrySummary(
        Guid deviceId,
        CancellationToken cancellationToken = default)
    {
        var summary = await _dashboardQueryService.GetTelemetrySummaryAsync(deviceId, cancellationToken);
        return Ok(summary);
    }

    [HttpGet("events")]
    public async Task<ActionResult<IReadOnlyList<RecentEventDto>>> GetRecentEvents(
        [FromQuery] int limit = 20,
        CancellationToken cancellationToken = default)
    {
        Guid? tenantId = User.IsInRole("Admin") || User.HasClaim("permission", "platform:admin") ? null : GetTenantId();
        var events = await _dashboardQueryService.GetRecentEventsAsync(tenantId, limit, cancellationToken);
        return Ok(events);
    }

    [HttpGet("incidents")]
    public async Task<ActionResult<IReadOnlyList<Incident>>> GetActiveIncidents(
        CancellationToken cancellationToken = default)
    {
        Guid? tenantId = User.IsInRole("Admin") || User.HasClaim("permission", "platform:admin") ? null : GetTenantId();
        var incidents = await _incidentService.GetActiveIncidentsAsync(tenantId, cancellationToken);
        return Ok(incidents);
    }
}
