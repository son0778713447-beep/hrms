using Hrms.Modules.Organization.Data;
using Hrms.Shared.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Hrms.Shared.Authorization;
using System.Security.Claims;

namespace Hrms.Modules.Organization.Endpoints;

public static class OrgEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        // Ca nhom doi dang nhap. Route nao can mo cong khai thi phai goi AllowAnonymous.
        var g = app.MapGroup("/api/org").WithTags("Organization")
            .RequireAuthorization("AnyRole");

        g.MapGet("/employees", async (OrgDbContext db, ClaimsPrincipal user,
            WorkforceAccess access, CancellationToken ct) =>
        {
            if (!user.IsInRole("Admin") && WorkforceAccess.EmployeeId(user) is null)
                return Results.Problem(title: "EMPLOYEE_NOT_LINKED", statusCode: 403);
            var ids = await access.EmployeeIdsAsync(user, ct);
            return Results.Ok(await db.Employees
                    .AsNoTracking()
                    .Where(e => ids == null || ids.Contains(e.Id))
                    .OrderBy(e => e.Code)
                    .Select(e => new
                    {
                        e.Id,
                        e.Code,
                        e.FullName,
                        DepartmentName = e.Department.Name,
                        e.PositionName,
                        e.IsActive,
                        e.JoinedDate
                    })
                    .ToListAsync(ct));
        })
            .WithName("ListEmployees")
            .WithSummary("Danh sach nhan vien");

        g.MapGet("/departments", async (OrgDbContext db, CancellationToken ct) =>
                await db.Departments
                    .AsNoTracking()
                    .Where(d => d.IsActive)
                    .OrderBy(d => d.Name)
                    .Select(d => new { d.Id, d.Code, d.Name })
                    .ToListAsync(ct))
            .WithName("ListDepartments")
            .WithSummary("Danh sach phong ban dang hoat dong");

        g.MapGet("/employees/{id:guid}", async (
                Guid id, IEmployeeLookup lookup, ClaimsPrincipal user, WorkforceAccess access, CancellationToken ct) =>
        {
            if (!await access.CanReadEmployeeAsync(user, id, ct)) return Results.StatusCode(403);
            var e = await lookup.GetAsync(id, ct);
            return e is null ? Results.NotFound() : Results.Ok(e);
        })
            .WithName("GetEmployee")
            .WithSummary("Mot nhan vien theo id");

        g.MapGet("/employees/{id:guid}/skills", async (
                Guid id, IEmployeeSkillLookup lookup, IEmployeeLookup employees,
                ClaimsPrincipal user, WorkforceAccess access, CancellationToken ct) =>
        {
            if (!await access.CanReadEmployeeAsync(user, id, ct)) return Results.StatusCode(403);
            if (await employees.GetAsync(id, ct) is null) return Results.NotFound();
            return Results.Ok(await lookup.GetSkillsAsync(id, ct));
        })
            .WithName("GetEmployeeSkills")
            .WithSummary("Ky nang da duyet cua mot nhan vien");

        g.MapGet("/leave-days", async (
                string ids, DateOnly from, DateOnly to,
                 ILeaveLookup lookup, ClaimsPrincipal user, WorkforceAccess access, CancellationToken ct) =>
        {
            var parsed = new List<Guid>();
            foreach (var s in ids.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                if (!Guid.TryParse(s, out var g))
                    return Results.Problem(title: "INVALID_IDS",
                        detail: "Tham so ids phai la danh sach Guid.",
                        statusCode: StatusCodes.Status400BadRequest);
                parsed.Add(g);
            }

            var visible = await access.EmployeeIdsAsync(user, ct);
            if (visible is not null && parsed.Any(id => !visible.Contains(id)))
                return Results.StatusCode(403);

            // Hop dong: from > to tra dictionary rong, khong nem loi.
            if (from > to)
                return Results.Ok(new Dictionary<Guid, IReadOnlyList<DateOnly>>());

            // Lookup nem khi qua 366 ngay; endpoint phai tra 400 truoc khi goi.
            if (to.DayNumber - from.DayNumber + 1 > 366)
                return Results.Problem(title: "RANGE_TOO_LONG",
                    detail: "Khoang hoi toi da 366 ngay.",
                    statusCode: StatusCodes.Status400BadRequest);

            return Results.Ok(await lookup.GetApprovedLeaveDaysAsync(
                parsed, from, to, ct));
        })
            .WithName("GetLeaveDays")
            .WithSummary("Cac ngay nghi da duyet theo nhan vien")
            // Chat hon policy cua nhom: nhan vien khong duoc xem nghi cua nguoi khac.
            .RequireAuthorization("ManagerOrAdmin");
    }
}
