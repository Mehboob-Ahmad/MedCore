using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MedicHp.Application.Common;
using MedicHp.Application.Common.Services;
using MedicHp.Application.Features.Admin.Queries.GetSystemStats;
using MedicHp.Application.Features.Admin.Queries.GetUsers;
using MedicHp.Application.Features.Auth.DTOs;
using MedicHp.Application.Features.Auth.Interfaces;
using MedicHp.Application.Features.Auth.Services;
using MedicHp.Application.Features.Doctors.Commands.AddPatient;
using MedicHp.Application.UnitTests.Helpers;
using MedicHp.Domain.Entities.Admin;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Domain.Entities.Core;
using MedicHp.Domain.Entities.Lookup;
using MedicHp.Domain.Enums;
using MedicHp.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;

namespace MedicHp.Application.UnitTests.Features.Admin;

public class AdminDashboardStatsTests
{
    private static AuthService CreateAuthService(MedicHp.Persistence.ApplicationDbContext db)
    {
        var tokenMock = new Mock<ITokenService>();
        tokenMock.Setup(x => x.GenerateAccessTokenAsync(It.IsAny<User>())).ReturnsAsync("jwt-access-token");
        tokenMock.Setup(x => x.GenerateRefreshToken()).Returns("refresh-token");

        var emailMock = new Mock<IEmailService>();
        var currentUserMock = new Mock<ICurrentUserService>();
        var logMock = new Mock<ISystemLogService>();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>()).Build();

