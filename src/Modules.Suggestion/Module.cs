using Hrms.Modules.Suggestion.Endpoints;
using Hrms.Modules.Suggestion.Services;
using Hrms.Shared.Abstractions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hrms.Modules.Suggestion;

public sealed class Module : IModule
{
    public string Name => "Suggestion";

    // Identity 10, Organization 20, Projects 30, Allocation 40,
    // Suggestion 50, Reporting 60, Notifications 70.
    public int Order => 50;

    public void RegisterServices(IServiceCollection services, IConfiguration config)
        => services.AddScoped<SuggestionService>();

    public void MapEndpoints(IEndpointRouteBuilder app)
        => SuggestionEndpoints.Map(app);
}
