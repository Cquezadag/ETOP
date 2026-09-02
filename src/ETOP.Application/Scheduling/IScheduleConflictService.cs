namespace ETOP.Application.Scheduling;

public interface IScheduleConflictService
{
    Task<ScheduleConflictResult> CheckConflictAsync(
        Guid deviceId,
        Guid? excludeScheduleId,
        DateTime startDate,
        DateTime endDate,
        string? dayStartTime,
        string? dayEndTime,
        string activeDays,
        CancellationToken ct);
}

public class ScheduleConflictResult
{
    public bool HasConflict { get; set; }
    public string? ConflictingScheduleId { get; set; }
    public string? ConflictingScheduleName { get; set; }
    public string? Message { get; set; }
}
