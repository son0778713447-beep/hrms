# HRMS Business Alignment and Free Release Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Hoàn thiện nghiệp vụ theo nhận xét hướng dẫn, tạo dữ liệu demo, phát hành Somee free và tích hợp GitHub cho nhóm.

**Architecture:** Giữ Modular Monolith, React/Ant Design và SQL Server. Mỗi module sở hữu dữ liệu/audit của mình, giao tiếp qua Hrms.Shared. Kiểm thử domain và SQL/API trước khi đóng gói Production; UI nâng cấp theo bản thiết kế riêng được duyệt.

**Tech Stack:** ASP.NET Core 9, EF Core 9, SQL Server 2022, xUnit, React/TypeScript/Vite/Ant Design, IIS/Somee.

**Spec:** `docs/superpowers/specs/2026-12-23-business-alignment-deployment-design.md`

## Global Constraints
- Không sửa Google Docs, không tuyên bố nhận xét đã được giảng viên nghiệm thu.
- Không mua dịch vụ/thẻ/tên miền, không cam kết SLA production trên hosting free.
- Không xóa thay đổi hoặc dữ liệu có sẵn; không deploy khi test/HTTPS/scope thất bại.
- Ngày lịch bao gồm hai đầu; truy vấn tối đa 366 ngày; phân công from < to.
- Tỷ lệ 5..100 bước 5; Normal <90, Warning 90..100, Overload >100.
- Gợi ý trọng số 45/25/20/10; PM có thể chọn ngoài top nhưng không vượt BR-01..08.
- Không seed phân công active vượt 100%; email giả lập miền example.test.
- Không commit hoặc in JWT secret, connection string, FTP password, backup dữ liệu.
- Dùng nhánh/worktree riêng; không force-push, không reset, chỉ stage file thuộc nhiệm vụ.

## Review Focus
- Hai request đồng thời cho cùng nhân viên: tối đa một request gây vượt tải được lưu (Task 3).
- Khóa/đổi quyền người đã có token: request tiếp theo không dùng quyền cũ (Task 5).
- Hai phân công 60% rời nhau trong một tháng: peak 60%, không overload (Task 1).
- Chọn tay ngoài top, sau đó thay đổi dữ liệu trước lúc lưu: luôn kiểm tra lại (Task 2/3).
- Seed/migration khi đích có dữ liệu cũ: không ghi đè; preflight vi phạm phải dừng (Task 8/10).

## Repository preflight

Đã xác minh origin: `https://github.com/son0778713447-beep/hrms.git`.
Nhánh làm việc hiện tại `fix/demo-polish` ở `34c32d2`; `origin/develop` ở `15d519f`;
`main` chỉ có commit khởi tạo. README quy định `develop` là nhánh tích hợp.

Có worktree khác trên nhánh `sweetsoft-hrms-audit` với các commit `a549ff8`,
`f3608ba`, `49029fd`, đồng thời có thay đổi CHƯA commit trong API/Projects/hosting/tests.
Đây là công việc có sẵn, không phải thay đổi do kế hoạch này tạo ra. Phải đọc và
đối chiếu trước khi tái sử dụng; không commit, stash, xóa hay sửa worktree đó.
Không merge toàn bộ nhánh đó vào nhánh nhóm khi chưa review cả các commit.

`gh` chưa có trong PATH. `git ls-remote origin` đọc được remote; chưa xác minh
quyền push/merge. Có thể dùng GitHub UI đang đăng nhập, không yêu cầu dán token vào chat.

## Task 0: Isolate and inventory reusable work
**Files:** worktree mới qua using-git-worktrees; spec/plan này; `docs/business-release-evidence.md`.
**Interfaces:** consumes current branch + read-only existing audit diff; produces branch `feat/business-ready-demo` with no unrelated changes.
- [ ] Đọc skill using-git-worktrees, tạo worktree từ `fix/demo-polish`; mang đúng spec/plan bằng copy không đổi bản gốc.
- [ ] Đọc diff 3 commit audit và diff chưa commit, ghi bảng reusable/overlap/missing; chỉ chuyển code sau khi test tái hiện lỗi tương ứng.
- [ ] Chạy `dotnet test Hrms.sln --nologo` và frontend `npm ci`, `npm run build`; baseline phải rõ số test và exit code.
- [ ] Commit riêng spec/plan; không `git add .`, không stage file untracked của người dùng.

