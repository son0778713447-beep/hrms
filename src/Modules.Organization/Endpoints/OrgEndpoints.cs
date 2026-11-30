using Hrms.Modules.Organization.Data;
using Hrms.Shared.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Organization.Endpoints;

public static class OrgEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/org").WithTags("Organization");

        g.MapGet("/employees", async (OrgDbContext db, CancellationToken ct) =>
                await db.Employees
                    .AsNoTracking()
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
                    .ToListAsync(ct))
            .WithName("ListEmployees")
            .WithSummary("Danh sach nhan vien");

        g.MapGet("/employees/{id:guid}", async (
                Guid id, IEmployeeLookup lookup, CancellationToken ct) =>
        {
            var e = await lookup.GetAsync(id, ct);
            return e is null ? Results.NotFound() : Results.Ok(e);
        })
            .WithName("GetEmployee")
            .WithSummary("Mot nhan vien theo id");

        g.MapGet("/employees/{id:guid}/skills", async (
                Guid id, IEmployeeSkillLookup lookup, CancellationToken ct) =>
                Results.Ok(await lookup.GetSkillsAsync(id, ct)))
            .WithName("GetEmployeeSkills")
            .WithSummary("Ky nang da duyet cua mot nhan vien");

        g.MapGet("/leave-days", async (
                string ids, DateOnly from, DateOnly to,
                ILeaveLookup lookup, CancellationToken ct) =>
        {
            var parsed = ids.Split(',', StringSplitOptions.RemoveEmptyEntries)
                            .Select(Guid.Parse)
                            .ToList();
            return Results.Ok(await lookup.GetApprovedLeaveDaysAsync(
                parsed, from, to, ct));
        })
            .WithName("GetLeaveDays")
            .WithSummary("Cac ngay nghi da duyet theo nhan vien");
    }
}
