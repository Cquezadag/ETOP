using ETOP.Application.Common.Interfaces;
using ETOP.Application.Devices.DTOs;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Enums;
using ETOP.Domain.Incidents.Entities;
using ETOP.Domain.Incidents.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.Devices.Queries.GetDeviceById;

public class GetDeviceByIdQueryHandler : IRequestHandler<GetDeviceByIdQuery, DeviceDetailsPageDto?>
{
    private readonly IApplicationDbContext _context;

    public GetDeviceByIdQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DeviceDetailsPageDto?> Handle(GetDeviceByIdQuery request, CancellationToken cancellationToken)
    {
        var query = _context.Set<Device>().AsQueryable();

        if (request.TenantId.HasValue)
        {
            query = query.Where(d => d.TenantId == request.TenantId.Value);
        }

        var device = await query.FirstOrDefaultAsync(d => d.Id == request.DeviceId, cancellationToken);

        if (device is null)
            return null;

        var twentyFourHoursAgo = DateTime.UtcNow.AddHours(-24);

        var recentTelemetry = await _context.Set<TelemetryStream>()
            .Where(t => t.DeviceId == request.DeviceId)
            .OrderByDescending(t => t.Timestamp)
            .Take(50)
            .ToListAsync(cancellationToken);

        var recentCommands = await _context.Set<Command>()
            .Where(c => c.DeviceId == request.DeviceId)
            .OrderByDescending(c => c.SentAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        var activeIncidents = await _context.Set<Incident>()
            .Where(i => i.DeviceId == request.DeviceId && i.Status != IncidentStatus.Closed)
            .OrderByDescending(i => i.CreatedAt)
            .Take(10)
            .ToListAsync(cancellationToken);

        var totalCommands = await _context.Set<Command>()
            .CountAsync(c => c.DeviceId == request.DeviceId, cancellationToken);

        var commandsLast24h = await _context.Set<Command>()
            .CountAsync(c => c.DeviceId == request.DeviceId && c.SentAt >= twentyFourHoursAgo, cancellationToken);

        var successfulCommands = await _context.Set<Command>()
            .CountAsync(c => c.DeviceId == request.DeviceId && c.Status == CommandStatus.Completed, cancellationToken);

        var failedCommands = await _context.Set<Command>()
            .CountAsync(c => c.DeviceId == request.DeviceId && (c.Status == CommandStatus.Failed || c.Status == CommandStatus.TimedOut), cancellationToken);

        var totalTelemetryPoints = await _context.Set<TelemetryStream>()
            .CountAsync(t => t.DeviceId == request.DeviceId, cancellationToken);

        var telemetryPointsLast24h = await _context.Set<TelemetryStream>()
            .CountAsync(t => t.DeviceId == request.DeviceId && t.Timestamp >= twentyFourHoursAgo, cancellationToken);

        var activeIncidentCount = activeIncidents.Count;

        return new DeviceDetailsPageDto
        {
            Device = device.ToDetailDto(),
            RecentTelemetry = recentTelemetry.Select(t => t.ToDto()).ToList(),
            RecentCommands = recentCommands.Select(c => c.ToDto()).ToList(),
            ActiveIncidents = activeIncidents.Select(i => i.ToDto()).ToList(),
            Stats = new DeviceSummaryStatsDto
            {
                TotalCommands = totalCommands,
                CommandsLast24h = commandsLast24h,
                SuccessfulCommands = successfulCommands,
                FailedCommands = failedCommands,
                TotalTelemetryPoints = totalTelemetryPoints,
                TelemetryPointsLast24h = telemetryPointsLast24h,
                ActiveIncidents = activeIncidentCount,
                LastTelemetryAt = device.LastTelemetryAt,
                LastCommandAt = device.LastCommandAt
            }
        };
    }
}
