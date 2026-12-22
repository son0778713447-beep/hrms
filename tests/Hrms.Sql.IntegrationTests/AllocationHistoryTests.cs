using System.Net;
using System.Security.Claims;
using Hrms.Modules.Allocation.Data;
using Hrms.Modules.Allocation.Endpoints;
using Hrms.Modules.Allocation.Lookups;
using Hrms.Modules.Allocation.Services;
using Hrms.Shared.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Hrms.Sql.IntegrationTests;

public sealed class AllocationHistoryTests(ITestOutputHelper output)
{
    [Fact]
    public async Task History_allows_admin_own_pm_but_not_foreign_pm_or_employee()
    {
        await using var database = new SqlDatabase(output);
        await database.CreateAsync();
        var options = new DbContextOptionsBuilder<AllocDbContext>().UseSqlServer(database.ConnectionString).Options;
        Guid id;
        Guid project;
        await using (var setup = new AllocDbContext(options))
        {
            await setup.Database.MigrateAsync();
            var assignment = await setup.Assignments.FirstAsync();
            id = assignment.Id;
            project = assignment.ProjectId;
        }
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthorization(o =>
        {
            o.AddPolicy("AnyRole", p => p.RequireAuthenticatedUser());
            o.AddPolicy("ManagerOrAdmin", p => p.RequireAuthenticatedUser());
        });
        builder.Services.AddDbContext<AllocDbContext>(o => o.UseSqlServer(database.ConnectionString));
        builder.Services.AddScoped<IAllocationLookup, AllocationLookup>();
        builder.Services.AddSingleton<IProjectLookup>(new Projects(project));
        builder.Services.AddScoped<AssignmentService>(_ => throw new InvalidOperationException("Write service not used by history read."));
        await using var app = builder.Build();
        app.Use(async (context, next) =>
        {
            context.User = new ClaimsPrincipal(new ClaimsIdentity([
                new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.Role, context.Request.Headers["Test-Role"].ToString()),
                new Claim("emp_id", context.Request.Headers["Test-Employee"].ToString()),
            ], "Test"));
            await next();
        });
        app.UseAuthorization();
        AllocEndpoints.Map(app);
        await app.StartAsync();
        var client = app.GetTestClient();
        async Task<HttpResponseMessage> Get(string role, Guid employee, Guid assignment)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/alloc/assignments/{assignment}/history");
            request.Headers.Add("Test-Role", role);
            request.Headers.Add("Test-Employee", employee.ToString());
            return await client.SendAsync(request);
        }
        using var admin = await Get("Admin", Guid.Empty, id);
        Assert.Equal(HttpStatusCode.OK, admin.StatusCode);
        Assert.Contains("ImportedLegacy", await admin.Content.ReadAsStringAsync());
        using var own = await Get("ProjectManager", Projects.Owner, id);
        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
        using var foreign = await Get("ProjectManager", Guid.NewGuid(), id);
        Assert.Equal(HttpStatusCode.Forbidden, foreign.StatusCode);
        using var employee = await Get("Employee", Projects.Owner, id);
        Assert.Equal(HttpStatusCode.Forbidden, employee.StatusCode);
        using var missing = await Get("Admin", Guid.Empty, Guid.NewGuid());
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    private sealed class Projects(Guid project) : IProjectLookup
    {
        public static readonly Guid Owner = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        public Task<IReadOnlyList<ProjectSnapshot>> GetByManagerAsync(Guid id, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<ProjectSnapshot>>(id == Owner
                ? [new(project, "Demo", "Demo", ProjectStatus.DangChay, new(2026, 1, 1), new(2027, 12, 31), Owner, null, true)] : []);
        public Task<ProjectSnapshot?> GetAsync(Guid id, CancellationToken ct = default)
            => Task.FromResult<ProjectSnapshot?>(id == project
                ? new(project, "Demo", "Demo", ProjectStatus.DangChay, new(2026, 1, 1), new(2027, 12, 31), Owner, null, true) : null);
        public Task<IReadOnlyList<ProjectSnapshot>> GetActiveAsync(CancellationToken ct = default) => throw new NotSupportedException();
    }
}
