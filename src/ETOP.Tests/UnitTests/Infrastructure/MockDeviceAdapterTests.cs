using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;
using ETOP.MockAdapter;
using FluentAssertions;
using Xunit;

namespace ETOP.Tests.UnitTests.Infrastructure;

public class MockDeviceAdapterTests
{
    private readonly MockDeviceAdapter _adapter = new();
    private static AdapterConfiguration CreateConfig() => new("mock-adapter", Guid.NewGuid(), "mock://localhost");

    [Fact]
    public void AdapterId_ShouldBeMockAdapter()
    {
        _adapter.AdapterId.Should().Be("mock-adapter");
    }

    [Fact]
    public void Manufacturer_ShouldBeETOP()
    {
        _adapter.Manufacturer.Should().Be("ETOP");
    }

    [Fact]
    public void SupportedDeviceTypes_ShouldIncludeMockTypes()
    {
        _adapter.SupportedDeviceTypes.Should().Contain("mock-device");
        _adapter.SupportedDeviceTypes.Should().Contain("mock-isatphone");
        _adapter.SupportedDeviceTypes.Should().Contain("mock-isatdock");
    }

    [Fact]
    public void Capabilities_ShouldSupportTelemetryAndCommands()
    {
        _adapter.Capabilities.SupportsRealTimeTelemetry.Should().BeTrue();
        _adapter.Capabilities.SupportsCommandExecution.Should().BeTrue();
    }

    [Fact]
    public async Task Connect_ShouldSetOnline()
    {
        var connection = await _adapter.ConnectAsync(CreateConfig());

        connection.Should().NotBeNull();
        _adapter.State.IsOnline.Should().BeTrue();
        _adapter.State.ConnectedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Disconnect_ShouldSetOffline()
    {
        await _adapter.ConnectAsync(CreateConfig());
        await _adapter.DisconnectAsync();

        _adapter.State.IsOnline.Should().BeFalse();
        _adapter.State.DisconnectedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task CheckHealth_ShouldReturnHealthy_WhenOnline()
    {
        await _adapter.ConnectAsync(CreateConfig());

        var health = await _adapter.CheckHealthAsync();

        health.Status.Should().Be(HealthStatus.Healthy);
    }

    [Fact]
    public async Task CheckHealth_ShouldReturnUnhealthy_WhenOffline()
    {
        var health = await _adapter.CheckHealthAsync();

        health.Status.Should().Be(HealthStatus.Unhealthy);
    }

    [Fact]
    public async Task SimulateTelemetry_ShouldUpdateState()
    {
        await _adapter.ConnectAsync(CreateConfig());
        _adapter.SetRssi(25);

        _adapter.State.Rssi.Should().Be(25);
    }

    [Fact]
    public void SetBatteryLevel_ShouldUpdateState()
    {
        _adapter.SetBatteryLevel(42);

        _adapter.State.BatteryLevel.Should().Be(42);
    }

    [Fact]
    public void SetOnline_ShouldToggleState()
    {
        _adapter.SetOnline(true);
        _adapter.State.IsOnline.Should().BeTrue();

        _adapter.SetOnline(false);
        _adapter.State.IsOnline.Should().BeFalse();
    }

    [Fact]
    public void SimulateAlarm_ShouldReturnAlarm()
    {
        _adapter.SetOnline(true);

        var alarm = _adapter.SimulateAlarm("LowBattery", "High");

        alarm.Should().NotBeNull();
        alarm!.AlarmType.Should().Be("LowBattery");
        alarm.Severity.Should().Be("High");
        _adapter.State.ActiveAlarms.Should().ContainSingle(a => a.AlarmId == alarm.AlarmId);
    }

    [Fact]
    public void SimulateAlarm_ShouldReturnNull_WhenOffline()
    {
        _adapter.SetOnline(false);

        var alarm = _adapter.SimulateAlarm("Test", "Low");

        alarm.Should().BeNull();
    }

    [Fact]
    public async Task SimulateIncomingCall_ShouldReturnCall()
    {
        await _adapter.ConnectAsync(CreateConfig());
        _adapter.SetCallEnabled(true);

        var call = _adapter.SimulateIncomingCall();

        call.Should().NotBeNull();
        call!.Direction.Should().Be("Incoming");
        call.CallerNumber.Should().StartWith("+");
        _adapter.State.TotalCalls.Should().Be(1);
    }

    [Fact]
    public async Task SimulateIncomingCall_ShouldReturnNull_WhenCallDisabled()
    {
        await _adapter.ConnectAsync(CreateConfig());
        _adapter.SetCallEnabled(false);

        var call = _adapter.SimulateIncomingCall();

        call.Should().BeNull();
    }

    [Fact]
    public async Task SimulateOutgoingCall_ShouldReturnCall()
    {
        await _adapter.ConnectAsync(CreateConfig());
        _adapter.SetCallEnabled(true);

        var call = _adapter.SimulateOutgoingCall("+1234567890");

        call.Should().NotBeNull();
        call!.Direction.Should().Be("Outgoing");
        call.CallerNumber.Should().Be("+1234567890");
    }

    [Fact]
    public async Task StartStopSimulation_ShouldToggleSimulation()
    {
        await _adapter.ConnectAsync(CreateConfig());

        _adapter.StartSimulation(TimeSpan.FromSeconds(1));
        await Task.Delay(100);
        _adapter.State.LastTelemetryAt.Should().NotBeNull();

        _adapter.StopSimulation();
    }

    [Fact]
    public async Task GetTelemetryHistory_ShouldReturnHistory()
    {
        await _adapter.ConnectAsync(CreateConfig());
        _adapter.SetOnline(true);
        _adapter.StartSimulation(TimeSpan.FromMilliseconds(10));
        await Task.Delay(100);
        _adapter.StopSimulation();

        var history = _adapter.GetTelemetryHistory(10);

        history.Should().NotBeEmpty();
    }

    [Fact]
    public void Rssi_ShouldClampBetween0And30()
    {
        _adapter.SetRssi(-5);
        _adapter.State.Rssi.Should().Be(0);

        _adapter.SetRssi(50);
        _adapter.State.Rssi.Should().Be(30);
    }

    [Fact]
    public void BatteryLevel_ShouldClampBetween0And100()
    {
        _adapter.SetBatteryLevel(-10);
        _adapter.State.BatteryLevel.Should().Be(0);

        _adapter.SetBatteryLevel(150);
        _adapter.State.BatteryLevel.Should().Be(100);
    }
}
