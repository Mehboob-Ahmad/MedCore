using FluentValidation;

namespace MedicHp.Application.Features.Consultations.Commands.AddConsultationAddendum;

public class AddConsultationAddendumCommandValidator : AbstractValidator<AddConsultationAddendumCommand>
{
    public AddConsultationAddendumCommandValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Addendum content is required.")
            .MinimumLength(3)
            .MaximumLength(4000);

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Amendment reason is required.")
            .MaximumLength(500);
    }
}

