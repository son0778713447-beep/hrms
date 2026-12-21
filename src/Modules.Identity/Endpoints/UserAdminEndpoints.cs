using System.Security.Claims;
using Hrms.Modules.Identity.Data;
using Hrms.Modules.Identity.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Identity.Endpoints;

public sealed record UserListItem(
    Guid Id, string UserName, string FullName, string Email, bool IsActive,
    Guid? EmployeeId, IReadOnlyList<string> Roles, DateTimeOffset CreatedAt);

public sealed record ChangeRoleRequest(string? Role);

public sealed record UserRolesResponse(Guid Id, IReadOnlyList<string> Roles);

public sealed record UserActiveResponse(Guid Id, bool IsActive);

/// <summary>Quan ly tai khoan: xem danh sach, doi vai tro, khoa/mo khoa. Chi Admin.</summary>
public static class UserAdminEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/auth/users")
            .WithTags("Identity - Users")
            .RequireAuthorization("AdminOnly");

        g.MapGet(string.Empty, async (AuthDbContext db, CancellationToken ct) =>
        {
            var rows = await db.Users.AsNoTracking()
                .OrderBy(u => u.UserName)
                .Select(u => new
                {
                    u.Id, u.UserName, u.FullName, u.Email,
                    u.IsActive, u.EmployeeId, u.CreatedAt,
                })
                .ToListAsync(ct);

            // Mot query join cho toan bo vai tro, khong goi GetRolesAsync tung nguoi.
            var roleRows = await (
                from ur in db.UserRoles.AsNoTracking()
                join r in db.Roles.AsNoTracking() on ur.RoleId equals r.Id
                select new { ur.UserId, r.Name })
                .ToListAsync(ct);
            var rolesByUser = roleRows
                .GroupBy(x => x.UserId)
                .ToDictionary(
                    x => x.Key,
                    x => (IReadOnlyList<string>)x.Select(y => y.Name ?? string.Empty)
                        .OrderBy(n => n, StringComparer.Ordinal).ToList());

            return Results.Ok(rows.Select(u => new UserListItem(
                u.Id, u.UserName ?? string.Empty, u.FullName, u.Email ?? string.Empty,
                u.IsActive, u.EmployeeId,
                rolesByUser.TryGetValue(u.Id, out var roles) ? roles : [],
                u.CreatedAt)));
        })
        .WithName("ListUsers")
        .WithSummary("Danh sach tai khoan kem vai tro");

        g.MapPut("/{id:guid}/role", async (
            Guid id, ChangeRoleRequest req, ClaimsPrincipal principal,
            AuthDbContext db, UserManager<AuthUser> users, CancellationToken ct) =>
        {
            if (!TryReadActor(principal, out var actorId)) return ActorUnknown();

            var snapshots = await LoadSnapshotsAsync(db, ct);
            var error = UserAdminRules.CheckChangeRole(actorId, id, req.Role, snapshots);
            if (error is not null) return ToProblem(error);

            var newRole = req.Role!;
            var user = await users.FindByIdAsync(id.ToString());
            if (user is null) return ToProblem(NotFoundError());

            var current = await users.GetRolesAsync(user);
            var toRemove = current.Where(r => r != newRole).ToList();
            if (toRemove.Count > 0)
            {
                var removed = await users.RemoveFromRolesAsync(user, toRemove);
                if (!removed.Succeeded) return Failed("ROLE_CHANGE_FAILED", removed);
            }

            if (!current.Contains(newRole))
            {
                var added = await users.AddToRoleAsync(user, newRole);
                if (!added.Succeeded) return Failed("ROLE_CHANGE_FAILED", added);
            }

            await users.UpdateSecurityStampAsync(user);
            var roles = await users.GetRolesAsync(user);
            return Results.Ok(new UserRolesResponse(user.Id, roles.ToList()));
        })
        .WithName("ChangeUserRole")
        .WithSummary("Doi vai tro cua mot tai khoan");

        g.MapPost("/{id:guid}/lock", async (
            Guid id, ClaimsPrincipal principal, AuthDbContext db,
            UserManager<AuthUser> users, CancellationToken ct) =>
            await SetActiveAsync(id, false, principal, db, users, ct))
        .WithName("LockUser")
        .WithSummary("Khoa tai khoan");

        g.MapPost("/{id:guid}/unlock", async (
            Guid id, ClaimsPrincipal principal, AuthDbContext db,
            UserManager<AuthUser> users, CancellationToken ct) =>
            await SetActiveAsync(id, true, principal, db, users, ct))
        .WithName("UnlockUser")
        .WithSummary("Mo khoa tai khoan");
    }

    private static async Task<IResult> SetActiveAsync(
        Guid id, bool active, ClaimsPrincipal principal, AuthDbContext db,
        UserManager<AuthUser> users, CancellationToken ct)
    {
        if (!TryReadActor(principal, out var actorId)) return ActorUnknown();

        var snapshots = await LoadSnapshotsAsync(db, ct);
        var error = active
            ? UserAdminRules.CheckUnlock(id, snapshots)
            : UserAdminRules.CheckLock(actorId, id, snapshots);
        if (error is not null) return ToProblem(error);

        var user = await users.FindByIdAsync(id.ToString());
        if (user is null) return ToProblem(NotFoundError());

        user.IsActive = active;
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded) return Failed("USER_UPDATE_FAILED", result);

        return Results.Ok(new UserActiveResponse(user.Id, user.IsActive));
    }

    private static async Task<IReadOnlyList<UserSnapshot>> LoadSnapshotsAsync(
        AuthDbContext db, CancellationToken ct)
    {
        var adminRoleId = await db.Roles.AsNoTracking()
            .Where(r => r.Name == UserAdminRules.AdminRole)
            .Select(r => (Guid?)r.Id)
            .FirstOrDefaultAsync(ct);

        var adminIds = adminRoleId is null
            ? new HashSet<Guid>()
            : (await db.UserRoles.AsNoTracking()
                .Where(ur => ur.RoleId == adminRoleId)
                .Select(ur => ur.UserId)
                .ToListAsync(ct)).ToHashSet();

        var all = await db.Users.AsNoTracking()
            .Select(u => new { u.Id, u.IsActive })
            .ToListAsync(ct);

        return all.Select(u => new UserSnapshot(u.Id, u.IsActive, adminIds.Contains(u.Id)))
            .ToList();
    }

    private static bool TryReadActor(ClaimsPrincipal principal, out Guid actorId)
        => Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out actorId);

    private static IResult ActorUnknown()
        => Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
            title: "ACTOR_UNKNOWN", detail: "Token khong co ma nguoi dung.");

    private static UserAdminError NotFoundError()
        => new("USER_NOT_FOUND", "Khong tim thay tai khoan.", 404);

    private static IResult ToProblem(UserAdminError error)
        => Results.Problem(statusCode: error.StatusCode, title: error.Code,
            detail: error.Message);

    private static IResult Failed(string code, IdentityResult result)
        => Results.Problem(statusCode: StatusCodes.Status500InternalServerError,
            title: code,
            detail: string.Join("; ", result.Errors.Select(e => e.Description)));
}
