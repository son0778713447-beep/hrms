using Hrms.Modules.Identity.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Hrms.Modules.Identity.Auth;

/// <summary>Tao ba vai tro va cac tai khoan demo. Chay lai nhieu lan khong sao.</summary>
public static class AuthSeeder
{
    public const string DemoPassword = "Hrms@2026";

    // Trung voi Id nhan vien mau trong module Organization. Tham chieu logic.
    private static readonly Guid EmpSon = Guid.Parse("22222222-2222-2222-2222-222222222201");  // NV001
    private static readonly Guid EmpAn = Guid.Parse("22222222-2222-2222-2222-222222222202");   // NV002
    private static readonly Guid EmpQuan = Guid.Parse("22222222-2222-2222-2222-222222222203"); // NV003
    private static readonly Guid EmpChau = Guid.Parse("22222222-2222-2222-2222-222222222204"); // NV004
    private static readonly Guid EmpHong = Guid.Parse("22222222-2222-2222-2222-222222222205"); // NV005

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AuthUser>>();

        foreach (var role in new[] { "Admin", "ProjectManager", "Employee" })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole<Guid>(role));

        await UpsertAsync(users, "admin", "Nguyen Truong Son", "admin@hrms.local", "Admin", EmpSon);
        await UpsertAsync(users, "pm", "Tran Nhat An", "pm@hrms.local", "ProjectManager", EmpAn);
        await UpsertAsync(users, "emp", "Le Hoang Quan", "emp@hrms.local", "Employee", EmpQuan);
        await UpsertAsync(users, "emp2", "Pham Minh Chau", "emp2@hrms.local", "Employee", EmpChau);
        // emp3 bi khoa san de demo man hinh mo khoa.
        await UpsertAsync(users, "emp3", "Vo Thi Hong", "emp3@hrms.local", "Employee", EmpHong,
            isActive: false);
    }

    private static async Task UpsertAsync(UserManager<AuthUser> users, string userName,
        string fullName, string email, string role, Guid? employeeId, bool isActive = true)
    {
        var user = await users.FindByNameAsync(userName);
        if (user is null)
        {
            user = new AuthUser
            {
                UserName = userName,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true,
                // Chi dat luc tao moi: chay lai khong khoa/mo lai tai khoan da chinh tay.
                IsActive = isActive,
            };

            var created = await users.CreateAsync(user, DemoPassword);
            if (!created.Succeeded)
                throw new InvalidOperationException("Tao tai khoan that bai: "
                    + string.Join("; ", created.Errors.Select(e => e.Description)));
        }

        if (!await users.IsInRoleAsync(user, role))
            await users.AddToRoleAsync(user, role);

        // Chi gan khi dang null de khong de len chinh sua tay.
        if (user.EmployeeId is null && employeeId is { } eid)
        {
            user.EmployeeId = eid;
            await users.UpdateAsync(user);
        }
    }
}
