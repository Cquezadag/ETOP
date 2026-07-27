using ETOP.Domain.Devices.Entities;

namespace ETOP.Application.Rules;

public interface IRuleEvaluator
{
    Task<IReadOnlyList<RuleViolation>> EvaluateAsync(TelemetryStream telemetry, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RuleDefinition>> GetRulesAsync(string? deviceType = null, CancellationToken cancellationToken = default);
}

public class RuleDefinition
{
    public string RuleId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string StreamName { get; init; } = string.Empty;
    public string MetricName { get; init; } = string.Empty;
    public RuleCondition Condition { get; init; } = new();
    public string Severity { get; init; } = "Medium";
    public string? DeviceType { get; init; }
}

public class RuleCondition
{
    public string Operator { get; init; } = "LessThan";
    public double Threshold { get; init; }
    public TimeSpan? Duration { get; init; }
}

public class RuleViolation
{
    public string RuleId { get; init; } = string.Empty;
    public string RuleName { get; init; } = string.Empty;
    public Guid DeviceId { get; init; }
    public string StreamName { get; init; } = string.Empty;
    public string MetricName { get; init; } = string.Empty;
    public double ActualValue { get; init; }
    public double Threshold { get; init; }
    public string Severity { get; init; } = string.Empty;
    public DateTime OccurredAt { get; init; }
    public string Message { get; init; } = string.Empty;
}
