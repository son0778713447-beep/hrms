using Hrms.Modules.Allocation.Data;
using Hrms.Modules.Allocation.Services;
using Hrms.Shared.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Hrms.Allocation.Tests;

public class UpdateAssignmentTests
{
    [Fact]
    public async Task Current_project_owner_is_rechecked_inside_write_for_create_update_and_cancel()
    {
        var (db, svc) = Make();
        var formerManager = Guid.NewGuid();
        var denied = await svc.CreateAsync(new(P1, Emp, 30m, D("2026-12-10"), D("2026-12-20")),
            Actor, managerEmployeeId: formerManager);
        AssertError(denied, "OUT_OF_SCOPE");
        Assert.Empty(await db.Assignments.ToListAsync());
        var created = await svc.CreateAsync(new(P1, Emp, 30m, D("2026-12-10"), D("2026-12-20")), Actor);
        var update = await svc.UpdateAsync(created.Id!.Value, Req(40m, "2026-12-10", "2026-12-20"),
            Actor, managerEmployeeId: formerManager);
        AssertError(update, "OUT_OF_SCOPE");
        var cancel = await svc.CancelAsync(created.Id.Value, Actor, managerEmployeeId: formerManager);
        Assert.Equal("OUT_OF_SCOPE", cancel.Error?.Code);
        Assert.Equal(30m, (await db.Assignments.SingleAsync()).AllocationPct);
        Assert.True((await db.Assignments.SingleAsync()).IsActive);
        Assert.Single(await db.AssignmentAudits.ToListAsync());
    }

    [Fact]
    public async Task Override_create_update_remove_overlap_retains_all_historic_events()
    {
        var (db, svc) = Make(leave: LeaveOn12And13());
        var created = await svc.CreateAsync(new(P1, Emp, 30m, D("2026-12-10"), D("2026-12-20"),
            "Khach hang yeu cau gap"), Actor);
        Assert.Null(created.Error);
        var updated = await svc.UpdateAsync(created.Id!.Value,
            Req(40m, "2026-12-10", "2026-12-20", "Da thong nhat voi nhan vien"), Actor);
        Assert.Null(updated.Error);
        var cleared = await svc.UpdateAsync(created.Id.Value, Req(40m, "2026-12-20", "2026-12-31"), Actor);
        Assert.Null(cleared.Error);
        var events = await db.AssignmentAudits.OrderBy(a => a.OccurredAt).ToListAsync();
        Assert.Equal(new[] { "Created", "Updated", "Updated" }, events.Select(a => a.Action));
        Assert.All(events, a => Assert.Equal(Actor, a.ActorId));
        Assert.Null(events[0].BeforeJson);
        Assert.Equal("Khach hang yeu cau gap", events[0].Reason);
        Assert.Contains("Khach hang yeu cau gap", events[1].BeforeJson!);
        Assert.Contains("Da thong nhat voi nhan vien", events[2].BeforeJson!);
        Assert.Null((await Reload(db, created.Id.Value)).OverrideNote);
    }

    [Fact]
    public async Task Failed_validation_saves_neither_assignment_nor_audit()
    {
        var (db, svc) = Make();
        var result = await svc.CreateAsync(new(P1, Emp, 7m, D("2026-12-10"), D("2026-12-20")), Actor);
        AssertError(result, "ASSIGN_PERCENT_INVALID");
        Assert.Empty(await db.Assignments.ToListAsync());
        Assert.Empty(await db.AssignmentAudits.ToListAsync());
    }

    [Fact]
    public async Task Overload_is_not_overrideable()
    {
        var (db, svc) = Make();
        await Seed(db, P2, 80m, "2026-12-10", "2026-12-20");
        var result = await svc.CreateAsync(new(P1, Emp, 30m, D("2026-12-10"), D("2026-12-20"),
            "Duoc phep cua quan ly"), Actor);
        AssertError(result, "ALLOC_OVERLOAD");
        Assert.Single(await db.Assignments.ToListAsync());
        Assert.Empty(await db.AssignmentAudits.ToListAsync());
    }

