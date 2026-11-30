using Hrms.Modules.Organization.Data;
using Hrms.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Organization.Lookups;

public sealed class LeaveLookup(OrgDbContext db) : ILeaveLookup
{
    private const int MaxRangeDays = 366;

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<DateOnly>>>
        GetApprovedLeaveDaysAsync(
            IReadOnlyCollection<Guid> employeeIds,
            DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var result = new Dictionary<Guid, IReadOnlyList<DateOnly>>();

        if (employeeIds.Count == 0 || from > to)
            return result;

        if (to.DayNumber - from.DayNumber + 1 > MaxRangeDays)
            throw new ArgumentOutOfRangeException(
                nameof(to), "Khoang hoi toi da 366 ngay.");

        var idList = employeeIds.Distinct().ToList();

        var rows = await db.LeaveRequests
            .AsNoTracking()
            .Where(l => idList.Contains(l.EmployeeId)
                        && l.Status == "DaDuyet"
                        && l.FromDate <= to
                        && l.ToDate >= from)
            .Select(l => new { l.EmployeeId, l.FromDate, l.ToDate })
            .ToListAsync(ct);

        // Moi nhan vien deu co key, ke ca nguoi khong nghi ngay nao.
        var days = idList.ToDictionary(id => id, _ => new SortedSet<DateOnly>());

        foreach (var row in rows)
        {
            // Cat don nghi vao dung khoang hoi truoc khi trai ngay.
            var start = row.FromDate > from ? row.FromDate : from;
            var end = row.ToDate < to ? row.ToDate : to;

            for (var day = start; day <= end; day = day.AddDays(1))
                days[row.EmployeeId].Add(day);
        }

        foreach (var (id, set) in days)
            result[id] = set.ToArray();

        return result;
    }
}
