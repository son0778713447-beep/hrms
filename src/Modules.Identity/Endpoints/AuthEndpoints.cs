using Hrms.Modules.Identity.Auth;
using Hrms.Modules.Identity.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using System.Security.Claims;

namespace Hrms.Modules.Identity.Endpoints;

public sealed record LoginRequest(string UserName, string Password);

public sealed record LoginResponse(
    string AccessToken, DateTimeOffset ExpiresAt, string FullName, IReadOnlyList<string> Roles);

public sealed record MeResponse(
    Guid Id, string FullName, string Email, IReadOnlyList<string> Roles, Guid? EmployeeId);

public static class AuthEndpoints
{
    /// <summary>Mot thong diep duy nhat cho sai ten va sai mat khau: khong de lo
    /// tai khoan nao ton tai.</summary>
    private const string BadCredentials = "Ten dang nhap hoac mat khau khong dung.";

    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/login", async (
            LoginRequest request,
            UserManager<AuthUser> users,
            TokenService tokens) =>
        {
            var user = await users.FindByNameAsync(request.UserName);
            if (user is null || !user.IsActive)
                return Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
                    title: "INVALID_CREDENTIALS", detail: BadCredentials);

            if (!await users.CheckPasswordAsync(user, request.Password))
                return Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
                    title: "INVALID_CREDENTIALS", detail: BadCredentials);

            var roles = await users.GetRolesAsync(user);
            var (accessToken, expiresAt) = tokens.Create(
                user.Id, user.FullName, user.Email ?? string.Empty, roles.ToList(),
                user.EmployeeId);

            return Results.Ok(new LoginResponse(
                accessToken, expiresAt, user.FullName, roles.ToList()));
        })
        .AllowAnonymous()
        .WithName("Login")
        .WithSummary("Dang nhap, tra ve JWT");

        app.MapGet("/api/auth/me", async (
            ClaimsPrincipal principal,
            UserManager<AuthUser> users) =>
        {
            var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(raw, out var id))
                return Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
                    title: "INVALID_TOKEN", detail: "Token khong co ma nguoi dung.");

            var user = await users.FindByIdAsync(id.ToString());
            if (user is null || !user.IsActive)
                return Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
                    title: "USER_INACTIVE", detail: "Tai khoan khong con hieu luc.");

            var roles = await users.GetRolesAsync(user);
            return Results.Ok(new MeResponse(
                user.Id, user.FullName, user.Email ?? string.Empty, roles.ToList(),
                user.EmployeeId));
        })
        .RequireAuthorization()
        .WithName("Me")
        .WithSummary("Thong tin nguoi dang dang nhap");
    }
}