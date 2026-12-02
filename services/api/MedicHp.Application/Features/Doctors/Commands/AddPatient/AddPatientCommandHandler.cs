using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using MedicHp.Application.Common;
using MedicHp.Application.Common.Interfaces;
using MedicHp.Application.Features.Auth.DTOs;
using MedicHp.Application.Features.Auth.Interfaces;
using MedicHp.Domain.Entities.Admin;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Domain.Entities.Core;
using MedicHp.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MedicHp.Application.Features.Doctors.Commands.AddPatient;

public class AddPatientCommandHandler : IRequestHandler<AddPatientCommand, UserDto>
{
    private readonly IAuthService _authService;
    private readonly IGenericRepository<User> _userRepository;
    private readonly IGenericRepository<Role> _roleRepository;
    private readonly IGenericRepository<PatientProfile> _patientProfileRepository;
    private readonly IGenericRepository<AuditLog> _auditLogRepository;
    private readonly IPatientAccessService _patientAccessService;
    private readonly IUnitOfWork _unitOfWork;

    public AddPatientCommandHandler(
        IAuthService authService,
        IGenericRepository<User> userRepository,
        IGenericRepository<Role> roleRepository,
        IGenericRepository<PatientProfile> patientProfileRepository,
        IGenericRepository<AuditLog> auditLogRepository,
        IPatientAccessService patientAccessService,
        IUnitOfWork unitOfWork)
    {
        _authService = authService;
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _patientProfileRepository = patientProfileRepository;
        _auditLogRepository = auditLogRepository;
        _patientAccessService = patientAccessService;
        _unitOfWork = unitOfWork;
    }

    public async Task<UserDto> Handle(AddPatientCommand request, CancellationToken cancellationToken)
    {
        var trimmedEmail = request.Email?.Trim();
        var normalizedEmail = !string.IsNullOrWhiteSpace(trimmedEmail) ? trimmedEmail.ToUpperInvariant() : null;
        var trimmedPhone = request.PhoneNumber.Trim();

        // 1. Identity deduplication: check existing non-demo patient by email or phone before creating a new record.
        var existingUser = await _userRepository.GetQueryable()
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.PatientProfile)
            .FirstOrDefaultAsync(u =>
                u.AccountType != AccountType.Demo &&
                ((normalizedEmail != null && u.NormalizedEmail == normalizedEmail) ||
                 u.PhoneNumber == trimmedPhone),
                cancellationToken);

        if (existingUser != null)
        {
            if (existingUser.PatientProfile == null)
            {
                await _patientProfileRepository.AddAsync(new PatientProfile
                {
                    UserId = existingUser.Id,
                    Gender = request.Gender,
                    DateOfBirth = request.DateOfBirth,
                    BloodType = request.BloodType,
                    DataSharingConsent = true,
                    ProfileCompletionPct = 0
                }, cancellationToken);
            }

            await _patientAccessService.EnsureDoctorPatientLinkAsync(
                request.DoctorId, existingUser.Id, "DoctorAdded", cancellationToken);

            await _auditLogRepository.AddAsync(new AuditLog
            {
                UserId = request.DoctorId,
                Action = "LinkExistingPatient",
                EntityType = "DoctorPatient",
                EntityId = existingUser.Id,
                Timestamp = DateTime.UtcNow
            }, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new UserDto
            {
                Id = existingUser.Id,
                FirstName = existingUser.FirstName,
                LastName = existingUser.LastName,
                Email = existingUser.Email,
                EmailConfirmed = existingUser.EmailConfirmed,
                Roles = existingUser.UserRoles.Select(ur => ur.Role?.Name ?? "Patient").ToList()
            };
        }

        // 2. If doctor explicitly requested a platform portal login account, use AuthService registration + link DoctorPatient.
        if (request.CreateLoginAccount)
        {
            var registerDto = new RegisterPatientDto
            {
                Email = trimmedEmail!,
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                PhoneNumber = trimmedPhone,
                Password = request.Password!,
                ConfirmPassword = request.ConfirmPassword!
            };

            var registeredDto = await _authService.RegisterPatientAsync(registerDto);
            await _patientAccessService.EnsureDoctorPatientLinkAsync(
                request.DoctorId, registeredDto.Id, "DoctorAdded", cancellationToken);

            await _auditLogRepository.AddAsync(new AuditLog
            {
                UserId = request.DoctorId,
                Action = "CreatePatientWithAccount",
                EntityType = "PatientProfile",
                EntityId = registeredDto.Id,
                Timestamp = DateTime.UtcNow
            }, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return registeredDto;
        }

        // 3. Default path: create clinical patient record without creating a platform login account.
        var clinicalEmail = !string.IsNullOrWhiteSpace(trimmedEmail)
            ? trimmedEmail
            : $"clinical-{Guid.NewGuid():N}@patients.medichp.local";

        var patientUser = new User
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = clinicalEmail,
            NormalizedEmail = clinicalEmail.ToUpperInvariant(),
            PhoneNumber = trimmedPhone,
            PasswordHash = string.Empty,
            EmailConfirmed = false,
            AccountStatus = AccountStatus.Active,
            AccountType = AccountType.ClinicalRecordOnly
        };

        var patientRole = await _roleRepository.FirstOrDefaultAsync(r => r.NormalizedName == "PATIENT", cancellationToken: cancellationToken);
        if (patientRole != null)
        {
            patientUser.UserRoles.Add(new UserRole { RoleId = patientRole.Id });
        }

        patientUser.PatientProfile = new PatientProfile
        {
            Gender = request.Gender,
            DateOfBirth = request.DateOfBirth,
            BloodType = request.BloodType,
            DataSharingConsent = true,
            ProfileCompletionPct = 0
        };

        await _userRepository.AddAsync(patientUser, cancellationToken);
        await _patientAccessService.EnsureDoctorPatientLinkAsync(
            request.DoctorId, patientUser.Id, "DoctorAdded", cancellationToken);

        await _auditLogRepository.AddAsync(new AuditLog
        {
            UserId = request.DoctorId,
            Action = "CreateClinicalPatient",
            EntityType = "PatientProfile",
            EntityId = patientUser.Id,
            Timestamp = DateTime.UtcNow
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new UserDto
        {
            Id = patientUser.Id,
            FirstName = patientUser.FirstName,
            LastName = patientUser.LastName,
            Email = patientUser.Email,
            EmailConfirmed = false,
            Roles = new List<string> { "Patient" }
        };
    }
}
