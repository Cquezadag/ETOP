using ETOP.Application.Common.Interfaces;
using ETOP.Application.Scheduling;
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

    public CallSchedulerService(
        IServiceScopeFactory scopeFactory,
        ILogger<CallSchedulerService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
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
        var callService = scope.ServiceProvider.GetRequiredService<IAsteriskCallService>();
        var executionService = scope.ServiceProvider.GetRequiredService<IScheduledCallExecutionService>();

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
            _logger.LogError(ex, "Failed to query schedules");
            return;
        }

        // Safety: hang up any active calls for schedules that no longer exist or are disabled
        var activeScheduleIds = _activeSessions.Keys.ToList();
        foreach (var activeId in activeScheduleIds)
        {
            if (!schedules.Any(s => s.Id == activeId))
            {
                if (_activeSessions.TryRemove(activeId, out var orphanSession))
                {
                    _logger.LogWarning("Schedule {Id}: Orphaned session found (schedule disabled/removed), hanging up", activeId);
                    try { await callService.ForceHangupActiveCallAsync(ct); } catch { /* best effort */ }
                }
            }
        }

        foreach (var schedule in schedules)
        {
            // Calculate the exact expiration moment
            DateTime expirationMoment;
            if (!string.IsNullOrEmpty(schedule.DayEndTime) && TimeOnly.TryParse(schedule.DayEndTime, out var endDayTime))
            {
                // Use EndDate + DayEndTime as the exact expiration
                expirationMoment = schedule.EndDate.Date.Add(endDayTime.ToTimeSpan());
            }
            else
            {
                // No DayEndTime: expire at end of EndDate day (23:59:59)
                expirationMoment = schedule.EndDate.Date.AddDays(1).AddSeconds(-1);
            }

            if (now >= expirationMoment)
            {
                // Before disabling: hang up any active call on this schedule
                if (_activeSessions.TryGetValue(schedule.Id, out var expiringSession))
                {
                    _logger.LogWarning("Schedule {Id}: Expired while call active, hanging up", schedule.Id);
                    try { await callService.ForceHangupActiveCallAsync(ct); } catch { /* best effort */ }
                    var expElapsed = (DateTime.UtcNow - expiringSession.StartedAt).TotalSeconds;
                    await FinalizeCallAsync(schedule, expiringSession, callService, executionService, expElapsed, ct);
                }
                schedule.IsEnabled = false;
                _logger.LogInformation("Schedule {Id} expired at {Expire} (EndDate {End}, DayEndTime {Time}), disabling", schedule.Id, expirationMoment, schedule.EndDate, schedule.DayEndTime);
                await context.SaveChangesAsync(ct);
                continue;
            }

            if (schedule.StartDate > now)
                continue;

            var activeDays = schedule.ActiveDays.Split(',', StringSplitOptions.RemoveEmptyEntries);
            if (!activeDays.Contains(currentDayAbbr, StringComparer.OrdinalIgnoreCase))
                continue;

            // Check if current time is outside the daily window
            var inTimeWindow = true;
            if (!string.IsNullOrEmpty(schedule.DayStartTime) && !string.IsNullOrEmpty(schedule.DayEndTime))
            {
                if (TimeOnly.TryParse(schedule.DayStartTime, out var startTime) && TimeOnly.TryParse(schedule.DayEndTime, out var endTime))
                {
                    // Handle wrap-around midnight: if endTime < startTime, the window crosses midnight
                    if (endTime > startTime)
                        inTimeWindow = currentTime >= startTime && currentTime <= endTime;
                    else
                        inTimeWindow = currentTime >= startTime || currentTime <= endTime;
                }
            }

            if (_activeSessions.TryGetValue(schedule.Id, out var session))
            {
                await HandleActiveSessionAsync(schedule, session, callService, executionService, ct);
            }
            else
            {
                // If a call is active but we have no session (e.g. after API restart),
                // adopt it if it matches this schedule's device
                if (callService.IsCallActive && callService.ActiveDeviceId == schedule.DeviceId)
                {
                    _logger.LogInformation("Schedule {Id}: Adopting orphaned active call on device {Device}", schedule.Id, schedule.DeviceId);
                    _activeSessions[schedule.Id] = new CallSessionState
                    {
                        StartedAt = callService.CallStartedAt ?? DateTime.UtcNow,
                        State = CallState.Active,
                        ActiveSince = callService.CallStartedAt ?? DateTime.UtcNow,
                        Channel = callService.ActiveChannel
                    };
                    continue;
                }

                if (schedule.NextCallAt.HasValue && schedule.NextCallAt > now)
                    continue;

                // If outside time window, recalculate NextCallAt to next valid window start
                // and skip this tick — next tick will start the call when window opens
                if (!inTimeWindow)
                {
                    if (TimeOnly.TryParse(schedule.DayStartTime, out var startTime))
                    {
                        var nextWindowStart = now.Date.Add(startTime.ToTimeSpan());
                        if (nextWindowStart <= now)
                            nextWindowStart = nextWindowStart.AddDays(1);
                        schedule.NextCallAt = nextWindowStart;
                    }
                    _logger.LogDebug("Schedule {Id}: Outside time window, NextCallAt set to {Next}", schedule.Id, schedule.NextCallAt);
                    continue;
                }

                // Don't start if a manual call is active
                if (callService.IsCallActive)
                {
                    _logger.LogDebug("Schedule {Id}: Manual call active, skipping", schedule.Id);
                    continue;
                }

                // Don't start if in cooldown
                if (callService.IsInCooldown)
                {
                    _logger.LogDebug("Schedule {Id}: Cooldown active, skipping", schedule.Id);
                    continue;
                }

                await StartNewCallAsync(schedule, callService, executionService, context, ct);
            }
        }

        await context.SaveChangesAsync(ct);
    }

    private async Task StartNewCallAsync(
        ScheduledCall schedule,
        IAsteriskCallService callService,
        IScheduledCallExecutionService executionService,
        IApplicationDbContext context,
        CancellationToken ct)
    {
        DeviceTelemetryPoller.CommandsInProgress[schedule.DeviceId] = 1;
        try
        {
            _logger.LogInformation(
                "Schedule {Id}: Starting call to {Number}",
                schedule.Id, schedule.PhoneNumber);

            // Create execution record
            var execution = new ScheduledCallExecution
            {
                TenantId = schedule.TenantId,
                DeviceId = schedule.DeviceId,
                ScheduledCallId = schedule.Id,
                PhoneNumber = schedule.PhoneNumber,
                ScheduledAt = DateTime.UtcNow,
                StartedAt = DateTime.UtcNow,
                Status = "Dialing"
            };
            execution = await executionService.CreateExecutionAsync(execution, ct);

            // Use AsteriskCallService.DialAsync for the call
            var callerInfo = !string.IsNullOrEmpty(schedule.CreatedBy)
                ? $"Schedule: {schedule.Name} ({schedule.CreatedBy})"
                : $"Schedule: {schedule.Name}";
            var result = await callService.DialAsync(
                schedule.TenantId,
                schedule.DeviceId,
                schedule.PhoneNumber,
                callerInfo,
                ct);

            schedule.LastCallAt = DateTime.UtcNow;
            schedule.LastExecutionAt = DateTime.UtcNow;
            schedule.TotalCalls++;

            if (!result.Success)
            {
                _logger.LogWarning("Schedule {Id}: Call failed ({Error}), scheduling retry after rest", schedule.Id, result.Error);
                await executionService.UpdateExecutionStatusAsync(execution.Id, "Failed", error: result.Error, ct: ct);
                schedule.NextCallAt = CalculateNextCallAtWithinWindow(schedule);
                schedule.FailedCalls++;
            }
            else
            {
                _activeSessions[schedule.Id] = new CallSessionState
                {
                    StartedAt = DateTime.UtcNow,
                    State = CallState.Dialing,
                    ExecutionId = execution.Id,
                    Channel = result.Channel
                };

                await executionService.UpdateExecutionStatusAsync(execution.Id, "Active", channel: result.Channel, ct: ct);

                _logger.LogInformation(
                    "Schedule {Id}: Call initiated to {Number}, channel {Channel}",
                    schedule.Id, schedule.PhoneNumber, result.Channel);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Schedule {Id}: Failed to initiate call", schedule.Id);
            schedule.NextCallAt = CalculateNextCallAtWithinWindow(schedule);
            schedule.FailedCalls++;
        }
        finally
        {
            DeviceTelemetryPoller.CommandsInProgress.TryRemove(schedule.DeviceId, out _);
        }
    }

    private async Task HandleActiveSessionAsync(
        ScheduledCall schedule,
        CallSessionState session,
        IAsteriskCallService callService,
        IScheduledCallExecutionService executionService,
        CancellationToken ct)
    {
        var elapsed = (DateTime.UtcNow - session.StartedAt).TotalSeconds;

        switch (session.State)
        {
            case CallState.Dialing:
                // Check if call ended during dialing phase
                if (!callService.IsCallActive)
                {
                    _logger.LogInformation("Schedule {Id}: Call ended during dialing, attempting hangup as safety", schedule.Id);
                    try { await callService.ForceHangupActiveCallAsync(ct); } catch { /* best effort */ }
                    await FinalizeCallAsync(schedule, session, callService, executionService, elapsed, ct);
                    return;
                }

                // Wait for call to establish (grace period)
                if (elapsed > 35)
                {
                    session.State = CallState.Active;
                    session.ActiveSince = DateTime.UtcNow;
                    _logger.LogInformation("Schedule {Id}: Call assumed active", schedule.Id);
                }
                break;

            case CallState.Active:
                // Check if call is still active via AsteriskCallService
                if (!callService.IsCallActive)
                {
                    _logger.LogInformation("Schedule {Id}: Call reported as ended, attempting hangup as safety measure", schedule.Id);
                    // Safety: always attempt hangup even if service says call ended
                    // This handles cases where IsCallActive is out of sync
                    try { await callService.ForceHangupActiveCallAsync(ct); } catch { /* best effort */ }
                    await FinalizeCallAsync(schedule, session, callService, executionService, elapsed, ct);
                    return;
                }

                var callDuration = (DateTime.UtcNow - session.ActiveSince!.Value).TotalSeconds;
                // Hang up when duration reached (0 = immediate hangup after becoming active)
                if (callDuration >= schedule.CallDurationSeconds)
                {
                    _logger.LogInformation(
                        "Schedule {Id}: Call duration reached ({Duration}s, configured={Configured}s), hanging up",
                        schedule.Id, callDuration, schedule.CallDurationSeconds);

                    await callService.ForceHangupActiveCallAsync(ct);
                    await FinalizeCallAsync(schedule, session, callService, executionService, callDuration, ct);
                }
                break;
        }
    }

    private async Task FinalizeCallAsync(
        ScheduledCall schedule,
        CallSessionState session,
        IAsteriskCallService callService,
        IScheduledCallExecutionService executionService,
        double callDuration,
        CancellationToken ct)
    {
        // Calculate actual duration from StartedAt to now
        var actualDuration = (int)(DateTime.UtcNow - session.StartedAt).TotalSeconds;
        var totalMinutes = actualDuration / 60;
        schedule.TotalCallMinutes += (int)totalMinutes;
        // Use actual call duration + rest for next call time, ensuring it stays within window
        schedule.NextCallAt = CalculateNextCallAtWithinWindow(schedule, actualDuration);

        // Finalize execution record with actual duration
        if (session.ExecutionId.HasValue)
        {
            await executionService.CompleteExecutionAsync(session.ExecutionId.Value, actualDuration, ct);
        }

        _activeSessions.Remove(schedule.Id);

        _logger.LogInformation(
            "Schedule {Id}: Call finalized, Duration={Duration}s (configured={Configured}s), Next={Next}",
            schedule.Id, actualDuration, schedule.CallDurationSeconds, schedule.NextCallAt);
    }

    private static DateTime CalculateNextCallAtWithinWindow(ScheduledCall schedule, double? actualDuration = null)
    {
        var now = DateTime.UtcNow;
        var duration = actualDuration ?? schedule.CallDurationSeconds;
        var nextCall = now.AddSeconds(duration + schedule.RestDurationSeconds);

        // Calculate the exact expiration moment
        DateTime expirationMoment;
        if (!string.IsNullOrEmpty(schedule.DayEndTime) && TimeOnly.TryParse(schedule.DayEndTime, out var endDayTime))
        {
            expirationMoment = schedule.EndDate.Date.Add(endDayTime.ToTimeSpan());
        }
        else
        {
            expirationMoment = schedule.EndDate.Date.AddDays(1).AddSeconds(-1);
        }

        // Don't schedule past expiration
        if (nextCall >= expirationMoment)
        {
            // If we're before expiration today, retry next tick
            if (now < expirationMoment)
                return now;
            return expirationMoment;
        }

        // If no time window configured, return raw next call time (24h scheduling)
        if (string.IsNullOrEmpty(schedule.DayStartTime) || string.IsNullOrEmpty(schedule.DayEndTime))
            return nextCall;

        if (!TimeOnly.TryParse(schedule.DayStartTime, out var startTime) || !TimeOnly.TryParse(schedule.DayEndTime, out var endTime))
            return nextCall;

        var nextTimeOnly = TimeOnly.FromDateTime(nextCall);
        var inWindow = false;

        if (endTime > startTime)
            inWindow = nextTimeOnly >= startTime && nextTimeOnly <= endTime;
        else
            inWindow = nextTimeOnly >= startTime || nextTimeOnly <= endTime;

        if (inWindow)
            return nextCall;

        // Next call falls outside window — snap to next window start
        var nextWindowStart = now.Date.Add(startTime.ToTimeSpan());
        if (nextWindowStart <= now)
            nextWindowStart = nextWindowStart.AddDays(1);

        return nextWindowStart;
    }
}

internal class CallSessionState
{
    public DateTime StartedAt { get; set; }
    public CallState State { get; set; }
    public DateTime? ActiveSince { get; set; }
    public Guid? ExecutionId { get; set; }
    public string? Channel { get; set; }
}

internal enum CallState
{
    Dialing,
    Active,
    Resting
}
