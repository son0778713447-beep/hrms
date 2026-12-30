using Hrms.Modules.Organization.Data;
using Hrms.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Organization.Lookups;

public sealed class SkillLookup(OrgDbContext db) : IEmployeeSkillLookup
{
    public async Task<IReadOnlyList<EmployeeSkillSnapshot>> GetSkillsAsync(
        Guid employeeId, CancellationToken ct = default)
        => await db.EmployeeSkills
            .AsNoTracking()
            .Where(s => s.EmployeeId == employeeId && s.IsApproved)
            .OrderByDescending(s => s.Level)
            .ThenByDescending(s => s.Years)
            .Select(s => new EmployeeSkillSnapshot(
                s.SkillId,
                s.Skill.Name,
                s.Level,
                s.Years))
            .ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<EmployeeSkillSnapshot>>> GetSkillsAsync(
        IReadOnlyCollection<Guid> employeeIds, CancellationToken ct = default)
    {
        var result = new Dictionary<Guid, IReadOnlyList<EmployeeSkillSnapshot>>();
        if (employeeIds.Count == 0) return result;

        // Distinct + List<Guid> de EF dich duoc Contains thanh IN (...).
        var ids = employeeIds.Distinct().ToList();

        // Luon co key cho moi id, ke ca id khong ton tai / khong co ky nang.
        foreach (var id in ids)
            result[id] = [];

        // Mot query duy nhat cho ca danh sach.
        var rows = await db.EmployeeSkills
            .AsNoTracking()
            .Where(s => ids.Contains(s.EmployeeId) && s.IsApproved)
            .OrderByDescending(s => s.Level)
            .ThenByDescending(s => s.Years)
            .Select(s => new
            {
                s.EmployeeId,
                s.SkillId,
                SkillName = s.Skill.Name,
                s.Level,
                s.Years
            })
            .ToListAsync(ct);

        // GroupBy giu thu tu xuat hien -> moi nhom van sap Level, Years giam dan.
        foreach (var group in rows.GroupBy(r => r.EmployeeId))
        {
            result[group.Key] = group
                .Select(r => new EmployeeSkillSnapshot(r.SkillId, r.SkillName, r.Level, r.Years))
                .ToList();
        }

        return result;
    }
}