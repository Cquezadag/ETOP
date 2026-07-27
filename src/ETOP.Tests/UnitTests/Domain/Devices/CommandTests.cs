using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Events;
using ETOP.Domain.Enums;
using Xunit;

namespace ETOP.Tests.UnitTests.Domain.Devices;

public class CommandTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _deviceId = Guid.NewGuid();

    [Fact]
    public void Command_Constructor_ShouldCreateCommandWithPendingStatus()
    {
        var command = new Command(_tenantId, _deviceId, "reboot");

        Assert.Equal(_tenantId, command.TenantId);
        Assert.Equal(_deviceId, command.DeviceId);
        Assert.Equal("reboot", command.CommandType);
        Assert.Equal(CommandStatus.Pending, command.Status);
    }

    [Fact]
    public void Command_Dispatch_ShouldSetStatusDispatched()
    {
        var command = new Command(_tenantId, _deviceId, "reboot");
        command.Dispatch();

        Assert.Equal(CommandStatus.Dispatched, command.Status);
        Assert.NotNull(command.StartedAt);
    }

    [Fact]
    public void Command_Dispatch_ShouldPublishCommandDispatchedEvent()
    {
        var command = new Command(_tenantId, _deviceId, "reboot");
        command.Dispatch();

        var domainEvent = command.DomainEvents.OfType<CommandDispatchedEvent>().FirstOrDefault();
        Assert.NotNull(domainEvent);
        Assert.Equal(command.Id, domainEvent.CommandId);
    }

    [Fact]
    public void Command_Complete_ShouldSetStatusCompleted()
    {
        var command = new Command(_tenantId, _deviceId, "status");
        command.Dispatch();
        command.Complete("OK");

        Assert.Equal(CommandStatus.Completed, command.Status);
        Assert.Equal("OK", command.ResultOutput);
        Assert.NotNull(command.CompletedAt);
    }

    [Fact]
    public void Command_Complete_ShouldPublishCommandCompletedEvent()
    {
        var command = new Command(_tenantId, _deviceId, "status");
        command.Dispatch();
        command.Complete("OK");

        var domainEvent = command.DomainEvents.OfType<CommandCompletedEvent>().FirstOrDefault();
        Assert.NotNull(domainEvent);
        Assert.True(domainEvent.Success);
    }

    [Fact]
    public void Command_Fail_ShouldSetStatusFailed()
    {
        var command = new Command(_tenantId, _deviceId, "reboot");
        command.Dispatch();
        command.Fail("Connection error", "CONN_ERROR");

        Assert.Equal(CommandStatus.Failed, command.Status);
        Assert.Equal("Connection error", command.ErrorMessage);
        Assert.Equal("CONN_ERROR", command.ErrorCode);
    }

    [Fact]
    public void Command_Fail_ShouldPublishCommandFailedEvent()
    {
        var command = new Command(_tenantId, _deviceId, "reboot");
        command.Dispatch();
        command.Fail("Connection error", "CONN_ERROR");

        var domainEvent = command.DomainEvents.OfType<CommandFailedEvent>().FirstOrDefault();
        Assert.NotNull(domainEvent);
        Assert.Equal("Connection error", domainEvent.Error);
        Assert.Equal("CONN_ERROR", domainEvent.ErrorCode);
    }

    [Fact]
    public void Command_Timeout_ShouldSetStatusTimedOut()
    {
        var command = new Command(_tenantId, _deviceId, "status");
        command.Dispatch();
        command.Timeout();

        Assert.Equal(CommandStatus.TimedOut, command.Status);
        Assert.Equal("TIMEOUT", command.ErrorCode);
    }

    [Fact]
    public void Command_Timeout_ShouldPublishCommandTimedOutEvent()
    {
        var command = new Command(_tenantId, _deviceId, "status");
        command.Dispatch();
        command.Timeout();

        var domainEvent = command.DomainEvents.OfType<CommandTimedOutEvent>().FirstOrDefault();
        Assert.NotNull(domainEvent);
    }
}
