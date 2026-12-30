using Hrms.Modules.Allocation.Domain;
using Xunit;

namespace Hrms.Allocation.Tests;

public class WorkloadCalculatorTests
{
    [Fact]
    public void Average_includes_idle_days()
    {
        var slices = new[] { Slice(60, "2026-03-01", "2026-03-02") };
        Assert.Equal(30m, WorkloadCalculator.Average(slices,
            new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 4)));
    }

    [Fact]
    public void Empty_range_is_zero()
    {
        var slices = new[] { Slice(60, "2026-03-01", "2026-03-31") };
        Assert.Equal(0m, WorkloadCalculator.Total(slices,
            new DateOnly(2026, 3, 2), new DateOnly(2026, 3, 1)));
        Assert.Equal(0m, WorkloadCalculator.Average(slices,
            new DateOnly(2026, 3, 2), new DateOnly(2026, 3, 1)));
    }

    [Fact]
    public void Cancelled_does_not_contribute_to_peak()
    {
        var slices = new[] { Slice(100, "2026-03-01", "2026-03-31", false) };
        Assert.Equal(0m, WorkloadCalculator.Peak(slices,
            new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31)));
    }

    [Fact]
    public void Total_disjoint_assignments_is_60_not_120()
    {
        var slices = new[]
        {
            Slice(60, "2026-03-01", "2026-03-15"),
            Slice(60, "2026-03-16", "2026-03-31"),
        };
        Assert.Equal(60m, WorkloadCalculator.Total(slices,
            new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31)));
    }

    private static AllocationSlice Slice(
        decimal pct, string from, string to, bool active = true)
        => new(Guid.NewGuid(), Guid.Empty, Guid.Empty, pct,
               DateOnly.Parse(from), DateOnly.Parse(to), active);

    [Fact]
    public void Total_chi_tinh_phan_cong_hoat_dong_va_giao_khoang()
    {
        var slices = new[]
        {
            Slice(40, "2026-03-01", "2026-04-30"),
            Slice(30, "2026-03-15", "2026-05-15"),
            Slice(50, "2026-06-01", "2026-06-30"),
            Slice(20, "2026-03-01", "2026-04-30", active: false),
        };

        Assert.Equal(70m, WorkloadCalculator.Total(
            slices, new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 30)));
        Assert.Equal(30m, WorkloadCalculator.Total(
            slices, new DateOnly(2026, 5, 10), new DateOnly(2026, 5, 10)));
        Assert.Equal(0m, WorkloadCalculator.Total(
            slices, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)));
    }

    [Fact]
    public void Daily_cong_don_theo_tung_ngay()
    {
        var slices = new[]
        {
            Slice(40, "2026-03-01", "2026-03-03"),
            Slice(30, "2026-03-02", "2026-03-02"),
        };

        var daily = WorkloadCalculator.Daily(
            slices, new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 3));

        Assert.Equal(40m, daily[new DateOnly(2026, 3, 1)]);
        Assert.Equal(70m, daily[new DateOnly(2026, 3, 2)]);
        Assert.Equal(40m, daily[new DateOnly(2026, 3, 3)]);
    }

    [Fact]
    public void DaysOverLimit_tra_dung_ngay_vuot()
    {
        var slices = new[]
        {
            Slice(60, "2026-03-01", "2026-03-05"),
            Slice(50, "2026-03-04", "2026-03-05"),
        };

        var days = WorkloadCalculator.DaysOverLimit(
            slices, new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 5));

        Assert.Equal(
            new[] { new DateOnly(2026, 3, 4), new DateOnly(2026, 3, 5) },
            days);
    }

    [Fact]
    public void FindViolations_chi_bao_khi_vuot_nguong()
    {
        var existing = new[] { Slice(50, "2026-03-01", "2026-03-31") };

        var ok = new AllocationSlice(
            Guid.NewGuid(), Guid.Empty, Guid.Empty, 40m,
            new DateOnly(2026, 3, 10), new DateOnly(2026, 3, 20), true);

        var bad = ok with { Percent = 60m };

        Assert.Empty(OverlapDetector.FindViolations(existing, ok));

        var violations = OverlapDetector.FindViolations(existing, bad);
        Assert.Single(violations);
        Assert.Equal(110m, violations[0].TotalPercent);
    }
}
