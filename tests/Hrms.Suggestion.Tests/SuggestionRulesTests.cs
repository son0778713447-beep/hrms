using Hrms.Modules.Suggestion.Domain;
using Hrms.Shared.Contracts;
using Xunit;

namespace Hrms.Suggestion.Tests;

public class SuggestionRulesTests
{
    [Theory]
    [InlineData(5, 0, Backend, 100)]
    [InlineData(5, 20, Backend, 95)]
    [InlineData(5, 0, "Ke toan", 95)]
    [InlineData(4, 0, Backend, 96)]
    public void Weights_match_45_25_20_10(int level, int load, string role, int expected)
    {
        var r = Assert.Single(Rank(Project(), Cand("A", current: load, position: role,
            skills: [new(SkCs, "C#", level, 0m), new(SkSql, "SQL Server", level, 0m)])));
        Assert.Equal(expected, r.Score);
    }

    [Fact]
    public void Tie_prefers_skill_before_load()
    {
        var req = new[] { new ProjectRequirementSnapshot(SkCs, "C#", 5, 1m, 1) };
        var high = Cand("High", current: 80m, skills: [new(SkCs, "C#", 5, 0m)]);
        var low = Cand("Low", current: 28m, skills: [new(SkCs, "C#", 4, 0m)]);
        var ranked = SuggestionRules.Rank(Project(), req, [low, high], From, To);
        Assert.All(ranked, r => Assert.Equal(80m, r.Score));
        Assert.Equal(new[] { "High", "Low" }, ranked.Select(r => r.FullName));
    }

    [Fact]
    public void Expertise_uses_skill_level_not_years_and_documented_weights()
    {
        var r = Assert.Single(Rank(Project(), Cand("A", current: 20m)));
        // S1=1, S2=.8, S3=3/5, S4=1 ->45+20+12+10=87.
        Assert.Equal(0.6m, r.S3Experience);
        Assert.Equal(87m, r.Score);
    }

    [Fact]
    public void Full_leave_excluded()
    {
        var days = Enumerable.Range(0, 31).Select(From.AddDays).ToArray();
        Assert.Empty(Rank(Project(), Cand("A", leave: days)));
    }

    [Fact]
    public void No_role_renormalizes_applicable_weights()
    {
        var r = Assert.Single(Rank(Project(null), Cand("A")));
        // (45+25+12)/.9 =91.111...
        Assert.Equal(91.1m, r.Score);
    }

    private static readonly Guid SkCs = Guid.Parse("33333333-3333-3333-3333-333333333301");
    private static readonly Guid SkSql = Guid.Parse("33333333-3333-3333-3333-333333333302");
    private const string Backend = "Lap trinh vien backend";

    private static readonly DateOnly From = new(2026, 12, 1);
    private static readonly DateOnly To = new(2026, 12, 31);

    private static ProjectSnapshot Project(string? role = Backend)
        => new(Guid.Parse("55555555-5555-5555-5555-555555555502"), "DA002", "Cong thong tin",
               ProjectStatus.DangChay, new DateOnly(2026, 12, 15), new DateOnly(2027, 2, 28),
               Guid.Parse("22222222-2222-2222-2222-222222222202"), role, true);

    private static readonly ProjectRequirementSnapshot[] Reqs =
    [
        new(SkCs, "C#", 3, 5m, 1),
        new(SkSql, "SQL Server", 3, 3m, 1),
    ];

    private static EmployeeSkillSnapshot[] FullSkills() =>
    [
        new(SkCs, "C#", 3, 5m),
        new(SkSql, "SQL Server", 3, 5m),
    ];

    private static SuggestionCandidate Cand(
        string name, decimal current = 0m, string position = Backend,
        string joined = "2024-01-01", EmployeeSkillSnapshot[]? skills = null,
        DateOnly[]? leave = null)
        => new(Guid.NewGuid(), "NV-" + name, name, "Phong CNTT", position,
               DateOnly.Parse(joined), current,
               skills ?? FullSkills(), leave ?? Array.Empty<DateOnly>());

