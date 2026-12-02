using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using MediatR;

namespace MedicHp.Application.Features.Consultations.Commands.CreateConsultation;

public class CreateConsultationPrescriptionItemInput
{
    public string MedicationName { get; set; } = string.Empty;
    public string? Strength { get; set; }
    public string Dosage { get; set; } = string.Empty;
    public string Frequency { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
    public string? Route { get; set; }
    public string? Timing { get; set; }
    public string? Quantity { get; set; }
    public string? Instructions { get; set; }
    public int SortOrder { get; set; }
}

public class CreateConsultationCommand : IRequest<Guid>
{
    public Guid PatientId { get; set; }
    public Guid? AppointmentId { get; set; }
    public DateTime? ConsultationDate { get; set; }
    public string? VisitType { get; set; }
    public string? ChiefComplaint { get; set; }
    public string? Symptoms { get; set; }
    public string Diagnosis { get; set; } = string.Empty;
    public string? TreatmentPlan { get; set; }
    public string? ClinicalNotes { get; set; }
    public string? PatientNotes { get; set; }
    public string? PrivateNotes { get; set; }
    public DateTime? FollowUpDate { get; set; }
    public string? FollowUpUrgency { get; set; }
    public string? FollowUpInstructions { get; set; }
    public string? PrescriptionNotes { get; set; }
    public List<CreateConsultationPrescriptionItemInput>? PrescriptionItems { get; set; }
    public bool FinalizeImmediately { get; set; } = false;

    [JsonIgnore]
    public Guid DoctorId { get; set; }
}

