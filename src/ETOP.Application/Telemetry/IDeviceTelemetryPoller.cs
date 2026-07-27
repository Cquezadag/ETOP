namespace ETOP.Application.Telemetry;

public interface IDeviceTelemetryPoller
{
    Task StartAsync(CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
}
