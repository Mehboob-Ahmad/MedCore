using System;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation.Results;
using MedicHp.Application.Common;
using MedicHp.Domain.Entities.Admin;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Shared.Exceptions;
using MediatR;

namespace MedicHp.Application.Features.Consultations.Commands.SaveConsultationDraft;

public class SaveConsultationDraftCommandHandler : IRequestHandler<SaveConsultationDraftCommand, Unit>
{
    private readonly IGenericRepository<Consultation> _consultationRepository;
    private readonly IGenericRepository<AuditLog> _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SaveConsultationDraftCommandHandler(
        IGenericRepository<Consultation> consultationRepository,
        IGenericRepository<AuditLog> auditLogRepository,
        IUnitOfWork unitOfWork)
    {
        _consultationRepository = consultationRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Unit> Handle(SaveConsultationDraftCommand request, CancellationToken cancellationToken)
    {
        var consultation = await _consultationRepository.GetByIdAsync(request.ConsultationId, cancellationToken);

        if (consultation == null)
            throw new NotFoundException(nameof(Consultation), request.ConsultationId);

        if (consultation.DoctorId != request.DoctorId)
            throw new ForbiddenAccessException("You can only edit your own consultations.");

        if (consultation.IsFinalized)
            throw new ValidationException(new[]
            {
                new ValidationFailure("ConsultationId", "Finalized consultations cannot be edited directly. Add an addendum instead.")
            });

        if (request.ConsultationDate.HasValue)
            consultation.ConsultationDate = request.ConsultationDate.Value.ToUniversalTime();

        consultation.ChiefComplaint = request.ChiefComplaint ?? consultation.ChiefComplaint;
        consultation.Symptoms = request.Symptoms ?? consultation.Symptoms;
        consultation.Diagnosis = request.Diagnosis ?? consultation.Diagnosis;
        consultation.TreatmentPlan = request.TreatmentPlan ?? consultation.TreatmentPlan;
        consultation.ClinicalNotes = request.ClinicalNotes;
        consultation.PrivateNotes = request.PrivateNotes;
        consultation.PatientNotes = request.PatientNotes;
        consultation.VisitType = request.VisitType;
        consultation.FollowUpDate = request.FollowUpDate;
        consultation.FollowUpUrgency = request.FollowUpUrgency;
        consultation.FollowUpInstructions = request.FollowUpInstructions;

        await _consultationRepository.UpdateAsync(consultation, cancellationToken);

        await _auditLogRepository.AddAsync(new AuditLog
        {
            UserId = request.DoctorId,
            Action = "DraftUpdated",
            EntityType = "Consultation",
            EntityId = consultation.Id,
            Timestamp = DateTime.UtcNow
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
