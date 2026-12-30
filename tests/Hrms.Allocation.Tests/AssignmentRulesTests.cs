using Hrms.Modules.Allocation.Domain;
using Xunit;

namespace Hrms.Allocation.Tests;

public class AssignmentRulesTests
{
    private static readonly Guid Emp = Guid.Parse("22222222-2222-2222-2222-222222222201");
    private static readonly Guid Proj = Guid.Parse("55555555-5555-5555-5555-555555555501");

    private static AllocationSlice Slice(
        decimal pct, string from, string to, Guid? project = null, Guid? id = null)
        => new(id ?? Guid.NewGuid(), Emp, project ?? Proj, pct,
               DateOnly.Parse(from), DateOnly.Parse(to), true);

    // ---------------- BR-02 ----------------

    [Theory]
    [InlineData(5)]
    [InlineData(40)]
    [InlineData(100)]
    public void BR02_ty_le_hop_le_khong_bao_loi(decimal pct)
        => Assert.Null(AssignmentRules.CheckPercent(pct));

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(105)]
    [InlineData(-5)]
    public void BR02_ty_le_ngoai_khoang_bao_loi(decimal pct)
    {
        var v = AssignmentRules.CheckPercent(pct);
        Assert.NotNull(v);
        Assert.Equal("ASSIGN_PERCENT_INVALID", v.Code);
    }

    [Fact]
    public void BR02_ty_le_khong_phai_boi_so_cua_5_bao_loi()
    {
        var v = AssignmentRules.CheckPercent(42m);
        Assert.NotNull(v);
        Assert.Equal("ASSIGN_PERCENT_INVALID", v.Code);
    }

    // ---------------- BR-03 ----------------

    [Fact]
    public void BR03_ngay_bat_dau_truoc_ngay_ket_thuc_hop_le()
        => Assert.Null(AssignmentRules.CheckRange(
            new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)));

    [Fact]
    public void BR03_hai_ngay_bang_nhau_bao_loi()
    {
        var v = AssignmentRules.CheckRange(
            new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 31));
        Assert.NotNull(v);
        Assert.Equal("ASSIGN_INVALID_RANGE", v.Code);
    }

    [Fact]
    public void BR03_ngay_bat_dau_sau_ngay_ket_thuc_bao_loi()
    {
        var v = AssignmentRules.CheckRange(
            new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 1));
        Assert.NotNull(v);
        Assert.Equal("ASSIGN_INVALID_RANGE", v.Code);
    }

    // ---------------- BR-07 ----------------

    [Fact]
    public void BR07_cung_du_an_giao_khoang_bao_loi()
    {
        var existing = new[] { Slice(40, "2026-12-01", "2026-12-31") };
        var candidate = Slice(30, "2026-12-15", "2027-01-15");

        var v = AssignmentRules.CheckDuplicate(existing, candidate);
        Assert.NotNull(v);
        Assert.Equal("ASSIGN_DUPLICATE", v.Code);
    }

    [Fact]
    public void BR07_cung_du_an_khong_giao_khoang_khong_bao_loi()
    {
        var existing = new[] { Slice(40, "2026-12-01", "2026-12-31") };
        var candidate = Slice(30, "2027-01-01", "2027-01-31");

        Assert.Null(AssignmentRules.CheckDuplicate(existing, candidate));
    }

    [Fact]
    public void BR07_khac_du_an_giao_khoang_khong_bao_loi()
    {
        var other = Guid.Parse("55555555-5555-5555-5555-555555555502");
        var existing = new[] { Slice(40, "2026-12-01", "2026-12-31") };
        var candidate = Slice(30, "2026-12-15", "2026-12-20", project: other);

        Assert.Null(AssignmentRules.CheckDuplicate(existing, candidate));
    }

    // ---------------- BR-01 / BR-10 ----------------

    [Fact]
    public void BR01_tong_vuot_100_bao_loi()
    {
        var existing = new[] { Slice(60, "2026-12-01", "2026-12-31") };
        var candidate = Slice(50, "2026-12-05", "2026-12-20");

        var v = AssignmentRules.CheckOverload(existing, candidate);
        Assert.NotNull(v);
        Assert.Equal("ALLOC_OVERLOAD", v.Code);
    }

    [Fact]
    public void BR01_tong_dung_100_khong_bao_loi()
    {
        var existing = new[] { Slice(60, "2026-12-01", "2026-12-31") };
        var candidate = Slice(40, "2026-12-05", "2026-12-20");

        Assert.Null(AssignmentRules.CheckOverload(existing, candidate));
    }

    [Fact]
    public void BR10_ba_phan_cong_cong_lai_vuot_du_moi_cap_deu_duoi_100()
    {
        // Day la ca ma ban tuan 1 bo sot: 50 + 50 + 30 = 130,
        // nhung tung cap chi 80, 80, 100.
        var existing = new[]
        {
            Slice(50, "2026-12-01", "2026-12-31"),
            Slice(50, "2026-12-01", "2026-12-31"),
        };
        var candidate = Slice(30, "2026-12-10", "2026-12-20");

        var v = AssignmentRules.CheckOverload(existing, candidate);
        Assert.NotNull(v);
        Assert.Equal("ALLOC_OVERLOAD", v.Code);
    }

    // ---------------- BR-09 ----------------

    [Fact]
    public void BR09_cap_nhat_chinh_minh_khong_tu_bao_xung_dot()
    {
        var id = Guid.NewGuid();
        var self = Slice(60, "2026-12-01", "2026-12-31", id: id);
        var other = Slice(30, "2026-12-01", "2026-12-31");

        // Cap nhat chinh ban ghi self len 70%: tong that = 70 + 30 = 100.
        var updated = Slice(70, "2026-12-01", "2026-12-31", id: id);

        Assert.Null(AssignmentRules.CheckOverload([self, other], updated));
    }
}
