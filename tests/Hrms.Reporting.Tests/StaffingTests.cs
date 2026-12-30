using Hrms.Modules.Reporting.Staffing;
using Hrms.Shared.Contracts;
using Xunit;

namespace Hrms.Reporting.Tests;

public class StaffingTests
{
    private static readonly Guid Skill = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccc01");
    private static readonly DateOnly From = DashboardFixture.From;
    private static readonly DateOnly To = DashboardFixture.To;

    private static StaffingService Create()
    {
        EmployeeSnapshot[] staff = [
            new(Ids.A, "NV-A", "A", Ids.DeptCntt, "IT", "Dev", true, From),
            new(Ids.B, "NV-B", "B", Ids.DeptKt, "KT", "Dev", true, From),
            new(Ids.C, "NV-C", "C", Ids.DeptCntt, "IT", "Dev", false, From)];
        return new(new FakeEmployeeLookup(staff), new Skills(),
            new FakeAllocationLookup(new Dictionary<Guid, IReadOnlyList<FakeAssignment>>
            {
                [Ids.A] = [new(Ids.P1, 30)],
                [Ids.B] = []
            }),
            new FakeRequirementLookup(new Dictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>>
            {
                [Ids.P1] = [new(Skill, "C#", 3, 1, 2)]
            }));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(30, 1)]
    [InlineData(31, 2)]
    [InlineData(100, 2)]
    public async Task Bench_uses_strict_threshold_and_active_staff(int max, int expected)
    {
        var report = await Create().BenchAsync(From, To, max, null);
        Assert.Equal(expected, report.Rows.Count);
        Assert.DoesNotContain(report.Rows, r => r.EmployeeId == Ids.C);
    }

    [Fact]
    public async Task Bench_filters_department()
    {
        var report = await Create().BenchAsync(From, To, 100, Ids.DeptCntt);
        Assert.Equal(Ids.A, Assert.Single(report.Rows).EmployeeId);
    }

    [Fact]
    public async Task Bench_sorts_by_load_and_counts_distinct_projects()
    {
        var report = await Create().BenchAsync(From, To, 100, null);
        Assert.Equal(Ids.B, report.Rows[0].EmployeeId);
        var a = report.Rows.Single(r => r.EmployeeId == Ids.A);
        Assert.Equal(1, a.ActiveProjectCount);
        Assert.Single(a.Skills);
    }

    [Fact]
    public async Task Staffing_counts_people_and_skill_coverage()
    {
        ProjectSnapshot[] projects = [new(Ids.P1, "P1", "Project", ProjectStatus.DangChay,
            From, To, Ids.Pm, null, true)];
        var report = await Create().StaffingAsync(projects, From, To);
        var row = Assert.Single(report.Projects);
        Assert.Equal(2, row.Required);
        Assert.Equal(1, row.Assigned);
        Assert.Equal(1, row.Missing);
        var requirement = Assert.Single(row.Requirements);
        Assert.Equal(1, requirement.Matched);
        Assert.Equal(1, requirement.Missing);
    }

    [Fact]
    public async Task Staffing_empty_scope_returns_empty()
    {
        Assert.Empty((await Create().StaffingAsync([], From, To)).Projects);
    }

    private sealed class Skills : IEmployeeSkillLookup
    {
        public Task<IReadOnlyList<EmployeeSkillSnapshot>> GetSkillsAsync(Guid id, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<EmployeeSkillSnapshot>>(id == Ids.A ? [new(Skill, "C#", 4, 2)] : []);
        public Task<IReadOnlyDictionary<Guid, IReadOnlyList<EmployeeSkillSnapshot>>> GetSkillsAsync(
            IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<EmployeeSkillSnapshot>>>(
                ids.Distinct().ToDictionary(id => id,
                    id => (IReadOnlyList<EmployeeSkillSnapshot>)(id == Ids.A ? [new(Skill, "C#", 4, 2)] : [])));
    }
}
