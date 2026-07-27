using ETOP.Domain.AlertRules.Entities;
using FluentAssertions;
using Xunit;

namespace ETOP.Tests.UnitTests.Domain.AlertRules;

public class AlertRuleTests
{
    [Fact]
    public void CreateDefaultRule_ShouldSetIsDefaultTrue()
    {
        var rule = new AlertRule(
            "LOW_RSSI", "Low Signal", "RSSI below threshold",
            "signal-quality", "rssi", "LessThan", 10, "High");

        rule.RuleId.Should().Be("LOW_RSSI");
        rule.IsDefault.Should().BeTrue();
        rule.TenantId.Should().BeNull();
        rule.IsActive.Should().BeTrue();
    }

    [Fact]
    public void CreateTenantOverride_ShouldSetTenantIdAndIsDefaultFalse()
    {
        var tenantId = Guid.NewGuid();
        var rule = AlertRule.CreateTenantOverride(
            tenantId, "LOW_RSSI", "Low Signal Custom", "Custom threshold",
            "signal-quality", "rssi", "LessThan", 8, "Critical");

        rule.TenantId.Should().Be(tenantId);
        rule.IsDefault.Should().BeFalse();
        rule.Threshold.Should().Be(8);
        rule.Severity.Should().Be("Critical");
    }

    [Fact]
    public void UpdateThreshold_ShouldChangeValue()
    {
        var rule = new AlertRule("TEST", "Test", "Desc", "stream", "metric", "LessThan", 10, "Medium");

        rule.UpdateThreshold(20);

        rule.Threshold.Should().Be(20);
    }

    [Fact]
    public void UpdateSeverity_ShouldChangeValue()
    {
        var rule = new AlertRule("TEST", "Test", "Desc", "stream", "metric", "LessThan", 10, "Medium");

        rule.UpdateSeverity("Critical");

        rule.Severity.Should().Be("Critical");
    }

    [Fact]
    public void Deactivate_ShouldSetIsActiveFalse()
    {
        var rule = new AlertRule("TEST", "Test", "Desc", "stream", "metric", "LessThan", 10, "Medium");

        rule.Deactivate();

        rule.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Activate_ShouldSetIsActiveTrue()
    {
        var rule = new AlertRule("TEST", "Test", "Desc", "stream", "metric", "LessThan", 10, "Medium");
        rule.Deactivate();

        rule.Activate();

        rule.IsActive.Should().BeTrue();
    }

    [Fact]
    public void UpdateOperator_ShouldChangeOperatorAndThreshold()
    {
        var rule = new AlertRule("TEST", "Test", "Desc", "stream", "metric", "LessThan", 10, "Medium");

        rule.UpdateOperator("GreaterThan", 50);

        rule.Operator.Should().Be("GreaterThan");
        rule.Threshold.Should().Be(50);
    }
}
