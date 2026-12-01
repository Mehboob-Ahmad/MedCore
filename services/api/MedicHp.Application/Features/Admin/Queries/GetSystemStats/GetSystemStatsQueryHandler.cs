using MediatR;
using MedicHp.Application.Common;
using MedicHp.Application.Features.Admin.DTOs;
using MedicHp.Domain.Entities.Core;
using MedicHp.Domain.Entities.Clinical;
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
        var totalUsers = await usersQuery.CountAsync(cancellationToken);

        var thirtyDaysAgo = DateTime.UtcNow.AddDays(-30);
        var monthlyActive = await usersQuery.CountAsync(
            u => (u.LastLoginAt.HasValue && u.LastLoginAt.Value >= thirtyDaysAgo) || u.CreatedAt >= thirtyDaysAgo,
            cancellationToken);

        var totalDoctors = await _doctorProfileRepository.GetQueryable().AsNoTracking().CountAsync(cancellationToken);
        var totalPatients = await _patientProfileRepository.GetQueryable().AsNoTracking().CountAsync(cancellationToken);

        return new SystemStatsDto
        {
            TotalUsers = totalUsers,
            TotalDoctors = totalDoctors,
            TotalPatients = totalPatients,
            MonthlyActive = monthlyActive
        };
    }
}
