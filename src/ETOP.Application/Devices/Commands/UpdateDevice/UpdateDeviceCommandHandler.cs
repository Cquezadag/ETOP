using ETOP.Application.Common.Interfaces;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.Devices.Commands.UpdateDevice;

public class UpdateDeviceCommandHandler : IRequestHandler<UpdateDeviceCommand, bool>
{
    private readonly IApplicationDbContext _context;

    public UpdateDeviceCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(UpdateDeviceCommand request, CancellationToken cancellationToken)
    {
        var query = _context.Set<Device>().AsQueryable();

        if (request.TenantId.HasValue)
        {
            query = query.Where(d => d.TenantId == request.TenantId.Value);
        }

        var device = await query.FirstOrDefaultAsync(d => d.Id == request.DeviceId, cancellationToken);

        if (device == null)
            return false;

        device.UpdateInfo(request.DeviceName, request.Description, request.Location);
        device.UpdateDetails(request.Model, request.Manufacturer, request.SerialNumber, request.DeviceTypeId);



        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
