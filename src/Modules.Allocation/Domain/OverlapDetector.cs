namespace Hrms.Modules.Allocation.Domain;

public sealed record OverlapViolation(
    DateOnly From, DateOnly To,
    decimal ExistingPercent, decimal AddedPercent, decimal TotalPercent);

public static class OverlapDetector
{
    /// <summary>
    /// Tim cac doan ngay ma tong ty le vuot nguong sau khi them candidate.
    /// Cac ngay vuot lien nhau duoc gop thanh mot doan, de khong bao trung
    /// mot ngay hai lan khi co nhieu phan cong cung giao.
    /// </summary>
    public static IReadOnlyList<OverlapViolation> FindViolations(
        IEnumerable<AllocationSlice> existing,
        AllocationSlice candidate,
        decimal limit = 100m)
    {
        if (candidate.From > candidate.To)
            return [];

        var others = existing
            .Where(a => a.IsActive
                        && a.EmployeeId == candidate.EmployeeId
                        && a.Id != candidate.Id
                        && a.From <= candidate.To
                        && a.To >= candidate.From)
            .ToArray();

        if (others.Length == 0)
            return [];

        var totalDaily = WorkloadCalculator.Daily(
            others.Append(candidate), candidate.From, candidate.To);

        var existingDaily = WorkloadCalculator.Daily(
            others, candidate.From, candidate.To);

        var violations = new List<OverlapViolation>();
        DateOnly? runStart = null;
        DateOnly runEnd = candidate.From;
        decimal runPeak = 0m;
        decimal runExisting = 0m;

        foreach (var day in totalDaily.Keys.OrderBy(d => d))
        {
            var total = totalDaily[day];

            if (total > limit)
            {
                if (runStart is null)
                {
                    runStart = day;
                    runPeak = total;
                    runExisting = existingDaily[day];
                }
                else
                {
                    if (total > runPeak) runPeak = total;
                    if (existingDaily[day] > runExisting)
                        runExisting = existingDaily[day];
                }

                runEnd = day;
            }
            else if (runStart is not null)
            {
                violations.Add(new OverlapViolation(
                    runStart.Value, runEnd, runExisting,
                    candidate.Percent, runPeak));
                runStart = null;
                runPeak = 0m;
                runExisting = 0m;
            }
        }

        if (runStart is not null)
            violations.Add(new OverlapViolation(
                runStart.Value, runEnd, runExisting,
                candidate.Percent, runPeak));
        return violations;
    }
}
