using System.Net.Mail;
using System.Security.Claims;
using Hrms.Modules.Identity.Data;
using Hrms.Modules.Identity.Services;
using Hrms.Shared.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Identity.Endpoints;

public sealed record UserListItem(
    Guid Id, string UserName, string FullName, string Email, bool IsActive,
    Guid? EmployeeId, IReadOnlyList<string> Roles, DateTimeOffset CreatedAt);

public sealed record CreateUserRequest(
    string? UserName, string? FullName, string? Email, string? Password,
    string? Role, Guid? EmployeeId);

public sealed record ChangeRoleRequest(string? Role);

public sealed record LinkEmployeeRequest(Guid? EmployeeId);

public sealed record UserLinkResponse(Guid Id, Guid? EmployeeId);

public sealed record ResetPasswordRequest(string? Password);

public sealed record UserRolesResponse(Guid Id, IReadOnlyList<string> Roles);

public sealed record UserActiveResponse(Guid Id, bool IsActive);

public sealed record PasswordResetResponse(Guid Id);

/// <summary>
/// Quan ly tai khoan: xem danh sach, tao, doi vai tro, dat lai mat khau,
/// khoa/mo khoa, xoa. Chi Admin.
/// </summary>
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

        g.MapPost(string.Empty, async (
            CreateUserRequest req, ClaimsPrincipal principal,
            AuthDbContext db, UserManager<AuthUser> users,
            IEmployeeLookup employees, CancellationToken ct) =>
        {
            if (!TryReadActor(principal, out _)) return ActorUnknown();

            var userName = req.UserName?.Trim() ?? string.Empty;
            var fullName = req.FullName?.Trim() ?? string.Empty;
            var email = string.IsNullOrWhiteSpace(req.Email)
                ? $"{userName.ToLowerInvariant()}@hrms.local"
                : req.Email.Trim();
            var role = UserAdminRules.ResolveRole(req.Role);
            var password = UserAdminRules.ResolvePassword(req.Password);

            var error = UserAdminRules.CheckCreate(role, password)
                ?? UserAdminRules.CheckEmployeeLink(req.EmployeeId);
            if (error is not null) return ToProblem(error);

            if (userName.Length == 0 || userName.Length > 100 || userName.Any(char.IsWhiteSpace))
                return ToProblem(new UserAdminError("INVALID_USERNAME",
                    "Ten dang nhap bat buoc, toi da 100 ky tu, khong chua khoang trang.", 400));

            if (fullName.Length == 0 || fullName.Length > 200)
                return ToProblem(new UserAdminError("INVALID_FULLNAME",
                    "Ho ten bat buoc, toi da 200 ky tu.", 400));

            if (!MailAddress.TryCreate(email, out _) || email.Length > 200)
                return ToProblem(new UserAdminError("INVALID_EMAIL",
                    "Thu dien tu khong hop le.", 400));

            var employeeId = req.EmployeeId!.Value;
            if (await employees.GetAsync(employeeId, ct) is null)
                return ToProblem(new UserAdminError("EMPLOYEE_NOT_FOUND",
                    "Khong tim thay nhan vien.", 404));

            if (await users.FindByNameAsync(userName) is not null)
                return ToProblem(new UserAdminError("USERNAME_TAKEN",
                    "Ten dang nhap da ton tai.", 409));

            if (await users.FindByEmailAsync(email) is not null)
                return ToProblem(new UserAdminError("EMAIL_TAKEN",
                    "Thu dien tu da duoc su dung.", 409));

            var user = new AuthUser
            {
                Id = Guid.NewGuid(),
                UserName = userName,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true,
                IsActive = true,
                EmployeeId = employeeId,
                CreatedAt = DateTimeOffset.UtcNow,
            };

            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded) return IdentityFailed("CREATE_USER_FAILED", created, 400);

            var added = await users.AddToRoleAsync(user, role);
            if (!added.Succeeded)
            {
                await users.DeleteAsync(user);
                return IdentityFailed("ROLE_CHANGE_FAILED", added, 500);
            }

            return Results.Created($"/api/auth/users/{user.Id}", new UserListItem(
                user.Id, user.UserName, user.FullName, user.Email, user.IsActive,
                user.EmployeeId, [role], user.CreatedAt));
        })
        .WithName("CreateUser")
        .WithSummary("Tao tai khoan moi");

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

        // Tai khoan tao truoc khi bat buoc gan ho so (hoac du lieu cu) duoc gan
        // ho so tai day; nguoi dung phai dang nhap lai de JWT co emp_id moi.
        g.MapPut("/{id:guid}/employee", async (
            Guid id, LinkEmployeeRequest req, ClaimsPrincipal principal,
            AuthDbContext db, UserManager<AuthUser> users,
            IEmployeeLookup employees, CancellationToken ct) =>
        {
            if (!TryReadActor(principal, out _)) return ActorUnknown();

            var snapshots = await LoadSnapshotsAsync(db, ct);
            var error = UserAdminRules.CheckLinkEmployee(id, req.EmployeeId, snapshots);
            if (error is not null) return ToProblem(error);

            var employeeId = req.EmployeeId!.Value;
            if (await employees.GetAsync(employeeId, ct) is null)
                return ToProblem(new UserAdminError("EMPLOYEE_NOT_FOUND",
                    "Khong tim thay nhan vien.", 404));

            var user = await users.FindByIdAsync(id.ToString());
            if (user is null) return ToProblem(NotFoundError());

            user.EmployeeId = employeeId;
            var result = await users.UpdateAsync(user);
            if (!result.Succeeded) return Failed("USER_UPDATE_FAILED", result);

            return Results.Ok(new UserLinkResponse(user.Id, user.EmployeeId));
        })
        .WithName("LinkUserEmployee")
        .WithSummary("Gan hoac doi ho so nhan vien cua tai khoan");

        g.MapPut("/{id:guid}/password", async (
            Guid id, ResetPasswordRequest req, ClaimsPrincipal principal,
            AuthDbContext db, UserManager<AuthUser> users, CancellationToken ct) =>
        {
            if (!TryReadActor(principal, out _)) return ActorUnknown();

            var snapshots = await LoadSnapshotsAsync(db, ct);
            var password = UserAdminRules.ResolvePassword(req.Password);
            var error = UserAdminRules.CheckResetPassword(id, password, snapshots);
            if (error is not null) return ToProblem(error);

            var user = await users.FindByIdAsync(id.ToString());
            if (user is null) return ToProblem(NotFoundError());

            var token = await users.GeneratePasswordResetTokenAsync(user);
            var reset = await users.ResetPasswordAsync(user, token, password);
            if (!reset.Succeeded) return IdentityFailed("PASSWORD_RESET_FAILED", reset, 400);

            await users.UpdateSecurityStampAsync(user);
            return Results.Ok(new PasswordResetResponse(user.Id));
        })
        .WithName("ResetUserPassword")
        .WithSummary("Dat lai mat khau cua mot tai khoan");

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

        g.MapDelete("/{id:guid}", async (
            Guid id, ClaimsPrincipal principal, AuthDbContext db,
            UserManager<AuthUser> users, CancellationToken ct) =>
        {
            if (!TryReadActor(principal, out var actorId)) return ActorUnknown();

            var snapshots = await LoadSnapshotsAsync(db, ct);
            var error = UserAdminRules.CheckDelete(actorId, id, snapshots);
            if (error is not null) return ToProblem(error);

            var user = await users.FindByIdAsync(id.ToString());
            if (user is null) return ToProblem(NotFoundError());

            var deleted = await users.DeleteAsync(user);
            if (!deleted.Succeeded) return Failed("USER_DELETE_FAILED", deleted);

            return Results.NoContent();
        })
        .WithName("DeleteUser")
        .WithSummary("Xoa tai khoan");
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
            .Select(u => new { u.Id, u.IsActive, u.EmployeeId })
            .ToListAsync(ct);

        return all.Select(u => new UserSnapshot(u.Id, u.IsActive, adminIds.Contains(u.Id), u.EmployeeId))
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

    private static IResult IdentityFailed(string code, IdentityResult result, int statusCode)
        => Results.Problem(statusCode: statusCode, title: code,
            detail: string.Join("; ", result.Errors.Select(e => e.Description)));
}
