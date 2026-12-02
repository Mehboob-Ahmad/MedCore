using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using MedicHp.Application.Features.Consultations.DTOs;
using MediatR;

namespace MedicHp.Application.Features.Consultations.Commands.SavePrescription;

public class SavePrescriptionCommand : IRequest<Guid>
{
    [JsonIgnore]
    public Guid ConsultationId { get; set; }

    [JsonIgnore]
    public Guid DoctorId { get; set; }

    public string? Notes { get; set; }
    public List<PrescriptionItemDto> Items { get; set; } = new();
}
