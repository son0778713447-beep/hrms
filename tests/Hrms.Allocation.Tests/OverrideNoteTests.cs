using Hrms.Modules.Allocation.Domain;
using Xunit;

namespace Hrms.Allocation.Tests;

public class OverrideNoteTests
{
    // ---------------- khong co canh bao ----------------

    [Fact]
    public void Khong_canh_bao_thi_khong_can_ly_do()
        => Assert.Null(AssignmentRules.CheckOverrideNote(null, warningFired: false));

    [Fact]
    public void Khong_canh_bao_thi_ly_do_bi_bo_qua()
        => Assert.Null(AssignmentRules.CheckOverrideNote("ly do bat ky", false));

    // ---------------- co canh bao ----------------

    [Fact]
    public void Co_canh_bao_thieu_ly_do_thi_bao_loi()
    {
        var v = AssignmentRules.CheckOverrideNote(null, true);
        Assert.NotNull(v);
        Assert.Equal("OVERRIDE_NOTE_REQUIRED", v!.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Co_canh_bao_ly_do_rong_thi_bao_loi(string note)
    {
        var v = AssignmentRules.CheckOverrideNote(note, true);
        Assert.NotNull(v);
        Assert.Equal("OVERRIDE_NOTE_REQUIRED", v!.Code);
    }

    [Fact]
    public void Co_canh_bao_ly_do_ngan_thi_bao_loi()
    {
        var v = AssignmentRules.CheckOverrideNote("ngan", true);
        Assert.NotNull(v);
        Assert.Equal("ASSIGN_INVALID_OVERRIDE_NOTE", v!.Code);
    }

    [Fact]
    public void Ly_do_toan_khoang_trang_khong_tinh_la_hop_le()
    {
        var v = AssignmentRules.CheckOverrideNote("              ", true);
        Assert.NotNull(v);
        Assert.Equal("OVERRIDE_NOTE_REQUIRED", v!.Code);
    }

    [Fact]
    public void Ly_do_du_dai_thi_qua()
        => Assert.Null(AssignmentRules.CheckOverrideNote(
            "Khach hang yeu cau giu nguoi", true));

    [Fact]
    public void Ly_do_dai_qua_gioi_han_thi_bao_loi()
    {
        var note = new string('a', AssignmentRules.MaxOverrideNoteLength + 1);

        var v = AssignmentRules.CheckOverrideNote(note, true);

        Assert.NotNull(v);
        Assert.Equal("ASSIGN_INVALID_OVERRIDE_NOTE", v!.Code);
    }

    [Fact]
    public void Ly_do_dung_gioi_han_thi_qua()
        => Assert.Null(AssignmentRules.CheckOverrideNote(
            new string('a', AssignmentRules.MaxOverrideNoteLength), true));
}