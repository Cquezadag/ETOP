using ETOP.Domain.Scheduling.Entities;

namespace ETOP.Application.Scheduling;

public interface IScheduledCallExecutionService
{
    Task<ScheduledCallExecution> CreateExecutionAsync(ScheduledCallExecution execution, CancellationToken ct = default);
    Task<ScheduledCallExecution?> GetExecutionAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<ScheduledCallExecution>> GetExecutionsByScheduleAsync(Guid scheduledCallId, int limit = 50, CancellationToken ct = default);
    Task<IReadOnlyList<ScheduledCallExecution>> GetRecentExecutionsAsync(Guid tenantId, int limit = 20, CancellationToken ct = default);
    Task<ScheduledCallExecution?> UpdateExecutionStatusAsync(Guid id, string status, string? channel = null, string? error = null, CancellationToken ct = default);
    Task<ScheduledCallExecution?> CompleteExecutionAsync(Guid id, int durationSeconds, CancellationToken ct = default);
    Task<ExecutionStatsDto> GetStatsAsync(Guid scheduledCallId, CancellationToken ct = default);
}

public class ExecutionStatsDto
{
    public int TotalExecutions { get; set; }
    public int Completed { get; set; }
    public int Failed { get; set; }
    public int NoAnswer { get; set; }
    public double SuccessRate { get; set; }
    public double AverageDurationSeconds { get; set; }
    public int TotalMinutes { get; set; }
}
