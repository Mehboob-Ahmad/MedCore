using System;
using System.Collections.Generic;
using System.Linq;
using MedicHp.Domain.Entities.Clinical;

namespace MedicHp.Application.Features.Consultations.DTOs;

public class ConsultationAddendumDto
{
    public Guid Id { get; set; }
    public Guid AddedByDoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class ConsultationDto
{
    public Guid Id { get; set; }
    public Guid? AppointmentId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid PatientId { get; set; }
    public DateTime Date { get; set; }
    public DateTime ConsultationDate { get; set; }

    public string DoctorName { get; set; } = string.Empty;
    public string? DoctorSpecialization { get; set; }
    public string PatientName { get; set; } = string.Empty;

    public string ChiefComplaint { get; set; } = string.Empty;
    public string Symptoms { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public string TreatmentPlan { get; set; } = string.Empty;

    // Notes
    public string? ClinicalNotes { get; set; }
    public string? PrivateNotes { get; set; }
    public string? PatientNotes { get; set; }

    // Follow up
    public string? VisitType { get; set; }
    public DateTime? FollowUpDate { get; set; }
    public string? FollowUpUrgency { get; set; }
    public string? FollowUpInstructions { get; set; }

    public bool IsFinalized { get; set; }
    public DateTime? FinalizedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Ownership & permission indicators for UI rendering
    public bool IsOwnConsultation { get; set; }
    public bool CanEdit { get; set; }
    public bool CanAmend { get; set; }
    public bool IsReadOnly { get; set; }

    public List<PrescriptionDto> Prescriptions { get; set; } = new();
    public List<ConsultationAddendumDto> Addenda { get; set; } = new();

    internal static ConsultationDto FromEntity(Consultation consultation, Guid viewerUserId, bool viewerIsDoctor)
    {
        var isOwner = consultation.DoctorId == viewerUserId;
        var consultationDate = consultation.ConsultationDate != default
            ? consultation.ConsultationDate
            : consultation.CreatedAt;

        var doctorFirst = consultation.Doctor?.FirstName ?? string.Empty;
        var doctorLast = consultation.Doctor?.LastName ?? string.Empty;
        var patientFirst = consultation.Patient?.FirstName ?? string.Empty;
        var patientLast = consultation.Patient?.LastName ?? string.Empty;

        return new ConsultationDto
        {
            Id = consultation.Id,
            AppointmentId = consultation.AppointmentId,
            DoctorId = consultation.DoctorId,
            PatientId = consultation.PatientId,
            Date = consultationDate,
            ConsultationDate = consultationDate,
            DoctorName = $"Dr. {doctorFirst} {doctorLast}".Trim(),
            DoctorSpecialization = consultation.Doctor?.DoctorProfile?.Specialization,
            PatientName = $"{patientFirst} {patientLast}".Trim(),
            ChiefComplaint = consultation.ChiefComplaint ?? string.Empty,
            Symptoms = consultation.Symptoms ?? string.Empty,
            Diagnosis = consultation.Diagnosis ?? string.Empty,
            TreatmentPlan = consultation.TreatmentPlan ?? string.Empty,
            ClinicalNotes = consultation.ClinicalNotes,
            // Only the authoring doctor may view PrivateNotes
            PrivateNotes = (viewerIsDoctor && isOwner) ? consultation.PrivateNotes : null,
            PatientNotes = consultation.PatientNotes,
            VisitType = consultation.VisitType,
            FollowUpDate = consultation.FollowUpDate,
            FollowUpUrgency = consultation.FollowUpUrgency,
            FollowUpInstructions = consultation.FollowUpInstructions,
            IsFinalized = consultation.IsFinalized,
            FinalizedAt = consultation.FinalizedAt,
            CreatedAt = consultation.CreatedAt,
            UpdatedAt = consultation.UpdatedAt,
            IsOwnConsultation = isOwner,
            CanEdit = viewerIsDoctor && isOwner && !consultation.IsFinalized,
            CanAmend = viewerIsDoctor && isOwner && consultation.IsFinalized,
            IsReadOnly = !isOwner || consultation.IsFinalized,
            Prescriptions = (consultation.Prescriptions ?? Enumerable.Empty<Prescription>())
                .Where(p => !p.IsDeleted && !p.IsSuperseded)
                .Select(p => new PrescriptionDto
                {
                    Id = p.Id,
                    IssuedAt = p.IssuedAt,
                    Notes = p.Notes,
                    Items = (p.Items ?? Enumerable.Empty<PrescriptionItem>())
                        .Where(i => !i.IsDeleted)
                        .OrderBy(i => i.SortOrder)
                        .Select(i => new PrescriptionItemDto
                        {
                            Id = i.Id,
                            MedicationName = i.MedicationName,
                            Strength = i.Strength,
                            Dosage = i.Dosage,
                            Frequency = i.Frequency,
                            Duration = i.Duration,
                            Route = i.Route,
                            Timing = i.Timing,
                            Quantity = i.Quantity,
                            Instructions = i.Instructions,
                            SortOrder = i.SortOrder
                        }).ToList()
                }).ToList(),
            Addenda = (consultation.Addenda ?? Enumerable.Empty<ConsultationAddendum>())
                .Where(a => !a.IsDeleted)
                .OrderBy(a => a.CreatedAt)
                .Select(a => new ConsultationAddendumDto
                {
                    Id = a.Id,
                    AddedByDoctorId = a.AddedByDoctorId,
                    DoctorName = a.AddedByDoctor != null
                        ? $"Dr. {a.AddedByDoctor.FirstName} {a.AddedByDoctor.LastName}".Trim()
                        : $"Dr. {doctorFirst} {doctorLast}".Trim(),
                    Content = a.Content,
                    Reason = a.Reason,
                    CreatedAt = a.CreatedAt
                }).ToList()
        };
    }
}

public class ConsultationSummaryDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string ChiefComplaint { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public string? VisitType { get; set; }
    public bool IsFinalized { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PrescriptionDto
{
    public Guid Id { get; set; }
    public DateTime IssuedAt { get; set; }
    public string? Notes { get; set; }
    public List<PrescriptionItemDto> Items { get; set; } = new();
}

public class PrescriptionItemDto
{
    public Guid Id { get; set; }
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
