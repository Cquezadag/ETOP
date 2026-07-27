using FluentValidation;

namespace ETOP.Application.Organizations.Commands.CreateOrganization;

public class CreateOrganizationCommandValidator : AbstractValidator<CreateOrganizationCommand>
{
    public CreateOrganizationCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(2)
            .MaximumLength(255);

        RuleFor(x => x.Slug)
            .NotEmpty()
            .MinimumLength(2)
            .MaximumLength(255)
            .Matches("^[a-z0-9]+(?:-[a-z0-9]+)*$").WithMessage("Slug must be URL-safe (lowercase alphanumeric with hyphens)");

        RuleFor(x => x.Plan)
            .NotEmpty()
            .Must(plan => Enum.TryParse<Domain.Organizations.Enums.SubscriptionPlan>(plan, ignoreCase: true, out _))
            .WithMessage("Invalid plan. Valid plans: Free, Starter, Professional, Enterprise");
    }
}
