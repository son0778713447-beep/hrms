using Hrms.Modules.Identity.Data;
using Hrms.Modules.Identity.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Hrms.Modules.Identity.Auth;

/// <summary>
/// Tao ba vai tro va bo tai khoan chuan: admin (Nguyen Truong Son),
/// pm (Tran Nhat An) va emp (Le Hoang Quan) cung vai tro ProjectManager,
/// nv1..nv16 cho 16 nhan vien that. Chay lai nhieu lan khong sao.
/// </summary>
public static class AuthSeeder
{
    public const string DemoPassword = UserAdminRules.DefaultPassword;

    private sealed record SeedAccount(
        string UserName, string FullName, string Role, Guid EmployeeId, bool IsActive = true);

    // Trung voi Id nhan vien that trong module Organization. Tham chieu logic.
    private static readonly Guid EmpSon = Guid.Parse("22222222-2222-2222-2222-222222222201");   // NV001
    private static readonly Guid EmpAn = Guid.Parse("22222222-2222-2222-2222-222222222202");    // NV002
    private static readonly Guid EmpQuan = Guid.Parse("22222222-2222-2222-2222-222222222203");  // NV003
    private static readonly Guid EmpChau = Guid.Parse("22222222-2222-2222-2222-222222222204");  // NV004
    private static readonly Guid EmpHong = Guid.Parse("22222222-2222-2222-2222-222222222205");  // NV005
    private static readonly Guid EmpBao = Guid.Parse("22222222-2222-2222-2222-222222222206");   // NV006 (inactive)
    private static readonly Guid EmpNam = Guid.Parse("22222222-2222-2222-2222-222222222207");   // NV007
    private static readonly Guid EmpTu = Guid.Parse("22222222-2222-2222-2222-222222222208");    // NV008
    private static readonly Guid EmpHuy = Guid.Parse("22222222-2222-2222-2222-222222222209");   // NV009
    private static readonly Guid EmpMai = Guid.Parse("22222222-2222-2222-2222-222222222210");   // NV010
    private static readonly Guid EmpBinh = Guid.Parse("22222222-2222-2222-2222-222222222211");  // NV011
    private static readonly Guid EmpPhuong = Guid.Parse("22222222-2222-2222-2222-222222222212"); // NV012
    private static readonly Guid EmpAnh = Guid.Parse("22222222-2222-2222-2222-222222222213");   // NV013
    private static readonly Guid EmpThinh = Guid.Parse("22222222-2222-2222-2222-222222222214"); // NV014
    private static readonly Guid EmpVy = Guid.Parse("22222222-2222-2222-2222-222222222215");    // NV015
    private static readonly Guid EmpKiet = Guid.Parse("22222222-2222-2222-2222-222222222216");  // NV016

    private static readonly SeedAccount[] Accounts =
    [
        new("admin", "Nguyễn Trường Sơn", UserAdminRules.AdminRole, EmpSon),
        new("pm", "Trần Nhật An", "ProjectManager", EmpAn),
        new("emp", "Lê Hoàng Quân", "ProjectManager", EmpQuan),
        new("nv1", "Nguyễn Trường Sơn", UserAdminRules.EmployeeRole, EmpSon),
        new("nv2", "Trần Nhật An", UserAdminRules.EmployeeRole, EmpAn),
        new("nv3", "Lê Hoàng Quân", UserAdminRules.EmployeeRole, EmpQuan),
        new("nv4", "Phạm Minh Châu", UserAdminRules.EmployeeRole, EmpChau),
        new("nv5", "Võ Thị Hồng", UserAdminRules.EmployeeRole, EmpHong),
        new("nv6", "Đặng Quốc Bảo", UserAdminRules.EmployeeRole, EmpBao, IsActive: false),
        new("nv7", "Nguyễn Hải Nam", UserAdminRules.EmployeeRole, EmpNam),
        new("nv8", "Lê Minh Tú", UserAdminRules.EmployeeRole, EmpTu),
        new("nv9", "Phạm Gia Huy", UserAdminRules.EmployeeRole, EmpHuy),
        new("nv10", "Trần Ngọc Mai", UserAdminRules.EmployeeRole, EmpMai),
        new("nv11", "Võ Thanh Bình", UserAdminRules.EmployeeRole, EmpBinh),
        new("nv12", "Đỗ Hoài Phương", UserAdminRules.EmployeeRole, EmpPhuong),
        new("nv13", "Bùi Đức Anh", UserAdminRules.EmployeeRole, EmpAnh),
        new("nv14", "Ngô Quốc Thịnh", UserAdminRules.EmployeeRole, EmpThinh),
        new("nv15", "Huỳnh Thảo Vy", UserAdminRules.EmployeeRole, EmpVy),
        new("nv16", "Phan Tuấn Kiệt", UserAdminRules.EmployeeRole, EmpKiet),
    ];

