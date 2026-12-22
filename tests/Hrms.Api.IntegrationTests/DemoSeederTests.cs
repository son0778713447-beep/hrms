using System.Text.Json;
using Hrms.DemoSeeder;
using Hrms.Modules.Allocation.Data;
using Hrms.Modules.Organization.Data;
using Hrms.Sql.IntegrationTests;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Hrms.Api.IntegrationTests;

public sealed class DemoSeederTests(ITestOutputHelper output)
{
    private static readonly Guid Batch = Guid.Parse("ef130004-6452-4d40-b053-d10cde000001");

    [Fact]
    public async Task Presentation_refresh_is_explicit_idempotent_and_refuses_edited_batch_rows()
    {
        await using var db = new SqlDatabase(output);
        await db.CreateAsync();
        await using var factory = new ApiFactory(db.ConnectionString);
        await factory.InitializeAsync();
        var target = new SqlConnectionStringBuilder(db.ConnectionString);
        await DemoSeedRunner.SeedAsync(db.ConnectionString, target.DataSource, target.InitialCatalog, Batch, new DateOnly(2026, 12, 1));
        var plan = DemoSeedPlan.Build(Batch, new DateOnly(2026, 12, 1));
        await using var org = new OrgDbContext(new DbContextOptionsBuilder<OrgDbContext>().UseSqlServer(db.ConnectionString).Options);
        var employee = await org.Employees.SingleAsync(e => e.Id == plan.Employees[0].Id);
        employee.FullName = "Demo Giả Lập An 01";
        await org.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => DemoPresentation.RefreshAsync(db.ConnectionString, "wrong-server", target.InitialCatalog, Batch));
        Assert.Equal(1, await DemoPresentation.RefreshAsync(db.ConnectionString, target.DataSource, target.InitialCatalog, Batch));
        org.ChangeTracker.Clear();
        employee = await org.Employees.SingleAsync(e => e.Id == plan.Employees[0].Id);
        Assert.Equal("Nguyễn Minh Anh", employee.FullName);
        Assert.Equal(0, await DemoPresentation.RefreshAsync(db.ConnectionString, target.DataSource, target.InitialCatalog, Batch));
        var edited = await org.Employees.SingleAsync(e => e.Id == plan.Employees[1].Id);
        edited.FullName = "Tên do người dùng chỉnh sửa";
        employee.FullName = "Demo Giả Lập An 01";
        await org.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => DemoPresentation.RefreshAsync(db.ConnectionString, target.DataSource, target.InitialCatalog, Batch));
        org.ChangeTracker.Clear();
        Assert.Equal("Demo Giả Lập An 01", (await org.Employees.SingleAsync(e => e.Id == employee.Id)).FullName);
        Assert.Equal("Tên do người dùng chỉnh sửa", (await org.Employees.SingleAsync(e => e.Id == edited.Id)).FullName);
    }

    [Fact]
    public void Plan_uses_natural_unique_names_and_meaningful_project_titles()
    {
        var plan = DemoSeedPlan.Build(Batch, new DateOnly(2026, 12, 23));
        Assert.Equal(60, plan.Employees.Select(e => e.FullName).Distinct().Count());
        Assert.All(plan.Employees, e => {
            Assert.DoesNotContain("Demo", e.FullName);
            Assert.DoesNotContain("Giả", e.FullName);
            Assert.DoesNotContain(e.FullName, char.IsDigit);
            Assert.InRange(e.FullName.Split(' ').Length, 3, 5);
        });
        Assert.All(plan.Departments, d => Assert.DoesNotContain("Demo", d.Name));
        Assert.Equal(12, plan.Projects.Select(p => p.Name).Distinct().Count());
        Assert.Contains(plan.Projects, p => p.Name == "Cổng dịch vụ nhân sự An Phát");
        Assert.All(plan.Projects, p => Assert.DoesNotContain("Demo", p.Name));
    }

    [Fact]
    public void Plan_is_deterministic_fictional_and_never_generates_active_overload_or_duplicates()
    {
        var a = DemoSeedPlan.Build(Batch, new DateOnly(2026, 12, 23));
        var b = DemoSeedPlan.Build(Batch, new DateOnly(2026, 12, 31));
        Assert.Equal(JsonSerializer.Serialize(a), JsonSerializer.Serialize(b));
        Assert.Equal(60, a.Employees.Length);
        Assert.Equal(6, a.Departments.Length);
        Assert.Equal(20, a.Skills.Length);
        Assert.Equal(12, a.Projects.Length);
        Assert.Equal(100, a.Assignments.Length);
        Assert.Equal(20, a.Leaves.Length);
        Assert.All(a.Employees, e => Assert.EndsWith("@example.test", e.Email));
        Assert.Equal(3, a.Projects.Select(p => p.ProjectManagerId).Distinct().Count());
        Assert.Contains(a.EmployeeSkills, s => !s.IsApproved);
        Assert.Contains(a.Assignments, x => !x.IsActive);
        Assert.Contains(a.Leaves, x => x.Status == "DaDuyet" && x.ToDate.DayNumber - x.FromDate.DayNumber > 20);
        Assert.All(a.Assignments, x => { Assert.True(x.FromDate < x.ToDate); Assert.Equal(0m, x.AllocationPct % 5); });
        foreach (var group in a.Assignments.Where(x => x.IsActive).GroupBy(x => x.EmployeeId))
        {
            var events = group.SelectMany(x => new[] { (Day: x.FromDate.DayNumber, Pct: x.AllocationPct), (Day: x.ToDate.DayNumber + 1, Pct: -x.AllocationPct) });
            decimal load = 0;
            foreach (var day in events.GroupBy(x => x.Day).OrderBy(x => x.Key))
            { load += day.Sum(x => x.Pct); Assert.InRange(load, 0, 100); }
            foreach (var pair in group.GroupBy(x => x.ProjectId)) Assert.Single(pair);
        }
        Assert.NotEqual(a.Employees[0].Id, DemoSeedPlan.Build(Guid.NewGuid(), a.Anchor).Employees[0].Id);
    }

    [Fact]
    public async Task Seed_twice_across_months_preserves_rows_anchor_audits_and_user_edits()
    {
        await using var db = new SqlDatabase(output);
        await db.CreateAsync();
        await using var factory = new ApiFactory(db.ConnectionString);
        await factory.InitializeAsync();
        var options = new DbContextOptionsBuilder<OrgDbContext>().UseSqlServer(db.ConnectionString).Options;
        await using var org = new OrgDbContext(options);
        var unrelated = await org.Employees.AsNoTracking().FirstAsync();
        var before = JsonSerializer.Serialize(unrelated);
        var target = new SqlConnectionStringBuilder(db.ConnectionString);
        var first = await DemoSeedRunner.SeedAsync(db.ConnectionString, target.DataSource, target.InitialCatalog, Batch, new DateOnly(2026, 12, 23));
        Assert.False(first.AlreadyApplied);
        var id = DemoSeedPlan.Build(Batch, first.Anchor).Employees[0].Id;
        var demo = await org.Employees.SingleAsync(x => x.Id == id);
        demo.PositionName = "User-maintained position";
        await org.SaveChangesAsync();
        var count = await org.EmployeeAudits.CountAsync();
        var second = await DemoSeedRunner.SeedAsync(db.ConnectionString, target.DataSource, target.InitialCatalog, Batch, new DateOnly(2027, 2, 1));
        Assert.True(second.AlreadyApplied);
        Assert.Equal(new DateOnly(2026, 12, 1), second.Anchor);
        org.ChangeTracker.Clear();
        Assert.Equal("User-maintained position", (await org.Employees.SingleAsync(x => x.Id == id)).PositionName);
        Assert.Equal(count, await org.EmployeeAudits.CountAsync());
        Assert.Equal(before, JsonSerializer.Serialize(await org.Employees.AsNoTracking().SingleAsync(x => x.Id == unrelated.Id)));
        Assert.All(await org.EmployeeAudits.Where(x => x.EmployeeId == id).ToListAsync(), x => Assert.Equal("System", x.ActorKind));
        await using var alloc = new AllocDbContext(new DbContextOptionsBuilder<AllocDbContext>().UseSqlServer(db.ConnectionString).Options);
        var assignmentId = DemoSeedPlan.Build(Batch, first.Anchor).Assignments[0].Id;
        Assert.Equal("SeedCreated", (await alloc.AssignmentAudits.SingleAsync(x => x.AssignmentId == assignmentId)).Action);
        output.WriteLine($"Demo database allocated data={second.DataMb:F2} MB, log={second.LogMb:F2} MB");
        Assert.InRange(second.DataMb, 0.01m, 30m);
    }

    [Fact]
    public async Task Completed_assignments_allow_closed_projects_and_inactive_employees_without_rewriting_history()
    {
        await using var db = new SqlDatabase(output);
        await db.CreateAsync();
        await using var factory = new ApiFactory(db.ConnectionString);
        await factory.InitializeAsync();
        var target = new SqlConnectionStringBuilder(db.ConnectionString);
        var anchor = new DateOnly(2020, 1, 1);
        await DemoSeedRunner.SeedAsync(db.ConnectionString, target.DataSource, target.InitialCatalog, Batch, anchor);
        var plan = DemoSeedPlan.Build(Batch, anchor);
        await using var org = new OrgDbContext(new DbContextOptionsBuilder<OrgDbContext>().UseSqlServer(db.ConnectionString).Options);
        await using var proj = new Hrms.Modules.Projects.Data.ProjDbContext(new DbContextOptionsBuilder<Hrms.Modules.Projects.Data.ProjDbContext>().UseSqlServer(db.ConnectionString).Options);
        var project = await proj.Projects.SingleAsync(p => p.Id == plan.Projects[0].Id);
        project.IsActive = false;
        project.Status = Hrms.Shared.Contracts.ProjectStatus.DaDong;
        await proj.SaveChangesAsync();
        var employee = await org.Employees.SingleAsync(e => e.Id == plan.Employees[0].Id);
        employee.IsActive = false;
        await org.SaveChangesAsync();
        var count = await org.EmployeeAudits.CountAsync();
        var repeat = await DemoSeedRunner.SeedAsync(db.ConnectionString, target.DataSource, target.InitialCatalog, Batch, DateOnly.FromDateTime(DateTime.UtcNow));
        Assert.True(repeat.AlreadyApplied);
        Assert.Equal(count, await org.EmployeeAudits.CountAsync());
        Assert.False((await proj.Projects.AsNoTracking().SingleAsync(p => p.Id == project.Id)).IsActive);
        var additional = await DemoSeedRunner.SeedAsync(db.ConnectionString, target.DataSource, target.InitialCatalog, Guid.NewGuid(), anchor);
        Assert.False(additional.AlreadyApplied);
    }

    [Theory]
    [InlineData("localhost", "different-host")]
    [InlineData("localhost,1433", "localhost")]
    [InlineData("localhost,1433", "localhost,1434")]
    public async Task Incorrect_target_confirmation_refuses_before_any_database_access(string server, string confirmation)
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => DemoSeedRunner.SeedAsync(
            $"Server={server};Database=NeverConnect;Integrated Security=true", confirmation, "NeverConnect", Batch, new DateOnly(2026, 12, 1)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => DemoAccounts.CreateAsync(
            $"Server={server};Database=NeverConnect;Integrated Security=true", confirmation, "NeverConnect", Batch,
            "Valid!TestPassword123", "Valid!TestPassword123", "Valid!TestPassword123"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Preflight_collision_or_existing_overload_stops_without_partial_seed(bool collision)
    {
        await using var db = new SqlDatabase(output);
        await db.CreateAsync();
        await using var factory = new ApiFactory(db.ConnectionString);
        await factory.InitializeAsync();
        var plan = DemoSeedPlan.Build(Batch, new DateOnly(2026, 12, 23));
        await using var org = new OrgDbContext(new DbContextOptionsBuilder<OrgDbContext>().UseSqlServer(db.ConnectionString).Options);
        if (collision)
        {
            org.Employees.Add(new Employee { Id = Guid.NewGuid(), Code = plan.Employees[0].Code,
                FullName = "Unrelated collision", DepartmentId = await org.Departments.Select(x => x.Id).FirstAsync(),
                PositionName = "Existing", JoinedDate = new DateOnly(2020, 1, 1) });
            await org.SaveChangesAsync();
        }
        else
        {
            await using var alloc = new AllocDbContext(new DbContextOptionsBuilder<AllocDbContext>().UseSqlServer(db.ConnectionString).Options);
            var existing = await alloc.Assignments.FirstAsync();
            alloc.Assignments.Add(new Assignment { Id = Guid.NewGuid(), EmployeeId = existing.EmployeeId,
                ProjectId = existing.ProjectId, FromDate = existing.FromDate, ToDate = existing.ToDate, AllocationPct = 100 });
            await alloc.SaveChangesAsync();
        }
        var before = await org.Employees.CountAsync();
        var target = new SqlConnectionStringBuilder(db.ConnectionString);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => DemoSeedRunner.SeedAsync(db.ConnectionString,
            target.DataSource, target.InitialCatalog, Batch, plan.Anchor));
        Assert.Equal(collision ? "Seed identifier collision; no existing rows may be adopted or overwritten."
            : "Existing data violates allocation/reference rules; no seed writes applied.", error.Message);
        Assert.Equal(before, await org.Employees.CountAsync());
        Assert.False(await org.Employees.AnyAsync(x => x.Id == plan.Employees[0].Id));
    }

    [Fact]
    public async Task Separate_accounts_are_idempotent_linked_and_never_reset_passwords()
    {
        await using var db = new SqlDatabase(output);
        await db.CreateAsync();
        await using var factory = new ApiFactory(db.ConnectionString);
        await factory.InitializeAsync();
        var target = new SqlConnectionStringBuilder(db.ConnectionString);
        await DemoSeedRunner.SeedAsync(db.ConnectionString, target.DataSource, target.InitialCatalog, Batch, new DateOnly(2026, 12, 23));
        var password = "T!" + Guid.NewGuid().ToString("N") + "a9";
        await DemoAccounts.CreateAsync(db.ConnectionString, target.DataSource, target.InitialCatalog, Batch, password, password, password);
        await DemoAccounts.CreateAsync(db.ConnectionString, target.DataSource, target.InitialCatalog, Batch, "Different!123456", "Different!123456", "Different!123456");
        using var scope = factory.Services.CreateScope();
        var users = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<Hrms.Modules.Identity.Data.AuthUser>>(scope.ServiceProvider);
        foreach (var account in DemoAccounts.Describe(Batch))
        {
            var user = await users.FindByNameAsync(account.UserName);
            Assert.NotNull(user);
            Assert.Equal(account.EmployeeId, user.EmployeeId);
            Assert.Equal(new[] { account.Role }, await users.GetRolesAsync(user));
            Assert.True(await users.CheckPasswordAsync(user, password));
            Assert.False(await users.CheckPasswordAsync(user, "Different!123456"));
        }
    }
}
