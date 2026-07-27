using ETOP.Application.Common.Interfaces;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.Devices.Commands.RegisterDevice;

public class RegisterDeviceCommandHandler : IRequestHandler<RegisterDeviceCommand, Guid>
{
    private readonly IApplicationDbContext _context;

    public RegisterDeviceCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(RegisterDeviceCommand request, CancellationToken cancellationToken)
    {
        var devices = _context.Set<Device>();

        if (await devices.AnyAsync(d => d.SerialNumber == request.SerialNumber && d.TenantId == request.TenantId, cancellationToken))
            throw new InvalidOperationException($"Device with serial number '{request.SerialNumber}' already exists for this tenant.");

        var device = new Device(
            request.TenantId,
            request.DeviceName,
            request.SerialNumber,
            request.Model,
            request.FirmwareVersion,
            request.Manufacturer,
            DeviceStatus.Offline,
            request.DeviceTypeId,
            description: request.Description,
            location: request.Location);

        devices.Add(device);
        await _context.SaveChangesAsync(cancellationToken);

        return device.Id;
    }
}
