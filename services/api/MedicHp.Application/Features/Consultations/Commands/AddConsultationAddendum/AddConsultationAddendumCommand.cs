using System;
using System.Text.Json.Serialization;
using MediatR;

namespace MedicHp.Application.Features.Consultations.Commands.AddConsultationAddendum;

public class AddConsultationAddendumCommand : IRequest<Guid>
{
    [JsonIgnore]
    public Guid ConsultationId { get; set; }

    [JsonIgnore]
    public Guid DoctorId { get; set; }

    public string Content { get; set; } = string.Empty;
    public string Reason { get; set; } = "Clinical Amendment";
}