    private static IReadOnlyList<SuggestionResult> Rank(
        ProjectSnapshot p, params SuggestionCandidate[] c)
        => SuggestionRules.Rank(p, Reqs, c, From, To);

    // ---------------- S1 ----------------

    [Fact]
    public void Du_ky_nang_cap_3_ranh_cung_role_cho_92_diem()
    {
        var r = Assert.Single(Rank(Project(), Cand("A")));

        Assert.Equal(92.0m, r.Score);
        Assert.Equal(1m, r.S1Skill);
        Assert.Empty(r.MissingSkills);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Thieu_skill_thi_S1_giam_va_liet_ke_ten_skill_thieu()
    {
        var onlyCs = new[] { new EmployeeSkillSnapshot(SkCs, "C#", 3, 5m) };

        var r = Assert.Single(Rank(Project(), Cand("A", skills: onlyCs)));

        // (1 * 5 + 0 * 3) / (5 + 3) = 0.625
        Assert.Equal(0.625m, r.S1Skill);
        Assert.Contains("SQL Server", r.MissingSkills);
        Assert.Contains("C#", r.MatchedSkills);
    }

    [Fact]
    public void Cap_thap_hon_yeu_cau_thi_tinh_theo_ti_le()
    {
        var lowCs = new[]
        {
            new EmployeeSkillSnapshot(SkCs, "C#", 2, 5m),
            new EmployeeSkillSnapshot(SkSql, "SQL Server", 3, 5m),
        };

        var r = Assert.Single(Rank(Project(), Cand("A", skills: lowCs)));

        // (2/3 * 5 + 1 * 3) / 8 = 0.7917
        Assert.Equal(0.792m, r.S1Skill);
    }

    [Fact]
    public void Cap_cao_hon_yeu_cau_khong_vuot_1()
    {
        var high = new[]
        {
            new EmployeeSkillSnapshot(SkCs, "C#", 5, 5m),
            new EmployeeSkillSnapshot(SkSql, "SQL Server", 5, 5m),
        };

        var r = Assert.Single(Rank(Project(), Cand("A", skills: high)));

        Assert.Equal(1m, r.S1Skill);
    }

    [Fact]
    public void Requirement_weight_0_bi_bo_khoi_mau_so()
    {
        var reqs = new[]
        {
            new ProjectRequirementSnapshot(SkCs, "C#", 3, 0m, 1),
            new ProjectRequirementSnapshot(SkSql, "SQL Server", 3, 3m, 1),
        };
        var onlySql = new[] { new EmployeeSkillSnapshot(SkSql, "SQL Server", 3, 5m) };

        var r = Assert.Single(SuggestionRules.Rank(Project(), reqs, [Cand("A", skills: onlySql)], From, To));

        Assert.Equal(1m, r.S1Skill);
    }

    [Fact]
    public void Du_an_khong_co_requirement_thi_S1_bang_1_va_S3_bang_0()
    {
        var r = Assert.Single(SuggestionRules.Rank(Project(), [], [Cand("A")], From, To));

        Assert.Equal(1m, r.S1Skill);
        Assert.Equal(0m, r.S3Experience);
        Assert.Equal(100.0m, r.Score);   // Chi S2/S4 ap dung: 35 / .35.
    }

    // ---------------- S2 ----------------

    [Fact]
    public void Dang_tai_90_thi_S2_thap_va_co_canh_bao_NEAR_FULL()
    {
        var r = Assert.Single(Rank(Project(), Cand("A", current: 90m)));

        Assert.Equal(0.1m, r.S2Availability);
        Assert.Contains("NEAR_FULL", r.Warnings);
    }

    [Fact]
    public void Co_ngay_nghi_trung_thi_tinh_leaveDays_va_canh_bao_LEAVE_OVERLAP()
    {
        var leave = new[]
        {
            new DateOnly(2026, 12, 3),
            new DateOnly(2026, 12, 4),
            new DateOnly(2026, 12, 20),   // ngoai khoang hoi, phai bi bo qua
        };

        var r = Assert.Single(SuggestionRules.Rank(
            Project(), Reqs, [Cand("A", leave: leave)],
            new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 10)));

        Assert.Equal(2, r.LeaveDays);
        Assert.Equal(0.8m, r.S2Availability);   // 1 * (1 - 2/10)
        Assert.Contains("LEAVE_OVERLAP", r.Warnings);
    }

