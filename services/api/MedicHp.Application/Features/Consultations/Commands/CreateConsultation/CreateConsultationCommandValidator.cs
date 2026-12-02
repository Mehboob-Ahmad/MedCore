using FluentValidation;

namespace MedicHp.Application.Features.Consultations.Commands.CreateConsultation;

public class CreateConsultationCommandValidator : AbstractValidator<CreateConsultationCommand>
{
    public CreateConsultationCommandValidator()
    {
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.Diagnosis).NotEmpty().MinimumLength(2).MaximumLength(1000);
        RuleFor(x => x.ChiefComplaint).MaximumLength(1000);
        RuleFor(x => x.Symptoms).MaximumLength(2000);
        RuleFor(x => x.TreatmentPlan).MaximumLength(4000);
        RuleFor(x => x.ClinicalNotes).MaximumLength(4000);
        RuleFor(x => x.PatientNotes).MaximumLength(2000);
        RuleFor(x => x.PrivateNotes).MaximumLength(2000);
        RuleFor(x => x.VisitType).MaximumLength(50);
    }
}

