using Hrms.Modules.Allocation.Data;
using Hrms.Shared.Abstractions;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Hrms.Modules.Allocation.Lookups;
using Hrms.Shared.Contracts;
using Hrms.Modules.Allocation.Endpoints;
using Hrms.Modules.Allocation.Services;

namespace Hrms.Modules.Allocation;

/// <summary>
/// Mau de An va Quan chep. Doi Name va Order, giu nguyen phan con lai.
/// Order: Identity 10, Organization 20, Projects 30, Allocation 40,
///        Suggestion 50, Reporting 60, Notifications 70.
/// </summary>
public sealed class Module : IModule
{
    public string Name => "Allocation";

    public int Order => 40;

    public void RegisterServices(IServiceCollection services, IConfiguration config)
    {
        var cs = config.GetConnectionString("Hrms")
            ?? throw new InvalidOperationException(
                "Thieu ConnectionStrings:Hrms. Chay: dotnet user-secrets set " +
                "\"ConnectionStrings:Hrms\" \"...\" --project src/Hrms.Api");

        services.AddDbContext<AllocDbContext>(o => o.UseSqlServer(cs, sql =>
            sql.MigrationsHistoryTable("__ef_migrations", "alloc")));
        services.AddScoped<IAllocationLookup, AllocationLookup>();
        services.AddScoped<IAssignmentVisibilityLookup, AssignmentVisibilityLookup>();
        services.AddScoped<IAllocationChangeGuard, AllocationChangeGuard>();
        services.AddScoped<AssignmentService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
        => AllocEndpoints.Map(app);
}