    [Fact]
    public void Khoang_ngay_nguoc_khong_chia_cho_0()
    {
        var r = Assert.Single(SuggestionRules.Rank(Project(), Reqs, [Cand("A")], To, From));

        Assert.Equal(0, r.LeaveDays);
        Assert.Equal(1m, r.S2Availability);
    }

    // ---------------- S4 ----------------

    [Theory]
    [InlineData(null, "Ke toan", 1.0)]
    [InlineData("", "Ke toan", 1.0)]
    [InlineData("Lap trinh vien backend", "Lap trinh vien backend", 1.0)]
    [InlineData("Lap trinh vien backend", "  LAP TRINH VIEN BACKEND ", 1.0)]
    [InlineData("Lap trinh vien backend", "Ke toan", 0.5)]
    public void S4_theo_vai_tro_yeu_cau(string? required, string position, double expected)
    {
        var r = Assert.Single(Rank(Project(required), Cand("A", position: position)));

        Assert.Equal((decimal)expected, r.S4RoleFit);
    }

    // ---------------- Bo loc F-06 ----------------

    [Theory]
    [InlineData(95, 1)]   // 95 + 5 = 100: van nhan duoc
    [InlineData(96, 0)]   // 96 + 5 > 100: bi loai
    public void Tai_cong_phan_bo_toi_thieu_vuot_100_thi_bi_loai(int current, int expectedCount)
        => Assert.Equal(expectedCount, Rank(Project(), Cand("A", current: current)).Count);

    [Fact]
    public void Co_phan_bo_de_xuat_thi_loc_theo_phan_bo_do()
    {
        var list = SuggestionRules.Rank(
            Project(), Reqs, [Cand("A", current: 75m)], From, To, proposedPercent: 30m);

        Assert.Empty(list);   // 75 + 30 > 100
    }

    // ---------------- Hoa diem va gioi han ----------------

    [Fact]
    public void Hoa_diem_thi_nguoi_tai_thap_hon_dung_truoc()
    {
        // X mat 5 diem san sang; Y mat 5 diem vai tro. Ca hai 87.
        var x = Cand("X", current: 20m);
        var y = Cand("Y", current: 0m, position: "Ke toan");

        var r = Rank(Project(), x, y);

        Assert.Equal(87.0m, r[0].Score);
        Assert.Equal(87.0m, r[1].Score);
        Assert.Equal(new[] { "Y", "X" }, r.Select(i => i.FullName));
    }

    [Fact]
    public void Cung_diem_cung_tai_thi_vao_som_hon_dung_truoc()
    {
        var late = Cand("Anh", joined: "2024-06-01");
        var early = Cand("Zed", joined: "2020-01-01");

        var r = Rank(Project(), late, early);

        Assert.Equal(new[] { "Zed", "Anh" }, r.Select(i => i.FullName));
    }

    [Fact]
    public void Cung_diem_cung_tai_cung_ngay_vao_thi_xep_theo_ten()
    {
        var r = Rank(Project(), Cand("Zed"), Cand("Anh"));

        Assert.Equal(new[] { "Anh", "Zed" }, r.Select(i => i.FullName));
    }

    [Fact]
    public void Limit_cat_danh_sach()
    {
        var r = SuggestionRules.Rank(
            Project(), Reqs, [Cand("A"), Cand("B"), Cand("C")], From, To, limit: 2);

        Assert.Equal(2, r.Count);
    }
}
