using ETOP.Application.Common.Interfaces;
using ETOP.Application.Common.Models;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ETOP.Alerting.Services;

public class DeviceOfflineDetector : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IDateTime _clock;
    private readonly ILogger<DeviceOfflineDetector> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromSeconds(60);
    // Shared thresholds — must stay in sync with DeviceStatusMonitorService.
    // Idle poll interval is 900s (15 min), so adapter-managed devices need
    // a threshold above that to avoid false offline on a single missed poll.
    private readonly TimeSpan _offlineThresholdWithAdapter = TimeSpan.FromMinutes(30);
    private readonly TimeSpan _offlineThresholdNoAdapter = TimeSpan.FromMinutes(5);

    public DeviceOfflineDetector(
        IServiceScopeFactory scopeFactory,
        IDateTime clock,
        ILogger<DeviceOfflineDetector> logger)
    {
        _scopeFactory = scopeFactory;
        _clock = clock;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("DeviceOfflineDetector started. Check interval: {Interval}, Threshold with adapter: {ThresholdAdapter}, Threshold without: {ThresholdNoAdapter}",
            _checkInterval, _offlineThresholdWithAdapter, _offlineThresholdNoAdapter);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckOfflineDevicesAsync(stoppingToken);
                await Task.Delay(_checkInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking offline devices");
                await Task.Delay(_checkInterval, stoppingToken);
            }
        }

        _logger.LogInformation("DeviceOfflineDetector stopped");
    }

    private async Task CheckOfflineDevicesAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var publisher = scope.ServiceProvider.GetRequiredService<IMediator>();

        var now = _clock.UtcNow;

        // Get devices with AdapterId (managed by poller) - use longer threshold
        var devicesWithAdapter = await context.Set<Device>()
            .Where(d => d.Status == DeviceStatus.Online &&
                        !string.IsNullOrEmpty(d.AdapterId) &&
                        d.LastSeenAt != null &&
                        d.LastSeenAt < now - _offlineThresholdWithAdapter)
            .ToListAsync(cancellationToken);

        // Get devices without AdapterId (not managed by poller) - use shorter threshold
        var devicesWithoutAdapter = await context.Set<Device>()
            .Where(d => d.Status == DeviceStatus.Online &&
                        string.IsNullOrEmpty(d.AdapterId) &&
                        d.LastSeenAt != null &&
                        d.LastSeenAt < now - _offlineThresholdNoAdapter)
            .ToListAsync(cancellationToken);

        var offlineDevices = devicesWithAdapter.Concat(devicesWithoutAdapter).ToList();

        foreach (var device in offlineDevices)
        {
            var threshold = string.IsNullOrEmpty(device.AdapterId) ? _offlineThresholdNoAdapter : _offlineThresholdWithAdapter;
            var offlineDuration = now - (device.LastSeenAt ?? now);

            _logger.LogWarning(
                "Device {DeviceId} ({DeviceName}) detected offline. Last seen: {LastSeenAt}, Duration: {Duration}, Threshold: {Threshold}",
                device.Id, device.DeviceName, device.LastSeenAt, offlineDuration, threshold);

            device.SetStatus(DeviceStatus.Offline);
            await context.SaveChangesAsync(cancellationToken);

            try
            {
                var evt = new Events.DeviceOfflineDetectedEvent(
                    device.TenantId,
                    device.Id,
                    device.LastSeenAt ?? now,
                    offlineDuration);

                await publisher.Publish(new DomainEventNotification<Events.DeviceOfflineDetectedEvent>(evt), cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to publish offline event for device {DeviceId} ({DeviceName}). Status was already set to Offline.",
                    device.Id, device.DeviceName);
            }
        }

        if (offlineDevices.Count > 0)
        {
            _logger.LogInformation("Detected {Count} offline devices", offlineDevices.Count);
        }
    }
}
