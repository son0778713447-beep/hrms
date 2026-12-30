using Microsoft.AspNetCore.StaticFiles;

namespace Hrms.Api.Hosting;

public static class SpaHosting
{
    public static void UseSpaAssets(this WebApplication app)
    {
        // Publish only compiled frontend assets; never serve source/config maps.
        var types = new FileExtensionContentTypeProvider();
        foreach (var extension in new[] { ".html", ".htm", ".json", ".map", ".config", ".cs", ".ts", ".tsx", ".xml", ".dll", ".pdb" })
            types.Mappings.Remove(extension);
        app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = types });
    }

    public static void MapSpaRoutes(this WebApplication app)
    {
        // Explicit UI allowlist: unknown API/static/source paths remain real 404s.
        foreach (var route in new[] { "/", "/index.html", "/login", "/projects", "/employees", "/employees/bench", "/allocations",
            "/leaves", "/suggestions", "/reports", "/profile", "/notifications", "/staffing", "/users" })
            app.MapGet(route, async (HttpContext context) =>
            {
                var index = Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "index.html");
                if (!File.Exists(index)) { context.Response.StatusCode = StatusCodes.Status404NotFound; return; }
                // The hosting provider may append mandatory advertising to HTML responses.
                // Stream the shell without a physical-file sendfile/content-length contract.
                // Keep compiled assets cacheable, but never cache a shell referencing an older release.
                context.Response.ContentType = "text/html; charset=utf-8";
                context.Response.Headers.CacheControl = "no-store";
                await using var stream = File.OpenRead(index);
                await stream.CopyToAsync(context.Response.Body, context.RequestAborted);
            }).ExcludeFromDescription();
    }
}
