using Hrms.Modules.Suggestion.Services;
using Xunit;

namespace Hrms.Suggestion.Tests;

public class SuggestionServiceTests
{
    [Fact]
    public async Task Selected_required_skill_needs_min_level_without_changing_project_requirements()
    {
        var w = new World();
        w.SkillData[Sid.A] = [new(Sid.SkSql, "SQL Server", 2, 9m)];
        var selected = await w.Service.SuggestAsync(Sid.P2, From, To, 10, null, AsAdmin,
            requiredSkillIds: [Sid.SkSql]);
        Assert.Null(selected.Error);
        Assert.Equal(new[] { "Dung" }, selected.Response!.Candidates.Select(c => c.FullName));

        var soft = await Suggest(w, Sid.P2, AsAdmin);
        Assert.Contains(soft.Response!.Candidates, c => c.EmployeeId == Sid.A);
        Assert.Contains(soft.Response.Candidates, c => c.EmployeeId == Sid.B);
        Assert.Equal(2, w.Reqs[Sid.P2].Count);
    }

    [Fact]
    public async Task Selected_skill_outside_project_is_rejected()
    {
        var outcome = await new World().Service.SuggestAsync(Sid.P2, From, To, 10, null, AsAdmin,
            requiredSkillIds: [Guid.NewGuid()]);
        AssertError(outcome, "INVALID_REQUIRED_SKILL", 400);
    }

    private static readonly DateOnly From = new(2026, 12, 1);
    private static readonly DateOnly To = new(2026, 12, 31);

    private static readonly SuggestionScope AsAdmin = new(true, null);
    private static readonly SuggestionScope AsPm = new(false, Sid.PmEmp);
    private static readonly SuggestionScope AsOtherPm = new(false, Sid.OtherPm);
    private static readonly SuggestionScope AsPmNotLinked = new(false, null);

    private static Task<SuggestionOutcome> Suggest(
        World w, Guid project, SuggestionScope scope, int limit = 10, decimal? pct = null,
        DateOnly? from = null, DateOnly? to = null)
        => w.Service.SuggestAsync(project, from ?? From, to ?? To, limit, pct, scope);

    private static void AssertError(SuggestionOutcome o, string code, int status)
    {
        Assert.Null(o.Response);
        Assert.NotNull(o.Error);
        Assert.Equal(code, o.Error!.Code);
        Assert.Equal(status, o.Error.Status);
    }

    // ---------------- Ket qua dung ----------------

    [Fact]
    public async Task Admin_nhan_danh_sach_dung_thu_tu_va_diem()
    {
        var o = await Suggest(new World(), Sid.P2, AsAdmin);

        Assert.Null(o.Error);
        var c = o.Response!.Candidates;

        // Anh: 45+25+12+10=92. Dung: tru 25*3/31 ->89.6.
        // Binh: .625*45+.4*25+.6*20+10=60.125 ->60.1.
        Assert.Equal(new[] { "Anh", "Dung", "Binh" }, c.Select(x => x.FullName));
        Assert.Equal(new[] { 92.0m, 89.6m, 60.1m }, c.Select(x => x.Score));
    }

    [Fact]
    public async Task Tra_ve_thong_tin_chung_cua_du_an()
    {
        var o = await Suggest(new World(), Sid.P2, AsAdmin);

        Assert.Equal(Sid.P2, o.Response!.ProjectId);
        Assert.Equal(From, o.Response.Range.From);
        Assert.Equal(To, o.Response.Range.To);
        Assert.Equal("Dev", o.Response.RequiredPositionName);
    }

    [Fact]
    public async Task Nguoi_tai_96_bi_loai_vi_khong_nhan_noi_phan_cong_toi_thieu()
    {
        var o = await Suggest(new World(), Sid.P2, AsAdmin);

        Assert.DoesNotContain(o.Response!.Candidates, x => x.FullName == "Cuong");
    }

