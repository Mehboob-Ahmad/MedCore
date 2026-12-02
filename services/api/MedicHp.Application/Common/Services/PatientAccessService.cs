using System;
using System.Threading;
using System.Threading.Tasks;
using MedicHp.Application.Common.Interfaces;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MedicHp.Application.Common.Services;

public class PatientAccessService : IPatientAccessService
{
    private readonly IGenericRepository<DoctorPatient> _doctorPatientRepository;
    private readonly IGenericRepository<Appointment> _appointmentRepository;
    private readonly IGenericRepository<Consultation> _consultationRepository;
    private readonly IGenericRepository<PatientProfile> _patientProfileRepository;

    public PatientAccessService(
        IGenericRepository<DoctorPatient> doctorPatientRepository,
        IGenericRepository<Appointment> appointmentRepository,
        IGenericRepository<Consultation> consultationRepository,
        IGenericRepository<PatientProfile> patientProfileRepository)
    {
        _doctorPatientRepository = doctorPatientRepository;
        _appointmentRepository = appointmentRepository;
        _consultationRepository = consultationRepository;
        _patientProfileRepository = patientProfileRepository;
    }

    public async Task<bool> HasDoctorAccessToPatientAsync(Guid doctorId, Guid patientId, CancellationToken cancellationToken = default)
    {
        if (await _doctorPatientRepository.GetQueryable().AsNoTracking()
                .AnyAsync(dp => dp.DoctorId == doctorId && dp.PatientId == patientId, cancellationToken))
        {
            return true;
        }

        if (await _consultationRepository.GetQueryable().AsNoTracking()
                .AnyAsync(c => c.DoctorId == doctorId && c.PatientId == patientId, cancellationToken))
        {
            return true;
        }

        return await _appointmentRepository.GetQueryable().AsNoTracking()
            .AnyAsync(a => a.DoctorId == doctorId && a.PatientId == patientId, cancellationToken);
    }

    public async Task EnsureDoctorAccessToPatientAsync(Guid doctorId, Guid patientId, CancellationToken cancellationToken = default)
    {
        if (!await HasDoctorAccessToPatientAsync(doctorId, patientId, cancellationToken))
        {
            throw new ForbiddenAccessException("You are not authorized to access this patient's medical records.");
        }
    }

    public async Task EnsureDoctorPatientLinkAsync(Guid doctorId, Guid patientId, string accessSource, CancellationToken cancellationToken = default)
    {
        var exists = await _doctorPatientRepository.GetQueryable()
            .AnyAsync(dp => dp.DoctorId == doctorId && dp.PatientId == patientId, cancellationToken);

        if (!exists)
        {
            await _doctorPatientRepository.AddAsync(new DoctorPatient
            {
                DoctorId = doctorId,
                PatientId = patientId,
                AccessSource = accessSource,
                GrantedAt = DateTime.UtcNow
            }, cancellationToken);
        }
    }

    public async Task<bool> HasDataSharingConsentAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var profile = await _patientProfileRepository.GetQueryable()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == patientId, cancellationToken);

        return profile == null || profile.DataSharingConsent;
    }
}

