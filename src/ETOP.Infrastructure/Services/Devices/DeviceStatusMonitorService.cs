using ETOP.Application.Common.Interfaces;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Devices;

/// <summary>
/// Safety net for devices that are Online but have never been seen
/// (LastSeenAt == null). Devices with LastSeenAt are handled exclusively by
/// DeviceOfflineDetector (ETOP.Alerting), which also publishes offline alerts —
/// Infrastructure must not race it or alerts would be skipped.
/// Thresholds are kept in sync with DeviceOfflineDetector.
/// </summary>
public class DeviceStatusMonitorService : BackgroundService, IDeviceStatusMonitor
{
    internal static readonly TimeSpan OfflineThresholdWithAdapter = TimeSpan.FromMinutes(30);
    internal static readonly TimeSpan OfflineThresholdNoAdapter = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan NeverSeenGracePeriod = TimeSpan.FromMinutes(5);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DeviceStatusMonitorService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(1);

    public DeviceStatusMonitorService(
        IServiceScopeFactory scopeFactory,
        ILogger<DeviceStatusMonitorService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Device Status Monitor Service started. Threshold with adapter: {ThresholdAdapter}, Threshold without: {ThresholdNoAdapter}, Never-seen grace: {Grace}",
            OfflineThresholdWithAdapter, OfflineThresholdNoAdapter, NeverSeenGracePeriod);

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

        var now = DateTime.UtcNow;
        var createdCutoff = now - NeverSeenGracePeriod;

        // Only devices that have never been seen. Devices with LastSeenAt are
        // owned by DeviceOfflineDetector so offline alerts are always published.
        var devicesToMarkOffline = await context.Set<Device>()
            .Where(d => d.Status == DeviceStatus.Online &&
                        d.LastSeenAt == null &&
                        d.CreatedAt < createdCutoff)
            .ToListAsync(cancellationToken);

        if (devicesToMarkOffline.Count == 0)
            return;

        foreach (var device in devicesToMarkOffline)
        {
            _logger.LogWarning(
                "Device {DeviceId} ({DeviceName}) marked Offline — Online but never seen (registered before {Cutoff})",
                device.Id, device.DeviceName, createdCutoff);

            device.SetStatus(DeviceStatus.Offline);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
