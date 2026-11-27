using Hrms.Shared.Abstractions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
    }
}
