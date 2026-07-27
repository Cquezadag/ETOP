using ETOP.Application.Common.Interfaces;
using ETOP.Application.RealTime.Interfaces;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ETOP.RealTime.Services;

public class DeviceAccessValidator : IDeviceAccessValidator
{
    private readonly IApplicationDbContext _context;
    private readonly ILogger<DeviceAccessValidator> _logger;

    public DeviceAccessValidator(IApplicationDbContext context, ILogger<DeviceAccessValidator> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<bool> ValidateAccessAsync(Guid tenantId, Guid deviceId, CancellationToken cancellationToken = default)
    {
        var device = await _context.Set<Device>()
            .FirstOrDefaultAsync(d => d.Id == deviceId, cancellationToken);

        if (device == null)
        {
            _logger.LogWarning("DeviceAccessValidator: Device {DeviceId} not found", deviceId);
            return false;
        }

        var belongs = device.TenantId == tenantId;
        if (!belongs)
        {
            _logger.LogWarning(
                "DeviceAccessValidator: Access denied. Device {DeviceId} belongs to Tenant {DeviceTenantId}, requested by Tenant {RequestedTenantId}",
                deviceId, device.TenantId, tenantId);
        }

        return belongs;
    }
}
