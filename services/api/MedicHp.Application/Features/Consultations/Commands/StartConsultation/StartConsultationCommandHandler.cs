using System;
using System.Threading;
using System.Threading.Tasks;
using MedicHp.Application.Common;
using MedicHp.Application.Common.Interfaces;
using MedicHp.Domain.Entities.Admin;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Shared.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MedicHp.Application.Features.Consultations.Commands.StartConsultation;

public class StartConsultationCommandHandler : IRequestHandler<StartConsultationCommand, Guid>
{
    private readonly IGenericRepository<Appointment> _appointmentRepository;
    private readonly IGenericRepository<Consultation> _consultationRepository;
    private readonly IGenericRepository<AuditLog> _auditLogRepository;
    private readonly IPatientAccessService _patientAccessService;
    private readonly IUnitOfWork _unitOfWork;

    public StartConsultationCommandHandler(
        IGenericRepository<Appointment> appointmentRepository,
        IGenericRepository<Consultation> consultationRepository,
        IGenericRepository<AuditLog> auditLogRepository,
        IPatientAccessService patientAccessService,
        IUnitOfWork unitOfWork)
    {
        _appointmentRepository = appointmentRepository;
        _consultationRepository = consultationRepository;
        _auditLogRepository = auditLogRepository;
        _patientAccessService = patientAccessService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(StartConsultationCommand request, CancellationToken cancellationToken)
    {
        var appointment = await _appointmentRepository.GetQueryable()
            .FirstOrDefaultAsync(a => a.Id == request.AppointmentId, cancellationToken);

        if (appointment == null)
            throw new NotFoundException(nameof(Appointment), request.AppointmentId);

        if (appointment.DoctorId != request.DoctorId)
            throw new ForbiddenAccessException("You can only start consultations for your own appointments.");

        // Check if consultation already exists
        var existingConsultation = await _consultationRepository.GetQueryable()
            .FirstOrDefaultAsync(c => c.AppointmentId == request.AppointmentId, cancellationToken);

        if (existingConsultation != null)
            return existingConsultation.Id;

        var consultation = new Consultation
        {
            AppointmentId = appointment.Id,
            DoctorId = appointment.DoctorId,
            PatientId = appointment.PatientId,
            ConsultationDate = DateTime.UtcNow,
            ChiefComplaint = string.Empty,
            Symptoms = string.Empty,
            Diagnosis = string.Empty,
            TreatmentPlan = string.Empty,
            IsFinalized = false
        };

        await _consultationRepository.AddAsync(consultation, cancellationToken);

        await _patientAccessService.EnsureDoctorPatientLinkAsync(
            request.DoctorId, appointment.PatientId, "Consultation", cancellationToken);

        if (appointment.Status == "Pending" || appointment.Status == "Confirmed")
        {
            var previousStatus = appointment.Status;
            appointment.Status = "InProgress";
            appointment.StatusHistory.Add(new AppointmentStatusHistory
            {
                FromStatus = previousStatus,
                ToStatus = "InProgress",
                ChangedByUserId = request.DoctorId,
                Reason = "Consultation started"
            });
            await _appointmentRepository.UpdateAsync(appointment, cancellationToken);
        }

        await _auditLogRepository.AddAsync(new AuditLog
        {
            UserId = request.DoctorId,
            Action = "Created",
            EntityType = "Consultation",
            EntityId = consultation.Id,
            NewValues = "{\"source\":\"appointment\"}",
            Timestamp = DateTime.UtcNow
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return consultation.Id;
    }
}
