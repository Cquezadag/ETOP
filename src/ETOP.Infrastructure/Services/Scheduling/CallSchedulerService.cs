using ETOP.Application.Common.Interfaces;
using ETOP.Application.Devices.Ports;
using ETOP.Application.Scheduling;
using ETOP.Domain.Devices.ValueObjects;
using ETOP.Domain.Scheduling.Entities;
using ETOP.Infrastructure.Recordings;
using ETOP.Infrastructure.Services.Telemetry;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Scheduling;

public class CallSchedulerService : BackgroundService, ICallSchedulerService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CallSchedulerService> _logger;
    private readonly Dictionary<Guid, CallSessionState> _activeSessions = new();
    private readonly ICallRecordingService _recordingService;

    public CallSchedulerService(
        IServiceScopeFactory scopeFactory,
        ILogger<CallSchedulerService> logger,
        ICallRecordingService recordingService)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _recordingService = recordingService;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Call Scheduler Service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessSchedulesAsync(stoppingToken);
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in call scheduler loop");
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
        }
    }

    private async Task ProcessSchedulesAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var adapterHost = scope.ServiceProvider.GetRequiredService<IAdapterHost>();

        var now = DateTime.UtcNow;
        var currentDayOfWeek = now.DayOfWeek;
        var currentDayAbbr = currentDayOfWeek.ToString()[..3];
        var currentTime = TimeOnly.FromDateTime(now);

        List<ScheduledCall> schedules;
        try
        {
            schedules = await context.Set<ScheduledCall>()
                .Where(s => s.IsEnabled)
                .ToListAsync(ct);
            _logger.LogInformation("Scheduler tick: {Day} {Time}, {Count} active schedules", currentDayAbbr, currentTime, schedules.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Schedule {Id}: Failed to query schedules", ex.Message);
            return;
        }

        foreach (var schedule in schedules)
        {
            if (schedule.EndDate < now.Date)
            {
                schedule.IsEnabled = false;
                _logger.LogInformation("Schedule {Id} expired, disabling", schedule.Id);
                await context.SaveChangesAsync(ct);
                continue;
            }

            if (schedule.StartDate > now.Date)
            {
                _logger.LogDebug("Schedule {Id}: Not started yet (Start={Start})", schedule.Id, schedule.StartDate);
                continue;
            }

            var activeDays = schedule.ActiveDays.Split(',', StringSplitOptions.RemoveEmptyEntries);
            if (!activeDays.Contains(currentDayAbbr, StringComparer.OrdinalIgnoreCase))
            {
                _logger.LogDebug("Schedule {Id}: Day {Day} not in active days [{Days}]", schedule.Id, currentDayAbbr, schedule.ActiveDays);
                continue;
            }

            if (!string.IsNullOrEmpty(schedule.DayStartTime) && !string.IsNullOrEmpty(schedule.DayEndTime))
            {
                if (TimeOnly.TryParse(schedule.DayStartTime, out var startTime) && TimeOnly.TryParse(schedule.DayEndTime, out var endTime))
                {
                    if (currentTime < startTime || currentTime > endTime)
                    {
                        _logger.LogDebug("Schedule {Id}: Time {Time} outside window {Start}-{End}", schedule.Id, currentTime, startTime, endTime);
                        continue;
                    }
                }
            }

            if (_activeSessions.TryGetValue(schedule.Id, out var session))
            {
                await HandleActiveSessionAsync(schedule, session, adapterHost, context, ct);
            }
            else
            {
                if (schedule.NextCallAt.HasValue && schedule.NextCallAt > now)
                {
                    _logger.LogDebug("Schedule {Id}: Resting until {Next}", schedule.Id, schedule.NextCallAt);
                    continue;
                }
                await StartNewCallAsync(schedule, adapterHost, context, ct);
            }
        }

        await context.SaveChangesAsync(ct);
    }

    private async Task StartNewCallAsync(
        ScheduledCall schedule,
        IAdapterHost adapterHost,
        IApplicationDbContext context,
        CancellationToken ct)
    {
        DeviceTelemetryPoller.CommandsInProgress[schedule.DeviceId] = 1;
        try
        {
            _logger.LogInformation(
                "Schedule {Id}: Starting call to {Number}",
                schedule.Id, schedule.PhoneNumber);

            var adapter = await adapterHost.GetAdapterInstanceAsync("isatphone-adapter", ct);
            if (adapter == null)
            {
                _logger.LogWarning("Adapter not found for schedule {Id}", schedule.Id);
                return;
            }

            var config = new AdapterConfiguration(
                "isatphone-adapter",
                schedule.TenantId,
                "COM7");

            var connection = await adapter.ConnectAsync(config, ct);
            var commandBytes = System.Text.Encoding.UTF8.GetBytes("ATH");
            await connection.SendAndReceiveAsync(commandBytes, TimeSpan.FromSeconds(5), ct);
            await Task.Delay(1000, ct);

            var dialNumber = $"ATD{schedule.PhoneNumber};";
            commandBytes = System.Text.Encoding.UTF8.GetBytes(dialNumber);
            var response = await connection.SendAndReceiveAsync(commandBytes, TimeSpan.FromSeconds(30), ct);
            var responseStr = System.Text.Encoding.UTF8.GetString(response);

            schedule.LastCallAt = DateTime.UtcNow;
            schedule.TotalCalls++;

            if (responseStr.Contains("NO CARRIER") || responseStr.Contains("BUSY") || responseStr.Contains("NO ANSWER"))
            {
                _logger.LogWarning("Schedule {Id}: Call failed ({Response}), scheduling retry after rest", schedule.Id, responseStr.Trim());
                schedule.NextCallAt = DateTime.UtcNow.AddSeconds(schedule.RestDurationSeconds);
            }
            else
            {
                _activeSessions[schedule.Id] = new CallSessionState
                {
                    StartedAt = DateTime.UtcNow,
                    State = CallState.Dialing
                };
                _logger.LogInformation(
                    "Schedule {Id}: Call initiated to {Number}",
                    schedule.Id, schedule.PhoneNumber);

                // Start recording on Asterisk
                try
                {
                    var recording = await _recordingService.StartRecordingAsync(
                        schedule.TenantId, schedule.DeviceId, schedule.PhoneNumber,
                        $"SIP/inmarsat-{schedule.PhoneNumber}", schedule.Id.ToString(), ct);
                    if (recording != null)
                    {
                        _activeSessions[schedule.Id].RecordingId = recording.Id;
                        _logger.LogInformation("Schedule {Id}: Recording started {RecId}", schedule.Id, recording.Id);
                    }
                }
                catch (Exception recEx)
                {
                    _logger.LogWarning(recEx, "Schedule {Id}: Failed to start recording (non-critical)", schedule.Id);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Schedule {Id}: Failed to initiate call", schedule.Id);
            schedule.NextCallAt = DateTime.UtcNow.AddSeconds(schedule.RestDurationSeconds);
        }
        finally
        {
            DeviceTelemetryPoller.CommandsInProgress.TryRemove(schedule.DeviceId, out _);
        }
    }

    private async Task HandleActiveSessionAsync(
        ScheduledCall schedule,
        CallSessionState session,
        IAdapterHost adapterHost,
        IApplicationDbContext context,
        CancellationToken ct)
    {
        var elapsed = (DateTime.UtcNow - session.StartedAt).TotalSeconds;

        switch (session.State)
        {
            case CallState.Dialing:
                if (elapsed > 35)
                {
                    session.State = CallState.Active;
                    session.ActiveSince = DateTime.UtcNow;
                    _logger.LogInformation("Schedule {Id}: Call assumed active", schedule.Id);
                }
                break;

            case CallState.Active:
                var callDuration = (DateTime.UtcNow - session.ActiveSince!.Value).TotalSeconds;
                if (callDuration >= schedule.CallDurationSeconds)
                {
                    _logger.LogInformation(
                        "Schedule {Id}: Call duration reached ({Duration}s), hanging up",
                        schedule.Id, schedule.CallDurationSeconds);

                    await HangUpCallAsync(adapterHost, schedule, ct);

                    var totalMinutes = (int)(callDuration / 60);
                    schedule.TotalCallMinutes += totalMinutes;
                    schedule.NextCallAt = DateTime.UtcNow.AddSeconds(schedule.RestDurationSeconds);

                    _activeSessions.Remove(schedule.Id);

                    _logger.LogInformation(
                        "Schedule {Id}: Next call at {Next}",
                        schedule.Id, schedule.NextCallAt);
                }
                break;
        }
    }

    private async Task HangUpCallAsync(
        IAdapterHost adapterHost,
        ScheduledCall schedule,
        CancellationToken ct)
    {
        DeviceTelemetryPoller.CommandsInProgress[schedule.DeviceId] = 1;
        try
        {
            // Stop recording on Asterisk
            try
            {
                await _recordingService.StopRecordingAsync($"SIP/inmarsat-{schedule.PhoneNumber}", ct);
                _logger.LogInformation("Schedule {Id}: Recording stopped", schedule.Id);
            }
            catch (Exception recEx)
            {
                _logger.LogWarning(recEx, "Schedule {Id}: Failed to stop recording (non-critical)", schedule.Id);
            }

            var adapter = await adapterHost.GetAdapterInstanceAsync("isatphone-adapter", ct);
            if (adapter == null) return;

            var config = new AdapterConfiguration(
                "isatphone-adapter",
                schedule.TenantId,
                "COM7");

            var connection = await adapter.ConnectAsync(config, ct);
            var commandBytes = System.Text.Encoding.UTF8.GetBytes("ATH");
            await connection.SendAndReceiveAsync(commandBytes, TimeSpan.FromSeconds(5), ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Schedule {Id}: Failed to hang up", schedule.Id);
        }
        finally
        {
            DeviceTelemetryPoller.CommandsInProgress.TryRemove(schedule.DeviceId, out _);
        }
    }
}

internal class CallSessionState
{
    public DateTime StartedAt { get; set; }
    public CallState State { get; set; }
    public DateTime? ActiveSince { get; set; }
    public Guid? RecordingId { get; set; }
}

internal enum CallState
{
    Dialing,
    Active,
    Resting
}
