using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Events;
using ETOP.Domain.Enums;
using ETOP.Domain.Devices.ValueObjects;
using Xunit;

namespace ETOP.Tests.UnitTests.Domain.Devices;

public class DeviceTests
{
    private readonly Guid _tenantId = Guid.NewGuid();

    [Fact]
    public void Device_Constructor_ShouldCreateDeviceWithCorrectProperties()
    {
        var device = new Device(
            _tenantId,
            "Test Device",
            "SN-001",
            "Model-A",
            "1.0.0",
            "TestCorp",
            DeviceStatus.Offline,
            "device-type-1");

        Assert.Equal(_tenantId, device.TenantId);
        Assert.Equal("Test Device", device.DeviceName);
        Assert.Equal("SN-001", device.SerialNumber);
        Assert.Equal(DeviceStatus.Offline, device.Status);
    }

    [Fact]
    public void Device_Constructor_ShouldPublishDeviceCreatedEvent()
    {
        var device = new Device(
            _tenantId,
            "Test Device",
            "SN-001",
            "Model-A",
            "1.0.0",
            "TestCorp",
            DeviceStatus.Offline,
            "device-type-1");

        var domainEvent = device.DomainEvents.OfType<DeviceCreatedEvent>().FirstOrDefault();
        Assert.NotNull(domainEvent);
        Assert.Equal(device.Id, domainEvent.DeviceId);
    }

    [Fact]
    public void Device_Connect_ShouldSetStatusOnline()
    {
        var device = CreateDefaultDevice();
        device.Connect("adapter-1");

        Assert.Equal(DeviceStatus.Online, device.Status);
        Assert.Equal("adapter-1", device.AdapterId);
    }

    [Fact]
    public void Device_Connect_ShouldPublishDeviceConnectedEvent()
    {
        var device = CreateDefaultDevice();
        device.Connect("adapter-1");

        var domainEvent = device.DomainEvents.OfType<DeviceConnectedEvent>().FirstOrDefault();
        Assert.NotNull(domainEvent);
        Assert.Equal("adapter-1", domainEvent.AdapterId);
    }

    [Fact]
    public void Device_Disconnect_ShouldSetStatusOffline()
    {
        var device = CreateDefaultDevice();
        device.Connect("adapter-1");
        device.Disconnect("adapter-1");

        Assert.Equal(DeviceStatus.Offline, device.Status);
        Assert.Null(device.AdapterId);
    }

    [Fact]
    public void Device_Disconnect_ShouldPublishDeviceDisconnectedEvent()
    {
        var device = CreateDefaultDevice();
        device.Connect("adapter-1");
        device.Disconnect("adapter-1");

        var domainEvent = device.DomainEvents.OfType<DeviceDisconnectedEvent>().FirstOrDefault();
        Assert.NotNull(domainEvent);
        Assert.Equal("adapter-1", domainEvent.AdapterId);
    }

    [Fact]
    public void Device_SetStatus_ShouldPublishDeviceStatusChangedEvent()
    {
        var device = CreateDefaultDevice();
        device.SetStatus(DeviceStatus.Degraded);

        var domainEvent = device.DomainEvents.OfType<DeviceStatusChangedEvent>().FirstOrDefault();
        Assert.NotNull(domainEvent);
        Assert.Equal(DeviceStatus.Offline, domainEvent.OldStatus);
        Assert.Equal(DeviceStatus.Degraded, domainEvent.NewStatus);
    }

    [Fact]
    public void Device_UpdateFirmware_ShouldPublishDeviceFirmwareUpdatedEvent()
    {
        var device = CreateDefaultDevice();
        device.UpdateFirmware("2.0.0");

        Assert.Equal("2.0.0", device.FirmwareVersion);
        var domainEvent = device.DomainEvents.OfType<DeviceFirmwareUpdatedEvent>().FirstOrDefault();
        Assert.NotNull(domainEvent);
        Assert.Equal("1.0.0", domainEvent.OldVersion);
        Assert.Equal("2.0.0", domainEvent.NewVersion);
    }

    [Fact]
    public void Device_Disable_ShouldSetStatusDecommissioned()
    {
        var device = CreateDefaultDevice();
        device.Connect("adapter-1");
        device.Disable();

        Assert.Equal(DeviceStatus.Decommissioned, device.Status);
        Assert.Null(device.AdapterId);
        Assert.Empty(device.ConnectedAdapters);
    }

    private Device CreateDefaultDevice()
    {
        return new Device(
            _tenantId,
            "Test Device",
            "SN-001",
            "Model-A",
            "1.0.0",
            "TestCorp",
            DeviceStatus.Offline,
            "device-type-1");
    }
}