    [Fact]
    public async Task Co_allocationPct_thi_loc_theo_phan_bo_do()
    {
        // Binh tai 60 + 45 = 105 nen bi loai; Anh va Dung con lai.
        var o = await Suggest(new World(), Sid.P2, AsAdmin, pct: 45m);

        Assert.Equal(new[] { "Anh", "Dung" }, o.Response!.Candidates.Select(x => x.FullName));
    }

    [Fact]
    public async Task Ngay_nghi_di_vao_ket_qua_va_canh_bao()
    {
        var o = await Suggest(new World(), Sid.P2, AsAdmin);

        var dung = o.Response!.Candidates.Single(x => x.FullName == "Dung");
        Assert.Equal(3, dung.LeaveDays);
        Assert.Contains("LEAVE_OVERLAP", dung.Warnings);
    }

    [Fact]
    public async Task Tai_85_thi_co_canh_bao_NEAR_FULL()
    {
        var w = new World();
        w.Load[Sid.B] = 85m;

        var o = await Suggest(w, Sid.P2, AsAdmin);

        var binh = o.Response!.Candidates.Single(x => x.FullName == "Binh");
        Assert.Contains("NEAR_FULL", binh.Warnings);
    }

    [Fact]
    public async Task Limit_cat_danh_sach()
    {
        var o = await Suggest(new World(), Sid.P2, AsAdmin, limit: 2);

        Assert.Equal(new[] { "Anh", "Dung" }, o.Response!.Candidates.Select(x => x.FullName));
    }

    [Fact]
    public async Task Khong_co_nhan_vien_nao_thi_danh_sach_rong_khong_loi()
    {
        var w = new World();
        w.Staff.Clear();

        var o = await Suggest(w, Sid.P2, AsAdmin);

        Assert.Null(o.Error);
        Assert.Empty(o.Response!.Candidates);
    }

    // ---------------- Pham vi ----------------

    [Fact]
    public async Task Pm_cua_du_an_duoc_goi_y()
    {
        var o = await Suggest(new World(), Sid.P2, AsPm);

        Assert.Null(o.Error);
        Assert.Equal(3, o.Response!.Candidates.Count);
    }

    [Fact]
    public async Task Pm_ngoai_pham_vi_bi_403()
    {
        var o = await Suggest(new World(), Sid.P2, AsOtherPm);

        AssertError(o, "OUT_OF_SCOPE", 403);
    }

    [Fact]
    public async Task Pm_thieu_emp_id_bi_403_EMPLOYEE_NOT_LINKED()
    {
        var o = await Suggest(new World(), Sid.P2, AsPmNotLinked);

        AssertError(o, "EMPLOYEE_NOT_LINKED", 403);
    }

    [Fact]
    public async Task Pm_goi_du_an_nhap_cua_nguoi_khac_nhan_403_chu_khong_409()
    {
        // Kiem pham vi truoc trang thai: PM khong biet duoc trang thai du an cua nguoi khac.
        var o = await Suggest(new World(), Sid.P3, AsPm);

        AssertError(o, "OUT_OF_SCOPE", 403);
    }

    // ---------------- Du an ----------------

    [Fact]
    public async Task Admin_goi_du_an_nhap_bi_409_PROJECT_CLOSED()
    {
        var o = await Suggest(new World(), Sid.P3, AsAdmin);

        AssertError(o, "PROJECT_CLOSED", 409);
    }

    [Fact]
    public async Task Du_an_khong_ton_tai_bi_404()
    {
        var o = await Suggest(new World(), Guid.NewGuid(), AsAdmin);

        AssertError(o, "PROJECT_NOT_FOUND", 404);
    }

    // ---------------- Loai thanh vien da co trong du an ----------------

    private static void Member(World w, Guid project, params Guid[] ids)
        => w.Allocations.Members[project] = ids.ToHashSet();

