using ETOP.Domain.Common;

namespace ETOP.Alerting.Events;

public class TelemetryThresholdExceededEvent : DomainEvent
{
    public override string EventType => "TelemetryThresholdExceeded";
    public Guid TenantId { get; }
    public Guid DeviceId { get; }
    public string RuleId { get; }
    public string MetricName { get; }
    public double ActualValue { get; }
    public double Threshold { get; }
    public string Severity { get; }

    public TelemetryThresholdExceededEvent(
        Guid tenantId, Guid deviceId, string ruleId, string metricName,
        double actualValue, double threshold, string severity)
    {
        TenantId = tenantId;
        DeviceId = deviceId;
        RuleId = ruleId;
        MetricName = metricName;
        ActualValue = actualValue;
        Threshold = threshold;
        Severity = severity;
    }
}
