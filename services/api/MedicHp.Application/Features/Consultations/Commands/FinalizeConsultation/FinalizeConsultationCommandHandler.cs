using System;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation.Results;
using MedicHp.Application.Common;
using MedicHp.Domain.Entities.Admin;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Shared.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MedicHp.Application.Features.Consultations.Commands.FinalizeConsultation;

public class FinalizeConsultationCommandHandler : IRequestHandler<FinalizeConsultationCommand, Unit>
{
    private readonly IGenericRepository<Consultation> _consultationRepository;
    private readonly IGenericRepository<Appointment> _appointmentRepository;
    private readonly IGenericRepository<AuditLog> _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;

    public FinalizeConsultationCommandHandler(
        IGenericRepository<Consultation> consultationRepository,
        IGenericRepository<Appointment> appointmentRepository,
        IGenericRepository<AuditLog> auditLogRepository,
        IUnitOfWork unitOfWork)
    {
        _consultationRepository = consultationRepository;
        _appointmentRepository = appointmentRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Unit> Handle(FinalizeConsultationCommand request, CancellationToken cancellationToken)
    {
        var consultation = await _consultationRepository.GetQueryable()
            .FirstOrDefaultAsync(c => c.Id == request.ConsultationId, cancellationToken);

        if (consultation == null)
            throw new NotFoundException(nameof(Consultation), request.ConsultationId);

        if (consultation.DoctorId != request.DoctorId)
            throw new ForbiddenAccessException("You can only finalize your own consultations.");

        if (consultation.IsFinalized)
            throw new ValidationException(new[]
            {
                new ValidationFailure("ConsultationId", "Consultation is already finalized.")
            });

        consultation.IsFinalized = true;
        consultation.FinalizedAt = DateTime.UtcNow;

        await _consultationRepository.UpdateAsync(consultation, cancellationToken);

        // Update linked Appointment status to Completed if this consultation came from an appointment
        if (consultation.AppointmentId.HasValue)
        {
            var appointment = await _appointmentRepository.GetQueryable()
                .Include(a => a.StatusHistory)
                .FirstOrDefaultAsync(a => a.Id == consultation.AppointmentId.Value, cancellationToken);

            if (appointment != null && appointment.Status != "Completed")
            {
                var previousStatus = appointment.Status;
                appointment.Status = "Completed";
                appointment.StatusHistory.Add(new AppointmentStatusHistory
                {
                    FromStatus = previousStatus,
                    ToStatus = "Completed",
                    ChangedByUserId = request.DoctorId,
                    Reason = "Consultation Finalized"
                });
                await _appointmentRepository.UpdateAsync(appointment, cancellationToken);
            }
        }

        await _auditLogRepository.AddAsync(new AuditLog
        {
            UserId = request.DoctorId,
            Action = "Finalized",
            EntityType = "Consultation",
            EntityId = consultation.Id,
            Timestamp = DateTime.UtcNow
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
