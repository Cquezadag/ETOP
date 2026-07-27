using FluentValidation;

namespace ETOP.Application.Devices.Commands.UpdateDevice;

public class UpdateDeviceCommandValidator : AbstractValidator<UpdateDeviceCommand>
{
    public UpdateDeviceCommandValidator()
    {
        RuleFor(x => x.TenantId)
            .NotEmpty();

        RuleFor(x => x.DeviceId)
            .NotEmpty();

        RuleFor(x => x.DeviceName)
            .NotEmpty()
            .MinimumLength(2)
            .MaximumLength(200);

        RuleFor(x => x.Model)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Manufacturer)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.DeviceTypeId)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.SerialNumber)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Description)
            .MaximumLength(2000);

        RuleFor(x => x.Location)
            .MaximumLength(500);

        RuleFor(x => x.Status)
            .Must(s => string.IsNullOrEmpty(s) || new[] { "Online", "Offline", "Degraded", "Maintenance", "Decommissioned" }.Contains(s))
            .WithMessage("Status must be one of: Online, Offline, Degraded, Maintenance, Decommissioned");
    }
}
