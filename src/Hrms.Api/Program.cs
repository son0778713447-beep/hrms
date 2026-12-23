using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using Hrms.Api.Notifications;
using Hrms.Api.Hosting;
using Hrms.Modules.Identity.Auth;
using Hrms.Modules.Identity.Data;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using Hrms.Shared.Abstractions;
using Hrms.Shared.Contracts;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? new JwtOptions();

// Get<T> tra object rong khi section vang mat, khong tra null.
// Vi vay phai kiem tra gia tri that, khong dua vao ?? throw.
if (string.IsNullOrWhiteSpace(jwt.SigningKey) || jwt.SigningKey.Length < 32)
    throw new InvalidOperationException(
        "Thieu Jwt:SigningKey (toi thieu 32 ky tu). Chay: dotnet user-secrets set "
        + "\"Jwt:SigningKey\" \"<chuoi>\" --project src/Hrms.Api");

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
        };
        // Signed claims establish identity, not a cached eight-hour authorization grant.
        o.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<AuthUser>>();
                var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var user = id is null ? null : await users.FindByIdAsync(id);
                if (user is null || !user.IsActive || await users.IsLockedOutAsync(user))
                {
                    context.Fail("Session is no longer active.");
                    return;
                }
                var identity = (ClaimsIdentity)context.Principal!.Identity!;
                foreach (var claim in identity.Claims.Where(c =>
                    c.Type == identity.RoleClaimType || c.Type == "emp_id").ToArray())
                    identity.RemoveClaim(claim);
                foreach (var role in await users.GetRolesAsync(user))
                    identity.AddClaim(new Claim(identity.RoleClaimType, role));
                if (user.EmployeeId is { } employeeId)
                    identity.AddClaim(new Claim("emp_id", employeeId.ToString()));
            },
        };
    });

builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
    o.AddPolicy("ManagerOrAdmin", p => p.RequireRole("Admin", "ProjectManager"));
    o.AddPolicy("AnyRole", p => p.RequireRole("Admin", "ProjectManager", "Employee"));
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

builder.Services.AddScoped<INotificationWriter, NullNotificationWriter>();
builder.Services.AddScoped<Hrms.Shared.Authorization.WorkforceAccess>();
builder.Services.AddHttpContextAccessor();

foreach (var module in modules)
    module.RegisterServices(builder.Services, builder.Configuration);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Dan token lay tu /api/auth/login, khong can chu Bearer.",
    });
    o.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                    { Type = ReferenceType.SecurityScheme, Id = "Bearer" },
            },
            Array.Empty<string>()
        },
    });
});

var app = builder.Build();
app.UseSpaAssets();
if (app.Environment.IsDevelopment())
    await Hrms.Modules.Identity.Auth.AuthSeeder.SeedAsync(app.Services);


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
// UseAuthentication phai dung truoc UseAuthorization. Dao lai thi User khong co
// danh tinh va moi RequireRole deu tra 403 du token dung.
app.UseAuthentication();
app.UseAuthorization();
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

app.MapSpaRoutes();
app.Run();

public partial class Program { }
