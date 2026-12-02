using System;
using System.Collections.Generic;
using MediatR;
using MedicHp.Domain.Enums;

namespace MedicHp.Application.Features.Doctors.Queries.GetDoctorPatients;

public class DoctorPatientDto
{
    public Guid PatientId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public int? Age { get; set; }
    public string? Gender { get; set; }
    public string? BloodGroup { get; set; }
    public AccountType AccountType { get; set; }
    public int TotalConsultations { get; set; }
    public DateTime? LastConsultationDate { get; set; }
    public string? LastDiagnosis { get; set; }
}

public class GetDoctorPatientsQuery : IRequest<List<DoctorPatientDto>>
{
    public Guid DoctorId { get; set; }

    public GetDoctorPatientsQuery(Guid doctorId)
    {
        DoctorId = doctorId;
    }
}