## Task 1: Daily workload with explicit peak/average
**Files:** `src/Modules.Allocation/Domain/WorkloadCalculator.cs`, `Lookups/AllocationLookup.cs`, `src/Hrms.Shared/Contracts/Lookups.cs`, Reporting contracts/service and corresponding tests.
**Interfaces:** add `Peak(slices, from, to): decimal`, `Average(slices, from, to): decimal`; `WorkloadSnapshot.TotalPercent` retains the peak-compatible field, add `AveragePercent` with a compatible default; update documented meaning everywhere.
- [ ] Add tests `Peak_disjoint_assignments_is_60_not_120`, `Average_includes_idle_days`, `Cancelled_does_not_contribute`, `Empty_range_is_zero`: peak=60 for two disjoint 60% assignments; average=(daily sum)/(inclusive days).
- [ ] Run `dotnet test --filter "FullyQualifiedName~WorkloadCalculatorTests"`; require intended RED before changing domain.
- [ ] Implement functions, update lookup level using peak, dashboard/report utilization using average; retain peak for warning/top load; redact foreign assignment details in Task 5.
- [ ] Run Allocation + Reporting tests; update old assertions only when new semantics are demonstrated by a regression case; commit `fix: calculate workload by daily peak and average`.

## Task 2: Suggestion scoring and mandatory query filters
**Files:** Suggestion domain/service/endpoints/models; `tests/Hrms.Suggestion.Tests/*`; frontend suggestion api/page.
**Interfaces:** extend `SuggestAsync` with selected mandatory skill IDs; keep project-owned requirements immutable during search. `Rank` consumes approved skills, peak/day leave and selected requirement IDs.
- [ ] Add tests `Weights_match_45_25_20_10`, `Expertise_uses_skill_level_not_years`, `No_role_renormalizes`, `Full_leave_excluded`, `Selected_required_skill_needs_min_level`, `Tie_prefers_skill_before_load` with concrete 0.45/0.25/0.20/0.10 weights and 0..100 scores.
- [ ] Run Suggestion tests to RED; implement selection validation (unknown/not-project requirement ->400), scoring/filtering and sort order from spec.
- [ ] Add test: no mandatory query selection leaves project skills soft; selecting one removes under-level/unapproved candidates; partial leave stays warned.
- [ ] Verify no assignment endpoint accepts/trusts rank, score or candidate list; run Suggestion tests and commit.

## Task 3: Assignment audit, locking, warnings and notifications
**Files:** Allocation `AssignmentService`, `AllocDbContext`, `AssignmentAudit` new entity, additive migration, history endpoint; Shared notification contract only if necessary; Allocation SQL integration tests.
**Interfaces:** `CancelAsync(Guid id, Guid actorId, CancellationToken ct)`; actor always authenticated. Append-only audit stores before/after/action/actor/UTC/reason, no write/delete API. `GET /api/alloc/assignments/{id}/history` is scoped.
- [ ] Write tests: override create->update->remove overlap retains all historic audit events; failed validation saves neither assignment nor audit; outside-top valid assignment succeeds; overload never overrideable.
- [ ] RED first; add transactional audit with employee-key SQL locking (`sp_getapplock` Transaction ownership or equivalent verified SQL strategy), same locking for create/update/cancel; no fake InMemory concurrency proof.
- [ ] Add SQL concurrency test using two contexts: existing 40%, two simultaneous +40% candidates ->one success, one409, final daily total80%; log test DB lifecycle, never touch hosted DB.
- [ ] Strengthen CHECK pct modulo5, inspect existing data before migration; preserve old override fields and label imported history honestly.
- [ ] Send create/update/cancel notifications to distinct employee/PM recipients with scoped links; log failure without exposing secrets; test duplicate recipient and failure semantics.
- [ ] Return near-limit warning at90..100 without losing leave-overlap acknowledgement; run Allocation/Notifications tests; commit.

