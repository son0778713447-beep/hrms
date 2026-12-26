using Hrms.Modules.Identity.Services;
using Xunit;

namespace Hrms.Identity.Tests;

public class UserAdminRulesTests
{
    private static readonly Guid Actor = Guid.NewGuid();
    private static readonly Guid Other = Guid.NewGuid();
    private static readonly Guid Staff = Guid.NewGuid();

    private static UserSnapshot U(Guid id, bool active = true, bool admin = false)
        => new(id, active, admin, Guid.NewGuid());

    private static UserSnapshot Unlinked(Guid id, bool active = true, bool admin = false)
        => new(id, active, admin, null);

    [Fact]
    public void ValidRoles_chi_gom_ba_vai_tro()
        => Assert.Equal(
            ["Admin", "ProjectManager", "Employee"], UserAdminRules.ValidRoles);

    [Theory]
    [InlineData("")]
    [InlineData("admin")]
    [InlineData("Boss")]
    public void ChangeRole_vai_tro_khong_hop_le(string role)
    {
        var e = UserAdminRules.CheckChangeRole(Actor, Staff, role,
            [U(Actor, admin: true), U(Staff)]);
        Assert.NotNull(e);
        Assert.Equal("INVALID_ROLE", e.Code);
        Assert.Equal(400, e.StatusCode);
    }

    [Fact]
    public void ChangeRole_khong_tim_thay_nguoi_dung()
    {
        var e = UserAdminRules.CheckChangeRole(Actor, Guid.NewGuid(), "Employee",
            [U(Actor, admin: true)]);
        Assert.NotNull(e);
        Assert.Equal("USER_NOT_FOUND", e.Code);
        Assert.Equal(404, e.StatusCode);
    }

    [Fact]
    public void ChangeRole_tu_ha_quyen_bi_chan()
    {
        var e = UserAdminRules.CheckChangeRole(Actor, Actor, "Employee",
            [U(Actor, admin: true), U(Other, admin: true)]);
        Assert.NotNull(e);
        Assert.Equal("CANNOT_DEMOTE_SELF", e.Code);
        Assert.Equal(409, e.StatusCode);
    }

    [Fact]
    public void ChangeRole_tu_giu_Admin_khong_loi()
    {
        var e = UserAdminRules.CheckChangeRole(Actor, Actor, "Admin",
            [U(Actor, admin: true)]);
        Assert.Null(e);
    }

    [Fact]
    public void ChangeRole_ha_quyen_Admin_cuoi_cung_bi_chan()
    {
        var e = UserAdminRules.CheckChangeRole(Actor, Other, "Employee",
            [U(Other, admin: true), U(Staff)]);
        Assert.NotNull(e);
        Assert.Equal("LAST_ADMIN", e.Code);
        Assert.Equal(409, e.StatusCode);
    }

    [Fact]
    public void ChangeRole_ha_quyen_Admin_khac_khi_con_Admin_hoat_dong()
    {
        var e = UserAdminRules.CheckChangeRole(Actor, Other, "Employee",
            [U(Actor, admin: true), U(Other, admin: true)]);
        Assert.Null(e);
    }

    [Fact]
    public void ChangeRole_Admin_con_lai_da_khoa_thi_khong_tinh()
    {
        var e = UserAdminRules.CheckChangeRole(Actor, Other, "Employee",
            [U(Actor, active: false, admin: true), U(Other, admin: true)]);
        Assert.NotNull(e);
        Assert.Equal("LAST_ADMIN", e.Code);
    }

    [Fact]
    public void ChangeRole_Employee_len_ProjectManager_thanh_cong()
    {
        var e = UserAdminRules.CheckChangeRole(Actor, Staff, "ProjectManager",
            [U(Actor, admin: true), U(Staff)]);
        Assert.Null(e);
    }

    [Fact]
    public void Lock_tu_khoa_bi_chan()
    {
        var e = UserAdminRules.CheckLock(Actor, Actor,
            [U(Actor, admin: true), U(Other, admin: true)]);
        Assert.NotNull(e);
        Assert.Equal("CANNOT_LOCK_SELF", e.Code);
        Assert.Equal(409, e.StatusCode);
    }

    [Fact]
    public void Lock_Admin_cuoi_cung_bi_chan()
    {
        var e = UserAdminRules.CheckLock(Actor, Other,
            [U(Other, admin: true), U(Staff)]);
        Assert.NotNull(e);
        Assert.Equal("LAST_ADMIN", e.Code);
    }

    [Fact]
    public void Lock_nguoi_thuong_thanh_cong()
    {
        var e = UserAdminRules.CheckLock(Actor, Staff,
            [U(Actor, admin: true), U(Staff)]);
        Assert.Null(e);
    }

    [Fact]
    public void Lock_khong_tim_thay()
    {
        var e = UserAdminRules.CheckLock(Actor, Guid.NewGuid(), [U(Actor, admin: true)]);
        Assert.NotNull(e);
        Assert.Equal("USER_NOT_FOUND", e.Code);
        Assert.Equal(404, e.StatusCode);
    }

    [Fact]
    public void Unlock_khong_tim_thay()
    {
        var e = UserAdminRules.CheckUnlock(Guid.NewGuid(), [U(Actor, admin: true)]);
        Assert.NotNull(e);
        Assert.Equal("USER_NOT_FOUND", e.Code);
    }

