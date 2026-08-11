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
    private readonly TimeSpan _offlineThreshold = TimeSpan.FromMinutes(16);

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
        _logger.LogInformation("DeviceOfflineDetector started. Check interval: {Interval}, Offline threshold: {Threshold}",
            _checkInterval, _offlineThreshold);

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

        var cutoff = _clock.UtcNow - _offlineThreshold;

        var offlineDevices = await context.Set<Device>()
            .Where(d => d.Status == DeviceStatus.Online &&
                        d.LastSeenAt != null &&
                        d.LastSeenAt < cutoff)
            .ToListAsync(cancellationToken);

        foreach (var device in offlineDevices)
        {
            var offlineDuration = _clock.UtcNow - (device.LastSeenAt ?? _clock.UtcNow);

            _logger.LogWarning(
                "Device {DeviceId} ({DeviceName}) detected offline. Last seen: {LastSeenAt}, Duration: {Duration}",
                device.Id, device.DeviceName, device.LastSeenAt, offlineDuration);

            var evt = new Events.DeviceOfflineDetectedEvent(
                device.TenantId,
                device.Id,
                device.LastSeenAt ?? _clock.UtcNow,
                offlineDuration);

            await publisher.Publish(new DomainEventNotification<Events.DeviceOfflineDetectedEvent>(evt), cancellationToken);
        }

        if (offlineDevices.Count > 0)
        {
            _logger.LogInformation("Detected {Count} offline devices", offlineDevices.Count);
        }
    }
}
