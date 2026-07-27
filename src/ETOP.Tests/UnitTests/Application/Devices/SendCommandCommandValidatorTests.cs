using ETOP.Application.Devices.Commands.SendCommand;
using FluentValidation.TestHelper;
using Xunit;

namespace ETOP.Tests.UnitTests.Application.Devices;

public class SendCommandCommandValidatorTests
{
    private readonly SendCommandCommandValidator _validator = new();

    [Fact]
    public void Validator_ShouldHaveError_WhenTenantIdIsEmpty()
    {
        var command = new SendCommandCommand { TenantId = Guid.Empty };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.TenantId);
    }

    [Fact]
    public void Validator_ShouldHaveError_WhenDeviceIdIsEmpty()
    {
        var command = new SendCommandCommand { TenantId = Guid.NewGuid(), DeviceId = Guid.Empty };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.DeviceId);
    }

    [Fact]
    public void Validator_ShouldHaveError_WhenCommandTypeIsEmpty()
    {
        var command = new SendCommandCommand { TenantId = Guid.NewGuid(), DeviceId = Guid.NewGuid(), CommandType = "" };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.CommandType);
    }

    [Fact]
    public void Validator_ShouldNotHaveError_WhenCommandIsValid()
    {
        var command = new SendCommandCommand
        {
            TenantId = Guid.NewGuid(),
            DeviceId = Guid.NewGuid(),
            CommandType = "reboot"
        };
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }
}
