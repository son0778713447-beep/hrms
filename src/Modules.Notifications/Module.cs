using Hrms.Modules.Notifications.Data;
using Hrms.Modules.Notifications.Endpoints;
using Hrms.Modules.Notifications.Services;
using Hrms.Shared.Abstractions;
using Hrms.Shared.Contracts;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hrms.Modules.Notifications;

public sealed class Module : IModule
{
    public string Name => "Notifications";
    public int Order => 70;

    public void RegisterServices(IServiceCollection services, IConfiguration config)
    {
        var cs = config.GetConnectionString("Hrms")
            ?? throw new InvalidOperationException(
                "Thieu ConnectionStrings:Hrms. Chay: dotnet user-secrets set " +
                "\"ConnectionStrings:Hrms\" \"...\" --project src/Hrms.Api");

        services.AddDbContext<NtfDbContext>(o => o.UseSqlServer(cs, sql =>
            sql.MigrationsHistoryTable("__ef_migrations", "ntf")));

        // Ghi de NullNotificationWriter da dang ky truoc do trong Hrms.Api/Program.cs.
        services.AddScoped<INotificationWriter, NotificationWriter>();
        services.AddScoped<NotificationService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
        => NotificationEndpoints.Map(app);
}