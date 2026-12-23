using Hrms.Modules.Identity.Data;
using Hrms.Modules.Organization.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hrms.DemoSeeder;

public sealed record DemoAccount(string UserName, string Role, Guid EmployeeId);
public static class DemoAccounts
{
    public static DemoAccount[] Describe(Guid batch)
    {
        var prefix = "demo-" + batch.ToString("N")[..10];
        return [new(prefix + "-admin", "Admin", DemoSeedPlan.Id(batch, 2, 58)),
            new(prefix + "-pm1", "ProjectManager", DemoSeedPlan.Id(batch, 2, 0)),
            new(prefix + "-pm2", "ProjectManager", DemoSeedPlan.Id(batch, 2, 1)),
            new(prefix + "-pm3", "ProjectManager", DemoSeedPlan.Id(batch, 2, 2)),
            new(prefix + "-emp", "Employee", DemoSeedPlan.Id(batch, 2, 3))];
    }

    public static async Task CreateAsync(string connectionString, string confirmedServer, string confirmedDatabase,
        Guid batch, string adminPassword, string managerPassword, string employeePassword)
    {
        var cs = new SqlConnectionStringBuilder(connectionString);
        if (batch == Guid.Empty || string.IsNullOrWhiteSpace(confirmedDatabase)
            || !string.Equals(cs.DataSource, confirmedServer, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(cs.InitialCatalog, confirmedDatabase, StringComparison.OrdinalIgnoreCase)
            || new[] { "master", "model", "msdb", "tempdb" }.Contains(cs.InitialCatalog, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Explicit matching target confirmation required.");
        if (new[] { adminPassword, managerPassword, employeePassword }.Any(p => string.IsNullOrWhiteSpace(p) || p.Length < 14 || p.Contains("Hrms@2026", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Supply nondefault passwords of at least 14 characters through environment variables.");
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await using (var cmd = new SqlCommand("DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource=N'hrms-demo-seed',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; IF @r<0 THROW 51000, 'Seed lock unavailable', 1; SELECT COUNT(*) FROM org.demo_seed_batches WHERE batch_id=@id AND version=1", connection, transaction))
        {
            cmd.Parameters.AddWithValue("@id", batch);
            if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) != 1) throw new InvalidOperationException("Complete the data batch before provisioning accounts.");
        }
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AuthDbContext>(o => o.UseSqlServer(connection));
        services.AddIdentityCore<AuthUser>(o => { o.Password.RequiredLength = 14; o.User.RequireUniqueEmail = true; })
            .AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<AuthDbContext>();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        await db.Database.UseTransactionAsync(transaction);
        await using var org = new OrgDbContext(new DbContextOptionsBuilder<OrgDbContext>().UseSqlServer(connection).Options);
        await org.Database.UseTransactionAsync(transaction);
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AuthUser>>();
        var accounts = Describe(batch);
        for (var index = 0; index < accounts.Length; index++)
        {
            var account = accounts[index];
            var employee = await org.Employees.SingleOrDefaultAsync(x => x.Id == account.EmployeeId && x.IsActive)
                ?? throw new InvalidOperationException("Seed account employee missing or inactive.");
            var user = await users.FindByNameAsync(account.UserName);
            if (user is not null)
            {
                if (user.Id != DemoSeedPlan.Id(batch, 8, index)
                    || user.EmployeeId != account.EmployeeId || !user.IsActive || await users.IsLockedOutAsync(user)
                    || !(await users.GetRolesAsync(user)).Order().SequenceEqual(new[] { account.Role }))
                    throw new InvalidOperationException("Existing account differs from batch identity/role; refusing changes.");
                continue; // Never reset an existing password or security stamp.
            }
            if (!await roles.RoleExistsAsync(account.Role)) Check(await roles.CreateAsync(new IdentityRole<Guid>(account.Role)));
            user = new AuthUser { Id = DemoSeedPlan.Id(batch, 8, index), UserName = account.UserName,
                FullName = employee.FullName, Email = account.UserName + "@example.test", EmployeeId = employee.Id, IsActive = true };
            Check(await users.CreateAsync(user, account.Role == "Admin" ? adminPassword : account.Role == "ProjectManager" ? managerPassword : employeePassword));
            Check(await users.AddToRoleAsync(user, account.Role));
        }
        await transaction.CommitAsync();
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException("Account provisioning rejected: " + string.Join(",", result.Errors.Select(x => x.Code)));
    }
}
