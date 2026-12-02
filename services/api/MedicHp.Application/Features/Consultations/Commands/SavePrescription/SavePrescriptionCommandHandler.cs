using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation.Results;
using MedicHp.Application.Common;
using MedicHp.Domain.Entities.Admin;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Shared.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MedicHp.Application.Features.Consultations.Commands.SavePrescription;

public class SavePrescriptionCommandHandler : IRequestHandler<SavePrescriptionCommand, Guid>
{
    private readonly IGenericRepository<Consultation> _consultationRepository;
    private readonly IGenericRepository<Prescription> _prescriptionRepository;
    private readonly IGenericRepository<AuditLog> _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SavePrescriptionCommandHandler(
        IGenericRepository<Consultation> consultationRepository,
        IGenericRepository<Prescription> prescriptionRepository,
        IGenericRepository<AuditLog> auditLogRepository,
        IUnitOfWork unitOfWork)
    {
        _consultationRepository = consultationRepository;
        _prescriptionRepository = prescriptionRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(SavePrescriptionCommand request, CancellationToken cancellationToken)
    {
        var consultation = await _consultationRepository.GetQueryable()
            .Include(c => c.Prescriptions)
                .ThenInclude(p => p.Items)
            .FirstOrDefaultAsync(c => c.Id == request.ConsultationId, cancellationToken);

        if (consultation == null)
            throw new NotFoundException(nameof(Consultation), request.ConsultationId);

        if (consultation.DoctorId != request.DoctorId)
            throw new ForbiddenAccessException("You can only update prescriptions for your own consultations.");

        if (consultation.IsFinalized)
            throw new ValidationException(new[]
            {
                new ValidationFailure("ConsultationId", "Cannot modify prescription on a finalized consultation. Add an addendum instead.")
            });

        var existingPrescription = consultation.Prescriptions.FirstOrDefault(p => !p.IsSuperseded);

        if (existingPrescription == null)
        {
            existingPrescription = new Prescription
            {
                ConsultationId = consultation.Id,
                DoctorId = consultation.DoctorId,
                PatientId = consultation.PatientId,
                IssuedAt = DateTime.UtcNow,
                Notes = request.Notes
            };
            await _prescriptionRepository.AddAsync(existingPrescription, cancellationToken);
        }
        else
        {
            existingPrescription.Notes = request.Notes;
            existingPrescription.IssuedAt = DateTime.UtcNow;
            existingPrescription.Items.Clear();
        }

        foreach (var itemDto in request.Items.OrderBy(i => i.SortOrder))
        {
            existingPrescription.Items.Add(new PrescriptionItem
            {
                MedicationName = itemDto.MedicationName,
                Strength = itemDto.Strength,
                Dosage = itemDto.Dosage,
                Frequency = itemDto.Frequency,
                Duration = itemDto.Duration,
                Route = itemDto.Route,
                Timing = itemDto.Timing,
                Quantity = itemDto.Quantity,
                Instructions = itemDto.Instructions,
                SortOrder = itemDto.SortOrder
            });
        }

        await _consultationRepository.UpdateAsync(consultation, cancellationToken);

        await _auditLogRepository.AddAsync(new AuditLog
        {
            UserId = request.DoctorId,
            Action = "PrescriptionSaved",
            EntityType = "Prescription",
            EntityId = existingPrescription.Id,
            Timestamp = DateTime.UtcNow
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return existingPrescription.Id;
    }
}
