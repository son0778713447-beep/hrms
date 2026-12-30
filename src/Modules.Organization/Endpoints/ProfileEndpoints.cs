using System.Security.Claims;
using Hrms.Modules.Organization.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Hrms.Shared.Authorization;

namespace Hrms.Modules.Organization.Endpoints;

public sealed record EmployeeProfileSkill(
    Guid SkillId, string SkillName, int Level, decimal Years, bool IsApproved);

public sealed record EmployeeProfile(
    Guid Id, string Code, string FullName, Guid DepartmentId, string DepartmentName,
    string PositionName, bool IsActive, DateOnly JoinedDate, string? Email,
    string? Phone, IReadOnlyList<EmployeeProfileSkill> Skills);

public sealed record UpdateEmployeeContactRequest(string? Email, string? Phone);

public sealed record UpsertEmployeeSkillRequest(Guid SkillId, int Level, decimal Years);

/// <summary>Profile, contact and skill approval endpoints for Organization.</summary>
public static class ProfileEndpoints
{
    private const string AdminRole = "Admin";
    private const string ProjectManagerRole = "ProjectManager";
    private const string EmployeeRole = "Employee";
    private const string EmployeeIdClaim = "emp_id";

    public static void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/org")
            .WithTags("Organization - Profile")
            .RequireAuthorization("AnyRole");

        group.MapGet("/skills", async (OrgDbContext db, CancellationToken ct) =>
                Results.Ok(await db.Skills.AsNoTracking()
                    .OrderBy(s => s.Name)
                    .Select(s => new { s.Id, s.Name })
                    .ToListAsync(ct)))
            .WithName("ListSkills")
            .WithSummary("Danh sach ky nang");

        group.MapGet("/employees/{id:guid}/profile", async (
            Guid id, ClaimsPrincipal principal, OrgDbContext db, WorkforceAccess access, CancellationToken ct) =>
        {
            var role = ReadRole(principal);
            if (role is null)
                return Problem(StatusCodes.Status403Forbidden, "FORBIDDEN", "Khong co quyen truy cap.");

            var employeeId = await db.Employees.AsNoTracking()
                .Where(e => e.Id == id)
                .Select(e => (Guid?)e.Id)
                .FirstOrDefaultAsync(ct);
            if (employeeId is null)
                return Problem(StatusCodes.Status404NotFound, "EMPLOYEE_NOT_FOUND", "Khong tim thay nhan vien.");

            if (!await access.CanReadEmployeeAsync(principal, id, ct))
                return Problem(StatusCodes.Status403Forbidden, "OUT_OF_SCOPE", "Ban chi duoc xem ho so cua minh.");

            var profile = await db.Employees.AsNoTracking()
                .Where(e => e.Id == id)
                .Select(e => new EmployeeProfile(
                    e.Id, e.Code, e.FullName, e.DepartmentId, e.Department.Name,
                    e.PositionName, e.IsActive, e.JoinedDate, e.Email, e.Phone,
                    e.Skills.OrderBy(x => x.Skill.Name)
                        .Select(x => new EmployeeProfileSkill(
                            x.SkillId, x.Skill.Name, x.Level, x.Years, x.IsApproved))
                        .ToList()))
                .FirstAsync(ct);

            return Results.Ok(profile);
        })
        .WithName("GetEmployeeProfile")
        .WithSummary("Ho so nhan vien kem trang thai duyet ky nang");

