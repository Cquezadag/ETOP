using ETOP.Application.Common.Interfaces;
using ETOP.Application.Telemetry;
using ETOP.Application.Incidents;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Incidents.Entities;
using ETOP.Domain.Incidents.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ETOP.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardQueryService _dashboardQueryService;
    private readonly IIncidentService _incidentService;
    private readonly ICurrentUserService _currentUser;
    private readonly IApplicationDbContext _context;

    public DashboardController(
        IDashboardQueryService dashboardQueryService,
        IIncidentService incidentService,
        ICurrentUserService currentUser,
        IApplicationDbContext context)
    {
        _dashboardQueryService = dashboardQueryService;
        _incidentService = incidentService;
        _currentUser = currentUser;
        _context = context;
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

    [HttpGet("activity")]
    public async Task<ActionResult<IReadOnlyList<HourlyActivityDto>>> GetHourlyActivity(
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var twentyFourHoursAgo = now.AddHours(-24);

        var commands = await _context.Set<Command>()
            .Where(c => c.SentAt >= twentyFourHoursAgo)
            .GroupBy(c => new { Hour = c.SentAt.Hour, Date = c.SentAt.Date })
            .Select(g => new { g.Key.Hour, g.Key.Date, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var hourlyData = new List<HourlyActivityDto>();
        for (var i = 23; i >= 0; i--)
        {
            var targetTime = now.AddHours(-i);
            var hour = targetTime.Hour;
            var date = targetTime.Date;
            var count = commands.Where(c => c.Hour == hour && c.Date == date).Sum(c => c.Count);
            hourlyData.Add(new HourlyActivityDto
            {
                Hour = $"{hour:D2}:00",
                Count = count
            });
        }

        return Ok(hourlyData);
    }
}

public class HourlyActivityDto
{
    public string Hour { get; set; } = string.Empty;
    public int Count { get; set; }
}
