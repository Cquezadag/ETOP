using ETOP.Application.Common.Interfaces;
using ETOP.Application.Devices.DTOs;
using ETOP.Application.Telemetry;
using ETOP.Domain.Devices.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.Devices.Queries.GetDevices;

public class GetDevicesQueryHandler : IRequestHandler<GetDevicesQuery, IReadOnlyList<DeviceDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ITelemetryRepository _telemetryRepository;

    public GetDevicesQueryHandler(IApplicationDbContext context, ITelemetryRepository telemetryRepository)
    {
        _context = context;
        _telemetryRepository = telemetryRepository;
    }

    public async Task<IReadOnlyList<DeviceDto>> Handle(GetDevicesQuery request, CancellationToken cancellationToken)
    {
        var query = _context.Set<Device>().AsQueryable();

        if (request.TenantId.HasValue)
        {
            query = query.Where(d => d.TenantId == request.TenantId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var search = request.SearchTerm.ToLower();
            query = query.Where(d =>
                d.DeviceName.ToLower().Contains(search) ||
                d.SerialNumber.ToLower().Contains(search) ||
                d.Manufacturer.ToLower().Contains(search) ||
                d.Model.ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            query = query.Where(d => d.Status.ToString() == request.Status);
        }

        if (!string.IsNullOrWhiteSpace(request.DeviceTypeId))
        {
            query = query.Where(d => d.DeviceTypeId == request.DeviceTypeId);
        }

        var dtos = await query
            .OrderBy(d => d.DeviceName)
            .Select(d => d.ToDto())
            .ToListAsync(cancellationToken);

        var deviceIds = dtos.Select(d => d.Id).ToList();
        var telemetry = await _telemetryRepository.GetLatestBatchForDevicesAsync(deviceIds, cancellationToken);
        
        foreach (var dto in dtos)
        {
            var deviceTelemetry = telemetry.Where(t => t.DeviceId == dto.Id && t.StreamName == "gps").ToList();
            var lat = deviceTelemetry.FirstOrDefault(t => t.MetricName == "latitude");
            var lon = deviceTelemetry.FirstOrDefault(t => t.MetricName == "longitude");
            if (lat != null && lon != null)
            {
                dto.Location = new GeoLocationDto
                {
                    Latitude = lat.Value,
                    Longitude = lon.Value
                };
            }
        }

        return dtos;
    }
}
