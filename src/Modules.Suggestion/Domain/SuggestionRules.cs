using Hrms.Shared.Contracts;

namespace Hrms.Modules.Suggestion.Domain;

/// <summary>
/// Cong thuc cham diem (T5-A1). Doi trong so thi doi o cac hang so ben duoi.
///
/// Bo loc cung:
///   F-06: tai hien tai + phan bo de xuat vuot 100% thi loai.
///         Khong truyen phan bo thi lay muc toi thieu 5% (BR-02).
///
/// Diem mem (moi tieu chi 0..1):
///   S1 Khop ky nang  (45): voi moi requirement co Weight > 0,
///        match = min(level / minLevel, 1) neu co ky nang, nguoc lai 0;
///        S1 = trung binh co trong so. Khong co requirement nao thi S1 = 1.
///   S2 San sang      (25): (1 - tai/100, khong am) * (1 - ngay nghi / tong ngay).
///   S3 Chuyen mon   (20): trung binh level / 5 tren cac ky nang khop requirement;
///        khong co ky nang nao khop thi 0.
///   S4 Phu hop vai tro (10): RequiredPositionName rong -> 1; trung PositionName
///        (cat khoang trang, khong phan biet hoa thuong) -> 1; con lai 0.5.
///
/// Score = trung binh co trong so 45/25/20/10 * 100; bo tieu chi khong ap dung.
///
/// Hoa diem: Score, S1 giam dan; tai tang dan; JoinedDate tang dan; FullName ordinal.
/// </summary>
public static class SuggestionRules
{
    public const decimal WeightSkill = 0.45m;
    public const decimal WeightAvailability = 0.25m;
    public const decimal WeightExperience = 0.20m;
    public const decimal WeightRole = 0.10m;

    public const decimal MinAssignmentPercent = 5m;   // BR-02: muc phan bo nho nhat
    public const decimal NearFullPercent = 80m;       // tu moc nay tro len canh bao NEAR_FULL
    public const decimal RoleMismatchScore = 0.5m;

    public const string WarnLeaveOverlap = "LEAVE_OVERLAP";
    public const string WarnNearFull = "NEAR_FULL";

    public static IReadOnlyList<SuggestionResult> Rank(
        ProjectSnapshot project,
        IReadOnlyList<ProjectRequirementSnapshot> requirements,
        IReadOnlyList<SuggestionCandidate> candidates,
        DateOnly from,
        DateOnly to,
        int limit = 10,
        decimal? proposedPercent = null)
    {
        if (limit <= 0 || candidates.Count == 0)
            return [];

        var need = proposedPercent ?? MinAssignmentPercent;
        var totalDays = to.DayNumber - from.DayNumber + 1;

        var scored = new List<(SuggestionCandidate Candidate, SuggestionResult Result)>();
        foreach (var c in candidates)
        {
            if (c.CurrentTotalPercent + need > 100m)
                continue;                                   // F-06

            if (totalDays > 0 && c.LeaveDays.Where(d => d >= from && d <= to)
                    .Distinct().Count() >= totalDays)
                continue;

            scored.Add((c, Score(project, requirements, c, from, to, totalDays)));
        }

        return scored
            .OrderByDescending(x => x.Result.Score)
            .ThenByDescending(x => x.Result.S1Skill)
            .ThenBy(x => x.Candidate.CurrentTotalPercent)
            .ThenBy(x => x.Candidate.JoinedDate)
            .ThenBy(x => x.Candidate.FullName, StringComparer.Ordinal)
            .Take(limit)
            .Select(x => x.Result)
            .ToList();
    }

    private static SuggestionResult Score(
        ProjectSnapshot project,
        IReadOnlyList<ProjectRequirementSnapshot> requirements,
        SuggestionCandidate c,
        DateOnly from,
        DateOnly to,
        int totalDays)
    {
        var matched = new List<string>();
        var missing = new List<string>();
        var experience = new List<decimal>();
        decimal weightSum = 0m;
        decimal weighted = 0m;

        foreach (var req in requirements)
        {
            var skill = c.Skills.FirstOrDefault(s => s.SkillId == req.SkillId);

            if (skill is null)
            {
                missing.Add(req.SkillName);
            }
            else
            {
                matched.Add(req.SkillName);
                experience.Add(Math.Clamp(skill.Level / 5m, 0m, 1m));
            }

            if (req.Weight <= 0m)
                continue;                                   // khong tinh vao S1

            var minLevel = Math.Max(req.MinLevel, 1);
            var match = skill is null ? 0m : Math.Min((decimal)skill.Level / minLevel, 1m);
            weighted += match * req.Weight;
            weightSum += req.Weight;
        }

        var s1 = weightSum > 0m ? weighted / weightSum : 1m;

        var leaveDays = c.LeaveDays.Where(d => d >= from && d <= to).Distinct().Count();
        var leaveRatio = totalDays <= 0 ? 0m : Math.Min((decimal)leaveDays / totalDays, 1m);
        var availability = Math.Max(0m, 1m - c.CurrentTotalPercent / 100m);
        var s2 = availability * (1m - leaveRatio);

        var s3 = experience.Count == 0 ? 0m : experience.Average();

        var required = project.RequiredPositionName?.Trim();
        var s4 = string.IsNullOrEmpty(required)
            ? 1m
            : string.Equals(required, c.PositionName.Trim(), StringComparison.OrdinalIgnoreCase)
                ? 1m
                : RoleMismatchScore;

        var raw = s1 * WeightSkill + s2 * WeightAvailability
                   + s3 * WeightExperience + s4 * WeightRole;
        var applicableWeight = WeightAvailability;
        if (requirements.Any(r => r.Weight > 0m)) applicableWeight += WeightSkill;
        else raw -= s1 * WeightSkill;
        if (requirements.Count > 0) applicableWeight += WeightExperience;
        else raw -= s3 * WeightExperience;
        if (!string.IsNullOrEmpty(required)) applicableWeight += WeightRole;
        else raw -= s4 * WeightRole;
        var score = Math.Round(raw / applicableWeight * 100m, 1, MidpointRounding.AwayFromZero);

        var warnings = new List<string>();
        if (leaveDays > 0) warnings.Add(WarnLeaveOverlap);
        if (c.CurrentTotalPercent >= NearFullPercent) warnings.Add(WarnNearFull);

        return new SuggestionResult(
            c.EmployeeId, c.EmployeeCode, c.FullName, c.DepartmentName, c.PositionName,
            score, R3(s1), R3(s2), R3(s3), R3(s4),
            c.CurrentTotalPercent, leaveDays, matched, missing, warnings);
    }

    private static decimal R3(decimal v) => Math.Round(v, 3, MidpointRounding.AwayFromZero);
}
