using ETOP.Application.Common.Models;
using ETOP.Application.RealTime.DTOs;
using ETOP.Application.RealTime.Interfaces;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.Events;
using ETOP.RealTime.Hubs;
using ETOP.RealTime.Services;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace ETOP.Tests.UnitTests.RealTime;

public class TelemetryUpdateDtoTests
{
    [Fact]
    public void TelemetryUpdateDto_ShouldHaveCorrectProperties()
    {
        var tenantId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        var timestamp = DateTime.UtcNow;
        var metrics = new Dictionary<string, object>
        {
            ["rssi"] = 90,
            ["battery"] = 95.5,
            ["stream"] = "device-telemetry"
        };

        var dto = new TelemetryUpdateDto
        {
            TenantId = tenantId,
            DeviceId = deviceId,
            Timestamp = timestamp,
            Metrics = metrics
        };

        dto.TenantId.Should().Be(tenantId);
        dto.DeviceId.Should().Be(deviceId);
        dto.Timestamp.Should().Be(timestamp);
        dto.Metrics.Should().HaveCount(3);
        dto.Metrics["rssi"].Should().Be(90);
        dto.Metrics["battery"].Should().Be(95.5);
    }

    [Fact]
    public void TelemetryUpdateDto_DefaultMetricsShouldBeEmpty()
    {
        var dto = new TelemetryUpdateDto();
        dto.Metrics.Should().NotBeNull().And.BeEmpty();
    }
}

public class TelemetryHubGroupNameTests
{
    [Fact]
    public void GetDeviceGroupName_ShouldReturnCorrectFormat()
    {
        var tenantId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();

        var groupName = TelemetryHub.GetDeviceGroupName(tenantId, deviceId);

        groupName.Should().Be($"tenant-{tenantId}-device-{deviceId}");
    }

    [Fact]
    public void GetDeviceGroupName_DifferentTenantsShouldProduceDifferentGroups()
    {
        var deviceId = Guid.NewGuid();
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();

        var group1 = TelemetryHub.GetDeviceGroupName(tenant1, deviceId);
        var group2 = TelemetryHub.GetDeviceGroupName(tenant2, deviceId);

        group1.Should().NotBe(group2);
    }

    [Fact]
    public void GetDeviceGroupName_DifferentDevicesShouldProduceDifferentGroups()
    {
        var tenantId = Guid.NewGuid();
        var device1 = Guid.NewGuid();
        var device2 = Guid.NewGuid();

        var group1 = TelemetryHub.GetDeviceGroupName(tenantId, device1);
        var group2 = TelemetryHub.GetDeviceGroupName(tenantId, device2);

        group1.Should().NotBe(group2);
    }
}

public class TelemetryBroadcastHandlerTests
{
    private readonly Mock<ITelemetryBroadcaster> _broadcasterMock;
    private readonly TelemetryBroadcastHandler _handler;

    public TelemetryBroadcastHandlerTests()
    {
        _broadcasterMock = new Mock<ITelemetryBroadcaster>();
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<TelemetryBroadcastHandler>.Instance;
        _handler = new TelemetryBroadcastHandler(_broadcasterMock.Object, logger);
    }

    [Fact]
    public async Task Handle_ShouldMapDomainEventToDtoAndBroadcast()
    {
        var deviceId = Guid.NewGuid();
        var timestamp = DateTime.UtcNow;
        var domainEvent = new TelemetryReceivedEvent(
            deviceId, "device-telemetry", "rssi", 85.0, "dBm",
            timestamp, TelemetryNormalizationStatus.Valid);

        var notification = new DomainEventNotification<TelemetryReceivedEvent>(domainEvent);

        await _handler.Handle(notification, CancellationToken.None);

        _broadcasterMock.Verify(b => b.BroadcastTelemetryAsync(
            It.Is<TelemetryUpdateDto>(dto =>
                dto.DeviceId == deviceId &&
                dto.Timestamp == timestamp &&
                dto.Metrics.ContainsKey("rssi") &&
                dto.Metrics["rssi"].Equals(85.0) &&
                dto.Metrics["stream"].Equals("device-telemetry") &&
                dto.Metrics["unit"].Equals("dBm") &&
                dto.Metrics["validationStatus"].Equals("Valid")),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }
}

public class TelemetryBroadcasterTests
{
    private readonly Mock<IHubContext<TelemetryHub>> _hubContextMock;
    private readonly TelemetryBroadcaster _broadcaster;

    public TelemetryBroadcasterTests()
    {
        _hubContextMock = new Mock<IHubContext<TelemetryHub>>();
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<TelemetryBroadcaster>.Instance;
        _broadcaster = new TelemetryBroadcaster(_hubContextMock.Object, logger);
    }

    [Fact]
    public async Task BroadcastTelemetryAsync_ShouldSendToCorrectGroup()
    {
        var tenantId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        var expectedGroup = $"tenant-{tenantId}-device-{deviceId}";

        var clientProxyMock = new Mock<IClientProxy>();
        _hubContextMock.Setup(h => h.Clients.Group(expectedGroup)).Returns(clientProxyMock.Object);

        var update = new TelemetryUpdateDto
        {
            TenantId = tenantId,
            DeviceId = deviceId,
            Timestamp = DateTime.UtcNow,
            Metrics = new Dictionary<string, object> { ["rssi"] = 90 }
        };

        await _broadcaster.BroadcastTelemetryAsync(update);

        _hubContextMock.Verify(h => h.Clients.Group(expectedGroup), Times.Once);
    }
}
