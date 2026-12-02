using System;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation.Results;
using MediatR;
using MedicHp.Application.Common;
using MedicHp.Domain.Entities.Admin;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Shared.Exceptions;

namespace MedicHp.Application.Features.Consultations.Commands.AddConsultationAddendum;

public class AddConsultationAddendumCommandHandler : IRequestHandler<AddConsultationAddendumCommand, Guid>
{
    private readonly IGenericRepository<Consultation> _consultationRepository;
    private readonly IGenericRepository<ConsultationAddendum> _addendumRepository;
    private readonly IGenericRepository<AuditLog> _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AddConsultationAddendumCommandHandler(
        IGenericRepository<Consultation> consultationRepository,
        IGenericRepository<ConsultationAddendum> addendumRepository,
        IGenericRepository<AuditLog> auditLogRepository,
        IUnitOfWork unitOfWork)
    {
        _consultationRepository = consultationRepository;
        _addendumRepository = addendumRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(AddConsultationAddendumCommand request, CancellationToken cancellationToken)
    {
        var consultation = await _consultationRepository.GetByIdAsync(request.ConsultationId, cancellationToken);
        if (consultation == null)
            throw new NotFoundException(nameof(Consultation), request.ConsultationId);

        if (consultation.DoctorId != request.DoctorId)
            throw new ForbiddenAccessException("You can only add an addendum to your own consultation.");

        if (!consultation.IsFinalized)
            throw new ValidationException(new[]
            {
                new ValidationFailure("ConsultationId", "Draft consultations can be edited directly; addenda are only for finalized consultations.")
            });

        var addendum = new ConsultationAddendum
        {
            ConsultationId = consultation.Id,
            AddedByDoctorId = request.DoctorId,
            Content = request.Content.Trim(),
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? "Clinical Amendment" : request.Reason.Trim()
        };

        await _addendumRepository.AddAsync(addendum, cancellationToken);

        await _auditLogRepository.AddAsync(new AuditLog
        {
            UserId = request.DoctorId,
            Action = "AddendumAdded",
            EntityType = "ConsultationAddendum",
            EntityId = addendum.Id,
            NewValues = $"{{\"consultationId\":\"{consultation.Id}\"}}",
            Timestamp = DateTime.UtcNow
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return addendum.Id;
    }
}

