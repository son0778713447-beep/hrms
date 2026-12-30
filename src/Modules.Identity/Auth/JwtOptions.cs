namespace Hrms.Modules.Identity.Auth;

/// <summary>Cau hinh phat va kiem tra JWT. Doc tu section "Jwt".</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;

    /// <summary>Khoa doi xung, toi thieu 32 byte. Dat trong user-secrets.</summary>
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>Mot ca lam viec. Het han thi frontend phai dang nhap lai.</summary>
    public int ExpiryMinutes { get; set; } = 480;
}
