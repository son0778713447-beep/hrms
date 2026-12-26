using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Hrms.Modules.Identity.Data;
using Hrms.Sql.IntegrationTests;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Hrms.Api.IntegrationTests;

public sealed class AccountGuardFlowTests(ITestOutputHelper output)
{
    private static JsonContent Json(object body) => JsonContent.Create(body);

    [Fact]
    public async Task Create_user_requires_employee_link_and_linked_account_can_use_profile_scope()
    {
        await using var database = new SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        await factory.SeedScopeAsync();
        using var admin = await factory.LoginAsync(TestRole.Admin);

        var missing = await admin.PostAsync("/api/auth/users", Json(new
        {
            userName = "linked.none", fullName = "Chua gan", role = "Employee", password = "Hrms@2026",
        }));
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal("EMPLOYEE_REQUIRED", await TitleAsync(missing));

        var empty = await admin.PostAsJsonAsync("/api/auth/users", new
        {
            userName = "linked.empty", fullName = "Gan rong", role = "Employee", password = "Hrms@2026",
            employeeId = Guid.Empty,
        });
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal("EMPLOYEE_REQUIRED", await TitleAsync(empty));

        var unknown = await admin.PostAsJsonAsync("/api/auth/users", new
        {
            userName = "linked.unknown", fullName = "Khong co ho so", role = "Employee", password = "Hrms@2026",
            employeeId = Guid.NewGuid(),
        });
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal("EMPLOYEE_NOT_FOUND", await TitleAsync(unknown));

        var linkedEmployee = factory.EmployeeIds[TestRole.Employee];
        var created = await admin.PostAsJsonAsync("/api/auth/users", new
        {
            userName = "linked.emp", fullName = "Da gan", email = "linked.emp@example.test",
            role = "Employee", password = "Hrms@2026", employeeId = linkedEmployee,
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(linkedEmployee, body.GetProperty("employeeId").GetGuid());

        using var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login",
            new { userName = "linked.emp", password = "Hrms@2026" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var employees = await client.GetAsync("/api/org/employees");
        Assert.Equal(HttpStatusCode.OK, employees.StatusCode);
    }

    [Fact]
    public async Task Orphan_account_must_be_relinked_before_role_change_and_only_admin_can_relink()
    {
        await using var database = new SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        await factory.SeedScopeAsync();
        using var admin = await factory.LoginAsync(TestRole.Admin);

        Guid orphanId;
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AuthUser>>();
            var orphan = new AuthUser
            {
                UserName = "orphan.emp",
                FullName = "Tai khoan mo coi",
                Email = "orphan.emp@example.test",
                EmailConfirmed = true,
                IsActive = true,
                EmployeeId = null,
            };
            var created = await users.CreateAsync(orphan, "Hrms@2026");
            Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(e => e.Description)));
            var role = await users.AddToRoleAsync(orphan, "Employee");
            Assert.True(role.Succeeded);
            orphanId = orphan.Id;
        }

        using var orphanClient = factory.CreateClient();
        var login = await orphanClient.PostAsJsonAsync("/api/auth/login",
            new { userName = "orphan.emp", password = "Hrms@2026" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("accessToken").GetString();
        orphanClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // No emp_id claim means no self-service scope until the link is repaired.
        var ownLeave = await orphanClient.PostAsJsonAsync("/api/org/leave-requests", new
        {
            employeeId = factory.EmployeeIds[TestRole.Employee],
            fromDate = factory.Today.AddDays(210),
            toDate = factory.Today.AddDays(211),
        });
        Assert.Equal(HttpStatusCode.Forbidden, ownLeave.StatusCode);

        var roleChange = await admin.PutAsJsonAsync($"/api/auth/users/{orphanId}/role",
            new { role = "ProjectManager" });
        Assert.Equal(HttpStatusCode.Conflict, roleChange.StatusCode);
        Assert.Equal("EMPLOYEE_REQUIRED", await TitleAsync(roleChange));

        var cleared = await admin.PutAsJsonAsync($"/api/auth/users/{orphanId}/employee",
            new { employeeId = (Guid?)null });
        Assert.Equal(HttpStatusCode.BadRequest, cleared.StatusCode);
        Assert.Equal("EMPLOYEE_REQUIRED", await TitleAsync(cleared));

        var unknown = await admin.PutAsJsonAsync($"/api/auth/users/{orphanId}/employee",
            new { employeeId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal("EMPLOYEE_NOT_FOUND", await TitleAsync(unknown));

        var targetEmployee = factory.EmployeeIds[TestRole.ProjectManager];
        var forbidden = await orphanClient.PutAsJsonAsync($"/api/auth/users/{orphanId}/employee",
            new { employeeId = targetEmployee });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var linked = await admin.PutAsJsonAsync($"/api/auth/users/{orphanId}/employee",
            new { employeeId = targetEmployee });
        Assert.Equal(HttpStatusCode.OK, linked.StatusCode);
        Assert.Equal(targetEmployee,
            (await linked.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("employeeId").GetGuid());

        var promoted = await admin.PutAsJsonAsync($"/api/auth/users/{orphanId}/role",
            new { role = "ProjectManager" });
        Assert.Equal(HttpStatusCode.OK, promoted.StatusCode);

        using var relogged = factory.CreateClient();
        var newLogin = await relogged.PostAsJsonAsync("/api/auth/login",
            new { userName = "orphan.emp", password = "Hrms@2026" });
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
        var newToken = (await newLogin.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("accessToken").GetString();
        relogged.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", newToken);
        var employees = await relogged.GetAsync("/api/org/employees");
        Assert.Equal(HttpStatusCode.OK, employees.StatusCode);
    }

    private static async Task<string?> TitleAsync(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString();
}