        group.MapPut("/employees/{id:guid}/contact", async (
            Guid id, UpdateEmployeeContactRequest request, ClaimsPrincipal principal,
            OrgDbContext db, CancellationToken ct) =>
        {
            var role = ReadRole(principal);
            if (role is null)
                return Problem(StatusCodes.Status403Forbidden, "FORBIDDEN", "Khong co quyen cap nhat.");

            var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (employee is null)
                return Problem(StatusCodes.Status404NotFound, "EMPLOYEE_NOT_FOUND", "Khong tim thay nhan vien.");

            if (!ProfileRules.CanEditEmployee(role, ReadEmployeeId(principal), id))
                return Problem(StatusCodes.Status403Forbidden, "OUT_OF_SCOPE", "Ban khong duoc sua lien he ho so nay.");

            var email = ProfileRules.NormalizeOptional(request.Email);
            var phone = ProfileRules.NormalizeOptional(request.Phone);
            if (email is not null && (email.Length > 200 || !ProfileRules.IsValidEmail(email)))
                return Problem(StatusCodes.Status400BadRequest, "INVALID_EMAIL", "Email khong hop le.");
            if (phone is not null && !ProfileRules.IsValidPhone(phone))
                return Problem(StatusCodes.Status400BadRequest, "INVALID_PHONE", "So dien thoai khong hop le.");

            employee.Email = email;
            employee.Phone = phone;
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { employee.Id, employee.Email, employee.Phone });
        })
        .WithName("UpdateEmployeeContact")
        .WithSummary("Cap nhat email va dien thoai cua nhan vien");

        group.MapPost("/employees/{id:guid}/skills", async (
            Guid id, UpsertEmployeeSkillRequest request, ClaimsPrincipal principal,
            OrgDbContext db, CancellationToken ct) =>
        {
            var role = ReadRole(principal);
            if (role is null)
                return Problem(StatusCodes.Status403Forbidden, "FORBIDDEN", "Khong co quyen cap nhat ky nang.");

            var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (employee is null)
                return Problem(StatusCodes.Status404NotFound, "EMPLOYEE_NOT_FOUND", "Khong tim thay nhan vien.");

            if (!ProfileRules.CanEditEmployee(role, ReadEmployeeId(principal), id))
                return Problem(StatusCodes.Status403Forbidden, "OUT_OF_SCOPE", "Ban khong duoc sua ky nang ho so nay.");
            if (!ProfileRules.IsValidSkillLevel(request.Level))
                return Problem(StatusCodes.Status400BadRequest, "INVALID_LEVEL", "Cap do ky nang phai tu 1 den 5.");
            if (!ProfileRules.IsValidYears(request.Years))
                return Problem(StatusCodes.Status400BadRequest, "INVALID_YEARS", "So nam kinh nghiem phai tu 0 den 50.");

            var skillExists = await db.Skills.AnyAsync(s => s.Id == request.SkillId, ct);
            if (!skillExists)
                return Problem(StatusCodes.Status400BadRequest, "SKILL_NOT_FOUND", "Khong tim thay ky nang.");

            var skill = await db.EmployeeSkills.FirstOrDefaultAsync(
                x => x.EmployeeId == id && x.SkillId == request.SkillId, ct);
            if (skill is null)
            {
                skill = new EmployeeSkill
                {
                    EmployeeId = id,
                    SkillId = request.SkillId,
                    Level = request.Level,
                    Years = request.Years,
                    IsApproved = ProfileRules.AutoApproveSkill(role),
                };
                db.EmployeeSkills.Add(skill);
            }
            else
            {
                skill.Level = request.Level;
                skill.Years = request.Years;
                // Non-admin edits always revoke approval, including own edits.
                skill.IsApproved = ProfileRules.AutoApproveSkill(role);
            }

            await db.SaveChangesAsync(ct);
            return Results.Ok(new
            {
                employeeId = id,
                skill.SkillId,
                skill.Level,
                skill.Years,
                skill.IsApproved,
            });
        })
        .WithName("UpsertEmployeeSkill")
        .WithSummary("Them hoac cap nhat ky nang nhan vien");

        group.MapPost("/employees/{id:guid}/skills/{skillId:guid}/approve", async (
            Guid id, Guid skillId, OrgDbContext db, CancellationToken ct) =>
        {
            var skill = await db.EmployeeSkills.FirstOrDefaultAsync(
                x => x.EmployeeId == id && x.SkillId == skillId, ct);
            if (skill is null)
                return Problem(StatusCodes.Status404NotFound, "SKILL_NOT_FOUND", "Khong tim thay ky nang.");

            skill.IsApproved = true;
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { employeeId = id, skillId, isApproved = true });
        })
        .RequireAuthorization("AdminOnly")
        .WithName("ApproveEmployeeSkill")
        .WithSummary("Duyet ky nang cua nhan vien");

        group.MapPost("/employees/{id:guid}/skills/{skillId:guid}/reject", async (
            Guid id, Guid skillId, OrgDbContext db, CancellationToken ct) =>
        {
            var skill = await db.EmployeeSkills.FirstOrDefaultAsync(
                x => x.EmployeeId == id && x.SkillId == skillId, ct);
            if (skill is null)
                return Problem(StatusCodes.Status404NotFound, "SKILL_NOT_FOUND", "Khong tim thay ky nang.");
            if (skill.IsApproved)
                return Problem(StatusCodes.Status409Conflict, "ALREADY_APPROVED", "Ky nang da duoc duyet.");

            db.EmployeeSkills.Remove(skill);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { employeeId = id, skillId, removed = true });
        })
        .RequireAuthorization("AdminOnly")
        .WithName("RejectEmployeeSkill")
        .WithSummary("Tu choi ky nang dang cho duyet");
    }

    private static string? ReadRole(ClaimsPrincipal principal)
        => new[] { AdminRole, ProjectManagerRole, EmployeeRole }
            .FirstOrDefault(principal.IsInRole);

    private static bool IsSelf(ClaimsPrincipal principal, Guid employeeId)
        => ReadEmployeeId(principal) == employeeId;

    private static Guid? ReadEmployeeId(ClaimsPrincipal principal)
        => Guid.TryParse(principal.FindFirstValue(EmployeeIdClaim), out var id) ? id : null;

    private static IResult Problem(int status, string title, string detail)
        => Results.Problem(statusCode: status, title: title, detail: detail);
}
