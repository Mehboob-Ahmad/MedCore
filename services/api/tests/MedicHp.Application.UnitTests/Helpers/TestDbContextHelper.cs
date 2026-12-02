using System;
using MedicHp.Application.Features.Auth.Interfaces;
using MedicHp.Domain.Entities.Core;
using MedicHp.Persistence;
using MedicHp.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace MedicHp.Application.UnitTests.Helpers;

public static class TestDbContextHelper
{
    public static ApplicationDbContext CreateInMemoryDbContext(Guid? currentUserId = null)
    {
        var currentUserMock = new Mock<ICurrentUserService>();
        currentUserMock.Setup(x => x.UserId).Returns(currentUserId);
        currentUserMock.Setup(x => x.IsAuthenticated).Returns(currentUserId.HasValue);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"MedicHpTestDb_{Guid.NewGuid():N}")
            .Options;

        var ctx = new ApplicationDbContext(options, new AuditableEntityInterceptor(currentUserMock.Object));

        ctx.Roles.AddRange(
            new Role { Id = Guid.NewGuid(), Name = "SystemAdmin", NormalizedName = "SYSTEMADMIN" },
            new Role { Id = Guid.NewGuid(), Name = "Doctor", NormalizedName = "DOCTOR" },
            new Role { Id = Guid.NewGuid(), Name = "Patient", NormalizedName = "PATIENT" }
        );
        ctx.SaveChanges();
        return ctx;
    }
}

