namespace Hrms.Modules.Allocation.Domain;

public sealed record OverlapViolation(
    DateOnly From, DateOnly To,
    decimal ExistingPercent, decimal AddedPercent, decimal TotalPercent);

public static class OverlapDetector
{
    // Tuần 1: kiểm theo từng phân công. Tuần 2 gộp các đoạn giao nhau
    // trước khi so ngưỡng, để không báo trùng một ngày hai lần.
    public static IReadOnlyList<OverlapViolation> FindViolations(
        IEnumerable<AllocationSlice> existing,
        AllocationSlice candidate,
        decimal limit = 100m)
    {
        var violations = new List<OverlapViolation>();

        var overlapping = existing
            .Where(a => a.IsActive
                        && a.EmployeeId == candidate.EmployeeId
                        && a.From <= candidate.To
                        && a.To >= candidate.From)
            .OrderBy(a => a.From);

        foreach (var a in overlapping)
        {
            var from = a.From > candidate.From ? a.From : candidate.From;
            var to = a.To < candidate.To ? a.To : candidate.To;
            var total = a.Percent + candidate.Percent;

            if (total > limit)
                violations.Add(new OverlapViolation(
                    from, to, a.Percent, candidate.Percent, total));
        }

        return violations;
    }
}
