using Hrms.Modules.Allocation.Domain;
using Xunit;

namespace Hrms.Allocation.Tests;

public class OverrideStampTests
{
    private static readonly Guid Actor =
        Guid.Parse("33333333-3333-3333-3333-333333333301");

    private static readonly DateTimeOffset Now =
        new(2026, 12, 7, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Khong_co_canh_bao_thi_khong_ghi_gi()
        => Assert.Null(AssignmentRules.ResolveOverride(false, null, Actor, Now));

    [Fact]
    public void Co_canh_bao_thi_ghi_ly_do_da_cat_khoang_trang()
    {
        var s = AssignmentRules.ResolveOverride(
            true, "  da bao truong phong  ", Actor, Now);

        Assert.NotNull(s);
        Assert.Equal("da bao truong phong", s!.Note);
    }

    [Fact]
    public void Co_canh_bao_thi_ghi_nguoi_xac_nhan()
    {
        var s = AssignmentRules.ResolveOverride(
            true, "da bao truong phong", Actor, Now);

        Assert.NotNull(s);
        Assert.Equal(Actor, s!.By);
    }

    [Fact]
    public void Co_canh_bao_thi_ghi_thoi_diem()
    {
        var s = AssignmentRules.ResolveOverride(
            true, "da bao truong phong", Actor, Now);

        Assert.NotNull(s);
        Assert.Equal(Now, s!.At);
    }

    [Fact]
    public void Thoi_diem_luon_ghi_theo_gio_utc()
    {
        var s = AssignmentRules.ResolveOverride(
            true, "da bao truong phong", Actor, DateTimeOffset.Now);

        Assert.NotNull(s);
        Assert.Equal(TimeSpan.Zero, s!.At.Offset);
    }

    [Fact]
    public void Thieu_ma_nguoi_xac_nhan_thi_nem_loi()
        => Assert.Throws<ArgumentException>(() => AssignmentRules.ResolveOverride(
            true, "da bao truong phong", Guid.Empty, Now));
}
