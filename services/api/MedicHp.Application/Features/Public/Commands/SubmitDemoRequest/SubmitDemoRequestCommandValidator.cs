using FluentValidation;

namespace MedicHp.Application.Features.Public.Commands.SubmitDemoRequest;

public class SubmitDemoRequestCommandValidator : AbstractValidator<SubmitDemoRequestCommand>
{
    public SubmitDemoRequestCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(40);
        RuleFor(x => x.ProfessionalType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Specialization).NotEmpty().MaximumLength(150);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ClinicOrHospital).NotEmpty().MaximumLength(200);
        RuleFor(x => x.YearsOfExperience).InclusiveBetween(0, 80);
        RuleFor(x => x.ProfessionalQualification).MaximumLength(200);
        RuleFor(x => x.AdditionalInformation).MaximumLength(2000);

        RuleFor(x => x.DegreeImageUrl)
            .Must(IsSafeDocumentUrl)
            .When(x => !string.IsNullOrWhiteSpace(x.DegreeImageUrl))
            .WithMessage("Invalid document URL scheme.");

        RuleFor(x => x.LicenseImageUrl)
            .Must(IsSafeDocumentUrl)
            .When(x => !string.IsNullOrWhiteSpace(x.LicenseImageUrl))
            .WithMessage("Invalid document URL scheme.");
    }

    private static bool IsSafeDocumentUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return true;
        var trimmed = url.Trim();
        return trimmed.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }
}

