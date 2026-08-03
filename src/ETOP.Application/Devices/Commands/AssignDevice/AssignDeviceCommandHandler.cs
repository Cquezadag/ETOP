using ETOP.Application.Common.Interfaces;
using ETOP.Domain.Devices.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.Devices.Commands.AssignDevice;

public class AssignDeviceCommandHandler : IRequestHandler<AssignDeviceCommand, bool>
{
    private readonly IApplicationDbContext _context;

    public AssignDeviceCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(AssignDeviceCommand request, CancellationToken cancellationToken)
    {
        var device = await _context.Set<Device>()
            .FirstOrDefaultAsync(d => d.Id == request.DeviceId, cancellationToken);

        if (device == null)
            return false;

        device.AssignToTenant(request.TargetTenantId);

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
