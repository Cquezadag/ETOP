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
        var device = await _context.Set<Device>()
            .FirstOrDefaultAsync(d => d.Id == request.DeviceId && d.TenantId == request.TenantId, cancellationToken);

        if (device == null)
            return false;

        device.UpdateInfo(request.DeviceName, request.Description, request.Location);
        device.UpdateDetails(request.Model, request.Manufacturer, request.SerialNumber, request.DeviceTypeId);

        if (Enum.TryParse<DeviceStatus>(request.Status, out var newStatus))
        {
            device.SetStatus(newStatus);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
