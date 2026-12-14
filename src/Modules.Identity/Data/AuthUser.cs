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

    /// <summary>
    /// Ma nhan vien tuong ung trong org.employees. Tham chieu logic,
    /// khong co khoa ngoai vi khac schema. Null voi tai khoan khong phai nhan vien.
    /// </summary>
    public Guid? EmployeeId { get; set; }
}