    [Fact]
    public async Task Audit_events_cannot_be_changed_or_deleted()
    {
        var (db, svc) = Make();
        await svc.CreateAsync(new(P1, Emp, 30m, D("2026-12-10"), D("2026-12-20")), Actor);
        var audit = await db.AssignmentAudits.SingleAsync();
        audit.Reason = "rewritten reason";
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        db.Entry(audit).State = EntityState.Unchanged;
        db.AssignmentAudits.Remove(audit);
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 1)]
    public async Task Notify_distinct_employee_and_pm(bool managerIsEmployee, int expected)
    {
        var (_, svc, ntf) = MakeWithNotify(manager: managerIsEmployee ? Emp : Actor);
        var created = await svc.CreateAsync(new(P1, Emp, 30m, D("2026-12-10"), D("2026-12-20")), Actor);
        Assert.Null(created.Error);
        Assert.Equal(expected, ntf.Calls.Count);
        Assert.Contains(ntf.Calls, c => c.Recipient == Emp && c.Link == "/profile");
        if (!managerIsEmployee)
            Assert.Contains(ntf.Calls, c => c.Recipient == Actor && c.Link == "/allocations");
        Assert.Null((await svc.UpdateAsync(created.Id!.Value, Req(40m, "2026-12-10", "2026-12-20"), Actor)).Error);
        Assert.Equal(expected * 2, ntf.Calls.Count);
        Assert.Null((await svc.CancelAsync(created.Id.Value, Actor)).Error);
        Assert.Equal(expected * 3, ntf.Calls.Count);
    }

    [Fact]
    public async Task Near_limit_has_warning_at_90_percent()
    {
        var (_, svc) = Make();
        var result = await svc.CreateAsync(new(P1, Emp, 90m, D("2026-12-10"), D("2026-12-20")), Actor);
        Assert.Null(result.Error);
        Assert.Equal("NEAR_FULL", result.Warning?.Code);
    }

    [Fact]
    public async Task Near_limit_does_not_bypass_leave_acknowledgement()
    {
        var (db, svc) = Make(leave: LeaveOn12And13());
        var rejected = await svc.CreateAsync(new(P1, Emp, 90m, D("2026-12-10"), D("2026-12-20")), Actor);
        AssertError(rejected, "OVERRIDE_NOTE_REQUIRED");
        Assert.Empty(await db.Assignments.ToListAsync());
        var accepted = await svc.CreateAsync(new(P1, Emp, 90m, D("2026-12-10"), D("2026-12-20"),
            "Nhan vien da dong y"), Actor);
        Assert.Null(accepted.Error);
        Assert.Equal("LEAVE_OVERLAP", accepted.Warning?.Code);
        Assert.Equal("Nhan vien da dong y", (await db.AssignmentAudits.SingleAsync()).Reason);
    }

    private static readonly Guid Emp = Guid.Parse("22222222-2222-2222-2222-222222222203");
    private static readonly Guid P1 = Guid.Parse("55555555-5555-5555-5555-555555555502");
    private static readonly Guid P2 = Guid.Parse("55555555-5555-5555-5555-555555555501");
    private static readonly Guid Actor = Guid.Parse("71f446af-7c88-46e2-d7ab-08df540930f7");

    // Khi BL-09 doi Status sang enum, doi hai hang so nay (va dong tao ProjectSnapshot trong Make).
    private const ProjectStatus Open = ProjectStatus.DangChay;
    private const ProjectStatus Draft = ProjectStatus.Nhap;

    private static DateOnly D(string s) => DateOnly.ParseExact(s, "yyyy-MM-dd");

    // ---------------- Dung moi truong ----------------

    private static (AllocDbContext Db, AssignmentService Svc) Make(
        ProjectStatus projectStatus = Open, bool projectActive = true, bool employeeActive = true,
        Dictionary<Guid, IReadOnlyList<DateOnly>>? leave = null)
    {
        var options = new DbContextOptionsBuilder<AllocDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AllocDbContext(options);

        var employees = new FakeEmployees(new EmployeeSnapshot(
            Emp, "NV003", "Le Hoang Quan", Guid.Empty, "CNTT", "Dev",
            employeeActive, new DateOnly(2022, 1, 1)));

        var projects = new FakeProjects(new ProjectSnapshot(
            P1, "DA002", "Cong thong tin", projectStatus,
            D("2026-12-01"), D("2027-03-31"), Guid.Empty, null, projectActive));

        var leaves = new FakeLeaves(leave ?? new Dictionary<Guid, IReadOnlyList<DateOnly>>());

        // Khi A3 them INotificationWriter va ILogger vao constructor, chi sua dong nay.
        var svc = new AssignmentService(
            db, employees, projects, leaves,
            new FakeNotifications(), NullLogger<AssignmentService>.Instance);
        return (db, svc);
    }

    private static (AllocDbContext Db, AssignmentService Svc, FakeNotifications Ntf) MakeWithNotify(
        bool throwNotify = false, Guid? manager = null)
    {
        var options = new DbContextOptionsBuilder<AllocDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AllocDbContext(options);

        var employees = new FakeEmployees(new EmployeeSnapshot(
            Emp, "NV003", "Le Hoang Quan", Guid.Empty, "CNTT", "Dev",
            true, new DateOnly(2022, 1, 1)));

        var projects = new FakeProjects(new ProjectSnapshot(
            P1, "DA002", "Cong thong tin", Open,
            D("2026-12-01"), D("2027-03-31"), manager ?? Guid.Empty, null, true));

        var leaves = new FakeLeaves(new Dictionary<Guid, IReadOnlyList<DateOnly>>());
        var ntf = new FakeNotifications(throwNotify);
        var svc = new AssignmentService(
            db, employees, projects, leaves, ntf, NullLogger<AssignmentService>.Instance);
        return (db, svc, ntf);
    }
    
    private static async Task<Assignment> Seed(
        AllocDbContext db, Guid project, decimal pct, string from, string to,
        bool active = true, string? note = null)
    {
        var a = new Assignment
        {
            Id = Guid.NewGuid(),
            ProjectId = project,
            EmployeeId = Emp,
            AllocationPct = pct,
            FromDate = D(from),
            ToDate = D(to),
            IsActive = active,
            OverrideNote = note,
            OverrideAt = note is null ? null : DateTimeOffset.UtcNow,
            OverrideBy = note is null ? null : Guid.NewGuid(),
        };
        db.Assignments.Add(a);
        await db.SaveChangesAsync();
        return a;
    }

    private static UpdateAssignmentRequest Req(
        decimal pct, string from, string to, string? note = null)
        => new(pct, D(from), D(to), note);

    private static void AssertError(CreateAssignmentResult r, string code)
    {
        Assert.Null(r.Id);
        Assert.NotNull(r.Error);
        Assert.Equal(code, r.Error!.Code);
    }

    private static Task<Assignment> Reload(AllocDbContext db, Guid id)
        => db.Assignments.AsNoTracking().SingleAsync(a => a.Id == id);

    // ---------------- Thanh cong ----------------

    [Fact]
    public async Task Sua_70_xuong_30_cung_du_an_thanh_cong_va_khong_doi_du_an_nhan_vien()
    {
        var (db, svc) = Make();
        var x = await Seed(db, P1, 70m, "2026-12-10", "2026-12-31");

        var r = await svc.UpdateAsync(x.Id, Req(30m, "2026-12-10", "2026-12-31"), Actor);

        Assert.Null(r.Error);
        Assert.Equal(x.Id, r.Id);
        var saved = await Reload(db, x.Id);
        Assert.Equal(30m, saved.AllocationPct);
        Assert.Equal(P1, saved.ProjectId);
        Assert.Equal(Emp, saved.EmployeeId);
    }

    // ---------------- BR-02, BR-03 ----------------

    [Theory]
    [InlineData(130)]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(3)]
    public async Task Ty_le_sai_thi_ASSIGN_PERCENT_INVALID_va_khong_doi_du_lieu(decimal pct)
    {
        var (db, svc) = Make();
        var x = await Seed(db, P1, 70m, "2026-12-10", "2026-12-31");

        var r = await svc.UpdateAsync(x.Id, Req(pct, "2026-12-10", "2026-12-31"), Actor);

        AssertError(r, "ASSIGN_PERCENT_INVALID");
        Assert.Equal(70m, (await Reload(db, x.Id)).AllocationPct);
    }

    [Theory]
    [InlineData("2026-12-20", "2026-12-20")]
    [InlineData("2026-12-25", "2026-12-20")]
    public async Task Ngay_bat_dau_khong_truoc_ngay_ket_thuc_thi_ASSIGN_INVALID_RANGE(
        string from, string to)
    {
        var (db, svc) = Make();
        var x = await Seed(db, P1, 70m, "2026-12-10", "2026-12-31");

        var r = await svc.UpdateAsync(x.Id, Req(30m, from, to), Actor);

        AssertError(r, "ASSIGN_INVALID_RANGE");
    }

    // ---------------- BR-04, BR-05, BR-06 ----------------

    [Theory]
    [InlineData("2026-12-10", "2027-04-01")]
    [InlineData("2026-11-30", "2026-12-20")]
    public async Task Ngoai_khoang_du_an_thi_ASSIGN_OUTSIDE_PROJECT(string from, string to)
    {
        var (db, svc) = Make();
        var x = await Seed(db, P1, 70m, "2026-12-10", "2026-12-31");

        var r = await svc.UpdateAsync(x.Id, Req(30m, from, to), Actor);

        AssertError(r, "ASSIGN_OUTSIDE_PROJECT");
    }

    [Fact]
    public async Task Du_an_o_trang_thai_Nhap_thi_PROJECT_CLOSED()
    {
        var (db, svc) = Make(projectStatus: Draft);
        var x = await Seed(db, P1, 70m, "2026-12-10", "2026-12-31");

        var r = await svc.UpdateAsync(x.Id, Req(30m, "2026-12-10", "2026-12-31"), Actor);

        AssertError(r, "PROJECT_CLOSED");
    }

    [Fact]
    public async Task Du_an_IsActive_false_thi_PROJECT_CLOSED()
    {
        var (db, svc) = Make(projectActive: false);
        var x = await Seed(db, P1, 70m, "2026-12-10", "2026-12-31");

        var r = await svc.UpdateAsync(x.Id, Req(30m, "2026-12-10", "2026-12-31"), Actor);

        AssertError(r, "PROJECT_CLOSED");
    }

    [Fact]
    public async Task Nhan_vien_da_nghi_viec_thi_EMPLOYEE_INACTIVE()
    {
        var (db, svc) = Make(employeeActive: false);
        var x = await Seed(db, P1, 70m, "2026-12-10", "2026-12-31");

        var r = await svc.UpdateAsync(x.Id, Req(30m, "2026-12-10", "2026-12-31"), Actor);

        AssertError(r, "EMPLOYEE_INACTIVE");
    }

    // ---------------- Ban ghi ----------------

    [Fact]
    public async Task Ban_ghi_khong_ton_tai_thi_ASSIGNMENT_NOT_FOUND()
    {
        var (_, svc) = Make();

        var r = await svc.UpdateAsync(
            Guid.NewGuid(), Req(30m, "2026-12-10", "2026-12-31"), Actor);

        AssertError(r, "ASSIGNMENT_NOT_FOUND");
    }

    [Fact]
    public async Task Ban_ghi_da_huy_thi_ASSIGNMENT_ALREADY_CANCELLED()
    {
        var (db, svc) = Make();
        var x = await Seed(db, P1, 70m, "2026-12-10", "2026-12-31", active: false);

        var r = await svc.UpdateAsync(x.Id, Req(30m, "2026-12-10", "2026-12-31"), Actor);

        AssertError(r, "ASSIGNMENT_ALREADY_CANCELLED");
    }

    // ---------------- BR-09: tu loai tru, trung that, qua tai ----------------

    [Fact]
    public async Task Tu_loai_tru_sua_chinh_no_len_60_khi_co_phan_cong_khac_40_thanh_cong()
    {
        // 50 + 40 = 90. Sua X len 60 thi tong that la 60 + 40 = 100.
        // Neu khong loai chinh X khoi tap so sanh se la 50 + 40 + 60 = 150 va bi tu choi.
        var (db, svc) = Make();
        var x = await Seed(db, P1, 50m, "2026-12-10", "2026-12-31");
        await Seed(db, P2, 40m, "2026-12-10", "2026-12-31");

        var r = await svc.UpdateAsync(x.Id, Req(60m, "2026-12-10", "2026-12-31"), Actor);

        Assert.Null(r.Error);
        Assert.Equal(60m, (await Reload(db, x.Id)).AllocationPct);
    }

    [Fact]
    public async Task Trung_that_voi_phan_cong_khac_cung_du_an_thi_ASSIGN_DUPLICATE()
    {
        var (db, svc) = Make();
        var x = await Seed(db, P1, 50m, "2026-12-10", "2026-12-20");
        await Seed(db, P1, 20m, "2026-12-25", "2026-12-31");

        // Keo dai X den 28/12 thi chong len phan cong cung du an bat dau 25/12.
        var r = await svc.UpdateAsync(x.Id, Req(50m, "2026-12-10", "2026-12-28"), Actor);

        AssertError(r, "ASSIGN_DUPLICATE");
    }

    [Fact]
    public async Task Tong_tai_vuot_100_thi_ALLOC_OVERLOAD()
    {
        var (db, svc) = Make();
        var x = await Seed(db, P1, 50m, "2026-12-10", "2026-12-31");
        await Seed(db, P2, 40m, "2026-12-10", "2026-12-31");

        var r = await svc.UpdateAsync(x.Id, Req(70m, "2026-12-10", "2026-12-31"), Actor);

        AssertError(r, "ALLOC_OVERLOAD");
        Assert.Equal(50m, (await Reload(db, x.Id)).AllocationPct);
    }

    // ---------------- BR-08: canh bao va override ----------------

    private static Dictionary<Guid, IReadOnlyList<DateOnly>> LeaveOn12And13()
        => new()
        {
            [Emp] = new[] { new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 13) },
        };

    [Fact]
    public async Task Trung_ngay_nghi_ma_khong_co_ly_do_thi_OVERRIDE_NOTE_REQUIRED()
    {
        var (db, svc) = Make(leave: LeaveOn12And13());
        var x = await Seed(db, P1, 30m, "2026-12-20", "2026-12-31");

        var r = await svc.UpdateAsync(x.Id, Req(30m, "2026-12-10", "2026-12-20"), Actor);

        AssertError(r, "OVERRIDE_NOTE_REQUIRED");
        // Khong ghi gi khi bi tu choi.
        Assert.Equal(D("2026-12-20"), (await Reload(db, x.Id)).FromDate);
    }

    [Fact]
    public async Task Ly_do_qua_ngan_thi_bi_tu_choi_va_khong_luu()
    {
        var (db, svc) = Make(leave: LeaveOn12And13());
        var x = await Seed(db, P1, 30m, "2026-12-20", "2026-12-31");

        var r = await svc.UpdateAsync(x.Id, Req(30m, "2026-12-10", "2026-12-20", "abc"), Actor);

        Assert.Null(r.Id);
        Assert.NotNull(r.Error);
        Assert.Contains("OVERRIDE", r.Error!.Code);   // file huong dan: ASSIGN_INVALID_OVERRIDE_NOTE
        Assert.Null((await Reload(db, x.Id)).OverrideNote);
    }

    [Fact]
    public async Task Co_ly_do_hop_le_thi_luu_canh_bao_va_ghi_ba_truong_override()
    {
        var (db, svc) = Make(leave: LeaveOn12And13());
        var x = await Seed(db, P1, 30m, "2026-12-20", "2026-12-31");

        var r = await svc.UpdateAsync(
            x.Id, Req(30m, "2026-12-10", "2026-12-20", "  Khach hang yeu cau gap  "), Actor);

        Assert.Null(r.Error);
        Assert.NotNull(r.Warning);
        Assert.Equal("LEAVE_OVERLAP", r.Warning!.Code);

        var saved = await Reload(db, x.Id);
        Assert.Equal("Khach hang yeu cau gap", saved.OverrideNote);   // da trim
        Assert.NotNull(saved.OverrideAt);
        Assert.Equal(Actor, saved.OverrideBy);                        // sub cua nguoi bam
    }

    [Fact]
    public async Task Sua_sang_khoang_khong_con_trung_nghi_thi_xoa_ca_ba_truong_override()
    {
        var (db, svc) = Make(leave: LeaveOn12And13());
        var x = await Seed(db, P1, 30m, "2026-12-10", "2026-12-20",
            note: "Ly do cu cua lan truoc");

        var r = await svc.UpdateAsync(x.Id, Req(30m, "2026-12-20", "2026-12-31"), Actor);

        Assert.Null(r.Error);
        Assert.Null(r.Warning);

        var saved = await Reload(db, x.Id);
        Assert.Null(saved.OverrideNote);
        Assert.Null(saved.OverrideAt);
        Assert.Null(saved.OverrideBy);
    }
    // ---------------- BR-07----------------
    [Fact]
    public async Task Tao_sua_huy_deu_ghi_thong_bao()
    {
        var (_, svc, ntf) = MakeWithNotify();

        var created = await svc.CreateAsync(
            new CreateAssignmentRequest(P1, Emp, 30m, D("2026-12-10"), D("2026-12-20")), Actor);
        Assert.Null(created.Error);
        Assert.Single(ntf.Calls);

        var updated = await svc.UpdateAsync(
            created.Id!.Value, Req(40m, "2026-12-10", "2026-12-20"), Actor);
        Assert.Null(updated.Error);
        Assert.Equal(2, ntf.Calls.Count);

        var cancelled = await svc.CancelAsync(created.Id.Value, Actor);
        Assert.Null(cancelled.Error);
        Assert.Equal(3, ntf.Calls.Count);
        Assert.All(ntf.Calls, c => Assert.Equal(Emp, c.Recipient));
    }

    [Fact]
    public async Task Thong_bao_loi_khong_pha_giao_dich_tao_va_sua()
    {
        var (db, svc, _) = MakeWithNotify(throwNotify: true);

        var created = await svc.CreateAsync(
            new CreateAssignmentRequest(P1, Emp, 30m, D("2026-12-10"), D("2026-12-20")), Actor);
        Assert.Null(created.Error);
        Assert.NotNull(created.Id);

        var updated = await svc.UpdateAsync(
            created.Id!.Value, Req(50m, "2026-12-10", "2026-12-20"), Actor);
        Assert.Null(updated.Error);

        var saved = await Reload(db, created.Id.Value);
        Assert.Equal(50m, saved.AllocationPct);
    }

    [Fact]
    public async Task Thong_bao_loi_khong_pha_giao_dich_huy()
    {
        var (db, svc, _) = MakeWithNotify(throwNotify: true);

        var created = await svc.CreateAsync(
            new CreateAssignmentRequest(P1, Emp, 30m, D("2026-12-10"), D("2026-12-20")), Actor);
        Assert.Null(created.Error);

        var cancelled = await svc.CancelAsync(created.Id!.Value, Actor);

        Assert.Null(cancelled.Error);
        Assert.False((await Reload(db, created.Id.Value)).IsActive);
        var audit = await db.AssignmentAudits.SingleAsync(a => a.Action == "Cancelled");
        Assert.Equal(Actor, audit.ActorId);
        Assert.Contains("\"IsActive\":true", audit.BeforeJson!);
        Assert.Contains("\"IsActive\":false", audit.AfterJson);
    }

    // ---------------- Lookup gia ----------------

    private sealed class FakeEmployees(EmployeeSnapshot employee) : IEmployeeLookup
    {
        public Task<EmployeeSnapshot?> GetAsync(Guid id, CancellationToken ct = default)
            => Task.FromResult<EmployeeSnapshot?>(employee.Id == id ? employee : null);

        public Task<IReadOnlyList<EmployeeSnapshot>> GetActiveAsync(CancellationToken ct = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<EmployeeSnapshot>> GetManyAsync(
            IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => throw new NotSupportedException();
    }

    private sealed class FakeProjects(ProjectSnapshot project) : IProjectLookup
    {
        public Task<ProjectSnapshot?> GetAsync(Guid id, CancellationToken ct = default)
            => Task.FromResult<ProjectSnapshot?>(project.Id == id ? project : null);

        public Task<IReadOnlyList<ProjectSnapshot>> GetActiveAsync(CancellationToken ct = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<ProjectSnapshot>> GetByManagerAsync(
            Guid managerId, CancellationToken ct = default)
            => throw new NotSupportedException();
    }

    private sealed class FakeLeaves(Dictionary<Guid, IReadOnlyList<DateOnly>> data) : ILeaveLookup
    {
        // Dung hop dong: chi tra ngay nghi nam trong khoang hoi, luon co key cho moi id.
        public Task<IReadOnlyDictionary<Guid, IReadOnlyList<DateOnly>>> GetApprovedLeaveDaysAsync(
            IReadOnlyCollection<Guid> employeeIds, DateOnly from, DateOnly to,
            CancellationToken ct = default)
        {
            var result = employeeIds.Distinct().ToDictionary(
                id => id,
                id => (IReadOnlyList<DateOnly>)(data.TryGetValue(id, out var days)
                    ? days.Where(d => d >= from && d <= to).ToList()
                    : new List<DateOnly>()));

            return Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<DateOnly>>>(result);
        }
    }

    private sealed class FakeNotifications(bool shouldThrow = false) : INotificationWriter
    {
        public List<(Guid Recipient, string Title, string Body, string? Link)> Calls { get; } = [];

        public Task WriteAsync(Guid recipientEmployeeId, string title, string body,
            string? link = null, CancellationToken ct = default)
        {
            if (shouldThrow) throw new InvalidOperationException("DB loi");
            Calls.Add((recipientEmployeeId, title, body, link));
            return Task.CompletedTask;
        }
    }   
}

