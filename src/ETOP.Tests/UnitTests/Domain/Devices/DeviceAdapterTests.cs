using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.Events;
using ETOP.Domain.Devices.ValueObjects;
using Xunit;

namespace ETOP.Tests.UnitTests.Domain.Devices;

public class DeviceAdapterTests
{
    [Fact]
    public void DeviceAdapter_Constructor_ShouldPublishAdapterDiscoveredEvent()
    {
        var adapter = new DeviceAdapter("adapter-1", "Test Adapter", "1.0.0", "TestCorp");

        var domainEvent = adapter.DomainEvents.OfType<AdapterDiscoveredEvent>().FirstOrDefault();
        Assert.NotNull(domainEvent);
        Assert.Equal("adapter-1", domainEvent.AdapterId);
        Assert.Equal(AdapterStatus.Discovered, adapter.Status);
    }

    [Fact]
    public void DeviceAdapter_Register_ShouldSetStatusRegistered()
    {
        var adapter = CreateDefaultAdapter();
        var config = new AdapterConfiguration("adapter-1", Guid.Empty, "tcp://localhost:5000");
        adapter.Register(config);

        Assert.Equal(AdapterStatus.Registered, adapter.Status);
        Assert.NotNull(adapter.Configuration);
    }

    [Fact]
    public void DeviceAdapter_Register_ShouldPublishAdapterRegisteredEvent()
    {
        var adapter = CreateDefaultAdapter();
        var config = new AdapterConfiguration("adapter-1", Guid.Empty, "tcp://localhost:5000");
        adapter.Register(config);

        var domainEvent = adapter.DomainEvents.OfType<AdapterRegisteredEvent>().FirstOrDefault();
        Assert.NotNull(domainEvent);
        Assert.Equal("adapter-1", domainEvent.AdapterId);
    }

    [Fact]
    public void DeviceAdapter_Connect_ShouldSetStatusConnected()
    {
        var adapter = CreateDefaultAdapter();
        adapter.Connect(AdapterHealth.Healthy());

        Assert.Equal(AdapterStatus.Connected, adapter.Status);
    }

    [Fact]
    public void DeviceAdapter_Connect_ShouldPublishAdapterConnectedEvent()
    {
        var adapter = CreateDefaultAdapter();
        adapter.Connect(AdapterHealth.Healthy());

        var domainEvent = adapter.DomainEvents.OfType<AdapterConnectedEvent>().FirstOrDefault();
        Assert.NotNull(domainEvent);
    }

    [Fact]
    public void DeviceAdapter_UpdateHealth_Healthy_ShouldSetActive()
    {
        var adapter = CreateDefaultAdapter();
        adapter.Connect(AdapterHealth.Healthy());
        adapter.UpdateHealth(AdapterHealth.Healthy());

        Assert.Equal(AdapterStatus.Active, adapter.Status);
    }

    [Fact]
    public void DeviceAdapter_UpdateHealth_Degraded_ShouldSetDegraded()
    {
        var adapter = CreateDefaultAdapter();
        adapter.Connect(AdapterHealth.Healthy());
        adapter.UpdateHealth(AdapterHealth.Degraded("Partial failure"));

        Assert.Equal(AdapterStatus.Degraded, adapter.Status);
    }

    [Fact]
    public void DeviceAdapter_UpdateHealth_ShouldPublishAdapterHealthChangedEvent()
    {
        var adapter = CreateDefaultAdapter();
        adapter.Connect(AdapterHealth.Healthy());
        adapter.UpdateHealth(AdapterHealth.Degraded("Partial failure"));

        var domainEvent = adapter.DomainEvents.OfType<AdapterHealthChangedEvent>().FirstOrDefault();
        Assert.NotNull(domainEvent);
        Assert.Equal(HealthStatus.Healthy, domainEvent.OldStatus);
        Assert.Equal(HealthStatus.Degraded, domainEvent.NewStatus);
    }

    [Fact]
    public void DeviceAdapter_Disconnect_ShouldSetStatusDisconnected()
    {
        var adapter = CreateDefaultAdapter();
        adapter.Connect(AdapterHealth.Healthy());
        adapter.Disconnect();

        Assert.Equal(AdapterStatus.Disconnected, adapter.Status);
    }

    [Fact]
    public void DeviceAdapter_Disconnect_ShouldPublishAdapterDisconnectedEvent()
    {
        var adapter = CreateDefaultAdapter();
        adapter.Connect(AdapterHealth.Healthy());
        adapter.Disconnect();

        var domainEvent = adapter.DomainEvents.OfType<AdapterDisconnectedEvent>().FirstOrDefault();
        Assert.NotNull(domainEvent);
    }

    private DeviceAdapter CreateDefaultAdapter()
    {
        return new DeviceAdapter("adapter-1", "Test Adapter", "1.0.0", "TestCorp");
    }
}
