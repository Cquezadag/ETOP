using ETOP.Application.Devices.Ports;
using ETOP.Application.Devices.Services;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;
using FluentAssertions;
using Moq;
using Xunit;

namespace ETOP.Tests.UnitTests.Infrastructure;

public class InMemoryAdapterRegistryTests
{
    private readonly InMemoryAdapterRegistry _registry = new();

    private static DeviceAdapter CreateTestAdapter(string adapterId = "test-adapter", string manufacturer = "TestMfg", params string[] deviceTypes)
    {
        var types = deviceTypes.Length > 0 ? deviceTypes : new[] { "test-device" };
        return new DeviceAdapter(adapterId, "Test Adapter", "1.0.0", manufacturer, types);
    }

    private static AdapterConfiguration CreateTestConfig(string adapterId = "test-adapter")
    {
        return new AdapterConfiguration(adapterId, Guid.NewGuid(), "tcp://localhost:5000");
    }

    [Fact]
    public async Task RegisterAdapter_ShouldAddToRegistry()
    {
        var adapter = CreateTestAdapter();
        var config = CreateTestConfig();

        var result = await _registry.RegisterAdapterAsync(adapter, config);

        result.Should().NotBeNull();
        result.AdapterId.Should().Be("test-adapter");
        (await _registry.AdapterExistsAsync("test-adapter")).Should().BeTrue();
    }

    [Fact]
    public async Task GetAdapter_ShouldReturnRegisteredAdapter()
    {
        var adapter = CreateTestAdapter();
        await _registry.RegisterAdapterAsync(adapter, CreateTestConfig());

        var result = await _registry.GetAdapterAsync("test-adapter");

        result.Should().NotBeNull();
        result!.AdapterId.Should().Be("test-adapter");
    }

    [Fact]
    public async Task GetAdapter_ShouldReturnNull_WhenNotExists()
    {
        var result = await _registry.GetAdapterAsync("nonexistent");
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAllAdapters_ShouldReturnAll()
    {
        await _registry.RegisterAdapterAsync(CreateTestAdapter("a1"), CreateTestConfig("a1"));
        await _registry.RegisterAdapterAsync(CreateTestAdapter("a2"), CreateTestConfig("a2"));

        var result = await _registry.GetAllAdaptersAsync();

        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetAdaptersByStatus_ShouldFilterCorrectly()
    {
        var adapter = CreateTestAdapter();
        await _registry.RegisterAdapterAsync(adapter, CreateTestConfig());

        var result = await _registry.GetAdaptersByStatusAsync(AdapterStatus.Registered);

        result.Should().HaveCount(1);
        result[0].AdapterId.Should().Be("test-adapter");
    }

    [Fact]
    public async Task GetAdaptersByManufacturer_ShouldFilterCorrectly()
    {
        await _registry.RegisterAdapterAsync(CreateTestAdapter("a1", "MfgA"), CreateTestConfig("a1"));
        await _registry.RegisterAdapterAsync(CreateTestAdapter("a2", "MfgB"), CreateTestConfig("a2"));
        await _registry.RegisterAdapterAsync(CreateTestAdapter("a3", "MfgA"), CreateTestConfig("a3"));

        var result = await _registry.GetAdaptersByManufacturerAsync("MfgA");

        result.Should().HaveCount(2);
        result.Should().AllSatisfy(a => a.Manufacturer.Should().Be("MfgA"));
    }

    [Fact]
    public async Task GetAdaptersByDeviceType_ShouldFilterCorrectly()
    {
        await _registry.RegisterAdapterAsync(CreateTestAdapter("a1", "MfgA", "type-a", "type-b"), CreateTestConfig("a1"));
        await _registry.RegisterAdapterAsync(CreateTestAdapter("a2", "MfgA", "type-b", "type-c"), CreateTestConfig("a2"));
        await _registry.RegisterAdapterAsync(CreateTestAdapter("a3", "MfgA", "type-d"), CreateTestConfig("a3"));

        var result = await _registry.GetAdaptersByDeviceTypeAsync("type-b");

        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task FindAdapterForDevice_ShouldMatchByManufacturerAndType()
    {
        await _registry.RegisterAdapterAsync(CreateTestAdapter("a1", "IsatPhone", "isatphone", "isatdock"), CreateTestConfig("a1"));
        await _registry.RegisterAdapterAsync(CreateTestAdapter("a2", "Iridium", "iridium"), CreateTestConfig("a2"));

        var result = await _registry.FindAdapterForDeviceAsync("IsatPhone", "ModelX", "isatphone");

        result.Should().NotBeNull();
        result!.AdapterId.Should().Be("a1");
    }

    [Fact]
    public async Task FindAdapterForDevice_ShouldFallbackToDeviceTypeOnly()
    {
        await _registry.RegisterAdapterAsync(CreateTestAdapter("a1", "UnknownMfg", "isatphone"), CreateTestConfig("a1"));

        var result = await _registry.FindAdapterForDeviceAsync("SomeOtherMfg", "ModelX", "isatphone");

        result.Should().NotBeNull();
        result!.AdapterId.Should().Be("a1");
    }

    [Fact]
    public async Task RemoveAdapter_ShouldRemoveFromRegistry()
    {
        await _registry.RegisterAdapterAsync(CreateTestAdapter(), CreateTestConfig());

        await _registry.RemoveAdapterAsync("test-adapter");

        (await _registry.AdapterExistsAsync("test-adapter")).Should().BeFalse();
    }

    [Fact]
    public async Task UpdateAdapterStatus_ShouldUpdateAdapter()
    {
        var adapter = CreateTestAdapter();
        await _registry.RegisterAdapterAsync(adapter, CreateTestConfig());

        await _registry.UpdateAdapterStatusAsync("test-adapter", AdapterStatus.Connected);

        var updated = await _registry.GetAdapterAsync("test-adapter");
        updated.Should().NotBeNull();
    }
}
