using ETOP.Application.Common.Interfaces;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Devices;

public class DeviceStatusMonitorService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DeviceStatusMonitorService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(1);
    private readonly TimeSpan _offlineThreshold = TimeSpan.FromMinutes(16);

    public DeviceStatusMonitorService(
        IServiceScopeFactory scopeFactory,
        ILogger<DeviceStatusMonitorService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Device Status Monitor Service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckDeviceStatusesAsync(stoppingToken);
                await Task.Delay(_checkInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while monitoring device statuses.");
                await Task.Delay(_checkInterval, stoppingToken);
            }
        }
        
        _logger.LogInformation("Device Status Monitor Service stopped.");
    }

    private async Task CheckDeviceStatusesAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        var cutoffTime = DateTime.UtcNow.Subtract(_offlineThreshold);

        var devicesToMarkOffline = await context.Set<Device>()
            .Where(d => d.Status == DeviceStatus.Online && (d.LastTelemetryAt == null || d.LastTelemetryAt < cutoffTime))
            .ToListAsync(cancellationToken);

        if (devicesToMarkOffline.Count > 0)
        {
            foreach (var device in devicesToMarkOffline)
            {
                device.SetStatus(DeviceStatus.Offline);
                _logger.LogInformation("Device {DeviceId} marked as Offline due to inactivity.", device.Id);
            }

            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
