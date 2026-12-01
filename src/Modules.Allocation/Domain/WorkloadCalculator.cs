namespace Hrms.Modules.Allocation.Domain;

public static class WorkloadCalculator
{
    // Khong nhan theo so ngay: 60% trong 2 tuan van la 60%.
    public static decimal Total(
        IEnumerable<AllocationSlice> slices, DateOnly from, DateOnly to)
        => slices
            .Where(a => a.IsActive && a.From <= to && a.To >= from)
            .Sum(a => a.Percent);

    public static IReadOnlyDictionary<DateOnly, decimal> Daily(
        IEnumerable<AllocationSlice> slices, DateOnly from, DateOnly to)
    {
        var list = slices.Where(a => a.IsActive).ToArray();
        var result = new Dictionary<DateOnly, decimal>();

        for (var day = from; day <= to; day = day.AddDays(1))
            result[day] = list
                .Where(a => a.From <= day && a.To >= day)
                .Sum(a => a.Percent);

        return result;
    }

    public static IReadOnlyList<DateOnly> DaysOverLimit(
        IEnumerable<AllocationSlice> slices, DateOnly from, DateOnly to,
        decimal limit = 100m)
        => Daily(slices, from, to)
            .Where(kv => kv.Value > limit)
            .Select(kv => kv.Key)
            .OrderBy(d => d)
            .ToArray();
}
