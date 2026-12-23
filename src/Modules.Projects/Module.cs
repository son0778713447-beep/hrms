using Hrms.Modules.Projects.Data;
using Hrms.Shared.Abstractions;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Hrms.Modules.Projects.Lookups;
using Hrms.Shared.Contracts;
using Hrms.Modules.Projects.Endpoints;
namespace Hrms.Modules.Projects;
 
public sealed class Module : IModule
{
    public string Name => "Projects";
 
    public int Order => 30;
 
    public void RegisterServices(IServiceCollection services, IConfiguration config)
    {
        var cs = config.GetConnectionString("Hrms")
            ?? throw new InvalidOperationException(
                "Thieu ConnectionStrings:Hrms. Chay: dotnet user-secrets set " +
                "\"ConnectionStrings:Hrms\" \"...\" --project src/Hrms.Api");

        services.AddDbContext<ProjDbContext>(o => o.UseSqlServer(cs, sql => 
            sql.MigrationsHistoryTable("__ef_migrations", "proj")));
        services.AddScoped<IProjectLookup, ProjectLookup>();
        services.AddScoped<IProjectRequirementLookup, RequirementLookup>();
    }
 
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        ProjEndpoints.Map(app);
        ProjectManagementEndpoints.Map(app);
    }
}
