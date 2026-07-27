using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Application.Devices.Ports;

public interface IAdapterHealthChecker
{
    Task<AdapterHealth> CheckHealthAsync(string adapterId, CancellationToken cancellationToken = default);
    Task StartMonitoringAsync(string adapterId, TimeSpan interval, CancellationToken cancellationToken = default);
    Task StopMonitoringAsync(string adapterId, CancellationToken cancellationToken = default);
}
