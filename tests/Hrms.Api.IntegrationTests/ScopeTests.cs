using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit.Abstractions;
using Hrms.Modules.Identity.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using Hrms.Modules.Organization.Data;
using Hrms.Modules.Projects.Data;

namespace Hrms.Api.IntegrationTests;

public sealed class ScopeTests(ITestOutputHelper output)
{
    [Fact]
    public async Task Candidate_skill_filter_uses_approved_SQL_rows_and_never_opens_full_profile_access()
    {
        await using var database = new Hrms.Sql.IntegrationTests.SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        await factory.SeedScopeAsync();
        var skillId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var org = scope.ServiceProvider.GetRequiredService<OrgDbContext>();
            org.Skills.Add(new Skill { Id = skillId, Name = "Test skill " + skillId });
            org.EmployeeSkills.Add(new EmployeeSkill { EmployeeId = factory.OutsiderId,
                SkillId = skillId, Level = 5, Years = 2, IsApproved = false });
            await org.SaveChangesAsync();
            var projects = scope.ServiceProvider.GetRequiredService<ProjDbContext>();
            projects.Requirements.Add(new ProjectRequirement { ProjectId = factory.OwnProjectId,
                SkillId = skillId, MinLevel = 3, Weight = 1, Headcount = 1 });
            await projects.SaveChangesAsync();
        }
        using var manager = await factory.LoginAsync(TestRole.ProjectManager);
        var route = $"/api/sugg/projects/{factory.OwnProjectId}/candidates?from={factory.Today:yyyy-MM-dd}"
            + $"&to={factory.Today.AddDays(2):yyyy-MM-dd}&requiredSkillIds={skillId}&limit=50";
        var before = await manager.GetFromJsonAsync<JsonElement>(route);
        Assert.Empty(before.GetProperty("candidates").EnumerateArray());
        using var admin = await factory.LoginAsync(TestRole.Admin);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync(
            $"/api/org/employees/{factory.OutsiderId}/skills/{skillId}/approve", null)).StatusCode);
        var after = await manager.GetFromJsonAsync<JsonElement>(route);
        Assert.Contains(factory.OutsiderId.ToString(), after.GetProperty("candidates").ToString());
        Assert.Equal(HttpStatusCode.Forbidden,
            (await manager.GetAsync($"/api/org/employees/{factory.OutsiderId}/profile")).StatusCode);
    }

    [Fact]
    public async Task Unlinked_manager_cannot_use_operational_routes_and_admin_missing_ids_are_404()
    {
        await using var database = new Hrms.Sql.IntegrationTests.SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        using var manager = await factory.LoginAsync(TestRole.ProjectManager);
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AuthUser>>();
            var user = (await users.FindByNameAsync("test-ProjectManager"))!;
            user.EmployeeId = null;
            Assert.True((await users.UpdateAsync(user)).Succeeded);
        }
        var range = $"from={factory.Today:yyyy-MM-dd}&to={factory.Today.AddDays(2):yyyy-MM-dd}";
        foreach (var route in new[] { "/api/org/employees", "/api/proj/projects", "/api/alloc/assignments",
            "/api/reporting/bench", "/api/dashboard/summary", $"/api/alloc/projects/{Guid.NewGuid()}/candidates?{range}" })
            Assert.Equal(HttpStatusCode.Forbidden, (await manager.GetAsync(route)).StatusCode);
        using var admin = await factory.LoginAsync(TestRole.Admin);
        var missing = Guid.NewGuid();
        foreach (var route in new[] { $"/api/org/employees/{missing}", $"/api/org/employees/{missing}/skills",
            $"/api/org/employees/{missing}/profile", $"/api/proj/projects/{missing}",
            $"/api/proj/projects/{missing}/requirements", $"/api/alloc/assignments/{missing}/history" })
            Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(route)).StatusCode);
    }

    [Theory]
    [InlineData(TestRole.Employee)]
    [InlineData(TestRole.ProjectManager)]
    public async Task Organization_and_project_reads_do_not_escape_current_scope(TestRole role)
    {
        await using var database = new Hrms.Sql.IntegrationTests.SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        await factory.SeedScopeAsync();
        using var client = await factory.LoginAsync(role);
        var self = factory.EmployeeIds[role];
        var employees = await client.GetFromJsonAsync<JsonElement>("/api/org/employees");
        Assert.DoesNotContain(employees.EnumerateArray(), e => e.GetProperty("id").GetGuid() == factory.OutsiderId);
        Assert.DoesNotContain(employees.EnumerateArray(), e => e.GetProperty("id").GetGuid() == factory.PastMemberId);
        Assert.Contains(employees.EnumerateArray(), e => e.GetProperty("id").GetGuid() == self);
        foreach (var suffix in new[] { "", "/skills", "/profile" })
        {
            Assert.Equal(HttpStatusCode.Forbidden,
                (await client.GetAsync($"/api/org/employees/{factory.OutsiderId}{suffix}")).StatusCode);
            Assert.Equal(HttpStatusCode.OK,
                (await client.GetAsync($"/api/org/employees/{self}{suffix}")).StatusCode);
        }
        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.GetAsync($"/api/org/employees/{factory.PastMemberId}/profile")).StatusCode);
        foreach (var suffix in new[] { "", "/requirements" })
        {
            // Employee is assigned to both projects; an unassigned legacy project stays forbidden.
            var forbiddenProject = role == TestRole.ProjectManager
                ? factory.OtherProjectId : Guid.Parse("33333333-3333-3333-3333-333333333301");
            var response = await client.GetAsync($"/api/proj/projects/{forbiddenProject}{suffix}");
            Assert.Contains(response.StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.NotFound });
            Assert.Equal(HttpStatusCode.OK,
                (await client.GetAsync($"/api/proj/projects/{factory.OwnProjectId}{suffix}")).StatusCode);
        }
        using var contact = await client.PutAsJsonAsync($"/api/org/employees/{factory.OutsiderId}/contact",
            new { Email = "unchanged@example.test", Phone = (string?)null });
        Assert.Equal(HttpStatusCode.Forbidden, contact.StatusCode);
        if (role == TestRole.ProjectManager)
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(
                $"/api/org/leave-days?ids={factory.OutsiderId}&from={factory.Today:yyyy-MM-dd}&to={factory.Today:yyyy-MM-dd}")).StatusCode);
    }

    [Fact]
    public async Task Manager_workload_keeps_global_total_but_redacts_foreign_assignments()
    {
        await using var database = new Hrms.Sql.IntegrationTests.SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        await factory.SeedScopeAsync();
        using var client = await factory.LoginAsync(TestRole.ProjectManager);
        foreach (var route in new[] {
            $"/api/alloc/workload?ids={factory.EmployeeIds[TestRole.Employee]}",
            $"/api/alloc/projects/{factory.OwnProjectId}/workload?unused=1" })
        {
            var json = await client.GetFromJsonAsync<JsonElement>(
                route + $"&from={factory.Today:yyyy-MM-dd}&to={factory.Today.AddDays(2):yyyy-MM-dd}");
            var load = json.GetProperty(factory.EmployeeIds[TestRole.Employee].ToString());
            Assert.False(json.TryGetProperty(factory.PastMemberId.ToString(), out _));
            Assert.Equal(80m, load.GetProperty("totalPercent").GetDecimal());
            var assignments = load.GetProperty("assignments").EnumerateArray().ToList();
            Assert.Single(assignments);
            Assert.All(assignments, a => Assert.Equal(factory.OwnProjectId, a.GetProperty("projectId").GetGuid()));
            Assert.DoesNotContain(factory.OutsideAssignmentId.ToString(), json.ToString());
        }
    }

    [Fact]
    public async Task Bench_is_scoped_but_manual_candidate_search_is_project_scoped_company_wide()
    {
        await using var database = new Hrms.Sql.IntegrationTests.SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        await factory.SeedScopeAsync();
        using var client = await factory.LoginAsync(TestRole.ProjectManager);
        var range = $"from={factory.Today:yyyy-MM-dd}&to={factory.Today.AddDays(2):yyyy-MM-dd}";
        var bench = await client.GetFromJsonAsync<JsonElement>($"/api/reporting/bench?maxPercent=100&{range}");
        Assert.Single(bench.GetProperty("rows").EnumerateArray());
        Assert.Equal(factory.EmployeeIds[TestRole.Employee],
            bench.GetProperty("rows")[0].GetProperty("employeeId").GetGuid());
        var candidates = await client.GetFromJsonAsync<JsonElement>(
            $"/api/alloc/projects/{factory.OwnProjectId}/candidates?q={factory.OutsiderId}&{range}");
        var candidate = Assert.Single(candidates.EnumerateArray());
        Assert.Equal(factory.OutsiderId, candidate.GetProperty("id").GetGuid());
        foreach (var forbidden in new[] { "email", "phone", "assignments", "overrideNote", "audit" })
            Assert.False(candidate.TryGetProperty(forbidden, out _));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(
            $"/api/alloc/projects/{factory.OtherProjectId}/candidates?{range}")).StatusCode);
        using var employee = await factory.LoginAsync(TestRole.Employee);
        Assert.Equal(HttpStatusCode.Forbidden, (await employee.GetAsync(
            $"/api/alloc/projects/{factory.OwnProjectId}/candidates?{range}")).StatusCode);
    }
}
