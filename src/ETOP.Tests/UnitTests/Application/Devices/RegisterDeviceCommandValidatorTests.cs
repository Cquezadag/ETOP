using ETOP.Application.Devices.Commands.RegisterDevice;
using FluentValidation.TestHelper;
using Xunit;

namespace ETOP.Tests.UnitTests.Application.Devices;

public class RegisterDeviceCommandValidatorTests
{
    private readonly RegisterDeviceCommandValidator _validator = new();

    [Fact]
    public void Validator_ShouldHaveError_WhenTenantIdIsEmpty()
    {
        var command = new RegisterDeviceCommand { TenantId = Guid.Empty };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.TenantId);
    }

    [Fact]
    public void Validator_ShouldHaveError_WhenDeviceNameIsEmpty()
    {
        var command = new RegisterDeviceCommand { TenantId = Guid.NewGuid(), DeviceName = "" };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.DeviceName);
    }

    [Fact]
    public void Validator_ShouldHaveError_WhenSerialNumberIsEmpty()
    {
        var command = new RegisterDeviceCommand { TenantId = Guid.NewGuid(), SerialNumber = "" };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.SerialNumber);
    }

    [Fact]
    public void Validator_ShouldNotHaveError_WhenCommandIsValid()
    {
        var command = new RegisterDeviceCommand
        {
            TenantId = Guid.NewGuid(),
            DeviceName = "Test Device",
            SerialNumber = "SN-001",
            Model = "Model-A",
            FirmwareVersion = "1.0.0",
            Manufacturer = "TestCorp",
            DeviceTypeId = "device-type-1"
        };
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }
}
