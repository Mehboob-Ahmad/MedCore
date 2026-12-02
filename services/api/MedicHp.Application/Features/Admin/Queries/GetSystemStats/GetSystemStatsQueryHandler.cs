using MediatR;
using MedicHp.Application.Common;
using MedicHp.Application.Features.Admin.DTOs;
using MedicHp.Domain.Entities.Core;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using System;

namespace MedicHp.Application.Features.Admin.Queries.GetSystemStats;

public class GetSystemStatsQueryHandler : IRequestHandler<GetSystemStatsQuery, SystemStatsDto>
{
    private readonly IGenericRepository<User> _userRepository;
    private readonly IGenericRepository<DoctorProfile> _doctorProfileRepository;
    private readonly IGenericRepository<PatientProfile> _patientProfileRepository;

    public GetSystemStatsQueryHandler(
        IGenericRepository<User> userRepository,
        IGenericRepository<DoctorProfile> doctorProfileRepository,
        IGenericRepository<PatientProfile> patientProfileRepository)
    {
        _userRepository = userRepository;
        _doctorProfileRepository = doctorProfileRepository;
        _patientProfileRepository = patientProfileRepository;
    }

    public async Task<SystemStatsDto> Handle(GetSystemStatsQuery request, CancellationToken cancellationToken)
    {
        var usersQuery = _userRepository.GetQueryable().AsNoTracking();

        // Total genuine registered platform users (doctors + self-registered/login-enabled patients + admins),
        // excluding demo/test accounts and clinical-only non-login patient records.
        var totalUsers = await usersQuery.CountAsync(
            u => u.AccountType == AccountType.Registered
                 && (u.DoctorProfile == null || !u.DoctorProfile.IsDemoAccount)
                 && u.UserRoles.Any(ur => ur.Role != null
                     && (ur.Role.NormalizedName == "DOCTOR"
                         || ur.Role.NormalizedName == "PATIENT"
                         || ur.Role.NormalizedName == "SYSTEMADMIN"
                         || ur.Role.NormalizedName == "ADMIN")),
            cancellationToken);

        // Monthly Active Users (MAU): genuine registered users with a successful login in the last 30 days.
        // Never falls back to CreatedAt, never counts failed logins or never-logged-in users, excludes demo accounts.
        var thirtyDaysAgo = DateTime.UtcNow.AddDays(-30);
        var monthlyActive = await usersQuery.CountAsync(
            u => u.AccountType == AccountType.Registered
                 && (u.DoctorProfile == null || !u.DoctorProfile.IsDemoAccount)
                 && u.UserRoles.Any(ur => ur.Role != null
                     && (ur.Role.NormalizedName == "DOCTOR" || ur.Role.NormalizedName == "PATIENT"))
                 && u.LastLoginAt.HasValue
                 && u.LastLoginAt.Value >= thirtyDaysAgo,
            cancellationToken);

        // Total genuine Doctors: valid DoctorProfile + Doctor role + non-demo Registered account.
        var totalDoctors = await _doctorProfileRepository.GetQueryable().AsNoTracking()
            .CountAsync(
                d => !d.IsDemoAccount
                     && d.User.AccountType == AccountType.Registered
                     && d.User.UserRoles.Any(ur => ur.Role != null && ur.Role.NormalizedName == "DOCTOR"),
                cancellationToken);

        // Total Patients: self-registered patients + doctor-added clinical patients, excluding demo accounts.
        var totalPatients = await _patientProfileRepository.GetQueryable().AsNoTracking()
            .CountAsync(p => p.User.AccountType != AccountType.Demo, cancellationToken);

        return new SystemStatsDto
        {
            TotalUsers = totalUsers,
            TotalDoctors = totalDoctors,
            TotalPatients = totalPatients,
            MonthlyActive = monthlyActive
        };
    }
}
