namespace MedicHp.Application.Features.Auth.DTOs;

public class RefreshTokenDto
{
    public string? RefreshToken { get; set; }
    public bool? RememberMe { get; set; }
}
