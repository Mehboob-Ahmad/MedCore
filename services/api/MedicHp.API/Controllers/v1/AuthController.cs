using System;
using System.Threading.Tasks;
using MedicHp.Application.Features.Auth.DTOs;
using MedicHp.Application.Features.Auth.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MediatR;
using MedicHp.Application.Features.Auth.Commands.UpdatePushToken;

namespace MedicHp.Api.Controllers.v1;

[ApiController]
[Route("api/v1/auth")]
[Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("AuthLimiter")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IMediator _mediator;
    private readonly IEmailService _emailService;

    public AuthController(IAuthService authService, ICurrentUserService currentUserService, IMediator mediator, IEmailService emailService)
    {
        _authService = authService;
        _currentUserService = currentUserService;
        _mediator = mediator;
        _emailService = emailService;
    }

    [HttpPost("push-token")]
    [Authorize]
    public async Task<IActionResult> UpdatePushToken([FromBody] UpdatePushTokenCommand command)
    {
        await _mediator.Send(command);
        return Ok(new { success = true, message = "Push token updated." });
    }

    [HttpPost("register/patient")]
    [AllowAnonymous]
    public async Task<IActionResult> RegisterPatient([FromBody] RegisterPatientDto request)
    {
        var result = await _authService.RegisterPatientAsync(request);
        return Created("", new { success = true, message = "Registration successful. Please verify your email.", data = result });
    }

    [HttpPost("register/doctor")]
    [AllowAnonymous]
    public IActionResult RegisterDoctor([FromBody] RegisterDoctorDto request)
    {
        return StatusCode(StatusCodes.Status410Gone, new
        {
            success = false,
            message = "Direct doctor registration is disabled. Please submit a Demo Request for credential verification."
        });
    }

    [HttpPost("invite-admin")]
    [Authorize(Roles = "SystemAdmin")]
    public async Task<IActionResult> InviteAdmin([FromBody] InviteAdminDto request)
    {
        var result = await _authService.InviteAdminAsync(request);
        return Created("", new { success = true, message = "Admin invited successfully.", data = result });
    }

    private const string AccessCookieName = "medichp_access_token";
    private const string RefreshCookieName = "medichp_refresh_token";
    private const string RememberCookieName = "medichp_remember";

    private bool IsSecureCookie()
    {
        var env = HttpContext.RequestServices.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
        return Request.IsHttps || !env.IsDevelopment();
    }

    private void SetAuthCookies(TokenResponseDto tokens, bool rememberMe)
    {
        var secure = IsSecureCookie();

        Response.Cookies.Append(AccessCookieName, tokens.AccessToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = DateTimeOffset.UtcNow.AddMinutes(15)
        });

        Response.Cookies.Append(RefreshCookieName, tokens.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Lax,
            Path = "/api/v1/auth",
            Expires = rememberMe ? DateTimeOffset.UtcNow.AddDays(30) : null
        });

        Response.Cookies.Append(RememberCookieName, rememberMe ? "1" : "0", new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Lax,
            Path = "/api/v1/auth",
            Expires = rememberMe ? DateTimeOffset.UtcNow.AddDays(30) : null
        });
    }

    private void ClearAuthCookies()
    {
        var secure = IsSecureCookie();
        Response.Cookies.Delete(AccessCookieName, new CookieOptions { HttpOnly = true, Secure = secure, SameSite = SameSiteMode.Lax, Path = "/" });
        Response.Cookies.Delete(RefreshCookieName, new CookieOptions { HttpOnly = true, Secure = secure, SameSite = SameSiteMode.Lax, Path = "/api/v1/auth" });
        Response.Cookies.Delete(RememberCookieName, new CookieOptions { HttpOnly = true, Secure = secure, SameSite = SameSiteMode.Lax, Path = "/api/v1/auth" });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginDto request)
    {
        var result = await _authService.LoginAsync(request);
        SetAuthCookies(result, request.RememberMe);
        return Ok(new { success = true, message = "Login successful.", data = result });
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenDto? request = null)
    {
        var refreshToken = !string.IsNullOrWhiteSpace(request?.RefreshToken)
            ? request.RefreshToken
            : Request.Cookies[RefreshCookieName];

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return Unauthorized(new { success = false, message = "Refresh token missing." });
        }

        var rememberMe = request?.RememberMe ?? (Request.Cookies[RememberCookieName] == "1");
        var result = await _authService.RefreshTokenAsync(new RefreshTokenDto
        {
            RefreshToken = refreshToken,
            RememberMe = rememberMe
        });

        SetAuthCookies(result, rememberMe);
        return Ok(new { success = true, data = result });
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenDto? request = null)
    {
        var refreshToken = !string.IsNullOrWhiteSpace(request?.RefreshToken)
            ? request.RefreshToken
            : Request.Cookies[RefreshCookieName];

        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            await _authService.LogoutAsync(refreshToken);
        }

        ClearAuthCookies();
        return Ok(new { success = true, message = "Logged out successfully." });
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto request)
    {
        await _authService.ForgotPasswordAsync(request);
        return Ok(new { success = true, message = "If an account with that email exists, a password reset link has been sent." });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto request)
    {
        await _authService.ResetPasswordAsync(request);
        return Ok(new { success = true, message = "Password has been reset successfully. Please log in." });
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto request)
    {
        var userId = _currentUserService.UserId;
        if (userId == null) return Unauthorized();

        await _authService.ChangePasswordAsync(userId.Value, request);
        return Ok(new { success = true, message = "Password changed successfully." });
    }

    [HttpPost("verify-email")]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailDto request)
    {
        await _authService.VerifyEmailAsync(request);
        return Ok(new { success = true, message = "Email verified successfully." });
    }

    [HttpPost("resend-verification")]
    [AllowAnonymous]
    public async Task<IActionResult> ResendVerification([FromBody] ResendVerificationDto request)
    {
        await _authService.ResendVerificationEmailAsync(request);
        return Ok(new { success = true, message = "Verification code sent to your email." });
    }

    [HttpGet("test-email")]
    [Authorize(Roles = "SystemAdmin,Admin")]
    public async Task<IActionResult> TestEmail(
        [FromQuery] string? to,
        [FromQuery] string? type,
        [FromServices] Microsoft.Extensions.Configuration.IConfiguration configuration,
        [FromServices] Microsoft.AspNetCore.Hosting.IWebHostEnvironment env)
    {
        if (env.IsProduction())
        {
            return NotFound();
        }

        try
        {
            var recipient = string.IsNullOrWhiteSpace(to) ? "medichp.official@gmail.com" : to.Trim();
            var pwd = configuration["SMTP_PASSWORD"];
            if (string.IsNullOrEmpty(pwd))
            {
                return BadRequest(new
                {
                    success = false,
                    error = "SMTP_PASSWORD is not configured in environment variables (.env)."
                });
            }

            if (type?.ToLowerInvariant() == "otp")
            {
                var randomOtp = System.Security.Cryptography.RandomNumberGenerator.GetInt32(1000, 10000).ToString();
                await _emailService.SendVerificationEmailAsync(recipient, randomOtp);
                return Ok(new { success = true, message = $"OTP verification test email dispatched to {recipient}" });
            }

            await _emailService.SendWelcomeEmailAsync(recipient, "Test Practitioner", "MediCoreTemp123!");
            return Ok(new { success = true, message = $"Diagnostic test email dispatched to {recipient}." });
        }
        catch (System.Exception)
        {
            return BadRequest(new { success = false, error = "Failed to send diagnostic email. Check server logs." });
        }
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetProfile()
    {
        var userId = _currentUserService.UserId;
        if (userId == null) return Unauthorized();

        var profile = await _authService.GetProfileAsync(userId.Value);
        return Ok(new { success = true, data = profile });
    }

    [HttpPut("profile")]
    [Authorize]
    public IActionResult UpdateProfile()
    {
        // Placeholder for future sprint
        return Ok(new { success = true, message = "Profile updated (Not Implemented Yet)" });
    }

    [HttpDelete("account")]
    [Authorize]
    public IActionResult DeleteAccount()
    {
        // Placeholder for future sprint
        return Ok(new { success = true, message = "Account scheduled for deletion (Not Implemented Yet)" });
    }
}
