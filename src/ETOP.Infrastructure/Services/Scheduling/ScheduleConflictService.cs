using ETOP.Application.Common.Interfaces;
using ETOP.Application.Scheduling;
using ETOP.Domain.Scheduling.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Scheduling;

public class ScheduleConflictService : IScheduleConflictService
{
    private readonly IApplicationDbContext _context;
    private readonly ILogger<ScheduleConflictService> _logger;

    public ScheduleConflictService(IApplicationDbContext context, ILogger<ScheduleConflictService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ScheduleConflictResult> CheckConflictAsync(
        Guid deviceId,
        Guid? excludeScheduleId,
        DateTime startDate,
        DateTime endDate,
        string? dayStartTime,
        string? dayEndTime,
        string activeDays,
        CancellationToken ct)
    {
        var candidates = await _context.Set<ScheduledCall>()
            .Where(s => s.DeviceId == deviceId
                      && s.IsEnabled
                      && s.Id != excludeScheduleId)
            .ToListAsync(ct);

        var newDays = ParseActiveDays(activeDays);

        foreach (var existing in candidates)
        {
            if (startDate > existing.EndDate || endDate < existing.StartDate)
                continue;

            var existingDays = ParseActiveDays(existing.ActiveDays);
            if (!newDays.Overlaps(existingDays))
                continue;

            if (!TimeWindowsOverlap(dayStartTime, dayEndTime, existing.DayStartTime, existing.DayEndTime))
                continue;

            _logger.LogWarning(
                "Schedule conflict detected: Device {DeviceId}, new schedule conflicts with '{ExistingName}' ({ExistingId})",
                deviceId, existing.Name, existing.Id);

            return new ScheduleConflictResult
            {
                HasConflict = true,
                ConflictingScheduleId = existing.Id.ToString(),
                ConflictingScheduleName = existing.Name,
                Message = $"This device already has a schedule '{existing.Name}' that overlaps with the requested time slot. Pause or stop the existing schedule first."
            };
        }

        return new ScheduleConflictResult { HasConflict = false };
    }

    private static HashSet<string> ParseActiveDays(string activeDays)
    {
        return new HashSet<string>(
            activeDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            StringComparer.OrdinalIgnoreCase);
    }

    private static bool TimeWindowsOverlap(
        string? newStart, string? newEnd,
        string? existingStart, string? existingEnd)
    {
        if (string.IsNullOrEmpty(newStart) || string.IsNullOrEmpty(newEnd) ||
            string.IsNullOrEmpty(existingStart) || string.IsNullOrEmpty(existingEnd))
        {
            return true;
        }

        if (!TimeOnly.TryParse(newStart, out var newStartTime) ||
            !TimeOnly.TryParse(newEnd, out var newEndTime) ||
            !TimeOnly.TryParse(existingStart, out var existStartTime) ||
            !TimeOnly.TryParse(existingEnd, out var existEndTime))
        {
            return true;
        }

        var newStartMin = newStartTime.Hour * 60 + newStartTime.Minute;
        var newEndMin = newEndTime.Hour * 60 + newEndTime.Minute;
        var existStartMin = existStartTime.Hour * 60 + existStartTime.Minute;
        var existEndMin = existEndTime.Hour * 60 + existEndTime.Minute;

        bool newWraps = newEndMin < newStartMin;
        bool existWraps = existEndMin < existStartMin;

        if (!newWraps && !existWraps)
        {
            return newStartMin < existEndMin && existStartMin < newEndMin;
        }

        if (newWraps && existWraps)
        {
            return true;
        }

        if (newWraps && !existWraps)
        {
            return SegmentsOverlap(existStartMin, existEndMin, newStartMin, 1440) ||
                   SegmentsOverlap(existStartMin, existEndMin, 0, newEndMin);
        }

        return SegmentsOverlap(newStartMin, newEndMin, existStartMin, 1440) ||
               SegmentsOverlap(newStartMin, newEndMin, 0, existEndMin);
    }

    private static bool SegmentsOverlap(int start1, int end1, int start2, int end2)
    {
        return start1 < end2 && start2 < end1;
    }
}
