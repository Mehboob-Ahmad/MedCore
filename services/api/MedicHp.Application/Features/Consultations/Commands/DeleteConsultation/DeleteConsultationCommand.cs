using System;
using System.Text.Json.Serialization;
using MediatR;

namespace MedicHp.Application.Features.Consultations.Commands.DeleteConsultation;

public class DeleteConsultationCommand : IRequest<Unit>
{
    [JsonIgnore]
    public Guid ConsultationId { get; set; }

    [JsonIgnore]
    public Guid DoctorId { get; set; }
}

