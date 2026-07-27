using FluentValidation;

namespace ETOP.Application.Devices.Commands.SendCommand;

public class SendCommandCommandValidator : AbstractValidator<SendCommandCommand>
{
    public SendCommandCommandValidator()
    {
        RuleFor(x => x.TenantId)
            .NotEmpty();

        RuleFor(x => x.DeviceId)
            .NotEmpty();

        RuleFor(x => x.CommandType)
            .NotEmpty()
            .MaximumLength(100);
    }
}
