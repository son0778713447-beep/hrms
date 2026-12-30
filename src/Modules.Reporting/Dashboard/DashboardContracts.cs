using Hrms.Shared.Contracts;

namespace Hrms.Modules.Reporting.Dashboard;

public sealed record DashboardRange(DateOnly From, DateOnly To);

public sealed record DashboardKpis(
    int TotalEmployees,
    int Overloaded,
    decimal AvgUtilization,      // 1 chu so thap phan
    int ActiveProjects);

public sealed record LoadDistribution(int Normal, int Warning, int Overload);

public sealed record OverloadedEmployee(
    Guid EmployeeId, string FullName, string DepartmentName,
    decimal TotalPercent, WorkloadLevel Level);

public sealed record ShortProject(
    Guid ProjectId, string ProjectCode, string ProjectName,
    int Required, int Assigned, int Missing);

public sealed record DepartmentLoad(
    string DepartmentName, int Employees, decimal AvgUtilization);

public sealed record DashboardSummary(
    DateTimeOffset CalculatedAt,
    DashboardRange Range,
    DashboardKpis Kpis,
    LoadDistribution LoadDistribution,
    IReadOnlyList<DepartmentLoad> ByDepartment,
    IReadOnlyList<OverloadedEmployee> TopOverloaded,
    IReadOnlyList<ShortProject> ProjectsShortOfPeople);

public sealed record UtilizationRow(
    Guid EmployeeId,
    string EmployeeCode,
    string FullName,
    string DepartmentName,
    decimal TotalPercent,
    WorkloadLevel Level,
    int ActiveAssignmentCount)
{
    public decimal AveragePercent { get; init; } = TotalPercent;
}

public sealed record UtilizationReport(
    DateTimeOffset CalculatedAt,
    DashboardRange Range,
    Guid? DepartmentId,
    IReadOnlyList<UtilizationRow> Rows,
    DashboardKpis Kpis);