## Task 4: Reusable SQL/API integration harness
**Files:** `tests/Hrms.Api.IntegrationTests/*`, `Hrms.sln`, `.github/workflows/ci.yml`.
**Interfaces:** WebApplicationFactory<Program> using isolated SQL test database; factory injects test configuration without production/demo defaults; typed test auth helpers for Admin/PM/Employee.
- [ ] Add failing API smoke proving routing/auth/scopes, then minimal public partial Program host seam and test project; never add test-only endpoints to production.
- [ ] Execute against local Docker SQL with explicit test database name guard; fixture creates/migrates/drops ONLY its own generated database.
- [ ] Add CI SQL service and backend test/frontend build jobs; fail CI when SQL fixture cannot connect rather than silently skip.
- [ ] Run integration suite locally; commit test harness and workflow.

## Task 5: Consistent authorization and active session state
**Files:** Identity authentication validation, Organization/Projects/Profile endpoints, Allocation workload endpoints, Reporting/Staffing endpoints; SQL/API scope tests.
**Interfaces:** module-owned visibility helpers via Shared read-only contracts, no module reads another module's DbContext. API returns401 invalid/inactive session,403 role/scope,400/409 input conflict.
- [ ] RED tests: Employee cannot list/read others' profiles/skills/projects; PM cannot read/edit foreign projects, foreign audit/contact or leave; PM workload totals include outside load but payload excludes outside assignment IDs.
- [ ] Add session tests login->lock->request=401; login->change role->old privileges denied; implement current user/role verification with established Identity/JwtBearer APIs.
- [ ] Implement spec §8 visibility rules and date boundaries; keep candidate search minimal and permitted only for managed project. Scope bench endpoint rather than exposing full skills roster indiscriminately.
- [ ] Run full API authorization matrix with valid role and out-of-scope IDs, including missing IDs and no employee link; commit.

## Task 6: Organization and project write workflows + history
**Files:** Organization management endpoint/rules/audit/migration; Projects management rules/service/endpoints/audit/migration; corresponding new test projects; Shared cross-module validation contracts.
**Interfaces:** POST/PUT `/api/org/employees`, POST/PUT `/api/proj/projects`, GET/PUT project requirements, read-only scoped history routes. Admin manages employees; Admin/owning PM manages projects; PM assignment to others is Admin-only.
- [ ] RED tests reject duplicate codes, invalid dates/status, inactive/missing PM, invalid skill level/headcount/weight and mutation outside scope.
- [ ] Implement create/update + audit, no hard deletion. Changing employee active state or project date/status checks future live allocations through Shared, conflicts409 require prior remediation.
- [ ] Test skill approval/contact updates also append audit, including existing Profile routes. Admin-only org audit; project audit Admin/current PM only.
- [ ] Run unit and SQL/API tests; additive migrations only; commit.

## Task 7: Professional UI and complete manual workflow
**Files:** AppLayout, app.css, shared styles/theme/tokens/UI; all existing feature pages; new employee management components; frontend component/browser tests.
**Interfaces:** existing React Query API modules and new scoped endpoints; visual direction in separately approved UI spec, not decided by this plan.
- [ ] Add component tests for form required validation and error/empty/loading states; browser scenario creates employee/project/requirements/manual allocation, acknowledges leave with reason and sees audit.
- [ ] Implement cohesive shell/navigation, dashboard, tables/forms and per-feature pages using Ant Design; retain current routes and role-aware menus, never treat hidden menu as authorization.
- [ ] Manual allocation employee search uses minimal permitted candidate endpoint independent of suggestion ranking; update report labels peak/average and query invalidation after every write.
- [ ] Verify desktop1440/1280, tablet768, mobile390: no page-wide overflow, forms keyboard usable, focus/error labels, status text not just color, all visible actions function.
- [ ] Run frontend tests/build and three-role Playwright smoke; screenshot evidence contains fake data only; commit.

