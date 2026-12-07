using System.Reflection;
using System.Text.Json.Serialization;
using Hrms.Shared.Abstractions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// typeof(Program).Assembly chi thay type trong Hrms.Api.
// Module.cs nam o assembly rieng nen phai load theo ten file DLL
// trong thu muc output (ProjectReference copy sang).
var modules = Directory.GetFiles(AppContext.BaseDirectory, "Hrms.Modules.*.dll")
    .Select(p => Assembly.Load(AssemblyName.GetAssemblyName(p)))
    .SelectMany(a => a.GetTypes())
    .Where(t => typeof(IModule).IsAssignableFrom(t)
                && t is { IsAbstract: false, IsInterface: false })
    .Select(t => (IModule)Activator.CreateInstance(t)!)
    .OrderBy(m => m.Order)
    .ToArray();

// Khong nap duoc module nao thi dung han: chay tiep chi tao ra app rong,
// Swagger khong co endpoint va loi chi lo ra luc goi API.
if (modules.Length == 0)
    throw new InvalidOperationException(
        "Khong nap duoc module nao. Kiem tra cac file Hrms.Modules.*.dll "
        + "trong thu muc: " + AppContext.BaseDirectory);

foreach (var module in modules)
    module.RegisterServices(builder.Services, builder.Configuration);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
if (app.Environment.IsDevelopment())
    await Hrms.Modules.Identity.Auth.AuthSeeder.SeedAsync(app.Services);


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

foreach (var module in modules)
{
    app.Logger.LogInformation("Module nap: {Name} (order {Order})", module.Name, module.Order);
    module.MapEndpoints(app);
}

app.MapGet("/api/health", () => Results.Ok(new
{
    status = "ok",
    moduleCount = modules.Length,
    modules = modules.Select(m => new { name = m.Name, order = m.Order }),
}))
.WithName("Health")
.WithSummary("Trang thai ung dung va danh sach module da nap");

app.Run();