    [Fact]
    public void Unlock_thanh_cong()
    {
        var e = UserAdminRules.CheckUnlock(Staff, [U(Staff, active: false)]);
        Assert.Null(e);
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("ProjectManager")]
    [InlineData("Employee")]
    public void CheckCreate_hop_le_tra_null(string role)
        => Assert.Null(UserAdminRules.CheckCreate(role, "Hrms@2026"));

    [Fact]
    public void ResolveRole_mac_dinh_la_Employee()
        => Assert.Equal("Employee", UserAdminRules.ResolveRole(null));

    [Fact]
    public void ResolvePassword_mac_dinh_la_Hrms2026()
        => Assert.Equal("Hrms@2026", UserAdminRules.ResolvePassword("  "));

    [Theory]
    [InlineData("")]
    [InlineData("Sh0rt!")]
    [InlineData("alllowercase1!")]
    [InlineData("NoSpecial123")]
    public void CheckCreate_mat_khau_yeu_bi_chan(string password)
    {
        var e = UserAdminRules.CheckCreate("Employee", password);
        Assert.NotNull(e);
        Assert.Equal("WEAK_PASSWORD", e!.Code);
    }

    [Fact]
    public void CheckCreate_vai_tro_la_bi_chan()
    {
        var e = UserAdminRules.CheckCreate("SuperAdmin", "Hrms@2026");
        Assert.Equal("INVALID_ROLE", e!.Code);
    }

    [Fact]
    public void CheckResetPassword_tai_khoan_khong_ton_tai_tra_404()
        => Assert.Equal(404, UserAdminRules.CheckResetPassword(Other, "Hrms@2026", [U(Staff)])!.StatusCode);

    [Fact]
    public void CheckResetPassword_hop_le_tra_null()
        => Assert.Null(UserAdminRules.CheckResetPassword(Staff, "Hrms@2026", [U(Staff)]));

    [Fact]
    public void CheckDelete_tu_xoa_bi_chan()
    {
        var e = UserAdminRules.CheckDelete(Actor, Actor, [U(Actor, admin: true), U(Other, admin: true)]);
        Assert.Equal("CANNOT_DELETE_SELF", e!.Code);
    }

    [Fact]
    public void CheckDelete_admin_da_khoa_hop_le_tra_null()
        => Assert.Null(UserAdminRules.CheckDelete(Actor, Staff, [U(Actor, admin: true), U(Staff, admin: true, active: false)]));

    [Fact]
    public void CheckDelete_nhan_vien_hop_le_tra_null()
        => Assert.Null(UserAdminRules.CheckDelete(Actor, Staff, [U(Actor, admin: true), U(Staff)]));

    [Fact]
    public void CheckEmployeeLink_thieu_ho_so_tra_loi_400()
    {
        var missing = UserAdminRules.CheckEmployeeLink(null);
        Assert.Equal("EMPLOYEE_REQUIRED", missing!.Code);
        Assert.Equal(400, missing.StatusCode);

        var empty = UserAdminRules.CheckEmployeeLink(Guid.Empty);
        Assert.Equal("EMPLOYEE_REQUIRED", empty!.Code);
    }

    [Fact]
    public void CheckEmployeeLink_co_ho_so_hop_le_tra_null()
        => Assert.Null(UserAdminRules.CheckEmployeeLink(Guid.NewGuid()));

    [Theory]
    [InlineData("Employee")]
    [InlineData("ProjectManager")]
    public void ChangeRole_tai_khoan_chua_gan_ho_so_bi_chan(string role)
    {
        var e = UserAdminRules.CheckChangeRole(Actor, Staff, role,
            [U(Actor, admin: true), Unlinked(Staff)]);
        Assert.Equal("EMPLOYEE_REQUIRED", e!.Code);
        Assert.Equal(409, e.StatusCode);
    }

    [Fact]
    public void ChangeRole_tai_khoan_chua_gan_ho_so_lam_Admin_duoc()
        => Assert.Null(UserAdminRules.CheckChangeRole(Actor, Staff, "Admin",
            [U(Actor, admin: true), Unlinked(Staff)]));

    [Fact]
    public void ChangeRole_tai_khoan_da_gan_ho_so_hop_le()
        => Assert.Null(UserAdminRules.CheckChangeRole(Actor, Staff, "ProjectManager",
            [U(Actor, admin: true), U(Staff)]));

    [Fact]
    public void CheckLinkEmployee_khong_tim_thay_tai_khoan()
    {
        var e = UserAdminRules.CheckLinkEmployee(Guid.NewGuid(), Guid.NewGuid(), [U(Actor, admin: true)]);
        Assert.Equal("USER_NOT_FOUND", e!.Code);
        Assert.Equal(404, e.StatusCode);
    }

    [Fact]
    public void CheckLinkEmployee_thieu_ho_so_bi_chan()
    {
        var e = UserAdminRules.CheckLinkEmployee(Staff, null, [U(Actor, admin: true), Unlinked(Staff)]);
        Assert.Equal("EMPLOYEE_REQUIRED", e!.Code);
        Assert.Equal(400, e.StatusCode);
    }

    [Fact]
    public void CheckLinkEmployee_ho_so_hop_le_tra_null()
        => Assert.Null(UserAdminRules.CheckLinkEmployee(Staff, Guid.NewGuid(),
            [U(Actor, admin: true), Unlinked(Staff)]));
}
