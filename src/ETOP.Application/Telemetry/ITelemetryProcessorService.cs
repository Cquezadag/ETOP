namespace ETOP.Application.Telemetry;

public interface ITelemetryProcessorService
{
    Task StartAsync(CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
}
