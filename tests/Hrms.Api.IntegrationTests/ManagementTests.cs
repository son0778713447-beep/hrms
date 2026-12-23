using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hrms.Modules.Organization.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;
using Hrms.Modules.Identity.Data;
using Hrms.Modules.Projects.Data;
using Microsoft.AspNetCore.Identity;

namespace Hrms.Api.IntegrationTests;

public sealed class ManagementTests(ITestOutputHelper output)
{
    [Fact]
    public async Task Inactive_projects_remain_manageable_only_in_authorized_management_listing()
    {
        await using var database = new Hrms.Sql.IntegrationTests.SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        await factory.SeedScopeAsync();
        using var admin = await factory.LoginAsync(TestRole.Admin);
        using var pm = await factory.LoginAsync(TestRole.ProjectManager);
        using var employee = await factory.LoginAsync(TestRole.Employee);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProjDbContext>();
            foreach (var p in await db.Projects.Where(p => p.Id == factory.OwnProjectId || p.Id == factory.OtherProjectId).ToListAsync()) p.IsActive = false;
            await db.SaveChangesAsync();
        }
        foreach (var client in new[] { admin, pm })
        {
            var active = await client.GetFromJsonAsync<JsonElement>("/api/proj/projects");
            Assert.DoesNotContain(active.EnumerateArray(), p => p.GetProperty("id").GetGuid() == factory.OwnProjectId);
            var all = await client.GetFromJsonAsync<JsonElement>("/api/proj/projects?includeInactive=true");
            Assert.Contains(all.EnumerateArray(), p => p.GetProperty("id").GetGuid() == factory.OwnProjectId);
            if (client == pm) Assert.DoesNotContain(all.EnumerateArray(), p => p.GetProperty("id").GetGuid() == factory.OtherProjectId);
        }
        var visible = await employee.GetFromJsonAsync<JsonElement>("/api/proj/projects?includeInactive=true");
        Assert.DoesNotContain(visible.EnumerateArray(), p => p.GetProperty("id").GetGuid() == factory.OwnProjectId);
    }

    [Fact]
    public async Task Assignment_history_uses_current_project_manager_even_after_project_deactivation()
    {
        await using var database = new Hrms.Sql.IntegrationTests.SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        await factory.SeedScopeAsync();
        Guid id;
        using (var scope = factory.Services.CreateScope())
        {
            var allocations = scope.ServiceProvider.GetRequiredService<Hrms.Modules.Allocation.Data.AllocDbContext>();
            id = await allocations.Assignments.Where(a => a.ProjectId == factory.OwnProjectId && a.EmployeeId == factory.PastMemberId).Select(a => a.Id).SingleAsync();
            var db = scope.ServiceProvider.GetRequiredService<ProjDbContext>();
            var project = await db.Projects.SingleAsync(p => p.Id == factory.OwnProjectId);
            project.IsActive = false;
            await db.SaveChangesAsync();
        }
        using var pm = await factory.LoginAsync(TestRole.ProjectManager);
        Assert.Equal(HttpStatusCode.OK, (await pm.GetAsync($"/api/alloc/assignments/{id}/history")).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProjDbContext>();
            var project = await db.Projects.SingleAsync(p => p.Id == factory.OwnProjectId);
            project.ProjectManagerId = factory.OutsiderId;
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await pm.GetAsync($"/api/alloc/assignments/{id}/history")).StatusCode);
    }

    [Fact]
    public async Task Project_management_requirements_and_history_enforce_owner_and_live_assignment_constraints()
    {
        await using var database = new Hrms.Sql.IntegrationTests.SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        await factory.SeedScopeAsync();
        using var admin = await factory.LoginAsync(TestRole.Admin);
        using var pm = await factory.LoginAsync(TestRole.ProjectManager);
        var request = new ProjectWrite("NEW-PROJECT", "Dự án giả lập", "DangChay", factory.Today,
            factory.Today.AddDays(90), factory.EmployeeIds[TestRole.ProjectManager], "Developer", true);
        var created = await pm.PostAsJsonAsync("/api/proj/projects", request);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/proj/projects", request)).StatusCode);
        foreach (var bad in new[] { request with { Code = "" }, request with { StartDate = request.EndDate },
            request with { Status = "Invalid" }, request with { ProjectManagerId = Guid.NewGuid() },
            request with { ProjectManagerId = factory.OutsiderId } })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/proj/projects", bad)).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrgDbContext>();
            var manager = await db.Employees.SingleAsync(e => e.Id == request.ProjectManagerId);
            manager.IsActive = false;
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/proj/projects", request)).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrgDbContext>();
            var manager = await db.Employees.SingleAsync(e => e.Id == request.ProjectManagerId);
            manager.IsActive = true;
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await pm.PutAsJsonAsync($"/api/proj/projects/{factory.OtherProjectId}", request)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await pm.PutAsJsonAsync($"/api/proj/projects/{id}",
            request with { ProjectManagerId = factory.OutsiderId })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await pm.PutAsJsonAsync($"/api/proj/projects/{id}",
            request with { Name = "Dự án đổi tên" })).StatusCode);
        Guid skill;
        using (var scope = factory.Services.CreateScope())
            skill = await scope.ServiceProvider.GetRequiredService<OrgDbContext>().Skills.Select(s => s.Id).FirstAsync();
        foreach (var bad in new[] { new RequirementWrite(skill, 0, 1, 1), new(skill, 3, 0, 1),
            new(skill, 3, 1, 0), new(Guid.NewGuid(), 3, 1, 1) })
            Assert.Equal(HttpStatusCode.BadRequest, (await pm.PutAsJsonAsync($"/api/proj/projects/{id}/requirements",
                new { Requirements = new[] { bad } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await pm.PutAsJsonAsync($"/api/proj/projects/{id}/requirements",
            new { Requirements = new object?[] { null } })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await pm.PutAsJsonAsync($"/api/proj/projects/{id}/requirements",
            new { Requirements = new[] { new RequirementWrite(skill, 3, 2, 4) } })).StatusCode);
        var history = await pm.GetFromJsonAsync<JsonElement>($"/api/proj/projects/{id}/history");
        Assert.Equal(3, history.GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden, (await pm.GetAsync($"/api/proj/projects/{factory.OtherProjectId}/history")).StatusCode);
        using var employee = await factory.LoginAsync(TestRole.Employee);
        Assert.Equal(HttpStatusCode.Forbidden, (await employee.GetAsync($"/api/proj/projects/{id}/history")).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AuthUser>>();
            var user = (await users.FindByNameAsync("test-Employee"))!;
            Assert.True((await users.RemoveFromRoleAsync(user, "Employee")).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, "ProjectManager")).Succeeded);
        }
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/proj/projects/{id}",
            request with { ProjectManagerId = factory.EmployeeIds[TestRole.Employee] })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await pm.GetAsync($"/api/proj/projects/{id}/history")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await employee.GetAsync($"/api/proj/projects/{id}/history")).StatusCode);
        foreach (var bad in new[] { request with { Code = "TEST-OWN", EndDate = factory.Today.AddDays(1) },
            request with { Code = "TEST-OWN", Status = "DaDong" }, request with { Code = "TEST-OWN", IsActive = false } })
            Assert.Equal(HttpStatusCode.Conflict,
                (await pm.PutAsJsonAsync($"/api/proj/projects/{factory.OwnProjectId}", bad)).StatusCode);
    }

    [Fact]
    public async Task Self_skill_changes_approval_and_rejection_keep_before_and_after_history()
    {
        await using var database = new Hrms.Sql.IntegrationTests.SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        await factory.SeedScopeAsync();
        using var admin = await factory.LoginAsync(TestRole.Admin);
        using var employee = await factory.LoginAsync(TestRole.Employee);
        var id = factory.EmployeeIds[TestRole.Employee];
        Guid skill;
        using (var scope = factory.Services.CreateScope())
            skill = await scope.ServiceProvider.GetRequiredService<OrgDbContext>().Skills.Select(s => s.Id).FirstAsync();
        var route = $"/api/org/employees/{id}/skills";
        Assert.Equal(HttpStatusCode.OK, (await employee.PostAsJsonAsync(route, new { SkillId = skill, Level = 2, Years = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"{route}/{skill}/approve", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await employee.PostAsJsonAsync(route, new { SkillId = skill, Level = 3, Years = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"{route}/{skill}/reject", null)).StatusCode);
        var history = await admin.GetFromJsonAsync<JsonElement>($"/api/org/employees/{id}/history");
        var skills = history.EnumerateArray().Where(e => e.GetProperty("entityType").GetString() == "EmployeeSkill").ToList();
        Assert.Equal(4, skills.Count);
        Assert.Equal(new[] { "Added", "Modified", "Modified", "Deleted" }, skills.Select(e => e.GetProperty("action").GetString()));
        Assert.Contains("\"IsApproved\":true", skills[2].GetProperty("beforeJson").GetString());
        Assert.Null(skills[3].GetProperty("afterJson").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await employee.GetAsync($"/api/org/employees/{id}/history")).StatusCode);
    }

    [Fact]
    public async Task Organization_and_project_audit_failure_rolls_back_data_and_history_is_append_only()
    {
        await using var database = new Hrms.Sql.IntegrationTests.SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        await factory.SeedScopeAsync();
        using var scope = factory.Services.CreateScope();
        var org = scope.ServiceProvider.GetRequiredService<OrgDbContext>();
        var projects = scope.ServiceProvider.GetRequiredService<ProjDbContext>();
        var employeeAudit = await org.EmployeeAudits.FirstAsync();
        employeeAudit.Action = "Changed";
        await Assert.ThrowsAsync<InvalidOperationException>(() => org.SaveChangesAsync());
        org.ChangeTracker.Clear();
        var projectAudit = await projects.ProjectAudits.FirstAsync();
        projects.ProjectAudits.Remove(projectAudit);
        await Assert.ThrowsAsync<InvalidOperationException>(() => projects.SaveChangesAsync());
        projects.ChangeTracker.Clear();
        await org.Database.ExecuteSqlRawAsync("CREATE TRIGGER [org].[test_reject_audit] ON [org].[employee_audits] AFTER INSERT AS THROW 51003, 'Test failure', 1;");
        await projects.Database.ExecuteSqlRawAsync("CREATE TRIGGER [proj].[test_reject_audit] ON [proj].[project_audits] AFTER INSERT AS THROW 51003, 'Test failure', 1;");
        var employee = await org.Employees.FirstAsync(e => e.Id == factory.OutsiderId);
        var name = employee.FullName;
        employee.FullName = "Must roll back";
        await Assert.ThrowsAsync<DbUpdateException>(() => org.SaveChangesAsync());
        org.ChangeTracker.Clear();
        Assert.Equal(name, await org.Employees.Where(e => e.Id == factory.OutsiderId).Select(e => e.FullName).SingleAsync());
        var project = await projects.Projects.FirstAsync(p => p.Id == factory.OtherProjectId);
        var projectName = project.Name;
        project.Name = "Must roll back";
        await Assert.ThrowsAsync<DbUpdateException>(() => projects.SaveChangesAsync());
        projects.ChangeTracker.Clear();
        Assert.Equal(projectName, await projects.Projects.Where(p => p.Id == factory.OtherProjectId).Select(p => p.Name).SingleAsync());
    }

    [Fact]
    public async Task Employee_management_validates_changes_protects_live_work_and_records_history()
    {
        await using var database = new Hrms.Sql.IntegrationTests.SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        await factory.SeedScopeAsync();
        using var admin = await factory.LoginAsync(TestRole.Admin);
        using var pm = await factory.LoginAsync(TestRole.ProjectManager);
        Guid department;
        Guid skill;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrgDbContext>();
            department = await db.Departments.Select(d => d.Id).FirstAsync();
            skill = await db.Skills.Select(s => s.Id).FirstAsync();
        }
        var request = new EmployeeWrite("DEMO-NEW", "Nhân viên giả lập", department, "Developer",
            factory.Today, true, "demo-new@example.test", null);
        var created = await admin.PostAsJsonAsync("/api/org/employees", request);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/org/employees", request)).StatusCode);
        foreach (var bad in new[] { request with { Code = "" }, request with { FullName = "" },
            request with { DepartmentId = Guid.NewGuid() }, request with { Email = "not-an-email" },
            request with { JoinedDate = factory.Today.AddDays(1) } })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/org/employees", bad)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await pm.PostAsJsonAsync("/api/org/employees", request)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/org/employees/{id}",
            request with { FullName = "Tên cập nhật giả lập" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/org/employees/{id}/contact",
            new { Email = "changed@example.test", Phone = (string?)null })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync($"/api/org/employees/{id}/skills",
            new { SkillId = skill, Level = 3, Years = 2 })).StatusCode);
        var history = await admin.GetFromJsonAsync<JsonElement>($"/api/org/employees/{id}/history");
        Assert.Equal(4, history.GetArrayLength());
        Assert.All(history.EnumerateArray(), e => Assert.NotEqual(Guid.Empty, e.GetProperty("actorId").GetGuid()));
        Assert.Contains("changed@example.test", history.ToString());
        Assert.Equal(HttpStatusCode.Forbidden, (await pm.GetAsync($"/api/org/employees/{id}/history")).StatusCode);
        var member = factory.EmployeeIds[TestRole.Employee];
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync($"/api/org/employees/{member}",
            request with { Code = "MEMBER", IsActive = false })).StatusCode);
    }

    private sealed record EmployeeWrite(string Code, string FullName, Guid DepartmentId,
        string PositionName, DateOnly JoinedDate, bool IsActive, string? Email, string? Phone);
    private sealed record ProjectWrite(string Code, string Name, string Status, DateOnly StartDate,
        DateOnly EndDate, Guid ProjectManagerId, string? RequiredPositionName, bool IsActive);
    private sealed record RequirementWrite(Guid SkillId, int MinLevel, decimal Weight, int Headcount);
}
