using ETOP.Application.Common.Interfaces;
using ETOP.Domain.Devices.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.Devices.Commands.DeleteDevice;

public class DeleteDeviceCommandHandler : IRequestHandler<DeleteDeviceCommand, bool>
{
    private readonly IApplicationDbContext _context;

    public DeleteDeviceCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DeleteDeviceCommand request, CancellationToken cancellationToken)
    {
        var query = _context.Set<Device>().AsQueryable();

        if (request.TenantId.HasValue)
        {
            query = query.Where(d => d.TenantId == request.TenantId.Value);
        }

        var device = await query.FirstOrDefaultAsync(d => d.Id == request.DeviceId, cancellationToken);

        if (device == null)
            return false;

        _context.Set<Device>().Remove(device);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
