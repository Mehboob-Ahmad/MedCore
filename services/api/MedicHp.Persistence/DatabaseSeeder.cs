using MedicHp.Domain.Entities.Core;
using MedicHp.Domain.Entities.Lookup;
using Microsoft.EntityFrameworkCore;

namespace MedicHp.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        // 1. Roles
        if (!await context.Roles.AnyAsync())
        {
            var adminRole = new Role { Name = "SystemAdmin", NormalizedName = "SYSTEMADMIN", Description = "System Administrator" };
            var doctorRole = new Role { Name = "Doctor", NormalizedName = "DOCTOR", Description = "Medical Doctor" };
            var patientRole = new Role { Name = "Patient", NormalizedName = "PATIENT", Description = "Patient" };
            var staffRole = new Role { Name = "Staff", NormalizedName = "STAFF", Description = "Clinic Staff" };

            await context.Roles.AddRangeAsync(adminRole, doctorRole, patientRole, staffRole);
            await context.SaveChangesAsync();
        }

        // 2. Admin Users
        var sysAdminRole = await context.Roles.FirstOrDefaultAsync(r => r.NormalizedName == "SYSTEMADMIN");

        if (sysAdminRole != null)
        {
            var hasher = new Microsoft.AspNetCore.Identity.PasswordHasher<User>();

            // Skip expensive re-hashing on every startup when seeded users already exist
            var admin1 = await context.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == "TUSEEFAHMAD1995@GMAIL.COM");
            if (admin1 == null)
            {
                admin1 = new User
                {
                    FirstName = "Tuseef",
                    LastName = "Ahmad",
                    Email = "Tuseefahmad1995@gmail.com",
                    NormalizedEmail = "TUSEEFAHMAD1995@GMAIL.COM",
                    EmailConfirmed = true,
                    PhoneNumber = "+923000000001",
                    PhoneNumberConfirmed = true,
                    AccountStatus = MedicHp.Domain.Enums.AccountStatus.Active
                };
                admin1.PasswordHash = hasher.HashPassword(admin1, "tuseef123");
                await context.Users.AddAsync(admin1);
                await context.SaveChangesAsync();
                
                await context.UserRoles.AddAsync(new UserRole { UserId = admin1.Id, RoleId = sysAdminRole.Id, AssignedAt = DateTime.UtcNow });
            }

            // Admin 2: Medic Hp (medichp.official@gmail.com / admin123)
            var targetAdmin = await context.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == "MEDICHP.OFFICIAL@GMAIL.COM");
            if (targetAdmin == null)
            {
                var prevAdmin = await context.Users.FirstOrDefaultAsync(u => 
                    u.NormalizedEmail == "MEDCORE.PK.OFFICIAL@GMAIL.COM" || 
                    u.NormalizedEmail == "MEHBOOBAHMAD122005@GMAIL.COM");

                if (prevAdmin != null)
                {
                    prevAdmin.Email = "medichp.official@gmail.com";
                    prevAdmin.NormalizedEmail = "MEDICHP.OFFICIAL@GMAIL.COM";
                    prevAdmin.FirstName = "Medic";
                    prevAdmin.LastName = "Hp";
                    prevAdmin.EmailConfirmed = true;
                    prevAdmin.AccountStatus = MedicHp.Domain.Enums.AccountStatus.Active;
                    prevAdmin.PasswordHash = hasher.HashPassword(prevAdmin, "admin123");
                    await context.SaveChangesAsync();
                }
                else
                {
                    var admin2 = new User
                    {
                        FirstName = "Medic",
                        LastName = "Hp",
                        Email = "medichp.official@gmail.com",
                        NormalizedEmail = "MEDICHP.OFFICIAL@GMAIL.COM",
                        EmailConfirmed = true,
                        PhoneNumber = "+923000000002",
                        PhoneNumberConfirmed = true,
                        AccountStatus = MedicHp.Domain.Enums.AccountStatus.Active
                    };
                    admin2.PasswordHash = hasher.HashPassword(admin2, "admin123");
                    await context.Users.AddAsync(admin2);
                    await context.SaveChangesAsync();

                    await context.UserRoles.AddAsync(new UserRole { UserId = admin2.Id, RoleId = sysAdminRole.Id, AssignedAt = DateTime.UtcNow });
                    await context.SaveChangesAsync();
                }
            }
            await context.SaveChangesAsync();

            // 2b. Seed Doctor: Mehboob Ahmad (mehboob.lover@gmail.com / Mehboobdr-12)
            var doctorRole = await context.Roles.FirstOrDefaultAsync(r => r.NormalizedName == "DOCTOR");
            if (doctorRole != null)
            {
                const string doctorEmail = "mehboob.lover@gmail.com";
                var doctorNormalizedEmail = doctorEmail.ToUpper();

                var doctorUser = await context.Users
                    .Include(u => u.UserRoles)
                    .Include(u => u.DoctorProfile)
                    .FirstOrDefaultAsync(u => u.NormalizedEmail == doctorNormalizedEmail);

                if (doctorUser == null)
                {
                    doctorUser = new User
                    {
                        FirstName = "Mehboob",
                        LastName = "Ahmad",
                        Email = doctorEmail,
                        NormalizedEmail = doctorNormalizedEmail,
                        EmailConfirmed = true,
                        PhoneNumber = "+923000000003",
                        PhoneNumberConfirmed = true,
                        AccountStatus = MedicHp.Domain.Enums.AccountStatus.Active,
                        CreatedAt = DateTime.UtcNow
                    };
                    doctorUser.PasswordHash = hasher.HashPassword(doctorUser, "Mehboobdr-12");
                    await context.Users.AddAsync(doctorUser);
                    await context.SaveChangesAsync();

                    await context.UserRoles.AddAsync(new UserRole
                    {
                        UserId = doctorUser.Id,
                        RoleId = doctorRole.Id,
                        AssignedAt = DateTime.UtcNow
                    });

                    await context.DoctorProfiles.AddAsync(new MedicHp.Domain.Entities.Clinical.DoctorProfile
                    {
                        UserId = doctorUser.Id,
                        Specialization = "General Practice",
                        ProfessionalType = "Medical Doctor",
                        YearsOfExperience = 5,
                        ConsultationFee = 1500,
                        RegistrationNumber = "PMC-78601-D",
                        VerificationStatus = "Approved"
                    });
                    await context.SaveChangesAsync();
                }
                else
                {
                    var changed = false;
                    if (string.IsNullOrEmpty(doctorUser.PasswordHash))
                    {
                        doctorUser.PasswordHash = hasher.HashPassword(doctorUser, "Mehboobdr-12");
                        changed = true;
                    }
                    if (!doctorUser.EmailConfirmed)
                    {
                        doctorUser.EmailConfirmed = true;
                        changed = true;
                    }
                    if (!doctorUser.UserRoles.Any(ur => ur.RoleId == doctorRole.Id))
                    {
                        doctorUser.UserRoles.Add(new UserRole
                        {
                            UserId = doctorUser.Id,
                            RoleId = doctorRole.Id,
                            AssignedAt = DateTime.UtcNow
                        });
                        changed = true;
                    }
                    if (doctorUser.DoctorProfile == null)
                    {
                        await context.DoctorProfiles.AddAsync(new MedicHp.Domain.Entities.Clinical.DoctorProfile
                        {
                            UserId = doctorUser.Id,
                            Specialization = "General Practice",
                            ProfessionalType = "Medical Doctor",
                            YearsOfExperience = 5,
                            ConsultationFee = 1500,
                            RegistrationNumber = "PMC-78601-D",
                            VerificationStatus = "Approved"
                        });
                        changed = true;
                    }
                    if (changed)
                    {
                        await context.SaveChangesAsync();
                    }
                }

                // 2c. Seed Standalone Demo Doctor Portal (test.medichp@gmail.com / demo123)
                const string demoEmail = "test.medichp@gmail.com";
                var demoNormalizedEmail = demoEmail.ToUpper();
                var demoUser = await context.Users
                    .Include(u => u.UserRoles)
                    .Include(u => u.DoctorProfile)
                    .FirstOrDefaultAsync(u => u.NormalizedEmail == demoNormalizedEmail);

                if (demoUser == null)
                {
                    demoUser = new User
                    {
                        FirstName = "Demo",
                        LastName = "Practitioner",
                        Email = demoEmail,
                        NormalizedEmail = demoNormalizedEmail,
                        EmailConfirmed = true,
                        PhoneNumber = "+923000000099",
                        PhoneNumberConfirmed = true,
                        AccountStatus = MedicHp.Domain.Enums.AccountStatus.Active,
                        AccountType = MedicHp.Domain.Enums.AccountType.Demo,
                        CreatedAt = DateTime.UtcNow
                    };
                    demoUser.PasswordHash = hasher.HashPassword(demoUser, "demo123");
                    await context.Users.AddAsync(demoUser);
                    await context.SaveChangesAsync();

                    await context.UserRoles.AddAsync(new UserRole
                    {
                        UserId = demoUser.Id,
                        RoleId = doctorRole.Id,
                        AssignedAt = DateTime.UtcNow
                    });

                    await context.DoctorProfiles.AddAsync(new MedicHp.Domain.Entities.Clinical.DoctorProfile
                    {
                        UserId = demoUser.Id,
                        Specialization = "General Medicine (Demo Sandbox)",
                        ProfessionalType = "Medical Doctor",
                        YearsOfExperience = 8,
                        ConsultationFee = 1500,
                        ClinicName = "MedicHp Demo Clinical Sandbox",
                        RegistrationNumber = "DEMO-SANDBOX-01",
                        VerificationStatus = "Approved",
                        IsDemoAccount = true
                    });
                    await context.SaveChangesAsync();
                }
                else
                {
                    var demoChanged = false;
                    if (string.IsNullOrEmpty(demoUser.PasswordHash))
                    {
                        demoUser.PasswordHash = hasher.HashPassword(demoUser, "demo123");
                        demoChanged = true;
                    }
                    if (!demoUser.EmailConfirmed)
                    {
                        demoUser.EmailConfirmed = true;
                        demoChanged = true;
                    }
                    if (!demoUser.UserRoles.Any(ur => ur.RoleId == doctorRole.Id))
                    {
                        demoUser.UserRoles.Add(new UserRole
                        {
                            UserId = demoUser.Id,
                            RoleId = doctorRole.Id,
                            AssignedAt = DateTime.UtcNow
                        });
                        demoChanged = true;
                    }
                    if (demoUser.DoctorProfile == null)
                    {
                        await context.DoctorProfiles.AddAsync(new MedicHp.Domain.Entities.Clinical.DoctorProfile
                        {
                            UserId = demoUser.Id,
                            Specialization = "General Medicine (Demo Sandbox)",
                            ProfessionalType = "Medical Doctor",
                            YearsOfExperience = 8,
                            ConsultationFee = 1500,
                            ClinicName = "MedicHp Demo Clinical Sandbox",
                            RegistrationNumber = "DEMO-SANDBOX-01",
                            VerificationStatus = "Approved",
                            IsDemoAccount = true
                        });
                        demoChanged = true;
                    }
                    else if (!demoUser.DoctorProfile.IsDemoAccount)
                    {
                        demoUser.DoctorProfile.IsDemoAccount = true;
                        demoChanged = true;
                    }
                    if (demoUser.AccountType != MedicHp.Domain.Enums.AccountType.Demo)
                    {
                        demoUser.AccountType = MedicHp.Domain.Enums.AccountType.Demo;
                        demoChanged = true;
                    }
                    if (demoChanged)
                    {
                        await context.SaveChangesAsync();
                    }
                }

                // Ensure any existing demo doctor profile users also carry AccountType.Demo
                var syncedDemoUsers = await context.Users
                    .Include(u => u.DoctorProfile)
                    .Where(u => u.DoctorProfile != null && u.DoctorProfile.IsDemoAccount && u.AccountType != MedicHp.Domain.Enums.AccountType.Demo)
                    .ToListAsync();
                if (syncedDemoUsers.Count > 0)
                {
                    foreach (var du in syncedDemoUsers)
                    {
                        du.AccountType = MedicHp.Domain.Enums.AccountType.Demo;
                    }
                    await context.SaveChangesAsync();
                }
            }
        }

        // 3. Specializations
        if (!await context.Specializations.AnyAsync())
        {
            var specializations = new List<Specialization>
            {
                new Specialization { Id = Guid.Parse("11111111-1111-1111-1111-111111111111"), Name = "General Practice", Description = "Primary care for general health issues" },
                new Specialization { Id = Guid.Parse("22222222-2222-2222-2222-222222222222"), Name = "Cardiology", Description = "Heart and cardiovascular system" },
                new Specialization { Id = Guid.Parse("33333333-3333-3333-3333-333333333333"), Name = "Dermatology", Description = "Skin, hair, and nails" },
                new Specialization { Id = Guid.Parse("44444444-4444-4444-4444-444444444444"), Name = "Neurology", Description = "Nervous system disorders" }
            };

            await context.Specializations.AddRangeAsync(specializations);
            await context.SaveChangesAsync();
        }

        // 4. Pakistani Cities — Additive seeding (inserts only cities not already present)
        await SeedPakistaniCitiesAsync(context);
    }

    private static async Task SeedPakistaniCitiesAsync(ApplicationDbContext context)
    {
        var allCities = new List<(string Name, string Province)>
        {
            // ── Punjab ──
            ("Lahore", "Punjab"),
            ("Faisalabad", "Punjab"),
            ("Rawalpindi", "Punjab"),
            ("Multan", "Punjab"),
            ("Gujranwala", "Punjab"),
            ("Sialkot", "Punjab"),
            ("Bahawalpur", "Punjab"),
            ("Sargodha", "Punjab"),
            ("Sahiwal", "Punjab"),
            ("Okara", "Punjab"),
            ("Jhang", "Punjab"),
            ("Sheikhupura", "Punjab"),
            ("Rahim Yar Khan", "Punjab"),
            ("Dera Ghazi Khan", "Punjab"),
            ("Gujrat", "Punjab"),
            ("Kasur", "Punjab"),
            ("Mianwali", "Punjab"),
            ("Attock", "Punjab"),
            ("Chakwal", "Punjab"),
            ("Jhelum", "Punjab"),
            ("Hafizabad", "Punjab"),
            ("Mandi Bahauddin", "Punjab"),
            ("Chiniot", "Punjab"),
            ("Toba Tek Singh", "Punjab"),
            ("Khanewal", "Punjab"),
            ("Vehari", "Punjab"),
            ("Lodhran", "Punjab"),
            ("Muzaffargarh", "Punjab"),
            ("Layyah", "Punjab"),
            ("Bhakkar", "Punjab"),
            ("Pakpattan", "Punjab"),
            ("Narowal", "Punjab"),
            ("Khushab", "Punjab"),
            ("Nankana Sahib", "Punjab"),
            ("Rajanpur", "Punjab"),
            ("Bahawalnagar", "Punjab"),
            ("Murree", "Punjab"),
            ("Taxila", "Punjab"),
            ("Wah Cantt", "Punjab"),
            ("Kamoke", "Punjab"),
            ("Burewala", "Punjab"),
            ("Chishtian", "Punjab"),
            ("Haroonabad", "Punjab"),
            ("Kot Addu", "Punjab"),
            ("Ahmadpur East", "Punjab"),
            ("Jaranwala", "Punjab"),
            ("Samundri", "Punjab"),
            ("Talagang", "Punjab"),
            ("Daska", "Punjab"),
            ("Wazirabad", "Punjab"),

            // ── Sindh ──
            ("Karachi", "Sindh"),
            ("Hyderabad", "Sindh"),
            ("Sukkur", "Sindh"),
            ("Larkana", "Sindh"),
            ("Nawabshah", "Sindh"),
            ("Mirpur Khas", "Sindh"),
            ("Thatta", "Sindh"),
            ("Jacobabad", "Sindh"),
            ("Shikarpur", "Sindh"),
            ("Khairpur", "Sindh"),
            ("Dadu", "Sindh"),
            ("Badin", "Sindh"),
            ("Tando Allahyar", "Sindh"),
            ("Tando Adam", "Sindh"),
            ("Umerkot", "Sindh"),
            ("Sanghar", "Sindh"),
            ("Ghotki", "Sindh"),
            ("Kashmore", "Sindh"),
            ("Matiari", "Sindh"),
            ("Jamshoro", "Sindh"),
            ("Tharparkar", "Sindh"),
            ("Shahdadkot", "Sindh"),
            ("Kambar", "Sindh"),
            ("Kandhkot", "Sindh"),
            ("Hala", "Sindh"),
            ("Sehwan", "Sindh"),

            // ── Khyber Pakhtunkhwa ──
            ("Peshawar", "Khyber Pakhtunkhwa"),
            ("Mardan", "Khyber Pakhtunkhwa"),
            ("Abbottabad", "Khyber Pakhtunkhwa"),
            ("Mingora", "Khyber Pakhtunkhwa"),
            ("Kohat", "Khyber Pakhtunkhwa"),
            ("Dera Ismail Khan", "Khyber Pakhtunkhwa"),
            ("Swat", "Khyber Pakhtunkhwa"),
            ("Nowshera", "Khyber Pakhtunkhwa"),
            ("Charsadda", "Khyber Pakhtunkhwa"),
            ("Bannu", "Khyber Pakhtunkhwa"),
            ("Mansehra", "Khyber Pakhtunkhwa"),
            ("Swabi", "Khyber Pakhtunkhwa"),
            ("Haripur", "Khyber Pakhtunkhwa"),
            ("Lakki Marwat", "Khyber Pakhtunkhwa"),
            ("Tank", "Khyber Pakhtunkhwa"),
            ("Batagram", "Khyber Pakhtunkhwa"),
            ("Buner", "Khyber Pakhtunkhwa"),
            ("Shangla", "Khyber Pakhtunkhwa"),
            ("Lower Dir", "Khyber Pakhtunkhwa"),
            ("Upper Dir", "Khyber Pakhtunkhwa"),
            ("Chitral", "Khyber Pakhtunkhwa"),
            ("Karak", "Khyber Pakhtunkhwa"),
            ("Hangu", "Khyber Pakhtunkhwa"),
            ("Timergara", "Khyber Pakhtunkhwa"),
            ("Daggar", "Khyber Pakhtunkhwa"),

            // ── Balochistan ──
            ("Quetta", "Balochistan"),
            ("Gwadar", "Balochistan"),
            ("Turbat", "Balochistan"),
            ("Khuzdar", "Balochistan"),
            ("Chaman", "Balochistan"),
            ("Sibi", "Balochistan"),
            ("Zhob", "Balochistan"),
            ("Loralai", "Balochistan"),
            ("Hub", "Balochistan"),
            ("Dera Murad Jamali", "Balochistan"),
            ("Pishin", "Balochistan"),
            ("Mastung", "Balochistan"),
            ("Kalat", "Balochistan"),
            ("Nushki", "Balochistan"),
            ("Panjgur", "Balochistan"),
            ("Dera Bugti", "Balochistan"),
            ("Usta Muhammad", "Balochistan"),
            ("Bela", "Balochistan"),
            ("Dalbandin", "Balochistan"),
            ("Ziarat", "Balochistan"),
            ("Kharan", "Balochistan"),
            ("Washuk", "Balochistan"),
            ("Awaran", "Balochistan"),
            ("Jiwani", "Balochistan"),
            ("Surab", "Balochistan"),

            // ── Islamabad Capital Territory ──
            ("Islamabad", "Islamabad Capital Territory"),

            // ── Azad Jammu & Kashmir ──
            ("Muzaffarabad", "Azad Jammu & Kashmir"),
            ("Mirpur", "Azad Jammu & Kashmir"),
            ("Rawalakot", "Azad Jammu & Kashmir"),
            ("Bhimber", "Azad Jammu & Kashmir"),
            ("Kotli", "Azad Jammu & Kashmir"),
            ("Bagh", "Azad Jammu & Kashmir"),
            ("Pallandri", "Azad Jammu & Kashmir"),
            ("Athmuqam", "Azad Jammu & Kashmir"),
            ("Hattian Bala", "Azad Jammu & Kashmir"),
            ("Haveli", "Azad Jammu & Kashmir"),

            // ── Gilgit-Baltistan ──
            ("Gilgit", "Gilgit-Baltistan"),
            ("Skardu", "Gilgit-Baltistan"),
            ("Hunza", "Gilgit-Baltistan"),
            ("Chilas", "Gilgit-Baltistan"),
            ("Ghanche", "Gilgit-Baltistan"),
            ("Astore", "Gilgit-Baltistan"),
            ("Khaplu", "Gilgit-Baltistan"),
            ("Gahkuch", "Gilgit-Baltistan"),
            ("Aliabad", "Gilgit-Baltistan"),
            ("Nagar", "Gilgit-Baltistan"),
        };

        // Fetch existing city names to avoid duplicates
        var existingCityNames = await context.Cities
            .Select(c => c.Name.ToUpper())
            .ToListAsync();

        var existingSet = new HashSet<string>(existingCityNames);
        var citiesToAdd = new List<City>();

        foreach (var (name, province) in allCities)
        {
            if (!existingSet.Contains(name.ToUpper()))
            {
                citiesToAdd.Add(new City
                {
                    Name = name,
                    StateOrProvince = province,
                    Country = "Pakistan",
                    IsActive = true
                });
            }
        }

        if (citiesToAdd.Count > 0)
        {
            await context.Cities.AddRangeAsync(citiesToAdd);
            await context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Remove all non-admin users and their related profiles so that
    /// dashboard stats reflect real data only.
    /// </summary>
    private static async Task CleanupTestDataAsync(ApplicationDbContext context)
    {
        var adminRoleNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SYSTEMADMIN", "ADMIN" };

        // Find admin user IDs (users who have an admin role)
        var adminUserIds = await context.UserRoles
            .Include(ur => ur.Role)
            .Where(ur => adminRoleNames.Contains(ur.Role.NormalizedName))
            .Select(ur => ur.UserId)
            .Distinct()
            .ToListAsync();

        // Find non-admin users
        var nonAdminUsers = await context.Users
            .IgnoreQueryFilters()
            .Where(u => !adminUserIds.Contains(u.Id))
            .ToListAsync();

        if (nonAdminUsers.Count == 0) return;

        var nonAdminUserIds = nonAdminUsers.Select(u => u.Id).ToList();

        // Remove related patient profiles
        var patientProfiles = await context.PatientProfiles
            .IgnoreQueryFilters()
            .Where(p => nonAdminUserIds.Contains(p.UserId))
            .ToListAsync();
        if (patientProfiles.Count > 0)
            context.PatientProfiles.RemoveRange(patientProfiles);

        // Remove related doctor profiles
        var doctorProfiles = await context.DoctorProfiles
            .IgnoreQueryFilters()
            .Where(d => nonAdminUserIds.Contains(d.UserId))
            .ToListAsync();
        if (doctorProfiles.Count > 0)
            context.DoctorProfiles.RemoveRange(doctorProfiles);

        // Remove user roles for non-admin users
        var nonAdminUserRoles = await context.UserRoles
            .IgnoreQueryFilters()
            .Where(ur => nonAdminUserIds.Contains(ur.UserId))
            .ToListAsync();
        if (nonAdminUserRoles.Count > 0)
            context.UserRoles.RemoveRange(nonAdminUserRoles);

        // Remove refresh tokens for non-admin users
        var refreshTokens = await context.RefreshTokens
            .IgnoreQueryFilters()
            .Where(rt => nonAdminUserIds.Contains(rt.UserId))
            .ToListAsync();
        if (refreshTokens.Count > 0)
            context.RefreshTokens.RemoveRange(refreshTokens);

        // Finally remove the non-admin users themselves
        context.Users.RemoveRange(nonAdminUsers);

        await context.SaveChangesAsync();
    }
}
