using ETOP.Application.AlertRules;
using ETOP.Application.Rules;
using ETOP.Domain.AlertRules.Entities;
using ETOP.Domain.Devices.Entities;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Telemetry;

public class RuleEvaluator : IRuleEvaluator
{
    private readonly IAlertRuleService _alertRuleService;
    private readonly ILogger<RuleEvaluator> _logger;

    public RuleEvaluator(IAlertRuleService alertRuleService, ILogger<RuleEvaluator> logger)
    {
        _alertRuleService = alertRuleService;
        _logger = logger;
    }

    public async Task<IReadOnlyList<RuleViolation>> EvaluateAsync(TelemetryStream telemetry, CancellationToken cancellationToken = default)
    {
        var violations = new List<RuleViolation>();
        var rules = await _alertRuleService.GetRulesAsync(includeDefaults: true, cancellationToken: cancellationToken);

        foreach (var rule in rules)
        {
            if (rule.StreamName != telemetry.StreamName || rule.MetricName != telemetry.MetricName)
                continue;

            if (rule.DeviceType != null && rule.DeviceType != telemetry.DeviceId.ToString())
                continue;

            var violated = rule.Operator switch
            {
                "LessThan" => telemetry.Value < rule.Threshold,
                "GreaterThan" => telemetry.Value > rule.Threshold,
                "Equals" => telemetry.Value == rule.Threshold,
                "NotEquals" => telemetry.Value != rule.Threshold,
                _ => false
            };

            if (violated)
            {
                var violation = new RuleViolation
                {
                    RuleId = rule.RuleId,
                    RuleName = rule.Name,
                    DeviceId = telemetry.DeviceId,
                    StreamName = telemetry.StreamName,
                    MetricName = telemetry.MetricName,
                    ActualValue = telemetry.Value,
                    Threshold = rule.Threshold,
                    Severity = rule.Severity,
                    OccurredAt = telemetry.Timestamp,
                    Message = $"{rule.Name}: {telemetry.MetricName}={telemetry.Value} {telemetry.Unit} (threshold: {rule.Threshold})"
                };

                violations.Add(violation);
                _logger.LogWarning("Rule violation: {RuleName} for device {DeviceId}: {Message}",
                    rule.Name, telemetry.DeviceId, violation.Message);
            }
        }

        return violations;
    }

    public async Task<IReadOnlyList<RuleDefinition>> GetRulesAsync(string? deviceType = null, CancellationToken cancellationToken = default)
    {
        var alertRules = await _alertRuleService.GetRulesAsync(includeDefaults: true, cancellationToken: cancellationToken);

        var filtered = alertRules
            .Where(r => deviceType == null || r.DeviceType == null || r.DeviceType == deviceType)
            .Select(r => new RuleDefinition
            {
                RuleId = r.RuleId,
                Name = r.Name,
                Description = r.Description,
                StreamName = r.StreamName,
                MetricName = r.MetricName,
                Condition = new RuleCondition
                {
                    Operator = r.Operator,
                    Threshold = r.Threshold,
                    Duration = r.Duration
                },
                Severity = r.Severity,
                DeviceType = r.DeviceType
            })
            .ToList();

        return filtered;
    }
}
