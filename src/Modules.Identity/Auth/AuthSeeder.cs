using Hrms.Modules.Identity.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Hrms.Modules.Identity.Auth;

/// <summary>Tao ba vai tro va ba tai khoan demo. Chay lai nhieu lan khong sao.</summary>
public static class AuthSeeder
{
    public const string DemoPassword = "Hrms@2026";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AuthUser>>();

        foreach (var role in new[] { "Admin", "ProjectManager", "Employee" })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole<Guid>(role));

        await UpsertAsync(users, "admin", "Nguyen Truong Son", "admin@hrms.local", "Admin");
        await UpsertAsync(users, "pm", "Tran Nhat An", "pm@hrms.local", "ProjectManager");
        await UpsertAsync(users, "emp", "Le Hoang Quan", "emp@hrms.local", "Employee");
    }

    private static async Task UpsertAsync(UserManager<AuthUser> users, string userName,
        string fullName, string email, string role)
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
                IsActive = true,
            };

            var created = await users.CreateAsync(user, DemoPassword);
            if (!created.Succeeded)
                throw new InvalidOperationException("Tao tai khoan that bai: "
                    + string.Join("; ", created.Errors.Select(e => e.Description)));
        }

        if (!await users.IsInRoleAsync(user, role))
            await users.AddToRoleAsync(user, role);
    }
}
