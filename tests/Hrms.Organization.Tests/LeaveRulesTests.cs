using Hrms.Modules.Organization.Services;
using Xunit;

namespace Hrms.Organization.Tests;

public class LeaveRulesTests
{
    private static readonly Guid EmpA = Guid.NewGuid();
    private static readonly Guid EmpB = Guid.NewGuid();
    private static readonly DateOnly Dec1 = new(2026, 12, 1);
    private static readonly DateOnly Dec10 = new(2026, 12, 10);
    private static readonly DateOnly Dec12 = new(2026, 12, 12);
    private static readonly DateOnly Dec20 = new(2026, 12, 20);

    private static LeaveSnapshot L(Guid id, Guid emp, DateOnly from, DateOnly to, string status)
        => new(id, emp, from, to, status);

    [Fact]
    public void ValidateRange_ngay_hop_le_tra_null()
        => Assert.Null(LeaveRules.ValidateRange(Dec10, Dec12));

    [Fact]
    public void ValidateRange_dao_ngay_tra_loi()
    {
        var e = LeaveRules.ValidateRange(Dec12, Dec10);
        Assert.NotNull(e);
        Assert.Equal("LEAVE_INVALID_RANGE", e!.Code);
        Assert.Equal(400, e.StatusCode);
    }

    [Fact]
    public void ValidateRange_qua_366_ngay_tra_loi()
    {
        var e = LeaveRules.ValidateRange(new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 2));
        Assert.NotNull(e);
        Assert.Equal("LEAVE_RANGE_TOO_LONG", e!.Code);
    }

    [Fact]
    public void ValidateRange_dung_366_ngay_hop_le()
        => Assert.Null(LeaveRules.ValidateRange(new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1)));

    [Theory]
    [InlineData("ChoDuyet", true)]
    [InlineData("DaDuyet", true)]
    [InlineData("TuChoi", true)]
    [InlineData("NghiViec", false)]
    [InlineData(null, false)]
    public void ValidateStatus_theo_tap_hop_le(string? status, bool ok)
        => Assert.Equal(ok, LeaveRules.ValidateStatus(status) is null);

    [Fact]
    public void CheckOverlap_trung_don_cho_duyet_bi_chan()
    {
        var existing = new[] { L(Guid.NewGuid(), EmpA, Dec10, Dec12, LeaveRules.Pending) };
        var e = LeaveRules.CheckOverlap(null, EmpA, Dec12, Dec20, existing);
        Assert.NotNull(e);
        Assert.Equal("LEAVE_OVERLAP", e!.Code);
        Assert.Equal(409, e.StatusCode);
    }

    [Fact]
    public void CheckOverlap_trung_don_da_duyet_bi_chan()
    {
        var existing = new[] { L(Guid.NewGuid(), EmpA, Dec10, Dec12, LeaveRules.Approved) };
        Assert.NotNull(LeaveRules.CheckOverlap(null, EmpA, Dec1, Dec10, existing));
    }

    [Fact]
    public void CheckOverlap_don_tu_choi_khong_chan()
    {
        var existing = new[] { L(Guid.NewGuid(), EmpA, Dec10, Dec12, LeaveRules.Rejected) };
        Assert.Null(LeaveRules.CheckOverlap(null, EmpA, Dec10, Dec12, existing));
    }

    [Fact]
    public void CheckOverlap_khac_nhan_vien_khong_chan()
    {
        var existing = new[] { L(Guid.NewGuid(), EmpA, Dec10, Dec12, LeaveRules.Pending) };
        Assert.Null(LeaveRules.CheckOverlap(null, EmpB, Dec10, Dec12, existing));
    }

    [Fact]
    public void CheckOverlap_bo_qua_chinh_don_dang_sua()
    {
        var id = Guid.NewGuid();
        var existing = new[] { L(id, EmpA, Dec10, Dec12, LeaveRules.Pending) };
        Assert.Null(LeaveRules.CheckOverlap(id, EmpA, Dec10, Dec12, existing));
    }

    [Fact]
    public void CheckEmployeeEdit_chi_don_cho_duyet_moi_sua_hoac_huy()
    {
        Assert.Null(LeaveRules.CheckEmployeeEdit(LeaveRules.Pending));
        Assert.Equal("LEAVE_NOT_PENDING", LeaveRules.CheckEmployeeEdit(LeaveRules.Approved)!.Code);
        Assert.Equal("LEAVE_NOT_PENDING", LeaveRules.CheckEmployeeEdit(LeaveRules.Rejected)!.Code);
    }

    [Fact]
    public void CheckDecision_chi_don_cho_duyet_moi_duyet()
    {
        var pending = L(Guid.NewGuid(), EmpA, Dec10, Dec12, LeaveRules.Pending);
        var approved = L(Guid.NewGuid(), EmpA, Dec10, Dec12, LeaveRules.Approved);
        Assert.Null(LeaveRules.CheckDecision(pending));
        Assert.Equal("LEAVE_NOT_PENDING", LeaveRules.CheckDecision(approved)!.Code);
    }

    [Fact]
    public void CheckEmployeeActive_nhan_vien_con_hoat_dong_tra_null()
        => Assert.Null(LeaveRules.CheckEmployeeActive(true));

    [Fact]
    public void CheckEmployeeActive_nhan_vien_ngung_hoat_dong_tra_loi_409()
    {
        var e = LeaveRules.CheckEmployeeActive(false);
        Assert.Equal("EMPLOYEE_INACTIVE", e!.Code);
        Assert.Equal("Nhan vien da ngung hoat dong, khong the tao, sua hay duyet don nghi phep.", e.Message);
        Assert.Equal(409, e.StatusCode);
    }
}
