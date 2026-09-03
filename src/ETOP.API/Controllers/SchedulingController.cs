using ETOP.Application.Common.Interfaces;
using ETOP.Application.Scheduling;
using ETOP.Domain.Scheduling.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ETOP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SchedulingController : ControllerBase
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IScheduledCallExecutionService _executionService;
    private readonly IScheduleConflictService _conflictService;

    public SchedulingController(IApplicationDbContext context, ICurrentUserService currentUser, IScheduledCallExecutionService executionService, IScheduleConflictService conflictService)
    {
        _context = context;
        _currentUser = currentUser;
        _executionService = executionService;
        _conflictService = conflictService;
    }

    private Guid GetTenantId() => _currentUser.TenantId ?? throw new UnauthorizedAccessException("Tenant not found");

    private static object ToLocalSchedule(ScheduledCall s)
    {
        string? localStart = s.DayStartTime;
        string? localEnd = s.DayEndTime;
        DateTime? localNextCall = s.NextCallAt;
        DateTime? localLastCall = s.LastCallAt;

        if (!string.IsNullOrEmpty(s.Timezone) && s.Timezone != "UTC")
        {
            try
            {
                var tz = TimeZoneInfo.FindSystemTimeZoneById(s.Timezone);
                if (!string.IsNullOrEmpty(s.DayStartTime) && TimeOnly.TryParse(s.DayStartTime, out var startUtc))
                {
                    var utcDt = DateTime.SpecifyKind(DateTime.Today.Add(startUtc.ToTimeSpan()), DateTimeKind.Utc);
                    var localDt = TimeZoneInfo.ConvertTimeFromUtc(utcDt, tz);
                    localStart = localDt.ToString("HH:mm");
                }
                if (!string.IsNullOrEmpty(s.DayEndTime) && TimeOnly.TryParse(s.DayEndTime, out var endUtc))
                {
                    var utcDt = DateTime.SpecifyKind(DateTime.Today.Add(endUtc.ToTimeSpan()), DateTimeKind.Utc);
                    var localDt = TimeZoneInfo.ConvertTimeFromUtc(utcDt, tz);
                    localEnd = localDt.ToString("HH:mm");
                }
                if (s.NextCallAt.HasValue)
                    localNextCall = TimeZoneInfo.ConvertTimeFromUtc(s.NextCallAt.Value, tz);
                if (s.LastCallAt.HasValue)
                    localLastCall = TimeZoneInfo.ConvertTimeFromUtc(s.LastCallAt.Value, tz);
            }
            catch { /* keep UTC times if timezone is invalid */ }
        }

        return new
        {
            s.Id, s.TenantId, s.DeviceId, s.PhoneNumber, s.Name, s.IsEnabled,
            s.StartDate, s.EndDate, s.CallDurationSeconds, s.RestDurationSeconds,
            s.ActiveDays, DayStartTime = localStart, DayEndTime = localEnd,
            Timezone = s.Timezone, LastCallAt = localLastCall, NextCallAt = localNextCall,
            s.LastExecutionAt, s.TotalCalls, s.TotalCallMinutes, s.FailedCalls, s.CreatedAt
        };
    }

    [HttpGet("device/{deviceId}")]
    public async Task<IActionResult> GetByDevice(Guid deviceId)
    {
        var schedules = await _context.Set<ScheduledCall>()
            .Where(s => s.TenantId == GetTenantId() && s.DeviceId == deviceId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();
        return Ok(schedules.Select(ToLocalSchedule));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var schedule = await _context.Set<ScheduledCall>()
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == GetTenantId());
        if (schedule == null) return NotFound();
        return Ok(ToLocalSchedule(schedule));
    }

    private static DateTime ToUtc(DateTime dt) => dt.Kind == DateTimeKind.Unspecified
        ? DateTime.SpecifyKind(dt, DateTimeKind.Utc) : dt;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateScheduleRequest request)
    {
        var now = DateTime.UtcNow;
        DateTime? nextCallAt = null;

        // Convert DayStartTime/DayEndTime from user timezone to UTC
        string? utcDayStartTime = null;
        string? utcDayEndTime = null;
        TimeZoneInfo? userTz = null;

        if (!string.IsNullOrEmpty(request.Timezone))
        {
            try { userTz = TimeZoneInfo.FindSystemTimeZoneById(request.Timezone); }
            catch { userTz = null; }
        }

        if (!string.IsNullOrEmpty(request.DayStartTime) && TimeOnly.TryParse(request.DayStartTime, out var startTime))
        {
            var today = DateTime.SpecifyKind(now.Date, DateTimeKind.Unspecified);
            var localTime = today.Add(startTime.ToTimeSpan());
            if (userTz != null)
            {
                var utcTime = TimeZoneInfo.ConvertTimeToUtc(localTime, userTz);
                utcDayStartTime = utcTime.ToString("HH:mm");
            }
            else
            {
                utcDayStartTime = request.DayStartTime;
            }
        }

        if (!string.IsNullOrEmpty(request.DayEndTime) && TimeOnly.TryParse(request.DayEndTime, out var endTime))
        {
            var today = DateTime.SpecifyKind(now.Date, DateTimeKind.Unspecified);
            var localTime = today.Add(endTime.ToTimeSpan());
            if (userTz != null)
            {
                var utcTime = TimeZoneInfo.ConvertTimeToUtc(localTime, userTz);
                utcDayEndTime = utcTime.ToString("HH:mm");
            }
            else
            {
                utcDayEndTime = request.DayEndTime;
            }
        }

        if (request.IsEnabled)
        {
            var currentTimeUtc = TimeOnly.FromDateTime(now);
            if (!string.IsNullOrEmpty(utcDayStartTime) && TimeOnly.TryParse(utcDayStartTime, out var startUtc))
            {
                var todayWindowStart = now.Date.Add(startUtc.ToTimeSpan());
                if (currentTimeUtc > startUtc)
                {
                    nextCallAt = now.Date.AddDays(1).Add(startUtc.ToTimeSpan());
                }
                else
                {
                    nextCallAt = todayWindowStart;
                }
            }
            else
            {
                nextCallAt = now;
            }
        }

        var conflict = await _conflictService.CheckConflictAsync(
            request.DeviceId, null,
            ToUtc(request.StartDate), ToUtc(request.EndDate),
            utcDayStartTime, utcDayEndTime,
            request.ActiveDays ?? "Mon,Tue,Wed,Thu,Fri,Sat,Sun",
            CancellationToken.None);

        if (conflict.HasConflict)
            return Conflict(new { error = new { message = conflict.Message, statusCode = 409 } });

        var schedule = new ScheduledCall
        {
            TenantId = GetTenantId(),
            DeviceId = request.DeviceId,
            PhoneNumber = request.PhoneNumber,
            Name = request.Name,
            IsEnabled = request.IsEnabled,
            StartDate = ToUtc(request.StartDate),
            EndDate = ToUtc(request.EndDate),
            CallDurationSeconds = request.CallDurationSeconds,
            RestDurationSeconds = request.RestDurationSeconds,
            ActiveDays = request.ActiveDays ?? "Mon,Tue,Wed,Thu,Fri,Sat,Sun",
            DayStartTime = utcDayStartTime,
            DayEndTime = utcDayEndTime,
            Timezone = request.Timezone ?? "UTC",
            NextCallAt = nextCallAt,
            CreatedBy = _currentUser.Email,
        };

        _context.Set<ScheduledCall>().Add(schedule);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = schedule.Id }, schedule);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateScheduleRequest request)
    {
        var schedule = await _context.Set<ScheduledCall>()
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == GetTenantId());
        if (schedule == null) return NotFound();

        // Convert DayStartTime/DayEndTime from user timezone to UTC
        string? utcDayStartTime = request.DayStartTime;
        string? utcDayEndTime = request.DayEndTime;

        if (!string.IsNullOrEmpty(request.Timezone) && request.Timezone != "UTC")
        {
            try
            {
                var tz = TimeZoneInfo.FindSystemTimeZoneById(request.Timezone);
                var now = DateTime.UtcNow;
                if (!string.IsNullOrEmpty(request.DayStartTime) && TimeOnly.TryParse(request.DayStartTime, out var startTime))
                {
                    var localTime = DateTime.SpecifyKind(now.Date, DateTimeKind.Unspecified).Add(startTime.ToTimeSpan());
                    utcDayStartTime = TimeZoneInfo.ConvertTimeToUtc(localTime, tz).ToString("HH:mm");
                }
                if (!string.IsNullOrEmpty(request.DayEndTime) && TimeOnly.TryParse(request.DayEndTime, out var endTime))
                {
                    var localTime = DateTime.SpecifyKind(now.Date, DateTimeKind.Unspecified).Add(endTime.ToTimeSpan());
                    utcDayEndTime = TimeZoneInfo.ConvertTimeToUtc(localTime, tz).ToString("HH:mm");
                }
            }
            catch { /* keep original times if timezone invalid */ }
        }

        var conflict = await _conflictService.CheckConflictAsync(
            schedule.DeviceId, id,
            request.StartDate, request.EndDate,
            utcDayStartTime, utcDayEndTime,
            request.ActiveDays ?? schedule.ActiveDays,
            CancellationToken.None);

        if (conflict.HasConflict)
            return Conflict(new { error = new { message = conflict.Message, statusCode = 409 } });

        schedule.Name = request.Name;
        schedule.PhoneNumber = request.PhoneNumber;
        schedule.IsEnabled = request.IsEnabled;
        schedule.StartDate = request.StartDate;
        schedule.EndDate = request.EndDate;
        schedule.CallDurationSeconds = request.CallDurationSeconds;
        schedule.RestDurationSeconds = request.RestDurationSeconds;
        schedule.ActiveDays = request.ActiveDays ?? schedule.ActiveDays;
        schedule.DayStartTime = utcDayStartTime;
        schedule.DayEndTime = utcDayEndTime;

        if (request.IsEnabled)
        {
            // Recalculate NextCallAt to the next valid window start time
            if (TimeOnly.TryParse(utcDayStartTime, out var startTime))
            {
                var todayWindowStart = DateTime.UtcNow.Date.Add(startTime.ToTimeSpan());
                if (todayWindowStart > DateTime.UtcNow)
                    schedule.NextCallAt = todayWindowStart;
                else
                    schedule.NextCallAt = todayWindowStart.AddDays(1);
            }
            else
            {
                schedule.NextCallAt = DateTime.UtcNow;
            }
        }
        else
        {
            schedule.NextCallAt = null;
        }

        await _context.SaveChangesAsync();
        return Ok(schedule);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var schedule = await _context.Set<ScheduledCall>()
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == GetTenantId());
        if (schedule == null) return NotFound();

        _context.Set<ScheduledCall>().Remove(schedule);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id}/toggle")]
    public async Task<IActionResult> Toggle(Guid id)
    {
        var schedule = await _context.Set<ScheduledCall>()
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == GetTenantId());
        if (schedule == null) return NotFound();

        schedule.IsEnabled = !schedule.IsEnabled;
        if (schedule.IsEnabled)
        {
            // Calculate next valid window start time
            if (TimeOnly.TryParse(schedule.DayStartTime, out var startTime))
            {
                var nextWindowStart = DateTime.UtcNow.Date.Add(startTime.ToTimeSpan());
                if (nextWindowStart <= DateTime.UtcNow)
                    nextWindowStart = nextWindowStart.AddDays(1);
                schedule.NextCallAt = nextWindowStart;
            }
            else
            {
                schedule.NextCallAt = DateTime.UtcNow;
            }
        }
        else
        {
            schedule.NextCallAt = null;
        }
        await _context.SaveChangesAsync();
        return Ok(schedule);
    }

    [HttpGet("{id}/executions")]
    public async Task<IActionResult> GetExecutions(Guid id, [FromQuery] int limit = 50)
    {
        var executions = await _executionService.GetExecutionsByScheduleAsync(id, limit);
        return Ok(executions);
    }

    [HttpGet("{id}/stats")]
    public async Task<IActionResult> GetStats(Guid id)
    {
        var stats = await _executionService.GetStatsAsync(id);
        return Ok(stats);
    }

    [HttpGet("executions/recent")]
    public async Task<IActionResult> GetRecentExecutions([FromQuery] int limit = 20)
    {
        var executions = await _executionService.GetRecentExecutionsAsync(GetTenantId(), limit);
        return Ok(executions);
    }
}

public class CreateScheduleRequest
{
    public Guid DeviceId { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int CallDurationSeconds { get; set; } = 300;
    public int RestDurationSeconds { get; set; } = 300;
    public string? ActiveDays { get; set; }
    public string? DayStartTime { get; set; }
    public string? DayEndTime { get; set; }
    public string? Timezone { get; set; }
}

public class UpdateScheduleRequest
{
    public string PhoneNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int CallDurationSeconds { get; set; }
    public int RestDurationSeconds { get; set; }
    public string? ActiveDays { get; set; }
    public string? DayStartTime { get; set; }
    public string? DayEndTime { get; set; }
    public string? Timezone { get; set; }
}
