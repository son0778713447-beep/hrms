using Hrms.Modules.Organization.Data;
using Hrms.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Organization.Lookups;

public sealed class EmployeeLookup(OrgDbContext db) : IEmployeeLookup
{
    public async Task<EmployeeSnapshot?> GetAsync(
        Guid id, CancellationToken ct = default)
        => await db.Employees
            .AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EmployeeSnapshot(
                e.Id,
                e.Code,
                e.FullName,
                e.DepartmentId,
                e.Department.Name,
                e.PositionName,
                e.IsActive,
                e.JoinedDate))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<EmployeeSnapshot>> GetManyAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0)
            return [];

        // EF dich duoc Contains tren List<Guid> thanh menh de IN (...).
        // Tren IReadOnlyCollection thi khong, nen phai doi sang List truoc.
        var idList = ids.Distinct().ToList();

        return await db.Employees
            .AsNoTracking()
            .Where(e => idList.Contains(e.Id))
            .Select(e => new EmployeeSnapshot(
                e.Id,
                e.Code,
                e.FullName,
                e.DepartmentId,
                e.Department.Name,
                e.PositionName,
                e.IsActive,
                e.JoinedDate))
            .ToListAsync(ct);
    }
    // Code la chuoi nen NV0010 dung truoc NV002; du lieu mau it nen chap nhan.
    public async Task<IReadOnlyList<EmployeeSnapshot>> GetActiveAsync(
        CancellationToken ct = default)
        => await db.Employees
            .AsNoTracking()
            .Where(e => e.IsActive)
            .OrderBy(e => e.Code)
            .Select(e => new EmployeeSnapshot(
                e.Id, e.Code, e.FullName, e.DepartmentId,
                e.Department.Name, e.PositionName, e.IsActive, e.JoinedDate))
            .ToListAsync(ct);
}
