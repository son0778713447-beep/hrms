using Hrms.Modules.Identity.Auth;
using Hrms.Modules.Identity.Data;
using Hrms.Modules.Identity.Endpoints;
using Hrms.Shared.Abstractions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hrms.Modules.Identity;

public sealed class Module : IModule
{
    public string Name => "Identity";

    public int Order => 10;

    public void RegisterServices(IServiceCollection services, IConfiguration config)
    {
        var cs = config.GetConnectionString("Hrms")
            ?? throw new InvalidOperationException(
                "Thieu ConnectionStrings:Hrms. Chay: dotnet user-secrets set " +
                "\"ConnectionStrings:Hrms\" \"...\" --project src/Hrms.Api");

        services.AddDbContext<AuthDbContext>(o => o.UseSqlServer(cs, sql =>
            sql.MigrationsHistoryTable("__ef_migrations", "auth")));
        services.AddIdentityCore<AuthUser>(o =>
        {
            o.Password.RequiredLength = 8;
            o.Password.RequireDigit = true;
            o.Password.RequireUppercase = true;
            o.User.RequireUniqueEmail = true;
        })
        .AddRoles<IdentityRole<Guid>>()
        .AddEntityFrameworkStores<AuthDbContext>()
        .AddDefaultTokenProviders();
        services.Configure<JwtOptions>(config.GetSection(JwtOptions.SectionName));
        services.AddScoped<TokenService>();
        services.AddScoped<Hrms.Shared.Contracts.IProjectManagerEligibilityLookup,
            Hrms.Modules.Identity.Services.ProjectManagerEligibilityLookup>();

    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        AuthEndpoints.Map(app);
        UserAdminEndpoints.Map(app);
    }
}
