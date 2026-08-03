using ETOP.Application.Common.Interfaces;
using ETOP.Application.Devices.DTOs;
using ETOP.Domain.Devices.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.Devices.Queries.GetDevices;

public class GetDevicesQueryHandler : IRequestHandler<GetDevicesQuery, IReadOnlyList<DeviceDto>>
{
    private readonly IApplicationDbContext _context;

    public GetDevicesQueryHandler(IApplicationDbContext context)
    {
        _context = context;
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

        return await query
            .OrderBy(d => d.DeviceName)
            .Select(d => d.ToDto())
            .ToListAsync(cancellationToken);
    }
}
