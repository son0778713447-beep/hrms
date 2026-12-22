namespace Hrms.Modules.Allocation.Domain;

public static class WorkloadCalculator
{
    // Tai cao nhat theo ngay, khong cong cac phan cong khong dong thoi.
    public static decimal Total(
        IEnumerable<AllocationSlice> slices, DateOnly from, DateOnly to)
        => Peak(slices, from, to);

    public static decimal Peak(
        IEnumerable<AllocationSlice> slices, DateOnly from, DateOnly to)
        => Daily(slices, from, to).Values.DefaultIfEmpty(0m).Max();

    public static decimal Average(
        IEnumerable<AllocationSlice> slices, DateOnly from, DateOnly to)
        => Daily(slices, from, to).Values.DefaultIfEmpty(0m).Average();

    public static IReadOnlyDictionary<DateOnly, decimal> Daily(
        IEnumerable<AllocationSlice> slices, DateOnly from, DateOnly to)
    {
        var list = slices.Where(a => a.IsActive).ToArray();
        var result = new Dictionary<DateOnly, decimal>();

        for (var number = from.DayNumber; number <= to.DayNumber; number++)
        {
            var day = DateOnly.FromDayNumber(number);
            result[day] = list
                .Where(a => a.From <= day && a.To >= day)
                .Sum(a => a.Percent);
        }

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
