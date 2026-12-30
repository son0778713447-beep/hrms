using Hrms.Modules.Reporting.Dashboard;
using Hrms.Modules.Reporting.Endpoints;
using Hrms.Shared.Contracts;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Hrms.Reporting.Tests;

public class DashboardServiceTests
{
    [Fact]
    public async Task Utilization_uses_daily_average_but_level_uses_peak()
    {
        var service = new DashboardService(
            new FakeEmployeeLookup([new EmployeeSnapshot(Ids.A, "NV-A", "Demo",
                Ids.DeptCntt, "CNTT", "Dev", true, new DateOnly(2020, 1, 1))]),
            new FakeProjectLookup([]), new AverageAllocationLookup(),
            new FakeRequirementLookup(new Dictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>>()));

        var dashboard = await service.GetForAdminAsync(DashboardFixture.From, DashboardFixture.To);
        var report = await service.GetUtilizationForAdminAsync(DashboardFixture.From, DashboardFixture.To, null);
        Assert.Equal(30m, dashboard.Kpis.AvgUtilization);
        Assert.Equal(30m, Assert.Single(dashboard.ByDepartment).AvgUtilization);
        Assert.Equal(95m, Assert.Single(dashboard.TopOverloaded).TotalPercent);
        Assert.Equal(30m, report.Kpis.AvgUtilization);
        Assert.Equal(95m, Assert.Single(report.Rows).TotalPercent);
        Assert.Equal(WorkloadLevel.Warning, Assert.Single(report.Rows).Level);
    }

    private sealed class AverageAllocationLookup : IAllocationLookup
    {
        public Task<IReadOnlyDictionary<Guid, WorkloadSnapshot>> GetWorkloadAsync(
            IReadOnlyCollection<Guid> ids, DateOnly from, DateOnly to, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, WorkloadSnapshot>>(
                new Dictionary<Guid, WorkloadSnapshot>
                {
                    [Ids.A] = new(95m, WorkloadLevel.Warning, []) { AveragePercent = 30m }
                });

        public Task<IReadOnlyDictionary<Guid, WorkloadSnapshot>> GetProjectWorkloadAsync(
            Guid projectId, DateOnly from, DateOnly to, CancellationToken ct = default)
            => throw new NotSupportedException();
    }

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

    [Fact]
    public async Task Admin_loc_phong_ban_chi_tra_nhan_vien_phong_do()
    {
        var s = await Service().GetUtilizationForAdminAsync(
            DashboardFixture.From, DashboardFixture.To, Ids.DeptCntt);

        Assert.Equal(Ids.DeptCntt, s.DepartmentId);
        Assert.Equal(new[] { Ids.A, Ids.B }, s.Rows.Select(r => r.EmployeeId));

        var row = s.Rows[0];
        Assert.Equal("NV-A", row.EmployeeCode);
        Assert.Equal("Nguyen Van A", row.FullName);
        Assert.Equal("CNTT", row.DepartmentName);
        Assert.Equal(120m, row.TotalPercent);
        Assert.Equal(WorkloadLevel.Overload, row.Level);
        Assert.Equal(1, row.ActiveAssignmentCount);

        Assert.Equal(2, s.Kpis.TotalEmployees);
        Assert.Equal(1, s.Kpis.Overloaded);
        Assert.Equal(90.0m, s.Kpis.AvgUtilization);
    }

    [Fact]
    public async Task Pm_utilization_khong_thay_nhan_vien_ngoai_scope()
    {
        var s = await Service().GetUtilizationForManagerAsync(
            Ids.Pm, DashboardFixture.From, DashboardFixture.To, null);

        var row = Assert.Single(s.Rows);
        Assert.Equal(Ids.C, row.EmployeeId);
        Assert.Equal("NV-C", row.EmployeeCode);
        Assert.Equal(95m, row.TotalPercent);
        Assert.Equal(WorkloadLevel.Warning, row.Level);
        Assert.Equal(1, row.ActiveAssignmentCount);

        var filteredOut = await Service().GetUtilizationForManagerAsync(
            Ids.Pm, DashboardFixture.From, DashboardFixture.To, Ids.DeptCntt);
        Assert.Empty(filteredOut.Rows);
    }

    [Fact]
    public async Task Employee_utilization_chi_thay_chinh_minh()
    {
        var s = await Service().GetUtilizationForEmployeeAsync(
            Ids.C, DashboardFixture.From, DashboardFixture.To, null);

        var row = Assert.Single(s.Rows);
        Assert.Equal(Ids.C, row.EmployeeId);
        Assert.Equal("NV-C", row.EmployeeCode);
        Assert.Equal(95m, row.TotalPercent);
        Assert.Equal(WorkloadLevel.Warning, row.Level);
        Assert.Equal(1, row.ActiveAssignmentCount);

        var filteredOut = await Service().GetUtilizationForEmployeeAsync(
            Ids.C, DashboardFixture.From, DashboardFixture.To, Ids.DeptCntt);
        Assert.Empty(filteredOut.Rows);
    }

    [Fact]
    public void Utilization_range_khong_hop_le_tra_loi_dung_quy_uoc()
    {
        Assert.Null(DashboardEndpoints.CheckRange(
            DashboardFixture.From, DashboardFixture.To));

        var reversed = Assert.IsType<ProblemHttpResult>(DashboardEndpoints.CheckRange(
            DashboardFixture.To, DashboardFixture.From));
        Assert.Equal(400, reversed.StatusCode);
        Assert.Equal("INVALID_RANGE", reversed.ProblemDetails.Title);

        var tooLong = Assert.IsType<ProblemHttpResult>(DashboardEndpoints.CheckRange(
            new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 2)));
        Assert.Equal(400, tooLong.StatusCode);
        Assert.Equal("RANGE_TOO_LONG", tooLong.ProblemDetails.Title);
    }
}
