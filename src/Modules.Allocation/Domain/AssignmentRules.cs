namespace Hrms.Modules.Allocation.Domain;

/// <summary>Mot loi nghiep vu, kem ma de tra ve client.</summary>
public sealed record RuleViolation(string Code, string Message);

public static class AssignmentRules
{
    public const decimal MinPercent = 5m;
    public const decimal MaxPercent = 100m;
    public const decimal PercentStep = 5m;
    public const int MinOverrideNoteLength = 10;
    public const int MaxOverrideNoteLength = 500;

    /// <summary>BR-02: ty le tu 5 den 100, boi so cua 5.</summary>
    public static RuleViolation? CheckPercent(decimal percent)
    {
        if (percent < MinPercent || percent > MaxPercent)
            return new RuleViolation("ASSIGN_PERCENT_INVALID",
                $"Ty le phai trong khoang {MinPercent:0}-{MaxPercent:0}%.");

        if (percent % PercentStep != 0m)
            return new RuleViolation("ASSIGN_PERCENT_INVALID",
                $"Ty le phai la boi so cua {PercentStep:0}%.");

        return null;
    }

    /// <summary>BR-03: ngay bat dau phai nho hon ngay ket thuc.</summary>
    public static RuleViolation? CheckRange(DateOnly from, DateOnly to)
        => from >= to
            ? new RuleViolation("ASSIGN_INVALID_RANGE",
                "Ngay bat dau phai nho hon ngay ket thuc.")
            : null;

    /// <summary>BR-07: khong trung phan cong trong cung du an.</summary>
    public static RuleViolation? CheckDuplicate(
        IEnumerable<AllocationSlice> existing, AllocationSlice candidate)
    {
        var dup = existing.FirstOrDefault(a =>
            a.IsActive
            && a.EmployeeId == candidate.EmployeeId
            && a.ProjectId == candidate.ProjectId
            && a.Id != candidate.Id
            && a.From <= candidate.To
            && a.To >= candidate.From);

        return dup is null
            ? null
            : new RuleViolation("ASSIGN_DUPLICATE",
                "Nhan vien da co phan cong trong du an nay o khoang ngay nay.");
    }

    /// <summary>
    /// BR-01 va BR-10: tong ty le trong mot ngay khong vuot 100%.
    /// BR-09 duoc bao dam bang dieu kien a.Id != candidate.Id trong
    /// OverlapDetector — ban ghi dang sua khong tu bao xung dot voi chinh no.
    /// </summary>
    public static RuleViolation? CheckOverload(
        IEnumerable<AllocationSlice> existing, AllocationSlice candidate)
    {
        var violations = OverlapDetector.FindViolations(existing, candidate);

        if (violations.Count == 0)
            return null;

        var first = violations[0];
        return new RuleViolation("ALLOC_OVERLOAD",
            $"Vuot 100% tu {first.From:dd/MM/yyyy} den {first.To:dd/MM/yyyy} " +
            $"(cao nhat {first.TotalPercent:0}%).");
    }

    /// <summary>
    /// BR-08: canh bao LEAVE_OVERLAP thi phai kem ly do bo qua.
    /// Khong co canh bao thi khong can note — co gui cung bi bo qua.
    /// </summary>
    public static RuleViolation? CheckOverrideNote(string? note, bool warningFired)
    {
        if (!warningFired)
            return null;

        if (string.IsNullOrWhiteSpace(note))
            return new RuleViolation("OVERRIDE_NOTE_REQUIRED",
                "Canh bao LEAVE_OVERLAP phai kem ly do bo qua.");

        var length = note.Trim().Length;

        if (length < MinOverrideNoteLength)
            return new RuleViolation("ASSIGN_INVALID_OVERRIDE_NOTE",
                $"Ly do bo qua phai tu {MinOverrideNoteLength} ky tu tro len.");

        if (length > MaxOverrideNoteLength)
            return new RuleViolation("ASSIGN_INVALID_OVERRIDE_NOTE",
                $"Ly do bo qua toi da {MaxOverrideNoteLength} ky tu.");

        return null;
    }

    /// <summary>Ba cot override ghi cung mot luc, hoac khong ghi gi.</summary>
    public sealed record OverrideStamp(string Note, DateTimeOffset At, Guid By);

    /// <summary>
    /// Quyet dinh ba cot override. Tach khoi service de test duoc
    /// ma khong can database.
    /// </summary>
    public static OverrideStamp? ResolveOverride(
        bool hasWarning, string? note, Guid actorId, DateTimeOffset now)
    {
        if (!hasWarning) return null;

        // Endpoint da chan truong hop nay bang 401. Toi day la loi lap trinh.
        if (actorId == Guid.Empty)
            throw new ArgumentException("Thieu ma nguoi xac nhan.", nameof(actorId));

        return new OverrideStamp(
            (note ?? string.Empty).Trim(), now.ToUniversalTime(), actorId);
    }
}
