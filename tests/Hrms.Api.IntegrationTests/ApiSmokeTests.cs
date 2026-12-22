using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Hrms.Modules.Allocation.Data;
using Hrms.Modules.Identity.Data;
using Hrms.Modules.Notifications.Data;
using Hrms.Modules.Organization.Data;
using Hrms.Modules.Projects.Data;
using Hrms.Sql.IntegrationTests;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Hrms.Api.IntegrationTests;

public sealed class ApiSmokeTests(ITestOutputHelper output)
{
    [Fact]
    public async Task Real_host_health_login_and_role_scope_smoke()
    {
        await using var database = new SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync("/api/health")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/alloc/assignments")).StatusCode);

        using var admin = await factory.LoginAsync(TestRole.Admin);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/auth/users")).StatusCode);
        using var employee = await factory.LoginAsync(TestRole.Employee);
        Assert.Equal(HttpStatusCode.Forbidden, (await employee.GetAsync("/api/auth/users")).StatusCode);
        using var pm = await factory.LoginAsync(TestRole.ProjectManager);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await pm.GetAsync($"/api/alloc/assignments/{factory.ForeignAssignmentId}/history")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/alloc/assignments/{factory.ForeignAssignmentId}/history")).StatusCode);
    }
}

internal enum TestRole { Admin, ProjectManager, Employee }

internal sealed class ApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    private readonly string signingKey = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
    private readonly string password = "T!" + Guid.NewGuid().ToString("N") + "a9";
    public Guid ForeignAssignmentId { get; private set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Hrms", connectionString);
        builder.UseSetting("Jwt:SigningKey", signingKey);
        builder.UseSetting("Jwt:Issuer", "hrms-integration-tests");
        builder.UseSetting("Jwt:Audience", "hrms-integration-tests");
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        foreach (var db in new DbContext[] {
            scope.ServiceProvider.GetRequiredService<AuthDbContext>(),
            scope.ServiceProvider.GetRequiredService<OrgDbContext>(),
            scope.ServiceProvider.GetRequiredService<ProjDbContext>(),
            scope.ServiceProvider.GetRequiredService<AllocDbContext>(),
            scope.ServiceProvider.GetRequiredService<NtfDbContext>(),
        }) await db.Database.MigrateAsync();

        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AuthUser>>();
        foreach (var role in Enum.GetValues<TestRole>())
        {
            var name = role.ToString();
            Check(await roles.CreateAsync(new IdentityRole<Guid>(name)));
            var user = new AuthUser { UserName = "test-" + name, FullName = "Test " + name,
                Email = name + "@example.invalid", IsActive = true, EmployeeId = Guid.NewGuid() };
            Check(await users.CreateAsync(user, password));
            Check(await users.AddToRoleAsync(user, name));
        }
        ForeignAssignmentId = await scope.ServiceProvider.GetRequiredService<AllocDbContext>()
            .Assignments.Select(a => a.Id).FirstAsync();
    }

    public async Task<HttpClient> LoginAsync(TestRole role)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { UserName = "test-" + role, Password = password });
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<Login>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
        return client;
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Code)));
    }
    private sealed record Login(string AccessToken);
}
