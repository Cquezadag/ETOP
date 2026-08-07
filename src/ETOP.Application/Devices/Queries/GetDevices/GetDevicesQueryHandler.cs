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

        foreach (var dto in dtos)
        {
            var lat = await _telemetryRepository.GetLatestAsync(dto.Id, "gps", "latitude", cancellationToken);
            var lon = await _telemetryRepository.GetLatestAsync(dto.Id, "gps", "longitude", cancellationToken);
            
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
