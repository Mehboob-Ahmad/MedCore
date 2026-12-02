using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using MedicHp.Application.Common;
using MedicHp.Domain.Entities.Admin;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MedicHp.Application.Features.Consultations.Queries.GetConsultationAudit;

public class GetConsultationAuditQueryHandler : IRequestHandler<GetConsultationAuditQuery, List<ConsultationAuditEntryDto>>
{
    private readonly IGenericRepository<Consultation> _consultationRepository;
    private readonly IGenericRepository<ConsultationAddendum> _addendumRepository;
    private readonly IGenericRepository<AuditLog> _auditLogRepository;

    public GetConsultationAuditQueryHandler(
        IGenericRepository<Consultation> consultationRepository,
        IGenericRepository<ConsultationAddendum> addendumRepository,
        IGenericRepository<AuditLog> auditLogRepository)
    {
        _consultationRepository = consultationRepository;
        _addendumRepository = addendumRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<List<ConsultationAuditEntryDto>> Handle(GetConsultationAuditQuery request, CancellationToken cancellationToken)
    {
        var consultation = await _consultationRepository.GetByIdAsync(request.ConsultationId, cancellationToken);
        if (consultation == null)
            throw new NotFoundException(nameof(Consultation), request.ConsultationId);

        if (!request.IsAdmin && consultation.DoctorId != request.UserId)
            throw new ForbiddenAccessException("You are not authorized to inspect this consultation's audit history.");

        var addendumIds = await _addendumRepository.GetQueryable().AsNoTracking()
            .Where(a => a.ConsultationId == request.ConsultationId)
            .Select(a => (System.Guid?)a.Id)
            .ToListAsync(cancellationToken);

        var logs = await _auditLogRepository.GetQueryable().AsNoTracking()
            .Where(l =>
                (l.EntityType == "Consultation" && l.EntityId == request.ConsultationId) ||
                (l.EntityType == "ConsultationAddendum" && l.EntityId.HasValue && addendumIds.Contains(l.EntityId)))
            .OrderByDescending(l => l.Timestamp)
            .ToListAsync(cancellationToken);

        return logs.Select(l => new ConsultationAuditEntryDto
        {
            Id = l.Id,
            UserId = l.UserId,
            Action = l.Action,
            EntityType = l.EntityType,
            EntityId = l.EntityId,
            Timestamp = l.Timestamp
        }).ToList();
    }
}

