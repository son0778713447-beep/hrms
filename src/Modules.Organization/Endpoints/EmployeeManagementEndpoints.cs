using Hrms.Modules.Organization.Data;
using Hrms.Shared.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace Hrms.Modules.Organization.Endpoints;

public sealed record EmployeeWriteRequest(string Code, string FullName, Guid DepartmentId,
    string PositionName, DateOnly JoinedDate, bool IsActive, string? Email, string? Phone);

public static class EmployeeManagementEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/org/employees").RequireAuthorization("AdminOnly");
        group.MapPost("", (EmployeeWriteRequest request, OrgDbContext db, IAllocationChangeGuard guard, CancellationToken ct)
            => SaveAsync(null, request, db, guard, ct));
        group.MapPut("/{id:guid}", (Guid id, EmployeeWriteRequest request, OrgDbContext db,
            IAllocationChangeGuard guard, CancellationToken ct) => SaveAsync(id, request, db, guard, ct));
        group.MapGet("/{id:guid}/history", async (Guid id, OrgDbContext db, CancellationToken ct) =>
        {
            if (!await db.Employees.AnyAsync(e => e.Id == id, ct)) return Results.NotFound();
            return Results.Ok(await db.EmployeeAudits.AsNoTracking().Where(e => e.EmployeeId == id)
                .OrderBy(e => e.OccurredAt).ThenBy(e => e.Id).ToListAsync(ct));
        });
    }

    private static async Task<IResult> SaveAsync(Guid? id, EmployeeWriteRequest request,
        OrgDbContext db, IAllocationChangeGuard guard, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var code = request.Code?.Trim();
        var name = request.FullName?.Trim();
        var position = request.PositionName?.Trim();
        var email = ProfileRules.NormalizeOptional(request.Email);
        var phone = ProfileRules.NormalizeOptional(request.Phone);
        if (string.IsNullOrEmpty(code) || code.Length > 20 || string.IsNullOrEmpty(name) || name.Length > 200
            || string.IsNullOrEmpty(position) || position.Length > 120 || request.JoinedDate > today
            || request.JoinedDate == default || (email is not null && (email.Length > 200 || !ProfileRules.IsValidEmail(email)))
            || (phone is not null && !ProfileRules.IsValidPhone(phone)))
            return Results.Problem(title: "INVALID_EMPLOYEE", statusCode: 400);
        if (!await db.Departments.AnyAsync(d => d.Id == request.DepartmentId && d.IsActive, ct))
            return Results.Problem(title: "INVALID_DEPARTMENT", statusCode: 400);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (id is { } employeeId)
        {
            var resource = $"hrms:allocation:employee:{employeeId:D}";
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result=sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive',
                    @LockOwner='Transaction', @LockTimeout=15000;
                IF @result < 0 THROW 51000, 'Unable to acquire employee management lock.', 1;
                """, ct);
        }
        var employee = id is null ? new Employee { Id = Guid.NewGuid() }
            : await db.Employees.SingleOrDefaultAsync(e => e.Id == id, ct);
        if (employee is null) return Results.NotFound();
        if (await db.Employees.AnyAsync(e => e.Code == code && e.Id != employee.Id, ct))
            return Results.Problem(title: "DUPLICATE_EMPLOYEE_CODE", statusCode: 409);
        if (id is not null && !request.IsActive && await guard.HasLiveEmployeeAssignmentsAsync(employee.Id, today, ct))
            return Results.Problem(title: "LIVE_ASSIGNMENTS", detail: "Hãy xử lý phân công hiện tại/tương lai trước.", statusCode: 409);
        employee.Code = code; employee.FullName = name; employee.DepartmentId = request.DepartmentId;
        employee.PositionName = position; employee.JoinedDate = request.JoinedDate; employee.IsActive = request.IsActive;
        employee.Email = email; employee.Phone = phone;
        if (id is null) db.Employees.Add(employee);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Results.Problem(title: "DUPLICATE_EMPLOYEE_CODE", statusCode: 409);
        }
        return id is null ? Results.Created($"/api/org/employees/{employee.Id}", new { employee.Id })
            : Results.Ok(new { employee.Id });
    }
}