    [Fact]
    public async Task Nguoi_da_co_phan_cong_trong_du_an_khong_duoc_goi_y()
    {
        var w = new World();
        Member(w, Sid.P2, Sid.A);

        var o = await Suggest(w, Sid.P2, AsAdmin);

        Assert.DoesNotContain(o.Response!.Candidates, x => x.FullName == "Anh");
        Assert.Equal(new[] { "Dung", "Binh" }, o.Response.Candidates.Select(x => x.FullName));
    }

    [Fact]
    public async Task Thanh_vien_cua_du_an_khac_van_la_ung_vien()
    {
        var w = new World();
        Member(w, Sid.P1, Sid.A);        // Anh o P1, khong lien quan P2

        var o = await Suggest(w, Sid.P2, AsAdmin);

        Assert.Contains(o.Response!.Candidates, x => x.FullName == "Anh");
    }

    [Fact]
    public async Task Moi_nguoi_deu_la_thanh_vien_thi_danh_sach_rong_khong_loi()
    {
        var w = new World();
        Member(w, Sid.P2, Sid.A, Sid.B, Sid.C, Sid.D);

        var o = await Suggest(w, Sid.P2, AsAdmin);

        Assert.Null(o.Error);
        Assert.Empty(o.Response!.Candidates);
    }

    // ---------------- Dau vao ----------------

    [Fact]
    public async Task Ngay_bat_dau_sau_ngay_ket_thuc_bi_400()
    {
        var o = await Suggest(new World(), Sid.P2, AsAdmin, from: To, to: From);

        AssertError(o, "INVALID_RANGE", 400);
    }

    [Fact]
    public async Task Khoang_367_ngay_bi_400()
    {
        var o = await Suggest(new World(), Sid.P2, AsAdmin,
            from: new DateOnly(2026, 1, 1), to: new DateOnly(2027, 1, 2));

        AssertError(o, "RANGE_TOO_LONG", 400);
    }

    [Fact]
    public async Task Khoang_dung_366_ngay_van_hop_le()
    {
        var o = await Suggest(new World(), Sid.P2, AsAdmin,
            from: new DateOnly(2026, 1, 1), to: new DateOnly(2027, 1, 1));

        Assert.Null(o.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public async Task Limit_ngoai_khoang_1_den_50_bi_400(int limit)
    {
        var o = await Suggest(new World(), Sid.P2, AsAdmin, limit: limit);

        AssertError(o, "INVALID_LIMIT", 400);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(101)]
    public async Task AllocationPct_ngoai_khoang_5_den_100_bi_400(int pct)
    {
        var o = await Suggest(new World(), Sid.P2, AsAdmin, pct: pct);

        AssertError(o, "INVALID_PERCENT", 400);
    }

    [Fact]
    public async Task Dau_vao_sai_thi_khong_goi_lookup_nao()
    {
        var w = new World();

        await Suggest(w, Sid.P2, AsAdmin, from: To, to: From);

        Assert.Equal(0, w.Employees.ActiveCalls);
        Assert.Equal(0, w.Skills.BatchCalls);
        Assert.Equal(0, w.Allocations.Calls);
        Assert.Equal(0, w.Leaves.Calls);
        Assert.Equal(0, w.Allocations.ProjectCalls);
    }

    // ---------------- Khong N+1 ----------------

    [Fact]
    public async Task Moi_lookup_chi_duoc_goi_dung_mot_lan_du_co_nhieu_ung_vien()
    {
        var w = new World();
        for (var i = 0; i < 20; i++)
            w.Staff.Add(World.Emp(Guid.NewGuid(), "Ung vien " + i));

        var o = await Suggest(w, Sid.P2, AsAdmin, limit: 50);

        // Ham ky nang tung nguoi nem NotSupportedException, nen neu bi goi thi test da do.
        Assert.Null(o.Error);
        Assert.Equal(1, w.Employees.ActiveCalls);
        Assert.Equal(1, w.Skills.BatchCalls);
        Assert.Equal(1, w.Allocations.Calls);
        Assert.Equal(1, w.Leaves.Calls);
        Assert.Equal(1, w.Allocations.ProjectCalls);
    }
}
