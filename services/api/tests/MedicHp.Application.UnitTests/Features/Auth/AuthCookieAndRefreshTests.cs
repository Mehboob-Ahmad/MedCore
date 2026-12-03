using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using MedicHp.Application.Common;
using MedicHp.Application.Features.Auth.DTOs;
using MedicHp.Application.Features.Auth.Interfaces;
using MedicHp.Application.Features.Auth.Services;
using MedicHp.Application.UnitTests.Helpers;
using MedicHp.Domain.Entities.Core;
using MedicHp.Domain.Entities.Lookup;
using MedicHp.Domain.Enums;
using MedicHp.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;

namespace MedicHp.Application.UnitTests.Features.Auth;

public class AuthCookieAndRefreshTests
{
    private static AuthService CreateAuthService(MedicHp.Persistence.ApplicationDbContext db)
    {
        var tokenMock = new Mock<ITokenService>();
        tokenMock.Setup(x => x.GenerateAccessTokenAsync(It.IsAny<User>()))
            .ReturnsAsync(() => $"jwt-{Guid.NewGuid():N}");
        tokenMock.Setup(x => x.GenerateRefreshToken())
            .Returns(() => $"refresh-{Guid.NewGuid():N}");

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

    [Fact]
    public async Task RefreshToken_RotatesForActiveUser_RejectsFrozenAccount_AndRevokesOnReuse()
    {
        using var db = TestDbContextHelper.CreateInMemoryDbContext();
        var auth = CreateAuthService(db);

        var patient = await auth.RegisterPatientAsync(new RegisterPatientDto
        {
            FirstName = "Cookie",
            LastName = "Tester",
            Email = "cookie.tester@example.com",
            PhoneNumber = "+923009991111",
            Password = "Password1!",
            ConfirmPassword = "Password1!"
        });

        var user = await db.Users.FindAsync(patient.Id);
        user!.EmailConfirmed = true;
        await db.SaveChangesAsync();

        var loginRes = await auth.LoginAsync(new LoginDto
        {
            Email = "cookie.tester@example.com",
            Password = "Password1!",
            RememberMe = true
        });

        loginRes.AccessToken.Should().NotBeNullOrEmpty();
        loginRes.RefreshToken.Should().NotBeNullOrEmpty();

        // 1. Valid refresh rotates token and preserves session
        var refreshRes = await auth.RefreshTokenAsync(new RefreshTokenDto
        {
            RefreshToken = loginRes.RefreshToken,
            RememberMe = true
        });
        refreshRes.AccessToken.Should().NotBe(loginRes.AccessToken);
        refreshRes.RefreshToken.Should().NotBe(loginRes.RefreshToken);

        // 2. Reusing the already-rotated old refresh token triggers reuse detection & revokes active tokens
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            auth.RefreshTokenAsync(new RefreshTokenDto { RefreshToken = loginRes.RefreshToken }));

        var activeRemaining = await db.RefreshTokens.CountAsync(rt => rt.UserId == user.Id && !rt.IsRevoked);
        activeRemaining.Should().Be(0);

        // 3. Frozen account cannot refresh even with a fresh valid refresh token
        var freshToken = new RefreshToken
        {
            Token = "fresh-frozen-check",
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            IsRevoked = false
        };
        db.RefreshTokens.Add(freshToken);
        user.AccountStatus = AccountStatus.Frozen;
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            auth.RefreshTokenAsync(new RefreshTokenDto { RefreshToken = "fresh-frozen-check" }));
    }
}

