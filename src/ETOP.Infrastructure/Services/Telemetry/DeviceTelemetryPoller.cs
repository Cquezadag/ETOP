using System.Text;
using ETOP.Application.Common.Interfaces;
using ETOP.Application.Devices.Ports;
using ETOP.Application.Telemetry;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.ValueObjects;
using ETOP.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Telemetry;

public class DeviceTelemetryPoller : BackgroundService, IDeviceTelemetryPoller
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DeviceTelemetryPoller> _logger;
    private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(30);

    public DeviceTelemetryPoller(
        IServiceScopeFactory scopeFactory,
        ILogger<DeviceTelemetryPoller> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Device Telemetry Poller started. Interval: {Interval}", _pollInterval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PollAllDevicesAsync(stoppingToken);
                await Task.Delay(_pollInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in telemetry poller");
                await Task.Delay(_pollInterval, stoppingToken);
            }
        }

        _logger.LogInformation("Device Telemetry Poller stopped");
    }

    private async Task PollAllDevicesAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var adapterHost = scope.ServiceProvider.GetRequiredService<IAdapterHost>();
        var adapterRegistry = scope.ServiceProvider.GetRequiredService<IAdapterRegistry>();
        var telemetryRepo = scope.ServiceProvider.GetRequiredService<ITelemetryRepository>();

        var devices = await context.Set<Device>()
            .Where(d => d.Status == DeviceStatus.Online &&
                        !string.IsNullOrEmpty(d.AdapterId))
            .ToListAsync(cancellationToken);

        if (devices.Count == 0)
        {
            _logger.LogDebug("No online devices with adapters found");
            return;
        }

        _logger.LogDebug("Polling {Count} devices for telemetry", devices.Count);

        foreach (var device in devices)
        {
            try
            {
                await PollDeviceAsync(device, adapterHost, adapterRegistry, telemetryRepo, context, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to poll telemetry for device {DeviceId} ({DeviceName})",
                    device.Id, device.DeviceName);
            }
        }
    }

    private async Task PollDeviceAsync(
        Device device,
        IAdapterHost adapterHost,
        IAdapterRegistry adapterRegistry,
        ITelemetryRepository telemetryRepo,
        IApplicationDbContext context,
        CancellationToken cancellationToken)
    {
        var adapterId = device.AdapterId!;
        var adapterInstance = await adapterHost.GetAdapterInstanceAsync(adapterId, cancellationToken);
        if (adapterInstance == null)
        {
            _logger.LogDebug("Adapter {AdapterId} not running for device {DeviceId}", adapterId, device.Id);
            return;
        }

        var adapterRecord = await adapterRegistry.GetAdapterAsync(adapterId, cancellationToken);
        if (adapterRecord == null) return;

        var configuration = new AdapterConfiguration(
            adapterId,
            device.TenantId,
            adapterRecord.Configuration?.ProtocolEndpoint ?? string.Empty);

        var connection = await adapterInstance.ConnectAsync(configuration, cancellationToken);

        var timestamp = DateTime.UtcNow;
        var telemetryBatch = new List<TelemetryStream>();

        // CSQ - Signal Quality
        var csqResponse = await SendCommand(connection, "CSQ", cancellationToken);
        if (csqResponse != null && csqResponse.Contains("OK"))
        {
            var data = ExtractData(csqResponse);
            var csqParts = data.Split(':', StringSplitOptions.RemoveEmptyEntries);
            var valueStr = csqParts.Length > 1 ? csqParts[^1].Trim() : data.Trim();
            var parts = valueStr.Split(',', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 &&
                int.TryParse(parts[0].Trim(), out int rssi) &&
                int.TryParse(parts[1].Trim(), out int ber))
            {
                telemetryBatch.Add(new TelemetryStream(
                    device.Id, "signal-quality", "rssi", rssi, "dBm", timestamp, 0, 31));
                telemetryBatch.Add(new TelemetryStream(
                    device.Id, "signal-quality", "ber", ber, "%", timestamp, 0, 7));
            }
        }

        // CREG - Network Registration
        var cregResponse = await SendCommand(connection, "CREG", cancellationToken);
        if (cregResponse != null && cregResponse.Contains("OK"))
        {
            var data = ExtractData(cregResponse);
            var parts = data.Split(',', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 && int.TryParse(parts[1].Trim(), out int regStatus))
            {
                telemetryBatch.Add(new TelemetryStream(
                    device.Id, "network-registration", "registration-status", regStatus, "status", timestamp, 0, 5));
            }
        }

        // CPIN - SIM Status
        var cpinResponse = await SendCommand(connection, "CPIN", cancellationToken);
        if (cpinResponse != null && cpinResponse.Contains("OK"))
        {
            var data = ExtractData(cpinResponse);
            var simReady = data.Contains("READY") ? 1.0 : 0.0;
            telemetryBatch.Add(new TelemetryStream(
                device.Id, "sim-status", "sim-status", simReady, "status", timestamp, 0, 1));
        }

        if (telemetryBatch.Count > 0)
        {
            await telemetryRepo.SaveBatchAsync(telemetryBatch, cancellationToken);

            device.MarkTelemetryReceived();
            await context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Polled {Count} telemetry points from {DeviceName}: RSSI={Rssi}, Reg={Reg}, SIM={Sim}",
                telemetryBatch.Count,
                device.DeviceName,
                telemetryBatch.FirstOrDefault(t => t.MetricName == "rssi")?.Value,
                telemetryBatch.FirstOrDefault(t => t.MetricName == "registration-status")?.Value,
                telemetryBatch.FirstOrDefault(t => t.MetricName == "sim-status")?.Value);
        }
    }

    private static async Task<string?> SendCommand(IConnection connection, string command, CancellationToken cancellationToken)
    {
        var commandBytes = Encoding.UTF8.GetBytes(command);
        var responseBytes = await connection.SendAndReceiveAsync(commandBytes, cancellationToken: cancellationToken);
        return Encoding.UTF8.GetString(responseBytes);
    }

    private static string ExtractData(string response)
    {
        var lines = response.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var dataLines = lines.Where(l => !l.StartsWith("AT") && l != "OK" && l != "ERROR").ToList();
        return string.Join(",", dataLines);
    }
}