        return new AuthService(
            new GenericRepository<User>(db),
            new GenericRepository<Role>(db),
            new GenericRepository<UserRole>(db),
            new GenericRepository<RefreshToken>(db),
            new GenericRepository<PasswordResetToken>(db),
            new GenericRepository<Specialization>(db),
            new PasswordHasher<User>(),
            tokenMock.Object,
            emailMock.Object,
            new UnitOfWork(db),
            currentUserMock.Object,
            config,
            logMock.Object);
    }

    private static GetSystemStatsQueryHandler CreateStatsHandler(MedicHp.Persistence.ApplicationDbContext db)
    {
        return new GetSystemStatsQueryHandler(
            new GenericRepository<User>(db),
            new GenericRepository<DoctorProfile>(db),
            new GenericRepository<PatientProfile>(db));
    }

    private static AddPatientCommandHandler CreateAddPatientHandler(MedicHp.Persistence.ApplicationDbContext db, AuthService authService)
    {
        var accessService = new PatientAccessService(
            new GenericRepository<DoctorPatient>(db),
            new GenericRepository<Appointment>(db),
            new GenericRepository<Consultation>(db),
            new GenericRepository<PatientProfile>(db));

        return new AddPatientCommandHandler(
            authService,
            new GenericRepository<User>(db),
            new GenericRepository<Role>(db),
            new GenericRepository<PatientProfile>(db),
            new GenericRepository<AuditLog>(db),
            accessService,
            new UnitOfWork(db));
    }

    [Fact]
    public async Task Stats_ExcludeDemoAccounts_AndReflectRealRegistrationsAndClinicalPatientsAccurately()
    {
        using var db = TestDbContextHelper.CreateInMemoryDbContext();
        var auth = CreateAuthService(db);
        var statsHandler = CreateStatsHandler(db);
        var addPatientHandler = CreateAddPatientHandler(db, auth);
        var usersHandler = new GetUsersQueryHandler(new GenericRepository<User>(db));

        var doctorRole = await db.Roles.FirstAsync(r => r.NormalizedName == "DOCTOR");
        var adminRole = await db.Roles.FirstAsync(r => r.NormalizedName == "SYSTEMADMIN");

        // Seed 1 admin and 1 demo doctor who recently logged in:
        // admin counts in TotalUsers only (not TotalDoctors/TotalPatients/MAU); demo doctor is excluded from all stats.
        var adminUser = new User
        {
            FirstName = "Platform",
            LastName = "Admin",
            Email = "admin@medichp.local",
            NormalizedEmail = "ADMIN@MEDICHP.LOCAL",
            PhoneNumber = "+923001110001",
            PasswordHash = "hash",
            EmailConfirmed = true,
            AccountType = AccountType.Registered,
            LastLoginAt = DateTime.UtcNow
        };
        adminUser.UserRoles.Add(new UserRole { RoleId = adminRole.Id });

        var demoDoctor = new User
        {
            FirstName = "Demo",
            LastName = "Doctor",
            Email = "demo.doctor@medichp.local",
            NormalizedEmail = "DEMO.DOCTOR@MEDICHP.LOCAL",
            PhoneNumber = "+923001110002",
            PasswordHash = "hash",
            EmailConfirmed = true,
            AccountType = AccountType.Demo,
            LastLoginAt = DateTime.UtcNow,
            DoctorProfile = new DoctorProfile
            {
                Specialization = "General Practice",
                IsDemoAccount = true,
                VerificationStatus = "Approved"
            }
        };
        demoDoctor.UserRoles.Add(new UserRole { RoleId = doctorRole.Id });

        db.Users.AddRange(adminUser, demoDoctor);
        await db.SaveChangesAsync();

        var initialStats = await statsHandler.Handle(new GetSystemStatsQuery(), CancellationToken.None);
        initialStats.TotalUsers.Should().Be(1); // 1 registered admin (demo doctor excluded)
        initialStats.TotalDoctors.Should().Be(0);
        initialStats.TotalPatients.Should().Be(0);
        initialStats.MonthlyActive.Should().Be(0);

        // 1. Register a genuine doctor (has NOT logged in yet -> MAU remains 0)
        var docDto = await auth.RegisterDoctorAsync(new RegisterDoctorDto
        {
            FirstName = "Sana",
            LastName = "Khan",
            Email = "sana.khan@clinic.org",
            PhoneNumber = "+923001110003",
            Password = "Password1!",
            ConfirmPassword = "Password1!",
            Specialization = "Cardiology",
            ProfessionalType = "Medical Doctor"
        });

        var afterDocStats = await statsHandler.Handle(new GetSystemStatsQuery(), CancellationToken.None);
        afterDocStats.TotalUsers.Should().Be(2);
        afterDocStats.TotalDoctors.Should().Be(1);
        afterDocStats.TotalPatients.Should().Be(0);
        afterDocStats.MonthlyActive.Should().Be(0);

        // 2. Genuine patient self-registers (never logged in yet -> MAU still 0)
        await auth.RegisterPatientAsync(new RegisterPatientDto
        {
            FirstName = "Ali",
            LastName = "Raza",
            Email = "ali.raza@example.com",
            PhoneNumber = "+923001110004",
            Password = "Password1!",
            ConfirmPassword = "Password1!"
        });

        var afterSelfPatientStats = await statsHandler.Handle(new GetSystemStatsQuery(), CancellationToken.None);
        afterSelfPatientStats.TotalUsers.Should().Be(3);
        afterSelfPatientStats.TotalDoctors.Should().Be(1);
        afterSelfPatientStats.TotalPatients.Should().Be(1);
        afterSelfPatientStats.MonthlyActive.Should().Be(0);

        // 3. Doctor adds a new clinical patient (no login account -> TotalPatients +1, TotalUsers unchanged at 3)
        await addPatientHandler.Handle(new AddPatientCommand
        {
            DoctorId = docDto.Id,
            FirstName = "Bilal",
            LastName = "Tariq",
            PhoneNumber = "+923001110005",
            Email = "bilal.tariq@example.com",
            CreateLoginAccount = false
        }, CancellationToken.None);

        var afterClinicalPatientStats = await statsHandler.Handle(new GetSystemStatsQuery(), CancellationToken.None);
        afterClinicalPatientStats.TotalUsers.Should().Be(3);
        afterClinicalPatientStats.TotalDoctors.Should().Be(1);
        afterClinicalPatientStats.TotalPatients.Should().Be(2);

        // 4. Doctor adds the SAME patient again (deduplicated -> counts do not inflate)
        await addPatientHandler.Handle(new AddPatientCommand
        {
            DoctorId = docDto.Id,
            FirstName = "Bilal",
            LastName = "Tariq",
            PhoneNumber = "+923001110005",
            Email = "bilal.tariq@example.com",
            CreateLoginAccount = false
        }, CancellationToken.None);

        var afterDupStats = await statsHandler.Handle(new GetSystemStatsQuery(), CancellationToken.None);
        afterDupStats.TotalPatients.Should().Be(2);
        afterDupStats.TotalUsers.Should().Be(3);

        // 5. Clinical patient later self-registers -> upgrades in-place (TotalUsers +1 to 4, TotalPatients stays 2)
        await auth.RegisterPatientAsync(new RegisterPatientDto
        {
            FirstName = "Bilal",
            LastName = "Tariq",
            Email = "bilal.tariq@example.com",
            PhoneNumber = "+923001110005",
            Password = "Password1!",
            ConfirmPassword = "Password1!"
        });

        var afterUpgradeStats = await statsHandler.Handle(new GetSystemStatsQuery(), CancellationToken.None);
        afterUpgradeStats.TotalUsers.Should().Be(4);
        afterUpgradeStats.TotalPatients.Should().Be(2);

        // 6. Demo doctor remains visible in Admin Users list with IsDemoAccount = true
        var usersPage = await usersHandler.Handle(new GetUsersQuery { PageNumber = 1, PageSize = 50 }, CancellationToken.None);
        usersPage.Items.Should().Contain(u => u.Email == "demo.doctor@medichp.local" && u.IsDemoAccount && u.AccountType == AccountType.Demo);
    }

    [Fact]
    public async Task MAU_CountsOnlySuccessfulLoginsWithin30Days_IgnoresFailedLoginsAndOldLogins()
    {
        using var db = TestDbContextHelper.CreateInMemoryDbContext();
        var auth = CreateAuthService(db);
        var statsHandler = CreateStatsHandler(db);

        // Register two genuine patients
        var p1 = await auth.RegisterPatientAsync(new RegisterPatientDto
        {
            FirstName = "Active",
            LastName = "Patient",
            Email = "active@example.com",
            PhoneNumber = "+923002220001",
            Password = "Password1!",
            ConfirmPassword = "Password1!"
        });

        var p2 = await auth.RegisterPatientAsync(new RegisterPatientDto
        {
            FirstName = "Stale",
            LastName = "Patient",
            Email = "stale@example.com",
            PhoneNumber = "+923002220002",
            Password = "Password1!",
            ConfirmPassword = "Password1!"
        });

        // Confirm emails and set p2 LastLoginAt to 31 days ago
        var u1 = await db.Users.FindAsync(p1.Id);
        var u2 = await db.Users.FindAsync(p2.Id);
        u1!.EmailConfirmed = true;
        u2!.EmailConfirmed = true;
        u2.LastLoginAt = DateTime.UtcNow.AddDays(-31);
        await db.SaveChangesAsync();

        // Failed login attempt on u1 must NOT set LastLoginAt or count in MAU
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            auth.LoginAsync(new LoginDto { Email = "active@example.com", Password = "WrongPassword!" }));

        var statsAfterFailed = await statsHandler.Handle(new GetSystemStatsQuery(), CancellationToken.None);
        statsAfterFailed.MonthlyActive.Should().Be(0);
        u1.LastLoginAt.Should().BeNull();

        // Successful login on u1 updates LastLoginAt -> MAU becomes 1 (u2 at -31d still excluded)
        await auth.LoginAsync(new LoginDto { Email = "active@example.com", Password = "Password1!" });

        var statsAfterSuccess = await statsHandler.Handle(new GetSystemStatsQuery(), CancellationToken.None);
        statsAfterSuccess.MonthlyActive.Should().Be(1);
    }
}

