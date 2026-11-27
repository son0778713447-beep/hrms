using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hrms.Shared.Abstractions;

/// <summary>
/// Mọi module đều cài đặt interface này. Hrms.Api tự tìm và nạp,
/// nên thêm module mới không phải sửa Program.cs.
/// </summary>
public interface IModule
{
    string Name { get; }

    /// <summary>Thứ tự nạp. Identity = 10, Org = 20, Projects = 30, ...</summary>
    int Order { get; }

    void RegisterServices(IServiceCollection services, IConfiguration config);

    void MapEndpoints(IEndpointRouteBuilder app);
}