    public static async Task SeedAsync(IServiceProvider services, bool resetPasswords = false)
    {
        using var scope = services.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AuthUser>>();

        foreach (var role in UserAdminRules.ValidRoles)
        {
            if (await roles.RoleExistsAsync(role)) continue;

            var created = await roles.CreateAsync(new IdentityRole<Guid>(role));
            if (!created.Succeeded)
                throw new InvalidOperationException(
                    "Tao vai tro that bai: " + Describe(created));
        }

        foreach (var account in Accounts)
            await UpsertAsync(users, account, resetPasswords);
    }

    private static async Task UpsertAsync(
        UserManager<AuthUser> users, SeedAccount account, bool resetPasswords)
    {
        var user = await users.FindByNameAsync(account.UserName);
        if (user is null)
        {
            user = new AuthUser
            {
                Id = Guid.NewGuid(),
                UserName = account.UserName,
                Email = $"{account.UserName}@hrms.local",
                FullName = account.FullName,
                EmailConfirmed = true,
                IsActive = account.IsActive,
                EmployeeId = account.EmployeeId,
                CreatedAt = DateTimeOffset.UtcNow,
            };

            var created = await users.CreateAsync(user, DemoPassword);
            if (!created.Succeeded)
                throw new InvalidOperationException(
                    $"Tao tai khoan {account.UserName} that bai: " + Describe(created));
        }
        else
        {
            var changed = false;

            if (user.FullName != account.FullName)
            {
                user.FullName = account.FullName;
                changed = true;
            }

            if (user.EmployeeId != account.EmployeeId)
            {
                user.EmployeeId = account.EmployeeId;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(user.Email))
            {
                user.Email = $"{account.UserName}@hrms.local";
                user.EmailConfirmed = true;
                changed = true;
            }

            if (changed)
            {
                var updated = await users.UpdateAsync(user);
                if (!updated.Succeeded)
                    throw new InvalidOperationException(
                        $"Cap nhat tai khoan {account.UserName} that bai: " + Describe(updated));
            }

            if (resetPasswords && !await users.CheckPasswordAsync(user, DemoPassword))
                await ResetPasswordAsync(users, user, account.UserName);
        }

        var currentRoles = await users.GetRolesAsync(user);
        var staleRoles = currentRoles.Where(r => r != account.Role).ToList();
        var rolesChanged = false;

        if (staleRoles.Count > 0)
        {
            var removed = await users.RemoveFromRolesAsync(user, staleRoles);
            if (!removed.Succeeded)
                throw new InvalidOperationException(
                    $"Go vai tro cu {account.UserName} that bai: " + Describe(removed));
            rolesChanged = true;
        }

        if (!currentRoles.Contains(account.Role))
        {
            var added = await users.AddToRoleAsync(user, account.Role);
            if (!added.Succeeded)
                throw new InvalidOperationException(
                    $"Gan vai tro {account.UserName} that bai: " + Describe(added));
            rolesChanged = true;
        }

        if (rolesChanged) await users.UpdateSecurityStampAsync(user);
    }

    private static async Task ResetPasswordAsync(
        UserManager<AuthUser> users, AuthUser user, string userName)
    {
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var result = await users.ResetPasswordAsync(user, token, DemoPassword);
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"Dat lai mat khau {userName} that bai: " + Describe(result));
    }

    private static string Describe(IdentityResult result)
        => string.Join("; ", result.Errors.Select(e => e.Description));
}
