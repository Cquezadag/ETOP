using ETOP.Application.Devices.Ports;
using ETOP.Infrastructure.Services.Devices;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace ETOP.Tests.UnitTests.Infrastructure;

public class AdapterDiagnosticsTests
{
    private readonly Mock<ILogger<AdapterDiagnostics>> _loggerMock = new();
    private readonly AdapterDiagnostics _diagnostics;

    public AdapterDiagnosticsTests()
    {
        _diagnostics = new AdapterDiagnostics(_loggerMock.Object);
    }

    [Fact]
    public void LogAdapterStarted_ShouldUpdateLastActivity()
    {
        _diagnostics.LogAdapterStarted("adapter1", "Test Adapter", TimeSpan.FromMilliseconds(150));

        var metrics = _diagnostics.GetMetrics("adapter1");
        metrics.LastActivityAt.Should().NotBeNull();
        metrics.LastActivityAt!.Value.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void LogCommandDispatched_ShouldIncrementCounter()
    {
        _diagnostics.LogCommandDispatched("adapter1", Guid.NewGuid(), "GET_STATUS");

        var metrics = _diagnostics.GetMetrics("adapter1");
        metrics.CommandsDispatched.Should().Be(1);
        metrics.LastCommandAt.Should().NotBeNull();
    }

    [Fact]
    public void LogCommandCompleted_Success_ShouldIncrementSucceeded()
    {
        var commandId = Guid.NewGuid();
        _diagnostics.LogCommandDispatched("adapter1", commandId, "ECHO");
        _diagnostics.LogCommandCompleted("adapter1", commandId, TimeSpan.FromMilliseconds(50), true);

        var metrics = _diagnostics.GetMetrics("adapter1");
        metrics.CommandsSucceeded.Should().Be(1);
        metrics.CommandsFailed.Should().Be(0);
        metrics.AverageCommandDurationMs.Should().Be(50);
    }

    [Fact]
    public void LogCommandCompleted_Failure_ShouldIncrementFailed()
    {
        _diagnostics.LogCommandCompleted("adapter1", Guid.NewGuid(), TimeSpan.FromMilliseconds(100), false);

        var metrics = _diagnostics.GetMetrics("adapter1");
        metrics.CommandsFailed.Should().Be(1);
        metrics.CommandsSucceeded.Should().Be(0);
    }

    [Fact]
    public void LogCommandCompleted_AverageDuration_ShouldCalculateCorrectly()
    {
        _diagnostics.LogCommandCompleted("adapter1", Guid.NewGuid(), TimeSpan.FromMilliseconds(100), true);
        _diagnostics.LogCommandCompleted("adapter1", Guid.NewGuid(), TimeSpan.FromMilliseconds(200), true);

        var metrics = _diagnostics.GetMetrics("adapter1");
        metrics.AverageCommandDurationMs.Should().Be(150);
    }

    [Fact]
    public void LogConnectionCreated_ShouldIncrementCounter()
    {
        _diagnostics.LogConnectionCreated("adapter1", "conn-1", "tcp://localhost:5000");

        var metrics = _diagnostics.GetMetrics("adapter1");
        metrics.ConnectionsCreated.Should().Be(1);
    }

    [Fact]
    public void LogConnectionClosed_ShouldIncrementCounter()
    {
        _diagnostics.LogConnectionClosed("adapter1", "conn-1", "Manual");

        var metrics = _diagnostics.GetMetrics("adapter1");
        metrics.ConnectionsClosed.Should().Be(1);
    }

    [Fact]
    public void LogHealthCheck_Healthy_ShouldIncrementCount()
    {
        _diagnostics.LogHealthCheck("adapter1", true, TimeSpan.FromMilliseconds(25));

        var metrics = _diagnostics.GetMetrics("adapter1");
        metrics.HealthCheckCount.Should().Be(1);
        metrics.HealthCheckFailures.Should().Be(0);
        metrics.LastHeartbeatAt.Should().NotBeNull();
    }

    [Fact]
    public void LogHealthCheck_Unhealthy_ShouldIncrementFailures()
    {
        _diagnostics.LogHealthCheck("adapter1", false, TimeSpan.FromMilliseconds(5000));

        var metrics = _diagnostics.GetMetrics("adapter1");
        metrics.HealthCheckCount.Should().Be(1);
        metrics.HealthCheckFailures.Should().Be(1);
    }

    [Fact]
    public void LogTelemetryReceived_ShouldIncrementCounter()
    {
        _diagnostics.LogTelemetryReceived("adapter1", 5);

        var metrics = _diagnostics.GetMetrics("adapter1");
        metrics.TelemetryPointsReceived.Should().Be(5);
        metrics.LastTelemetryAt.Should().NotBeNull();
    }

    [Fact]
    public void LogAdapterReconnected_ShouldIncrementReconnectCount()
    {
        _diagnostics.LogAdapterReconnected("adapter1", 3);

        var metrics = _diagnostics.GetMetrics("adapter1");
        metrics.ReconnectCount.Should().Be(3);
    }

    [Fact]
    public void LogLatencySample_ShouldUpdateAverage()
    {
        _diagnostics.LogLatencySample("adapter1", 10);
        _diagnostics.LogLatencySample("adapter1", 20);

        var metrics = _diagnostics.GetMetrics("adapter1");
        metrics.AverageLatencyMs.Should().Be(15);
    }

    [Fact]
    public void LogHeartbeat_ShouldUpdateLastHeartbeat()
    {
        _diagnostics.LogHeartbeat("adapter1");

        var metrics = _diagnostics.GetMetrics("adapter1");
        metrics.LastHeartbeatAt.Should().NotBeNull();
    }

    [Fact]
    public void ResetMetrics_ShouldClearAllMetrics()
    {
        _diagnostics.LogCommandDispatched("adapter1", Guid.NewGuid(), "TEST");
        _diagnostics.LogTelemetryReceived("adapter1", 10);

        _diagnostics.ResetMetrics("adapter1");

        var metrics = _diagnostics.GetMetrics("adapter1");
        metrics.CommandsDispatched.Should().Be(0);
        metrics.TelemetryPointsReceived.Should().Be(0);
    }

    [Fact]
    public void GetMetrics_ShouldReturnDefault_WhenNoMetricsExist()
    {
        var metrics = _diagnostics.GetMetrics("nonexistent");

        metrics.Should().NotBeNull();
        metrics.AdapterId.Should().Be("nonexistent");
        metrics.CommandsDispatched.Should().Be(0);
    }
}
