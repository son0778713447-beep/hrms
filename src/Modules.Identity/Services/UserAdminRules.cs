namespace Hrms.Modules.Identity.Services;

/// <summary>Anh chup toi thieu cua mot tai khoan, du de kiem luat quan tri.</summary>
public sealed record UserSnapshot(Guid Id, bool IsActive, bool IsAdmin, Guid? EmployeeId = null);

/// <summary>Loi nghiep vu cua thao tac quan tri nguoi dung, kem ma HTTP.</summary>
public sealed record UserAdminError(string Code, string Message, int StatusCode);

/// <summary>
/// Luat thuan cho quan ly nguoi dung: khong goi DB, khong goi UserManager.
/// Endpoint doc du lieu, dua vao day, roi thuc hien neu khong co loi.
/// </summary>
public static class UserAdminRules
{
    public const string AdminRole = "Admin";
    public const string EmployeeRole = "Employee";
    public const string DefaultPassword = "Hrms@2026";

    public static readonly IReadOnlyList<string> ValidRoles =
        ["Admin", "ProjectManager", "Employee"];

    public static string ResolveRole(string? role)
        => string.IsNullOrWhiteSpace(role) ? EmployeeRole : role.Trim();

    public static string ResolvePassword(string? password)
        => string.IsNullOrWhiteSpace(password) ? DefaultPassword : password;

    /// <summary>Khop cau hinh Identity: 8+ ky tu, hoa, thuong, so, ky tu dac biet.</summary>
    public static bool IsStrongPassword(string password)
        => password.Length >= 8
           && password.Any(char.IsUpper)
           && password.Any(char.IsLower)
           && password.Any(char.IsDigit)
           && password.Any(c => !char.IsLetterOrDigit(c));

    public static UserAdminError? CheckCreate(string? role, string password)
    {
        if (!ValidRoles.Contains(role))
            return new UserAdminError("INVALID_ROLE",
                "Vai tro khong hop le. Chon Admin, ProjectManager hoac Employee.", 400);

        if (!IsStrongPassword(password))
            return new UserAdminError("WEAK_PASSWORD",
                "Mat khau toi thieu 8 ky tu, gom chu hoa, chu thuong, chu so va ky tu dac biet.", 400);

        return null;
    }

    /// <summary>
    /// Tai khoan phai gan ho so nhan vien ngay tu luc tao: khong co emp_id thi
    /// JWT thieu claim va nguoi dung khong mo duoc ho so hay don nghi cua minh.
    /// </summary>
    public static UserAdminError? CheckEmployeeLink(Guid? employeeId)
        => employeeId is null || employeeId == Guid.Empty
            ? new UserAdminError("EMPLOYEE_REQUIRED",
                "Tai khoan phai gan voi mot ho so nhan vien.", 400)
            : null;

    /// <summary>
    /// Gan hoac doi ho so nhan vien cho tai khoan da tao (cuu tai khoan mo coi).
    /// Ho so phai ton tai; nhieu tai khoan dung chung ho so la du lieu seed hien tai.
    /// </summary>
    public static UserAdminError? CheckLinkEmployee(
        Guid targetId, Guid? employeeId, IReadOnlyList<UserSnapshot> users)
    {
        if (!users.Any(u => u.Id == targetId)) return NotFound();

        return CheckEmployeeLink(employeeId);
    }

    public static UserAdminError? CheckResetPassword(Guid targetId, string password,
        IReadOnlyList<UserSnapshot> users)
    {
        if (!users.Any(u => u.Id == targetId)) return NotFound();

        if (!IsStrongPassword(password))
            return new UserAdminError("WEAK_PASSWORD",
                "Mat khau toi thieu 8 ky tu, gom chu hoa, chu thuong, chu so va ky tu dac biet.", 400);

        return null;
    }

    public static UserAdminError? CheckDelete(
        Guid actorId, Guid targetId, IReadOnlyList<UserSnapshot> users)
    {
        var target = users.FirstOrDefault(u => u.Id == targetId);
        if (target is null) return NotFound();

        if (actorId == targetId)
            return new UserAdminError("CANNOT_DELETE_SELF",
                "Khong the tu xoa tai khoan cua chinh minh.", 409);

        if (target.IsAdmin && IsLastActiveAdmin(target, users))
            return LastAdmin();

        return null;
    }

    public static UserAdminError? CheckChangeRole(
        Guid actorId, Guid targetId, string? newRole, IReadOnlyList<UserSnapshot> users)
    {
        if (newRole is null || !ValidRoles.Contains(newRole))
            return new UserAdminError("INVALID_ROLE",
                "Vai tro khong hop le. Chon Admin, ProjectManager hoac Employee.", 400);

        var target = users.FirstOrDefault(u => u.Id == targetId);
        if (target is null) return NotFound();

        if (actorId == targetId && newRole != AdminRole)
            return new UserAdminError("CANNOT_DEMOTE_SELF",
                "Khong the tu ha quyen cua chinh minh.", 409);

        if (target.IsAdmin && newRole != AdminRole && IsLastActiveAdmin(target, users))
            return LastAdmin();

        if (newRole != AdminRole && target.EmployeeId is null)
            return new UserAdminError("EMPLOYEE_REQUIRED",
                "Tai khoan chua gan ho so nhan vien, khong the chuyen sang vai tro nay.", 409);

        return null;
    }

    public static UserAdminError? CheckLock(
        Guid actorId, Guid targetId, IReadOnlyList<UserSnapshot> users)
    {
        var target = users.FirstOrDefault(u => u.Id == targetId);
        if (target is null) return NotFound();

        if (actorId == targetId)
            return new UserAdminError("CANNOT_LOCK_SELF",
                "Khong the tu khoa tai khoan cua chinh minh.", 409);

        if (target.IsAdmin && IsLastActiveAdmin(target, users))
            return LastAdmin();

        return null;
    }

    public static UserAdminError? CheckUnlock(Guid targetId, IReadOnlyList<UserSnapshot> users)
        => users.Any(u => u.Id == targetId) ? null : NotFound();

    private static bool IsLastActiveAdmin(UserSnapshot target, IReadOnlyList<UserSnapshot> users)
        => target.IsActive && users.Count(u => u.IsAdmin && u.IsActive) == 1;

    private static UserAdminError NotFound()
        => new("USER_NOT_FOUND", "Khong tim thay tai khoan.", 404);

    private static UserAdminError LastAdmin()
        => new("LAST_ADMIN",
            "Day la Admin dang hoat dong cuoi cung, khong the ha quyen hoac khoa.", 409);
}
