using System.Net;
using Hrms.Modules.Identity.Data;
using Hrms.Sql.IntegrationTests;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Hrms.Api.IntegrationTests;

public sealed class ProductionHostingTests(ITestOutputHelper output)
{
    [Fact]
    public async Task Production_serves_only_known_SPA_routes_and_public_assets_without_seeding()
    {
        await using var db = new SqlDatabase(output);
        await db.CreateAsync();
        await using var setup = new ApiFactory(db.ConnectionString);
        await setup.InitializeAsync();
        int count;
        using (var scope = setup.Services.CreateScope()) count = await scope.ServiceProvider.GetRequiredService<AuthDbContext>().Users.CountAsync();
        var root = Path.Combine(Environment.GetEnvironmentVariable("TEMP") ?? Path.GetTempPath(), "hrms-host-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "assets"));
        await File.WriteAllTextAsync(Path.Combine(root, "index.html"), "<!doctype html><title>Fictional SPA fixture</title>");
        await File.WriteAllTextAsync(Path.Combine(root, "assets", "fixture.js"), "window.fixture=true;");
        try
        {
            await using var factory = new ProductionFactory(db.ConnectionString, root);
            using var client = factory.CreateClient();
            foreach (var path in new[] { "/", "/login", "/projects", "/employees", "/employees/bench", "/allocations", "/leaves", "/profile?employeeId=fixture", "/reports", "/suggestions", "/staffing", "/notifications", "/users" })
            {
                using var response = await client.GetAsync(path);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
                Assert.True(response.Headers.CacheControl?.NoStore, "The SPA shell must not be cached across frontend releases.");
                Assert.Null(response.Content.Headers.LastModified);
                Assert.Contains("Fictional SPA fixture", await response.Content.ReadAsStringAsync());
            }
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/assets/fixture.js")).StatusCode);
            foreach (var path in new[] { "/api/not-real", "/api/seed", "/api/reset", "/api", "/unknown-route", "/assets/missing.js", "/appsettings.json", "/appsettings.Production.json", "/web.config", "/.git/config", "/Program.cs", "/src/Hrms.Api/Program.cs", "/assets/fixture.js.map", "/swagger/index.html" })
            {
                using var response = await client.GetAsync(path);
                Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
                Assert.DoesNotContain("Fictional SPA fixture", await response.Content.ReadAsStringAsync());
            }
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/health")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/users")).StatusCode);
            Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.PostAsync("/projects", null)).StatusCode);
            using var verify = factory.Services.CreateScope();
            Assert.Equal(count, await verify.ServiceProvider.GetRequiredService<AuthDbContext>().Users.CountAsync());
            Assert.False(await verify.ServiceProvider.GetRequiredService<AuthDbContext>().Users.AnyAsync(x => x.UserName == "admin"));
        }
        finally
        {
            File.Delete(Path.Combine(root, "index.html"));
            File.Delete(Path.Combine(root, "assets", "fixture.js"));
            Directory.Delete(Path.Combine(root, "assets"));
            Directory.Delete(root);
        }
    }
}

internal sealed class ProductionFactory(string connectionString, string webroot) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseWebRoot(webroot);
        builder.UseSetting("ConnectionStrings:Hrms", connectionString);
        builder.UseSetting("Jwt:SigningKey", Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
        builder.UseSetting("Jwt:Issuer", "hrms-production-tests");
        builder.UseSetting("Jwt:Audience", "hrms-production-tests");
    }
}
