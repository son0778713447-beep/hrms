using Hrms.Modules.Reporting.Dashboard;
using Hrms.Modules.Reporting.Staffing;
using Hrms.Modules.Reporting.Endpoints;
using Hrms.Shared.Abstractions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hrms.Modules.Reporting;

public sealed class Module : IModule
{
    public string Name => "Reporting";

    // Identity 10, Organization 20, Projects 30, Allocation 40,
    // Suggestion 50, Reporting 60, Notifications 70.
    public int Order => 60;

    public void RegisterServices(IServiceCollection services, IConfiguration config)
    {
        services.AddScoped<DashboardService>();
        services.AddScoped<StaffingService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        DashboardEndpoints.Map(app);
        StaffingEndpoints.Map(app);
    }
}