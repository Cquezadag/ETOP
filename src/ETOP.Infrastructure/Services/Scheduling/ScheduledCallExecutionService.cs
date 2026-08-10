using ETOP.Application.Common.Interfaces;
using ETOP.Application.Scheduling;
using ETOP.Domain.Scheduling.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Scheduling;

public class ScheduledCallExecutionService : IScheduledCallExecutionService
{
    private readonly IApplicationDbContext _context;
    private readonly ILogger<ScheduledCallExecutionService> _logger;

    public ScheduledCallExecutionService(IApplicationDbContext context, ILogger<ScheduledCallExecutionService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ScheduledCallExecution> CreateExecutionAsync(ScheduledCallExecution execution, CancellationToken ct = default)
    {
        _context.Set<ScheduledCallExecution>().Add(execution);
        await _context.SaveChangesAsync(ct);
        _logger.LogInformation("Execution created: {Id} for schedule {ScheduleId}", execution.Id, execution.ScheduledCallId);
        return execution;
    }

    public async Task<ScheduledCallExecution?> GetExecutionAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Set<ScheduledCallExecution>().FirstOrDefaultAsync(e => e.Id == id, ct);
    }

    public async Task<IReadOnlyList<ScheduledCallExecution>> GetExecutionsByScheduleAsync(Guid scheduledCallId, int limit = 50, CancellationToken ct = default)
    {
        return await _context.Set<ScheduledCallExecution>()
            .Where(e => e.ScheduledCallId == scheduledCallId)
            .OrderByDescending(e => e.ScheduledAt)
            .Take(limit)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ScheduledCallExecution>> GetRecentExecutionsAsync(Guid tenantId, int limit = 20, CancellationToken ct = default)
    {
        return await _context.Set<ScheduledCallExecution>()
            .Where(e => e.TenantId == tenantId)
            .OrderByDescending(e => e.ScheduledAt)
            .Take(limit)
            .ToListAsync(ct);
    }

    public async Task<ScheduledCallExecution?> UpdateExecutionStatusAsync(Guid id, string status, string? channel = null, string? error = null, CancellationToken ct = default)
    {
        var execution = await _context.Set<ScheduledCallExecution>().FirstOrDefaultAsync(e => e.Id == id, ct);
        if (execution == null) return null;

        execution.Status = status;
        if (channel != null) execution.AsteriskChannel = channel;
        if (error != null) execution.ErrorMessage = error;

        await _context.SaveChangesAsync(ct);
        return execution;
    }

    public async Task<ScheduledCallExecution?> CompleteExecutionAsync(Guid id, int durationSeconds, CancellationToken ct = default)
    {
        var execution = await _context.Set<ScheduledCallExecution>().FirstOrDefaultAsync(e => e.Id == id, ct);
        if (execution == null) return null;

        execution.Status = "Completed";
        execution.CompletedAt = DateTime.UtcNow;
        execution.DurationSeconds = durationSeconds;

        await _context.SaveChangesAsync(ct);
        _logger.LogInformation("Execution completed: {Id}, Duration: {Duration}s", id, durationSeconds);
        return execution;
    }

    public async Task<ExecutionStatsDto> GetStatsAsync(Guid scheduledCallId, CancellationToken ct = default)
    {
        var executions = await _context.Set<ScheduledCallExecution>()
            .Where(e => e.ScheduledCallId == scheduledCallId)
            .ToListAsync(ct);

        var completed = executions.Count(e => e.Status == "Completed");
        var failed = executions.Count(e => e.Status == "Failed" || e.Status == "Busy");
        var noAnswer = executions.Count(e => e.Status == "NoAnswer");

        return new ExecutionStatsDto
        {
            TotalExecutions = executions.Count,
            Completed = completed,
            Failed = failed,
            NoAnswer = noAnswer,
            SuccessRate = executions.Count > 0 ? Math.Round((double)completed / executions.Count * 100, 1) : 0,
            AverageDurationSeconds = completed > 0
                ? Math.Round(executions.Where(e => e.Status == "Completed" && e.DurationSeconds.HasValue).Average(e => e.DurationSeconds!.Value), 1)
                : 0,
            TotalMinutes = executions.Where(e => e.DurationSeconds.HasValue).Sum(e => e.DurationSeconds!.Value) / 60
        };
    }
}
