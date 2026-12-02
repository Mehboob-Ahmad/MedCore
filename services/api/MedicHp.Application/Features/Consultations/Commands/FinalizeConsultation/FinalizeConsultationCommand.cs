using System;
using System.Text.Json.Serialization;
using MediatR;

namespace MedicHp.Application.Features.Consultations.Commands.FinalizeConsultation;

public class FinalizeConsultationCommand : IRequest<Unit>
{
    [JsonIgnore]
    public Guid ConsultationId { get; set; }

    [JsonIgnore]
    public Guid DoctorId { get; set; }
}
