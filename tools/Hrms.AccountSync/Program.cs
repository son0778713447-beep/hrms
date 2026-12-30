using Hrms.AccountSync;
using Hrms.DemoSeeder;
using Hrms.Modules.Identity.Auth;
using Hrms.Modules.Identity.Data;
using Hrms.Modules.Identity.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

// Khong nhan connection string hay mat khau tren dong lenh.
if (args.Length != 7 || args[1] != "--server" || args[3] != "--database" || args[5] != "--batch"
    || args[0] is not ("cleanup-demo" or "sync-accounts" or "all") || !Guid.TryParse(args[6], out var batch))
{
    Console.Error.WriteLine(
        "Usage: cleanup-demo|sync-accounts|all --server <confirmed-server> --database <confirmed-db> --batch <guid>. "
        + "Set HRMS_SEED_CONNECTION externally. Passwords are never accepted on the command line.");
    return 2;
}

try
{
    var connection = Environment.GetEnvironmentVariable("HRMS_SEED_CONNECTION")
        ?? throw new InvalidOperationException("Missing external connection configuration.");
    var target = FlowTarget.Confirm(connection, args[2], args[4], batch);

    if (args[0] is "cleanup-demo" or "all")
    {
        var removed = await DemoCleanup.RunAsync(connection, batch);
        Console.WriteLine(
            $"Demo cleanup done for batch {batch:D}: employees={removed.Employees}, users={removed.Users}, "
            + "projects/requirements/assignments/leaves/audits/skills/departments removed. "
            + "Real employees untouched.");
    }

    if (args[0] is "sync-accounts" or "all")
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddDbContext<AuthDbContext>(o => o.UseSqlServer(connection));
        services.AddIdentityCore<AuthUser>(o =>
            {
                o.Password.RequiredLength = 8;
                o.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AuthDbContext>()
            .AddDefaultTokenProviders();
        await using var provider = services.BuildServiceProvider();
        await AuthSeeder.SeedAsync(provider, resetPasswords: true);

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AuthUser>>();
        var names = new[] { "admin", "pm", "emp" };
        names = [.. names, .. Enumerable.Range(1, 16).Select(i => $"nv{i}")];
        foreach (var name in names)
        {
            var user = await users.FindByNameAsync(name)
                ?? throw new InvalidOperationException($"Account {name} missing after sync.");
            var roles = await users.GetRolesAsync(user);
            Console.WriteLine($"{name}: roles=[{string.Join(",", roles)}] active={user.IsActive} employee={user.EmployeeId}");
        }
        Console.WriteLine($"Total accounts: {await db.Users.CountAsync()}");
    }

    return 0;
}
catch (Exception error)
{
    // Loi SQL/connection co the chua secret: khong in message.
    Console.Error.WriteLine($"AccountSync stopped ({error.GetType().Name}). No credentials logged.");
    return 1;
}
