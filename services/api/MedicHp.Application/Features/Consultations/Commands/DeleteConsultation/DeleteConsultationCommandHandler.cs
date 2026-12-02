using System;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation.Results;
using MediatR;
using MedicHp.Application.Common;
using MedicHp.Domain.Entities.Admin;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Shared.Exceptions;

namespace MedicHp.Application.Features.Consultations.Commands.DeleteConsultation;

public class DeleteConsultationCommandHandler : IRequestHandler<DeleteConsultationCommand, Unit>
{
    private readonly IGenericRepository<Consultation> _consultationRepository;
    private readonly IGenericRepository<AuditLog> _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteConsultationCommandHandler(
        IGenericRepository<Consultation> consultationRepository,
        IGenericRepository<AuditLog> auditLogRepository,
        IUnitOfWork unitOfWork)
    {
        _consultationRepository = consultationRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Unit> Handle(DeleteConsultationCommand request, CancellationToken cancellationToken)
    {
        var consultation = await _consultationRepository.GetByIdAsync(request.ConsultationId, cancellationToken);
        if (consultation == null)
            throw new NotFoundException(nameof(Consultation), request.ConsultationId);

        if (consultation.DoctorId != request.DoctorId)
            throw new ForbiddenAccessException("You can only delete your own draft consultations.");

        if (consultation.IsFinalized)
            throw new ValidationException(new[]
            {
                new ValidationFailure("ConsultationId", "Finalized clinical records cannot be deleted.")
            });

        await _consultationRepository.DeleteAsync(consultation, cancellationToken);

        await _auditLogRepository.AddAsync(new AuditLog
        {
            UserId = request.DoctorId,
            Action = "DraftDeleted",
            EntityType = "Consultation",
            EntityId = consultation.Id,
            Timestamp = DateTime.UtcNow
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}

