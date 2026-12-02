using System;
using System.Text.Json.Serialization;
using MediatR;

namespace MedicHp.Application.Features.Consultations.Commands.StartConsultation;

public class StartConsultationCommand : IRequest<Guid>
{
    public Guid AppointmentId { get; set; }

    [JsonIgnore]
    public Guid DoctorId { get; set; }
}
