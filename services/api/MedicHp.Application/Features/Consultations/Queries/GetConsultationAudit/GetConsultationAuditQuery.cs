using System;
using System.Collections.Generic;
using MediatR;

namespace MedicHp.Application.Features.Consultations.Queries.GetConsultationAudit;

public class ConsultationAuditEntryDto
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public DateTime Timestamp { get; set; }
}

public class GetConsultationAuditQuery : IRequest<List<ConsultationAuditEntryDto>>
{
    public Guid ConsultationId { get; set; }
    public Guid UserId { get; set; }
    public bool IsAdmin { get; set; }
}

