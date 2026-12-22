using Microsoft.AspNetCore.StaticFiles;

namespace Hrms.Api.Hosting;

public static class SpaHosting
{
    public static void UseSpaAssets(this WebApplication app)
    {
        // Publish only compiled frontend assets; never serve source/config maps.
        var types = new FileExtensionContentTypeProvider();
        foreach (var extension in new[] { ".json", ".map", ".config", ".cs", ".ts", ".tsx", ".xml", ".dll", ".pdb" })
            types.Mappings.Remove(extension);
        app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = types });
    }

    public static void MapSpaRoutes(this WebApplication app)
    {
        // Explicit UI allowlist: unknown API/static/source paths remain real 404s.
        foreach (var route in new[] { "/", "/login", "/projects", "/employees", "/employees/bench", "/allocations",
            "/suggestions", "/reports", "/profile", "/notifications", "/staffing", "/users" })
            app.MapGet(route, () =>
            {
                var index = Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "index.html");
                return File.Exists(index) ? Results.File(index, "text/html; charset=utf-8") : Results.NotFound();
            }).ExcludeFromDescription();
    }
}
