using Hrms.Modules.Organization.Data;
using Hrms.Modules.Organization.Endpoints;
using Hrms.Modules.Organization.Lookups;
using Hrms.Shared.Abstractions;
using Hrms.Shared.Contracts;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;


namespace Hrms.Modules.Organization;

public sealed class Module : IModule
{
    public string Name => "Organization";

    public int Order => 20;

    public void RegisterServices(IServiceCollection services, IConfiguration config)
    {
        var cs = config.GetConnectionString("Hrms")
            ?? throw new InvalidOperationException(
                "Thieu ConnectionStrings:Hrms. Chay: dotnet user-secrets set " +
                "\"ConnectionStrings:Hrms\" \"...\" --project src/Hrms.Api");

        services.AddDbContext<OrgDbContext>(o => o.UseSqlServer(cs, sql =>
            sql.MigrationsHistoryTable("__ef_migrations", "org")));
        services.AddScoped<IEmployeeLookup, EmployeeLookup>();
        services.AddScoped<IEmployeeSkillLookup, SkillLookup>();
        services.AddScoped<ILeaveLookup, LeaveLookup>();
        services.AddScoped<ISkillCatalogLookup, SkillCatalogLookup>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        OrgEndpoints.Map(app);
        ProfileEndpoints.Map(app);
        EmployeeManagementEndpoints.Map(app);
        LeaveManagementEndpoints.Map(app);
    }

}
