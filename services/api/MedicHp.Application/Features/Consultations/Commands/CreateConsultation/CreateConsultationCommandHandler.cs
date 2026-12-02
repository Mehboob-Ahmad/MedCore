using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation.Results;
using MediatR;
using MedicHp.Application.Common;
using MedicHp.Application.Common.Interfaces;
using MedicHp.Domain.Entities.Admin;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MedicHp.Application.Features.Consultations.Commands.CreateConsultation;

public class CreateConsultationCommandHandler : IRequestHandler<CreateConsultationCommand, Guid>
{
    private readonly IGenericRepository<PatientProfile> _patientProfileRepository;
    private readonly IGenericRepository<Appointment> _appointmentRepository;
    private readonly IGenericRepository<Consultation> _consultationRepository;
    private readonly IGenericRepository<Prescription> _prescriptionRepository;
    private readonly IGenericRepository<AuditLog> _auditLogRepository;
    private readonly IPatientAccessService _patientAccessService;
    private readonly IUnitOfWork _unitOfWork;

    public CreateConsultationCommandHandler(
        IGenericRepository<PatientProfile> patientProfileRepository,
        IGenericRepository<Appointment> appointmentRepository,
        IGenericRepository<Consultation> consultationRepository,
        IGenericRepository<Prescription> prescriptionRepository,
        IGenericRepository<AuditLog> auditLogRepository,
        IPatientAccessService patientAccessService,
        IUnitOfWork unitOfWork)
    {
        _patientProfileRepository = patientProfileRepository;
        _appointmentRepository = appointmentRepository;
        _consultationRepository = consultationRepository;
        _prescriptionRepository = prescriptionRepository;
        _auditLogRepository = auditLogRepository;
        _patientAccessService = patientAccessService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateConsultationCommand request, CancellationToken cancellationToken)
    {
        var patientExists = await _patientProfileRepository.GetQueryable().AsNoTracking()
            .AnyAsync(p => p.UserId == request.PatientId, cancellationToken);
        if (!patientExists)
            throw new NotFoundException(nameof(PatientProfile), request.PatientId);

        // Ensure authenticated doctor is authorized to treat/document this patient.
        await _patientAccessService.EnsureDoctorAccessToPatientAsync(
            request.DoctorId, request.PatientId, cancellationToken);

        Appointment? linkedAppointment = null;
        if (request.AppointmentId.HasValue)
        {
            linkedAppointment = await _appointmentRepository.GetQueryable()
                .FirstOrDefaultAsync(a => a.Id == request.AppointmentId.Value, cancellationToken);
            if (linkedAppointment == null)
                throw new NotFoundException(nameof(Appointment), request.AppointmentId.Value);
            if (linkedAppointment.DoctorId != request.DoctorId || linkedAppointment.PatientId != request.PatientId)
                throw new ForbiddenAccessException("You are not authorized to link this consultation to the specified appointment.");

            var existingForAppointment = await _consultationRepository.GetQueryable().AsNoTracking()
                .AnyAsync(c => c.AppointmentId == request.AppointmentId.Value, cancellationToken);
            if (existingForAppointment)
                throw new ValidationException(new[]
                {
                    new ValidationFailure("AppointmentId", "A consultation record already exists for this appointment.")
                });
        }

        var now = DateTime.UtcNow;
        var consultation = new Consultation
        {
            AppointmentId = request.AppointmentId,
            DoctorId = request.DoctorId,
            PatientId = request.PatientId,
            ConsultationDate = request.ConsultationDate?.ToUniversalTime() ?? now,
            VisitType = request.VisitType ?? "Consultation",
            ChiefComplaint = request.ChiefComplaint?.Trim() ?? string.Empty,
            Symptoms = request.Symptoms?.Trim() ?? string.Empty,
            Diagnosis = request.Diagnosis.Trim(),
            TreatmentPlan = request.TreatmentPlan?.Trim() ?? string.Empty,
            ClinicalNotes = request.ClinicalNotes?.Trim(),
            PatientNotes = request.PatientNotes?.Trim(),
            PrivateNotes = request.PrivateNotes?.Trim(),
            FollowUpDate = request.FollowUpDate?.ToUniversalTime(),
            FollowUpUrgency = request.FollowUpUrgency,
            FollowUpInstructions = request.FollowUpInstructions?.Trim(),
            IsFinalized = request.FinalizeImmediately,
            FinalizedAt = request.FinalizeImmediately ? now : null
        };

        await _consultationRepository.AddAsync(consultation, cancellationToken);

        if (request.PrescriptionItems != null && request.PrescriptionItems.Count > 0)
        {
            var prescription = new Prescription
            {
                ConsultationId = consultation.Id,
                DoctorId = request.DoctorId,
                PatientId = request.PatientId,
                IssuedAt = now,
                Notes = request.PrescriptionNotes?.Trim()
            };

            var idx = 0;
            foreach (var item in request.PrescriptionItems.Where(i => !string.IsNullOrWhiteSpace(i.MedicationName)))
            {
                prescription.Items.Add(new PrescriptionItem
                {
                    MedicationName = item.MedicationName.Trim(),
                    Strength = item.Strength?.Trim(),
                    Dosage = item.Dosage?.Trim() ?? string.Empty,
                    Frequency = item.Frequency?.Trim() ?? string.Empty,
                    Duration = item.Duration?.Trim() ?? string.Empty,
                    Route = item.Route?.Trim(),
                    Timing = item.Timing?.Trim(),
                    Quantity = item.Quantity?.Trim(),
                    Instructions = item.Instructions?.Trim(),
                    SortOrder = item.SortOrder > 0 ? item.SortOrder : ++idx
                });
            }

            if (prescription.Items.Count > 0 || !string.IsNullOrWhiteSpace(prescription.Notes))
            {
                await _prescriptionRepository.AddAsync(prescription, cancellationToken);
            }
        }

        if (linkedAppointment != null && request.FinalizeImmediately && linkedAppointment.Status != "Completed")
        {
            var prev = linkedAppointment.Status;
            linkedAppointment.Status = "Completed";
            linkedAppointment.StatusHistory.Add(new AppointmentStatusHistory
            {
                FromStatus = prev,
                ToStatus = "Completed",
                ChangedByUserId = request.DoctorId,
                Reason = "Consultation created and finalized"
            });
            await _appointmentRepository.UpdateAsync(linkedAppointment, cancellationToken);
        }

        await _auditLogRepository.AddAsync(new AuditLog
        {
            UserId = request.DoctorId,
            Action = request.FinalizeImmediately ? "CreatedAndFinalized" : "Created",
            EntityType = "Consultation",
            EntityId = consultation.Id,
            NewValues = "{\"source\":\"clinical-history\"}",
            Timestamp = now
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return consultation.Id;
    }
}

