using Microsoft.AspNetCore.Identity;

namespace Hrms.Modules.Identity.Data;

/// <summary>
/// Tai khoan dang nhap. Ke thua IdentityUser de dung san
/// bo may hash mat khau, khoa tai khoan va xac thuc hai lop cua ASP.NET Core.
/// </summary>
public sealed class AuthUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;

    /// <summary>Nhan vien da nghi viec thi khong cho dang nhap.</summary>
    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
