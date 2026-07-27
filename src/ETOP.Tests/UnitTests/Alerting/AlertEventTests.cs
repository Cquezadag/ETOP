using ETOP.Alerting.Events;
using FluentAssertions;
using Xunit;

namespace ETOP.Tests.UnitTests.Alerting;

public class AlertEventTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _deviceId = Guid.NewGuid();

    [Fact]
    public void TelemetryThresholdExceededEvent_ShouldInitializeCorrectly()
    {
        var evt = new TelemetryThresholdExceededEvent(
            _tenantId, _deviceId, "LOW_RSSI", "rssi", 5.0, 10.0, "High");

        evt.TenantId.Should().Be(_tenantId);
        evt.DeviceId.Should().Be(_deviceId);
        evt.RuleId.Should().Be("LOW_RSSI");
        evt.MetricName.Should().Be("rssi");
        evt.ActualValue.Should().Be(5.0);
        evt.Threshold.Should().Be(10.0);
        evt.Severity.Should().Be("High");
        evt.EventType.Should().Be("TelemetryThresholdExceeded");
    }

    [Fact]
    public void DeviceOfflineDetectedEvent_ShouldInitializeCorrectly()
    {
        var lastSeen = DateTime.UtcNow.AddMinutes(-10);
        var duration = TimeSpan.FromMinutes(10);

        var evt = new DeviceOfflineDetectedEvent(_tenantId, _deviceId, lastSeen, duration);

        evt.TenantId.Should().Be(_tenantId);
        evt.DeviceId.Should().Be(_deviceId);
        evt.LastSeenAt.Should().Be(lastSeen);
        evt.OfflineDuration.Should().Be(duration);
        evt.EventType.Should().Be("DeviceOfflineDetected");
    }

    [Fact]
    public void SignalQualityChangedEvent_ShouldInitializeCorrectly()
    {
        var evt = new SignalQualityChangedEvent(_tenantId, _deviceId, 20.0, 8.0, "Fair");

        evt.TenantId.Should().Be(_tenantId);
        evt.DeviceId.Should().Be(_deviceId);
        evt.PreviousRssi.Should().Be(20.0);
        evt.CurrentRssi.Should().Be(8.0);
        evt.QualityLevel.Should().Be("Fair");
        evt.EventType.Should().Be("SignalQualityChanged");
    }
}
