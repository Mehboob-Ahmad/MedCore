using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using MedicHp.Application.Common;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Domain.Entities.Core;
using MedicHp.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MedicHp.Application.Features.Doctors.Queries.GetDoctorPatients;

public class GetDoctorPatientsQueryHandler : IRequestHandler<GetDoctorPatientsQuery, List<DoctorPatientDto>>
{
    private readonly IGenericRepository<DoctorPatient> _doctorPatientRepository;
    private readonly IGenericRepository<Appointment> _appointmentRepository;
    private readonly IGenericRepository<Consultation> _consultationRepository;
    private readonly IGenericRepository<User> _userRepository;

    public GetDoctorPatientsQueryHandler(
        IGenericRepository<DoctorPatient> doctorPatientRepository,
        IGenericRepository<Appointment> appointmentRepository,
        IGenericRepository<Consultation> consultationRepository,
        IGenericRepository<User> userRepository)
    {
        _doctorPatientRepository = doctorPatientRepository;
        _appointmentRepository = appointmentRepository;
        _consultationRepository = consultationRepository;
        _userRepository = userRepository;
    }

    public async Task<List<DoctorPatientDto>> Handle(GetDoctorPatientsQuery request, CancellationToken cancellationToken)
    {
        var dpIds = await _doctorPatientRepository.GetQueryable().AsNoTracking()
            .Where(dp => dp.DoctorId == request.DoctorId)
            .Select(dp => dp.PatientId)
            .ToListAsync(cancellationToken);

        var aptIds = await _appointmentRepository.GetQueryable().AsNoTracking()
            .Where(a => a.DoctorId == request.DoctorId)
            .Select(a => a.PatientId)
            .ToListAsync(cancellationToken);

        var consIds = await _consultationRepository.GetQueryable().AsNoTracking()
            .Where(c => c.DoctorId == request.DoctorId)
            .Select(c => c.PatientId)
            .ToListAsync(cancellationToken);

        var patientIds = dpIds.Concat(aptIds).Concat(consIds).Distinct().ToList();
        if (patientIds.Count == 0)
            return new List<DoctorPatientDto>();

        var patients = await _userRepository.GetQueryable().AsNoTracking()
            .Include(u => u.PatientProfile)
            .Where(u => patientIds.Contains(u.Id) && u.AccountType != AccountType.Demo)
            .ToListAsync(cancellationToken);

        var consultations = await _consultationRepository.GetQueryable().AsNoTracking()
            .Where(c => patientIds.Contains(c.PatientId))
            .OrderByDescending(c => c.ConsultationDate)
            .ThenByDescending(c => c.CreatedAt)
            .Select(c => new { c.PatientId, c.DoctorId, c.ConsultationDate, c.Diagnosis })
            .ToListAsync(cancellationToken);

        return patients.Select(u =>
        {
            var canShare = u.PatientProfile?.DataSharingConsent ?? true;
            var pConsults = consultations
                .Where(c => c.PatientId == u.Id && (canShare || c.DoctorId == request.DoctorId))
                .ToList();
            var latest = pConsults.FirstOrDefault();
            return new DoctorPatientDto
            {
                PatientId = u.Id,
                FullName = $"{u.FirstName} {u.LastName}".Trim(),
                Email = u.AccountType == AccountType.ClinicalRecordOnly && u.Email.EndsWith("@patients.medichp.local", StringComparison.OrdinalIgnoreCase)
                    ? string.Empty
                    : u.Email,
                PhoneNumber = u.PhoneNumber ?? string.Empty,
                Age = u.PatientProfile?.Age,
                Gender = u.PatientProfile?.Gender,
                BloodGroup = u.PatientProfile?.BloodType,
                AccountType = u.AccountType,
                TotalConsultations = pConsults.Count,
                LastConsultationDate = latest?.ConsultationDate,
                LastDiagnosis = latest?.Diagnosis
            };
        })
        .OrderByDescending(p => p.LastConsultationDate ?? DateTime.MinValue)
        .ThenBy(p => p.FullName)
        .ToList();
    }
}
