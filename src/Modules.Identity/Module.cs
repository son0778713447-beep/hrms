using Hrms.Modules.Identity.Data;
using Hrms.Shared.Abstractions;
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
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
    }
}