## Task 8: Explicit, non-destructive demo seeding
**Files:** `tools/Hrms.DemoSeeder/*`, solution entry, module-owned seed services or privileged bootstrap composition, `docs/demo-data.md`.
**Interfaces:** console entry with explicit target confirmation and seed batch ID; anchor date persisted per batch; credentials read securely outside source. No public seed/reset API.
- [ ] RED tests deterministic IDs, seed twice no duplicate/change, batch date remains stable across months, unrelated row unchanged, no active overload or duplicate overlapping allocation.
- [ ] Implement ~60 employees/6 departments/20 skills/12 projects/~100 assignments/20 leave using fictional data, distinct active/warning/bench cases and multiple PM scopes.
- [ ] Preflight schema/data/size and stop on incompatible data; do not silently fix existing bad rows. New entity audit actor is explicitly system seed.
- [ ] Create three-role demo accounts separately with supplied secure passwords, admin password not repository default; no secret output. Run on isolated local DB twice and measure SQL data/log size.
- [ ] Commit tooling/docs without credentials/generated backups.

## Task 9: Reproducible Production package
**Files:** `src/Hrms.Api/Program.cs`, hosting helpers, `scripts/publish-somee.ps1`, `deploy/README.md`, safe example config, `.gitignore`, `frontend/vite.config.ts`.
**Interfaces:** publish script outputs ignored `artifacts/somee`; React assets under wwwroot; IIS framework-dependent server; API404 remains API404.
- [ ] RED integration tests `/projects` serves SPA, `/api/not-real`404 not HTML, static source/config/secrets not downloadable, production seed disabled.
- [ ] Implement static hosting + constrained SPA fallback and publish script; no Development deployment, no startup auto-migration/seed/reset endpoint.
- [ ] Split frontend assets and check published file sizes/total against Somee terms, preserve mandatory host ads; stop if actual free plan cannot comply.
- [ ] Run publish script, launch package in Production on isolated local DB, run smoke and inspect output for accidental secrets/source/.git. Commit.

## Task 10: Hosted migration, verification and GitHub integration
**Files:** `docs/business-release-evidence.md`, deployment docs; no hosted credentials in repo.
**Interfaces:** existing Somee `hrms-demo-son.somee.com`, DB `hrmsdemo`; origin/develop team integration branch. Use authenticated browser if CLI unavailable; no bypass of branch protections.
- [ ] Inspect actual runtime/HTTPS/free limits and remote DB data using existing authenticated UI; backup before mutations. If preflight/backup/access blocked, report precise blocker rather than overwrite.
- [ ] Apply reviewed additive SQL migrations and explicit seed, upload only validated production output. Confirm cert chain and HTTPS before login; no paid purchase.
- [ ] Run public health plus complete 3-role browser smoke, refresh deep link,404, scoped access and file-availability checks; record deployed commit/artifact hash and DB size.
- [ ] Fresh fetch origin, review diff against latest develop and third-party changes, run full tests/build on exact candidate commit; stage only task-owned files; check staged diff for secrets.
- [ ] Push feature branch and create PR to develop (README integration convention). Merge only with checks/review/protection satisfied; no force or admin bypass. If release policy requires another target, get targeted confirmation before changing it.
- [ ] Verify remote commit/PR merged status and match deployed commit; provide teammates `git fetch origin` then `git switch develop` and `git pull --ff-only origin develop` (warn them to save their own changes first).

## Self-review and execution handoff
- Spec mapped: workload1, suggestions2, assignment audit/concurrency3, test harness4,
  scopes/session5, org/project/history6, UI7, seed8, publish9, hosted/GitHub10.
- Five Review Focus items have regression assertions above; no build-only acceptance.
- UI design is an added request awaiting visual direction approval. Business scope
  already approved; this plan is awaiting user review and execution-method selection
  per writing-plans workflow. Recommend native execution to minimize overhead.
