using Hrms.Modules.Suggestion.Domain;
using Hrms.Shared.Contracts;

namespace Hrms.Modules.Suggestion.Services;

/// <summary>Pham vi cua nguoi goi. Admin xem het; PM chi du an minh quan ly (tra theo emp_id).</summary>
public sealed record SuggestionScope(bool IsAdmin, Guid? EmployeeId);

public sealed record SuggestionError(string Code, string Message, int Status);

public sealed record SuggestionRange(DateOnly From, DateOnly To);

public sealed record SuggestionResponse(
    Guid ProjectId,
    SuggestionRange Range,
    string? RequiredPositionName,
    IReadOnlyList<SuggestionResult> Candidates);

public sealed record SuggestionOutcome(SuggestionResponse? Response, SuggestionError? Error);

public sealed class SuggestionService(
    IProjectLookup projects,
    IProjectRequirementLookup requirements,
    IEmployeeLookup employees,
    IEmployeeSkillLookup skills,
    IAllocationLookup allocations,
    ILeaveLookup leaves)
{
    public const int MaxRangeDays = 366;
    public const int MaxLimit = 50;

    private static SuggestionOutcome Fail(string code, string message, int status)
        => new(null, new SuggestionError(code, message, status));

    public async Task<SuggestionOutcome> SuggestAsync(
        Guid projectId, DateOnly from, DateOnly to, int limit,
        decimal? allocationPct, SuggestionScope scope, CancellationToken ct = default,
        IReadOnlyCollection<Guid>? requiredSkillIds = null)
    {
        // 1. Kiem tra dau vao
        if (from > to)
            return Fail("INVALID_RANGE", "Ngay bat dau phai truoc hoac bang ngay ket thuc.", 400);
        if (to.DayNumber - from.DayNumber + 1 > MaxRangeDays)
            return Fail("RANGE_TOO_LONG", "Khoang hoi toi da 366 ngay.", 400);
        if (limit < 1 || limit > MaxLimit)
            return Fail("INVALID_LIMIT", "limit phai tu 1 den 50.", 400);
        if (allocationPct is { } pct && (pct < SuggestionRules.MinAssignmentPercent || pct > 100m))
            return Fail("INVALID_PERCENT", "allocationPct phai tu 5 den 100.", 400);

        // 2. Du an
        var project = await projects.GetAsync(projectId, ct);
        if (project is null)
            return Fail("PROJECT_NOT_FOUND", "Khong tim thay du an.", 404);

        // 3. Pham vi PM (kiem truoc trang thai de khong lo trang thai du an cua nguoi khac)
        if (!scope.IsAdmin)
        {
            if (scope.EmployeeId is not { } empId)
                return Fail("EMPLOYEE_NOT_LINKED",
                    "Tai khoan chua noi voi ho so nhan vien, lien he Admin.", 403);

            var mine = await projects.GetByManagerAsync(empId, ct);
            if (!mine.Any(p => p.Id == projectId))
                return Fail("OUT_OF_SCOPE", "Ban khong quan ly du an nay.", 403);
        }

        // Trang thai du an
        if (!project.IsActive || project.Status != ProjectStatus.DangChay)
            return Fail("PROJECT_CLOSED",
                "Chi goi y nhan su cho du an dang chay (trang thai hien tai: " + project.Status + ").", 409);

        // 4-5. Yeu cau ky nang va ung vien dang lam viec
        var reqs = await requirements.GetRequirementsAsync(projectId, ct);
        var selected = (requiredSkillIds ?? []).ToHashSet();
        if (selected.Except(reqs.Select(r => r.SkillId)).Any())
            return Fail("INVALID_REQUIRED_SKILL", "Ky nang bat buoc phai thuoc yeu cau du an.", 400);
        var mandatory = reqs.Where(r => selected.Contains(r.SkillId)).ToList();
        var active = await employees.GetActiveAsync(ct);

        // Nguoi da co phan cong hieu luc trong du an trong khoang nay se bi BR-07 tu choi,
        // nen khong goi y ho. Mot lan goi batch, khong N+1.
        var projectWorkload = await allocations.GetProjectWorkloadAsync(projectId, from, to, ct);
        var memberIds = projectWorkload
            .Where(kv => kv.Value.TotalPercent > 0m)
            .Select(kv => kv.Key)
            .ToHashSet();
        var pool = active.Where(e => !memberIds.Contains(e.Id)).ToList();

        // 6. Ba lan goi batch, khong N+1
        var ids = pool.Select(e => e.Id).Distinct().ToList();
        var skillMap = await skills.GetSkillsAsync(ids, ct);
        var workloadMap = await allocations.GetWorkloadAsync(ids, from, to, ct);
        var leaveMap = await leaves.GetApprovedLeaveDaysAsync(ids, from, to, ct);

        // 7. Ghep thanh ung vien va cham diem
        var candidates = pool.Select(e => new SuggestionCandidate(
                e.Id, e.Code, e.FullName, e.DepartmentName, e.PositionName, e.JoinedDate,
                workloadMap.TryGetValue(e.Id, out var w) ? w.TotalPercent : 0m,
                skillMap.TryGetValue(e.Id, out var s) ? s : [],
                leaveMap.TryGetValue(e.Id, out var l) ? l : []))
            .Where(c => mandatory.All(r => c.Skills.Any(s => s.SkillId == r.SkillId && s.Level >= r.MinLevel)))
            .ToList();

        var ranked = SuggestionRules.Rank(project, reqs, candidates, from, to, limit, allocationPct);

        // 8. Tra ket qua
        return new SuggestionOutcome(
            new SuggestionResponse(projectId, new SuggestionRange(from, to),
                project.RequiredPositionName, ranked),
            null);
    }
}


