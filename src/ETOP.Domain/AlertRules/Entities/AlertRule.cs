using ETOP.Domain.Common;

namespace ETOP.Domain.AlertRules.Entities;

public class AlertRule : AggregateRoot
{
    public Guid? TenantId { get; private set; }
    public string RuleId { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string StreamName { get; private set; } = string.Empty;
    public string MetricName { get; private set; } = string.Empty;
    public string Operator { get; private set; } = "LessThan";
    public double Threshold { get; private set; }
    public TimeSpan? Duration { get; private set; }
    public string Severity { get; private set; } = "Medium";
    public string? DeviceType { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool IsDefault { get; private set; }

    private AlertRule() { }

    public AlertRule(
        string ruleId,
        string name,
        string description,
        string streamName,
        string metricName,
        string @operator,
        double threshold,
        string severity,
        string? deviceType = null,
        TimeSpan? duration = null,
        bool isDefault = true)
    {
        RuleId = ruleId;
        Name = name;
        Description = description;
        StreamName = streamName;
        MetricName = metricName;
        Operator = @operator;
        Threshold = threshold;
        Severity = severity;
        DeviceType = deviceType;
        Duration = duration;
        IsDefault = isDefault;
        IsActive = true;
    }

    public static AlertRule CreateTenantOverride(
        Guid tenantId,
        string ruleId,
        string name,
        string description,
        string streamName,
        string metricName,
        string @operator,
        double threshold,
        string severity,
        string? deviceType = null,
        TimeSpan? duration = null)
    {
        var rule = new AlertRule(
            ruleId, name, description, streamName, metricName,
            @operator, threshold, severity, deviceType, duration, isDefault: false);
        rule.TenantId = tenantId;
        return rule;
    }

    public void UpdateThreshold(double newThreshold)
    {
        Threshold = newThreshold;
    }

    public void UpdateSeverity(string severity)
    {
        Severity = severity;
    }

    public void UpdateOperator(string @operator, double threshold)
    {
        Operator = @operator;
        Threshold = threshold;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void UpdateName(string name)
    {
        Name = name;
    }

    public void UpdateDescription(string description)
    {
        Description = description;
    }
}
