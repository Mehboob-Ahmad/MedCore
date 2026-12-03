using System;
using System.Linq;
using System.Threading.Tasks;
using MedicHp.Application.Common;
using MedicHp.Application.Features.Auth.DTOs;
using MedicHp.Application.Features.Auth.Interfaces;
using MedicHp.Domain.Entities.Core;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MedicHp.Domain.Entities.Lookup;
using MedicHp.Shared.Exceptions;
using FluentValidation.Results;
using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Configuration;

namespace MedicHp.Application.Features.Auth.Services;

public class AuthService : IAuthService
{
    private readonly IGenericRepository<User> _userRepository;
    private readonly IGenericRepository<Role> _roleRepository;
    private readonly IGenericRepository<UserRole> _userRoleRepository;
    private readonly IGenericRepository<RefreshToken> _refreshTokenRepository;
    private readonly IGenericRepository<PasswordResetToken> _passwordResetTokenRepository;
    private readonly IGenericRepository<Specialization> _specializationRepository;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IEmailService _emailService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;
    private readonly IConfiguration _configuration;
    private readonly ISystemLogService _systemLogService;

    public AuthService(
        IGenericRepository<User> userRepository,
        IGenericRepository<Role> roleRepository,
        IGenericRepository<UserRole> userRoleRepository,
        IGenericRepository<RefreshToken> refreshTokenRepository,
        IGenericRepository<PasswordResetToken> passwordResetTokenRepository,
        IGenericRepository<Specialization> specializationRepository,
        IPasswordHasher<User> passwordHasher,
        ITokenService tokenService,
        IEmailService emailService,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService,
        IConfiguration configuration,
        ISystemLogService systemLogService)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _userRoleRepository = userRoleRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _passwordResetTokenRepository = passwordResetTokenRepository;
        _specializationRepository = specializationRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _emailService = emailService;
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
        _configuration = configuration;
        _systemLogService = systemLogService;
    }

    public async Task<TokenResponseDto> LoginAsync(LoginDto request)
    {
        var adminEmail = _configuration["PRIMARY_ADMIN_EMAIL"];
        var adminPassword = _configuration["PRIMARY_ADMIN_PASSWORD"];

        if (!string.IsNullOrEmpty(adminEmail) && 
            !string.IsNullOrEmpty(adminPassword) && 
            request.Email?.Trim().Equals(adminEmail, StringComparison.OrdinalIgnoreCase) == true && 
            !string.IsNullOrEmpty(request.Password) &&
            CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(request.Password),
                Encoding.UTF8.GetBytes(adminPassword)))
        {
            var adminUser = new User 
            { 
                Id = Guid.Parse("00000000-0000-0000-0000-000000000002"),
                Email = adminEmail,
                FirstName = "Primary",
                LastName = "Admin",
                AccountStatus = MedicHp.Domain.Enums.AccountStatus.Active,
                EmailConfirmed = true,
                UserRoles = new List<UserRole> 
                { 
                    new UserRole { Role = new Role { Name = "SystemAdmin", NormalizedName = "SYSTEMADMIN" } } 
                }
            };
            
            var adminAccessToken = await _tokenService.GenerateAccessTokenAsync(adminUser);
            var adminRefreshTokenStr = _tokenService.GenerateRefreshToken();
            
            return new TokenResponseDto
            {
                AccessToken = adminAccessToken,
                RefreshToken = adminRefreshTokenStr,
                ExpiresIn = 900,
                User = MapToDto(adminUser)
            };
        }

        var normalizedEmail = request.Email?.Trim().ToUpper() ?? string.Empty;
        var user = await _userRepository.FirstOrDefaultAsync(
            u => u.NormalizedEmail == normalizedEmail,
            include: q => q.Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                           .Include(u => u.DoctorProfile));

        if (user == null)
            throw new UnauthorizedAccessException("Invalid email or password.");

        if (user.AccountType == MedicHp.Domain.Enums.AccountType.ClinicalRecordOnly || string.IsNullOrEmpty(user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email or password.");

        if (user.AccountStatus != MedicHp.Domain.Enums.AccountStatus.Active)
            throw new UnauthorizedAccessException("Your account has been frozen. Please contact MedicHp administration.");

        if (!user.EmailConfirmed)
            throw new UnauthorizedAccessException("Email not verified.");

        if (user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTime.UtcNow)
            throw new UnauthorizedAccessException("Account locked.");

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        
        if (result == PasswordVerificationResult.Failed)
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= 5)
            {
                user.LockoutEnd = DateTime.UtcNow.AddMinutes(15);
            }
            await _userRepository.UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync();
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.LastLoginAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user);

        var accessToken = await _tokenService.GenerateAccessTokenAsync(user);
        var refreshTokenStr = _tokenService.GenerateRefreshToken();

        var refreshToken = new RefreshToken
        {
            Token = refreshTokenStr,
            ExpiresAt = request.RememberMe ? DateTime.UtcNow.AddDays(30) : DateTime.UtcNow.AddDays(7),
            DeviceInfo = request.DeviceInfo,
            UserId = user.Id
        };
        
        await _refreshTokenRepository.AddAsync(refreshToken);
        await _unitOfWork.SaveChangesAsync();

        var primaryRole = user.UserRoles?.FirstOrDefault()?.Role?.Name ?? "User";
        _systemLogService.Log("INFO", "Auth", $"User logged in: {user.Email} (Role: {primaryRole})");

        return new TokenResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshTokenStr,
            ExpiresIn = 900,
            User = MapToDto(user)
        };
    }

    public async Task<UserDto> RegisterPatientAsync(RegisterPatientDto request)
    {
        var trimmedEmail = request.Email?.Trim() ?? string.Empty;
        var normalizedEmail = trimmedEmail.ToUpperInvariant();
        var trimmedPhone = request.PhoneNumber?.Trim() ?? string.Empty;

        var existingByEmail = await _userRepository.FirstOrDefaultAsync(
            u => u.NormalizedEmail == normalizedEmail,
            include: q => q.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).Include(u => u.PatientProfile));

        if (existingByEmail != null && existingByEmail.AccountType != MedicHp.Domain.Enums.AccountType.ClinicalRecordOnly)
            throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("Email", "Email already exists.") });

        User? existingByPhone = null;
        if (!string.IsNullOrEmpty(trimmedPhone))
        {
            existingByPhone = await _userRepository.FirstOrDefaultAsync(
                u => u.PhoneNumber == trimmedPhone,
                include: q => q.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).Include(u => u.PatientProfile));

            if (existingByPhone != null && existingByPhone.Id != existingByEmail?.Id && existingByPhone.AccountType != MedicHp.Domain.Enums.AccountType.ClinicalRecordOnly)
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("PhoneNumber", "Phone number already exists.") });
        }

        var patientRole = await _roleRepository.FirstOrDefaultAsync(r => r.NormalizedName == "PATIENT");
        var upgradeUser = existingByEmail ?? existingByPhone;

        User user;
        if (upgradeUser != null)
        {
            if (existingByEmail != null && existingByPhone != null && existingByEmail.Id != existingByPhone.Id)
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("PhoneNumber", "Phone number belongs to another record.") });

            upgradeUser.FirstName = request.FirstName.Trim();
            upgradeUser.LastName = request.LastName.Trim();
            upgradeUser.Email = trimmedEmail;
            upgradeUser.NormalizedEmail = normalizedEmail;
            if (!string.IsNullOrEmpty(trimmedPhone))
            {
                upgradeUser.PhoneNumber = trimmedPhone;
            }
            upgradeUser.AccountType = MedicHp.Domain.Enums.AccountType.Registered;
            upgradeUser.AccountStatus = MedicHp.Domain.Enums.AccountStatus.Active;
            upgradeUser.EmailConfirmed = false;
            upgradeUser.PasswordHash = _passwordHasher.HashPassword(upgradeUser, request.Password);

            if (patientRole != null && !upgradeUser.UserRoles.Any(ur => ur.RoleId == patientRole.Id))
            {
                upgradeUser.UserRoles.Add(new UserRole { UserId = upgradeUser.Id, RoleId = patientRole.Id });
            }

            if (upgradeUser.PatientProfile == null)
            {
                upgradeUser.PatientProfile = new MedicHp.Domain.Entities.Clinical.PatientProfile
                {
                    DataSharingConsent = true,
                    ProfileCompletionPct = 0
                };
            }

            var upgradeOtp = GenerateSecureOtp();
            upgradeUser.VerificationOtp = HashOtp(upgradeOtp);
            upgradeUser.VerificationOtpExpiry = DateTime.UtcNow.AddMinutes(15);
            upgradeUser.LastVerificationOtpRequestAt = DateTime.UtcNow;
            upgradeUser.VerificationOtpAttempts = 0;

            await _userRepository.UpdateAsync(upgradeUser);
            await _unitOfWork.SaveChangesAsync();

            _systemLogService.Log("AUDIT", "PatientRegister", $"Existing clinical patient activated portal account: {upgradeUser.Id}");
            var targetEmail = upgradeUser.Email;
            _ = Task.Run(async () =>
            {
                try { await _emailService.SendVerificationEmailAsync(targetEmail, upgradeOtp); }
                catch (Exception ex) { _systemLogService.Log("WARN", "EmailService", $"Failed to send verification email: {ex.Message}"); }
            });

            return MapToDto(upgradeUser);
        }

        user = new User
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = trimmedEmail,
            NormalizedEmail = normalizedEmail,
            PhoneNumber = trimmedPhone,
            AccountType = MedicHp.Domain.Enums.AccountType.Registered,
            AccountStatus = MedicHp.Domain.Enums.AccountStatus.Active,
            EmailConfirmed = false
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        if (patientRole != null)
        {
            user.UserRoles.Add(new UserRole { RoleId = patientRole.Id });
        }

        user.PatientProfile = new MedicHp.Domain.Entities.Clinical.PatientProfile
        {
            DataSharingConsent = true,
            ProfileCompletionPct = 0
        };

        await _userRepository.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();

        // Generate OTP and send
        var otp = GenerateSecureOtp();
        user.VerificationOtp = HashOtp(otp);
        user.VerificationOtpExpiry = DateTime.UtcNow.AddMinutes(15);
        user.LastVerificationOtpRequestAt = DateTime.UtcNow;
        user.VerificationOtpAttempts = 0;

        await _userRepository.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();

        // Record real-time audit log
        _systemLogService.Log("AUDIT", "PatientRegister", $"New Patient registered: {user.Id}");

        // Send OTP verification email in background without blocking response or throwing 500
        var recipientEmail = user.Email;
        _ = Task.Run(async () =>
        {
            try
            {
                await _emailService.SendVerificationEmailAsync(recipientEmail, otp);
            }
            catch (Exception ex)
            {
                _systemLogService.Log("WARN", "EmailService", $"Failed to send verification email: {ex.Message}");
            }
        });

        return MapToDto(user);
    }

    public async Task<UserDto> RegisterDoctorAsync(RegisterDoctorDto request)
    {
        var normalizedEmail = request.Email?.Trim().ToUpper() ?? string.Empty;
        var existingUser = await _userRepository.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail);
        if (existingUser != null)
            throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("Email", "Email already exists.") });

        if (!string.IsNullOrEmpty(request.PhoneNumber))
        {
            var existingPhone = await _userRepository.FirstOrDefaultAsync(u => u.PhoneNumber == request.PhoneNumber);
            if (existingPhone != null)
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("PhoneNumber", "Phone number already exists.") });
        }

        var user = new User
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email?.Trim() ?? string.Empty,
            NormalizedEmail = request.Email?.Trim().ToUpper() ?? string.Empty,
            PhoneNumber = request.PhoneNumber, // Might be empty now, will update in profile
            AccountStatus = MedicHp.Domain.Enums.AccountStatus.Active,
            EmailConfirmed = false
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        var doctorRole = await _roleRepository.FirstOrDefaultAsync(r => r.NormalizedName == "DOCTOR");
        if (doctorRole != null)
        {
            user.UserRoles.Add(new UserRole { RoleId = doctorRole.Id });
        }

        // Add doctor specific fields
        user.DoctorProfile = new MedicHp.Domain.Entities.Clinical.DoctorProfile
        {
            YearsOfExperience = 0,
            ConsultationFee = 0,
            RegistrationNumber = null, // No longer mandatory
            Specialization = request.Specialization,
            ProfessionalType = request.ProfessionalType
        };

        // Note: For File linking, we would ideally resolve the Files by ID and set their UploadedByUserId to the new user.Id.
        // We will leave this out for now or do a quick update on the DbContext if needed, 
        // but since we only return UserDto, and the Files already exist with Guid.Empty, we can leave as is or update them.

        await _userRepository.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();

        // Generate OTP and send
        var otp = GenerateSecureOtp();
        user.VerificationOtp = HashOtp(otp);
        user.VerificationOtpExpiry = DateTime.UtcNow.AddMinutes(15);
        user.LastVerificationOtpRequestAt = DateTime.UtcNow;
        user.VerificationOtpAttempts = 0;

        await _userRepository.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();

        await _emailService.SendVerificationEmailAsync(user.Email, otp);

        return MapToDto(user);
    }

    public async Task<UserDto> InviteAdminAsync(InviteAdminDto request)
    {
        var normalizedEmail = request.Email?.Trim().ToUpper() ?? string.Empty;
        // 1. Check if user already exists
        var existingUser = await _userRepository
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail);

        if (existingUser != null)
        {
            throw new ValidationException(new[] 
            { 
                new ValidationFailure("Email", "User with this email already exists.") 
            });
        }

        var existingPhone = await _userRepository
            .FirstOrDefaultAsync(u => u.PhoneNumber == request.PhoneNumber.Trim());

        if (existingPhone != null)
        {
            throw new ValidationException(new[] 
            { 
                new ValidationFailure("PhoneNumber", "User with this phone number already exists.") 
            });
        }

        // 2. Create User
        var user = new User
        {
            FirstName = string.IsNullOrWhiteSpace(request.FirstName) ? "New" : request.FirstName.Trim(),
            LastName = string.IsNullOrWhiteSpace(request.LastName) ? "Admin" : request.LastName.Trim(),
            Email = request.Email?.Trim() ?? string.Empty,
            NormalizedEmail = request.Email?.Trim().ToUpper() ?? string.Empty,
            EmailConfirmed = false, // Must verify their email
            PhoneNumber = request.PhoneNumber?.Trim() ?? string.Empty,
            PhoneNumberConfirmed = false,
            AccountStatus = MedicHp.Domain.Enums.AccountStatus.Active
        };

        // Generate secure temporary password
        var tempPassword = Guid.NewGuid().ToString("N").Substring(0, 8) + "A1!";
        user.PasswordHash = _passwordHasher.HashPassword(user, tempPassword);

        await _userRepository.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();

        // 3. Assign SystemAdmin Role
        var adminRole = await _roleRepository.FirstOrDefaultAsync(r => r.NormalizedName == "SYSTEMADMIN");
        if (adminRole == null)
            throw new Exception("SystemAdmin role not found.");

        await _userRoleRepository.AddAsync(new UserRole
        {
            UserId = user.Id,
            RoleId = adminRole.Id,
            AssignedAt = DateTime.UtcNow
        });
        await _unitOfWork.SaveChangesAsync();

        // 4. Send Email Notification
        await _emailService.SendWelcomeEmailAsync(user.Email, "System Admin", tempPassword);

        return await GetProfileAsync(user.Id);
    }

    public async Task<TokenResponseDto> RefreshTokenAsync(RefreshTokenDto request)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            throw new UnauthorizedAccessException("Refresh token missing.");

        var tokenRecord = await _refreshTokenRepository.FirstOrDefaultAsync(
            rt => rt.Token == request.RefreshToken,
            include: q => q.Include(rt => rt.User).ThenInclude(u => u.UserRoles).ThenInclude(ur => ur.Role)
                           .Include(rt => rt.User).ThenInclude(u => u.DoctorProfile));

        if (tokenRecord == null || tokenRecord.IsRevoked)
            throw new UnauthorizedAccessException("Invalid refresh token.");

        if (tokenRecord.ReplacedByToken != null)
        {
            // Token Reuse detected. Revoke all tokens for this user.
            var allUserTokens = await _refreshTokenRepository.GetAsync(rt => rt.UserId == tokenRecord.UserId && !rt.IsRevoked);
            foreach(var t in allUserTokens)
            {
                t.IsRevoked = true;
                await _refreshTokenRepository.UpdateAsync(t);
            }
            await _unitOfWork.SaveChangesAsync();
            throw new UnauthorizedAccessException("Refresh token reused. All sessions revoked.");
        }

        if (tokenRecord.ExpiresAt < DateTime.UtcNow)
            throw new UnauthorizedAccessException("Refresh token expired.");

        var user = tokenRecord.User;
        if (user.AccountStatus != MedicHp.Domain.Enums.AccountStatus.Active)
            throw new UnauthorizedAccessException("Your account has been frozen. Please contact MedicHp administration.");

        var newAccessToken = await _tokenService.GenerateAccessTokenAsync(user);
        var newRefreshTokenStr = _tokenService.GenerateRefreshToken();

        var isPersistent = request.RememberMe ?? ((tokenRecord.ExpiresAt - DateTime.UtcNow).TotalDays > 7);

        tokenRecord.ReplacedByToken = newRefreshTokenStr;
        await _refreshTokenRepository.UpdateAsync(tokenRecord);

        var newRefreshToken = new RefreshToken
        {
            Token = newRefreshTokenStr,
            ExpiresAt = DateTime.UtcNow.AddDays(isPersistent ? 30 : 7),
            IpAddress = "Refreshed",
            UserId = user.Id
        };
        
        await _refreshTokenRepository.AddAsync(newRefreshToken);
        await _unitOfWork.SaveChangesAsync();

        return new TokenResponseDto
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshTokenStr,
            ExpiresIn = 900,
            User = MapToDto(user)
        };
    }

    public async Task LogoutAsync(string? refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return;

        var tokenRecord = await _refreshTokenRepository.FirstOrDefaultAsync(rt => rt.Token == refreshToken);
        if (tokenRecord != null)
        {
            tokenRecord.IsRevoked = true;
            await _refreshTokenRepository.UpdateAsync(tokenRecord);
            await _unitOfWork.SaveChangesAsync();
        }
    }

    public async Task ForgotPasswordAsync(ForgotPasswordDto request)
    {
        var normalizedEmail = request.Email?.Trim().ToUpper() ?? string.Empty;
        
        // Prevent enumeration or resetting the Primary Admin account
        var adminEmail = _configuration["PRIMARY_ADMIN_EMAIL"];
        if (!string.IsNullOrEmpty(adminEmail) && request.Email?.Trim().Equals(adminEmail, StringComparison.OrdinalIgnoreCase) == true)
        {
            return; // Primary Admin cannot reset password through this flow
        }

        var user = await _userRepository.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail);
        if (user != null)
        {
            // Invalidate any previously active tokens
            var activeTokens = await _passwordResetTokenRepository.GetAsync(t => t.UserId == user.Id && !t.IsUsed && t.ExpiresAt > DateTime.UtcNow);
            foreach (var token in activeTokens)
            {
                token.IsUsed = true;
                await _passwordResetTokenRepository.UpdateAsync(token);
            }

            var rawToken = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
            var hashedToken = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

            var resetToken = new PasswordResetToken
            {
                UserId = user.Id,
                Token = hashedToken,
                ExpiresAt = DateTime.UtcNow.AddMinutes(60),
                IsUsed = false
            };

            await _passwordResetTokenRepository.AddAsync(resetToken);
            await _unitOfWork.SaveChangesAsync();

            await _emailService.SendPasswordResetEmailAsync(user.Email, rawToken);
        }
    }

    public async Task ResetPasswordAsync(ResetPasswordDto request)
    {
        var normalizedEmail = request.Email?.Trim().ToUpper() ?? string.Empty;
        
        var adminEmail = _configuration["PRIMARY_ADMIN_EMAIL"];
        if (!string.IsNullOrEmpty(adminEmail) && request.Email?.Trim().Equals(adminEmail, StringComparison.OrdinalIgnoreCase) == true)
        {
            throw new UnauthorizedAccessException("Primary Admin password cannot be reset.");
        }

        var user = await _userRepository.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail);
        if (user == null)
        {
            throw new UnauthorizedAccessException("Invalid token or email.");
        }

        var hashedToken = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(request.Token)));
        var activeToken = await _passwordResetTokenRepository.FirstOrDefaultAsync(
            t => t.UserId == user.Id && t.Token == hashedToken && !t.IsUsed && t.ExpiresAt > DateTime.UtcNow);

        if (activeToken == null)
        {
            throw new UnauthorizedAccessException("Invalid or expired reset token.");
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
        user.LockoutEnd = null;
        user.FailedLoginAttempts = 0;
        
        activeToken.IsUsed = true;

        await _passwordResetTokenRepository.UpdateAsync(activeToken);
        await _userRepository.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordDto request)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null) throw new UnauthorizedAccessException();

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword);
        if (result == PasswordVerificationResult.Failed)
            throw new UnauthorizedAccessException("Invalid current password.");

        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
        await _userRepository.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task VerifyEmailAsync(VerifyEmailDto request)
    {
        var normalizedEmail = request.Email?.Trim().ToUpper() ?? string.Empty;
        var user = await _userRepository.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail);
        
        if (user == null)
            throw new UnauthorizedAccessException("User not found.");

        if (user.EmailConfirmed)
            return; // Already confirmed

        if (string.IsNullOrEmpty(user.VerificationOtp) || user.VerificationOtpExpiry < DateTime.UtcNow)
            throw new UnauthorizedAccessException("OTP is expired or invalid. Please request a new one.");

        if (user.VerificationOtpAttempts >= 5)
        {
            user.VerificationOtp = null;
            user.VerificationOtpExpiry = null;
            await _userRepository.UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync();
            throw new UnauthorizedAccessException("Too many invalid attempts. Please request a new OTP.");
        }

        var hashedInputOtp = HashOtp(request.OtpCode);
        if (user.VerificationOtp == hashedInputOtp)
        {
            user.EmailConfirmed = true;
            user.VerificationOtp = null;
            user.VerificationOtpExpiry = null;
            user.VerificationOtpAttempts = 0;
            
            await _userRepository.UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync();
        }
        else
        {
            user.VerificationOtpAttempts++;
            await _userRepository.UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync();
            throw new UnauthorizedAccessException("Invalid OTP.");
        }
    }

    public async Task ResendVerificationEmailAsync(ResendVerificationDto request)
    {
        var normalizedEmail = request.Email?.Trim().ToUpper() ?? string.Empty;
        var user = await _userRepository.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail);
        
        if (user == null || user.EmailConfirmed)
            return; // Don't leak existence or resend if already confirmed

        // Rate limiting: 1 request per minute
        if (user.LastVerificationOtpRequestAt.HasValue && (DateTime.UtcNow - user.LastVerificationOtpRequestAt.Value).TotalMinutes < 1)
        {
            throw new UnauthorizedAccessException("Please wait at least 1 minute before requesting a new OTP.");
        }

        var otp = GenerateSecureOtp();
        user.VerificationOtp = HashOtp(otp);
        user.VerificationOtpExpiry = DateTime.UtcNow.AddMinutes(15);
        user.LastVerificationOtpRequestAt = DateTime.UtcNow;
        user.VerificationOtpAttempts = 0;

        await _userRepository.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();

        await _emailService.SendVerificationEmailAsync(user.Email, otp);
    }

    public async Task<UserDto> GetProfileAsync(Guid userId)
    {
        var user = await _userRepository.FirstOrDefaultAsync(
            u => u.Id == userId,
            include: q => q.Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                           .Include(u => u.DoctorProfile));

        if (user == null) throw new UnauthorizedAccessException();
        return MapToDto(user);
    }

    private static UserDto MapToDto(User user)
    {
        return new UserDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            EmailConfirmed = user.EmailConfirmed,
            Roles = user.UserRoles.Select(ur => ur.Role.Name).ToList(),
            IsDemoAccount = user.AccountType == MedicHp.Domain.Enums.AccountType.Demo ? true : user.DoctorProfile?.IsDemoAccount
        };
    }

    private string GenerateSecureOtp()
    {
        return RandomNumberGenerator.GetInt32(1000, 10000).ToString();
    }

    private string HashOtp(string otp)
    {
        using var sha256 = SHA256.Create();
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(otp));
        return Convert.ToBase64String(hashedBytes);
    }
}
