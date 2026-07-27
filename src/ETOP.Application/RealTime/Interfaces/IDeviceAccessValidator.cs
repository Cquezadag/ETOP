namespace ETOP.Application.RealTime.Interfaces;

public interface IDeviceAccessValidator
{
    Task<bool> ValidateAccessAsync(Guid tenantId, Guid deviceId, CancellationToken cancellationToken = default);
}
