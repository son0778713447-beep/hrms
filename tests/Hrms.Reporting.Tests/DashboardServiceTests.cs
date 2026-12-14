using Hrms.Modules.Reporting.Dashboard;

namespace Hrms.Reporting.Tests;

public class DashboardServiceTests
{
    private static DashboardService Service() => DashboardFixture.CreateService();

    [Fact]
    public async Task Admin_tinh_dung_kpi()
    {
        var s = await Service().GetForAdminAsync(DashboardFixture.From, DashboardFixture.To);

        Assert.Equal(4, s.Kpis.TotalEmployees);
        Assert.Equal(1, s.Kpis.Overloaded);
        Assert.Equal(68.8m, s.Kpis.AvgUtilization);
        Assert.Equal(2, s.Kpis.ActiveProjects);
    }

    [Fact]
    public async Task Phan_bo_muc_tai_cong_lai_bang_tong_nhan_vien()
    {
        var s = await Service().GetForAdminAsync(DashboardFixture.From, DashboardFixture.To);

        Assert.Equal(new LoadDistribution(2, 1, 1), s.LoadDistribution);
        Assert.Equal(
            s.Kpis.TotalEmployees,
            s.LoadDistribution.Normal + s.LoadDistribution.Warning + s.LoadDistribution.Overload);
    }

    [Fact]
    public async Task Theo_phong_ban_gom_dung_va_sap_giam_dan()
    {
        var s = await Service().GetForAdminAsync(DashboardFixture.From, DashboardFixture.To);

        Assert.Equal(
            new[] { "CNTT", "KT" },
            s.ByDepartment.Select(d => d.DepartmentName));

        Assert.Equal(2, s.ByDepartment[0].Employees);
        Assert.Equal(90.0m, s.ByDepartment[0].AvgUtilization);
        Assert.Equal(2, s.ByDepartment[1].Employees);
        Assert.Equal(47.5m, s.ByDepartment[1].AvgUtilization);
    }

    [Fact]
    public async Task Top_xep_theo_tai_giam_dan()
    {
        var s = await Service().GetForAdminAsync(DashboardFixture.From, DashboardFixture.To);

        Assert.Equal(
            new[] { Ids.A, Ids.C, Ids.B, Ids.D },
            s.TopOverloaded.Select(e => e.EmployeeId));

        Assert.Equal(120m, s.TopOverloaded[0].TotalPercent);
        Assert.Equal(95m, s.TopOverloaded[1].TotalPercent);
    }

    [Fact]
    public async Task Du_an_thieu_nguoi_chi_giu_dong_con_thieu()
    {
        var s = await Service().GetForAdminAsync(DashboardFixture.From, DashboardFixture.To);

        var row = Assert.Single(s.ProjectsShortOfPeople);
        Assert.Equal(Ids.P2, row.ProjectId);
        Assert.Equal(3, row.Required);
        Assert.Equal(1, row.Assigned);
        Assert.Equal(2, row.Missing);
    }

    [Fact]
    public async Task Pm_chi_thay_du_an_minh_quan_ly()
    {
        var s = await Service().GetForManagerAsync(
            Ids.Pm, DashboardFixture.From, DashboardFixture.To);

        Assert.Equal(1, s.Kpis.TotalEmployees);
        Assert.Equal(95.0m, s.Kpis.AvgUtilization);
        Assert.Equal(1, s.Kpis.ActiveProjects);

        var row = Assert.Single(s.TopOverloaded);
        Assert.Equal(Ids.C, row.EmployeeId);

        var missing = Assert.Single(s.ProjectsShortOfPeople);
        Assert.Equal(Ids.P2, missing.ProjectId);
        Assert.Equal(2, missing.Missing);
    }

    [Fact]
    public async Task Employee_chi_thay_chinh_minh_va_khong_co_du_an_thieu_nguoi()
    {
        var s = await Service().GetForEmployeeAsync(
            Ids.C, DashboardFixture.From, DashboardFixture.To);

        Assert.Equal(1, s.Kpis.TotalEmployees);
        Assert.Equal(95.0m, s.Kpis.AvgUtilization);
        Assert.Equal(1, s.Kpis.ActiveProjects);
        Assert.Empty(s.ProjectsShortOfPeople);
    }

    [Fact]
    public async Task Pham_vi_rong_tra_so_khong_va_mang_rong()
    {
        var s = await Service().GetForManagerAsync(
            Guid.NewGuid(), DashboardFixture.From, DashboardFixture.To);

        Assert.Equal(0, s.Kpis.TotalEmployees);
        Assert.Equal(0m, s.Kpis.AvgUtilization);
        Assert.Equal(new LoadDistribution(0, 0, 0), s.LoadDistribution);
        Assert.Empty(s.ByDepartment);
        Assert.Empty(s.TopOverloaded);
        Assert.Empty(s.ProjectsShortOfPeople);
    }
}
