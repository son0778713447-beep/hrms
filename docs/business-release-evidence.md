# Business release verification

Work is on `feat/business-ready-demo`, in `E:/hrms-worktrees/business-ready-demo`.
This is implementation evidence, not instructor acceptance or a production-readiness certification.
Design and requirements mapping: [approved design](superpowers/specs/2026-12-23-business-alignment-deployment-design.md).

## Visual acceptance HOLD — correction in progress

The user rejected the appearance of the deployed `ae618ab` frontend: its department ring was crowded and its login layout/transition differed from the selected Azure prototype. The functional, security and integrity results below **do not establish visual acceptance**. PR #50 remains unmerged and its description now records this hold.

Correction scope: [visual fidelity design](superpowers/specs/2026-12-23-azure-visual-fidelity-design.md) and [implementation checklist](superpowers/plans/2026-12-23-azure-visual-fidelity.md). Local corrections restore the centered blue/white reference login, real-auth success transition with reduced-motion/unsupported-browser fallback, and at most four department groups with an exact summed “Khác” remainder. These changes have **not been deployed**. Corrected running-app screenshots and prototype comparisons remain in ignored `artifacts/azure-visual-fidelity`; a static screenshot or green test does not substitute for the user's visual acceptance.

Local correction verification: **18 frontend files / 48 tests**, build and lint (existing AuthContext warning only); **75/75** real local API/SQL role/route/viewport checks; four login layout/error sizes; three modal sizes; visual/motion fixture checks across four login sizes, five authentication-motion modes and three chart sizes with zero page errors. Screenshots of the actual local SQL/API overview and prototype/corrected login were inspected. Fresh independent read-only review found a successful-login duplicate-submit race during the new outgoing transition; unit and native-Chrome regressions reproduced RED (two authentication requests), then passed after keeping successful submission locked until unmount. Failed authentication still re-enables the form. This code review is not GitHub approval or visual acceptance. A fresh backend run using `dotnet test Hrms.sln --configuration Release --artifacts-path artifacts/visual-fidelity-dotnet --nologo --verbosity minimal` passed **249/249**; the initial ordinary-output attempt failed before testing because a running local API locked its Release DLLs. Isolated build outputs resolved that infrastructure conflict without stopping the API or changing application code.

## Local navigation and project staffing UX — 23 December 2026

- Scope: [staffing UX plan](superpowers/plans/2026-12-23-project-staffing-ux.md). The sidebar now contains the primary work areas, with project list, staffing needs and candidate search together in contextual tabs. Staffing compares assigned people against the plan separately from each skill gap. Project cards open a shared skill editor with live plain-language summaries, decimal priorities and duplicate validation. A skill shortcut preselects the candidate filter; changing search criteria clears obsolete results. Motion uses brief fades rather than lateral sweeps or zooms; click waves remain disabled.
- Fresh local verification: full worktree frontend suite **20 files / 58 tests passed**; the application suite excluding the separate preview passed **19 files / 56 tests**. Build passed; lint has only the existing `AuthContext.tsx` fast-refresh warning. Full backend suite passed **249/249** with isolated output (`dotnet test Hrms.sln --configuration Release --artifacts-path artifacts/project-staffing-ux/dotnet --nologo --verbosity minimal`). Separate preview-route work in the worktree was preserved, not incorporated into this change; these are worktree checks, not a clean release artifact or exact-head CI.
- `scripts/test-azure-workspaces.cjs` passed **75/75** real local SQL/API role/route/viewport checks (Admin 33 / ProjectManager 27 / Employee 15), plus staffing filtering and skill-to-candidate handoff, keyboard dialog focus return, mobile navigation, runtime reduced motion and logout. No unexpected business API writes, page errors or API/asset failures. Focused staffing layouts were checked at **1440/1280/768/390px**. Actual desktop/mobile overview, project list, staffing detail and skill-dialog screenshots were inspected under ignored `artifacts/project-staffing-ux/browser`.
- `scripts/test-azure-visual-fidelity.cjs` passed **four login sizes, five authentication-motion modes and three chart sizes**, with zero page errors. `scripts/test-modal-layout.cjs` passed save-button hit-testing, required-field validation and Escape at **1440x1000, 768x1000 and 390x667** above a local provider-slot fixture. The fixture does not execute or modify real provider advertising.
- The prior read-only review's important stale-candidate and dialog-focus findings were fixed with RED→GREEN regression tests. Deferred minor issues: a fixed minimum width on the required-skill selector at unusually narrow viewports, and a brief previous visual counter value when reduced motion is switched off. Assistive-technology values remain final and correct. This review is not GitHub approval.
- **Local only:** no upload, push, merge, backend/DB contract change or hosted write acceptance. The deployed Somee frontend remains the source recorded below; the visual HOLD and independent authorized review/exact-head CI requirements still apply.

## Current frontend rollout — 23 December 2026

- Site: <https://hrms-demo-son.somee.com>. Deployed frontend source: **`ae618abfb9b08edb3ac3e8d2841070f54d39ebb8`**, clean package `20261223T073517081Z-ae618ab` (`dirtySource=false`, all 99 package files verified). Only frontend files were uploaded; backend, runtime configuration, secrets, database, TLS and mandatory provider advertising were unchanged.
- Hosted workspace regression: **75/75** role/route/viewport checks (Admin 33 / ProjectManager 27 / Employee 15 at 1440/768/390px). Covers real scoped API counter comparison, rapid navigation, runtime reduced motion, keyboard/Drawer focus, filtering/pagination, required-form validation without writes, confirmation cancellation and logout. No unexpected API/asset failures or page errors; body text measured 15px and table data at least 14px, with no document-wide overflow.
- Hosted login regression: **12/12** normal/required/long mocked-error layouts at 390x1000, 390x667, 768x1000 and 1440x1000, plus successful direct 390x667 real authentication/logout with token clearing. Submit and provider credit do not overlap. Four mocked 401 console messages were expected fixture responses; no unexpected console errors.
- Hosted project-editor regression: **6/6** Admin/PM cases at 1440x1000, 768x1000 and 390x667. After required-field errors, save controls remain clickable above the unchanged provider slot, modal-body scrolling works and Escape closes. **Zero business API writes** were made. Save-button bottom was 878px on desktop/tablet (provider banner starts at 935px) and 553px on mobile (667px viewport). Dialog, login-error, dashboard and long-table screenshots were inspected.
- Exactly **one** provider loader and visible required credit were verified for each role; eight observed loader responses were 200. Desktop screenshots retain the fixed provider banner; mobile screenshots retain the normal-flow credit. No provider DOM, styles or advertising code were hidden, removed or altered.
- Seven hosted boundary checks passed: `/api/health` 200; anonymous `/api/org/employees` 401; unknown API, configuration, source and missing static-file paths 404. A fresh trusted-HTTPS closeout check at **08:07 UTC** reconfirmed all seven responses, all **36 non-HTML frontend hashes**, and the exact 4096-byte candidate HTML prefix followed only by 455 bytes of provider injection. HTML retains `Cache-Control: no-store`, no Last-Modified and no stale tail.

| Deployed artifact | SHA-256 |
| --- | --- |
| Clean package manifest | `EAC9BF9E29B247A8ADEB2E7280B8EADB2A3465AFCAC5A000DFE03232A10928CE` |
| Padded `index.html` (4096 bytes) | `80AB54CEB9527B0E408101AFD04C4FFAF8DD42279BF35DDFCDF757A8D340FF40` |
| `assets/index-B1IGtE9C.css` | `207503869D51E98F92951FECF1141E6CB5EF8292BF6037E18D7B662AB041E193` |
| `assets/index-BBceILCb.js` | `1860FACD7487E991A64CCDCA61755CFA25B5B6CBC88786839CCBA27C2CE417A7` |

- The original 51-file frontend rollback archive remains private (SHA-256 `ECEFEA4D8F794E88CD373FD6D7142EB203195740C9D6F0BDF4E724908191497B`). Its shell was restored and verified during the rejected first attempt described below; no database restore is claimed.
- Application-source CI for `ae618ab` is green: [PR run 51277305675](https://github.com/son0778713447-beep/hrms/actions/runs/51277305675) and [push run 51277298725](https://github.com/son0778713447-beep/hrms/actions/runs/51277298725), frontend/backend successful in both. At **08:05 UTC**, PR [#50](https://github.com/son0778713447-beep/hrms/pull/50) targeted `develop`, was **open, not merged, blocked**, and had no submitted reviews. Independent authorized reviewers `trannhatandeptraibodoiqua-boop` and `Hoangquanle2604` are requested. Evidence-only follow-up commits still require their own exact-head CI before merge; they do not change the deployed application source.
- **Unclaimed:** physical-phone verification, tested backup restore, new hosted CRUD/write acceptance, instructor acceptance or production-readiness certification. Deferred minor: visual counters may briefly show their final value before count-up; accessible/API values remain correct.

## Verified locally

### Azure workspace release (23 December 2026)

- Resumed from committed UI `4cb024d`; the three completed shell/motion/overview tasks were not repeated. White/cyan workspaces retain existing role-aware routes and management features; overview uses four aggregate KPIs and two aggregate charts from the real scoped dashboard API.
- Fresh full backend Release run: **249 passed / 0 failed** (including27 full-host API tests and7 real-SQL integration tests). Fresh frontend: **17 files / 42 tests passed**; production build passes. Lint has no errors and the existing AuthContext fast-refresh warning.
- Reproducible `scripts/test-azure-workspaces.cjs` passes **75 role/route/viewport checks** (Admin33 / PM27 / Employee15 at1440/768/390), plus real-API counter comparison, rapid keyboard navigation, runtime reduced motion, filtering/pagination/focus, Drawer Escape/focus return, required-form errors without writes, user-confirmation cancellation and logout. A separate intercepted-response context checks empty/125%/API error/retry without changing server data. These are local built-SPA tests against an owned generated SQL database, not hosted write acceptance.
- Readability regression observed RED for12px codes/tags,12.5px status/mono and13px headers, then GREEN after fixing child font declarations. All measured visible table text is at least14px, navigation15px, body15px; no document-wide overflow.
- Independent read-only AI review found a row re-entry bug when Ant Design's role Select adds live-region text. Real Select regression RED expected2/actual3 entrances → GREEN with stable row identity. Confirmation dialog click-wave regression and held-login press-scale browser regression also observed RED→GREEN. Browser verification repeated after fixes. AI review is not independent GitHub approval.
- `scripts/test-login-layout.cjs` passes390x1000,390x667,768x1000,1440x1000 with both required-field and long simulated server-error messages; no press-scale, submit is clickable, normal-flow provider credit follows all content. This fixture does not execute the provider's advertising code. Screenshots for normal/empty/overload/error and desktop/mobile tables were inspected and remain ignored under `artifacts/azure-browser`.
- Deferred minor from review: visual counters can briefly show the final number before their count-up begins. Stable accessible final text and actual/API numeric correctness are preserved.
- Historical checkpoint before the Task 4 push: PR [#50](https://github.com/son0778713447-beep/hrms/pull/50) was open against`develop`, remote head`ba2c072`, with **no reviews**. This local evidence alone did not establish deployment or merge; current rollout evidence is recorded above.

### Hosted rollout attempt and modal regression (23 December 2026)

- Clean-source candidate`5788f4e` passed publish validation; all99 package files were checked against the manifest before preparing a37-file frontend-only overlay. The current51-file frontend was downloaded privately for rollback. Neither backend/configuration nor database files were uploaded.
- Assets were uploaded first and34/34 asset hashes matched before HTML cutover. The4096-byte padded HTML then matched the hosted response's first4096 bytes exactly (SHA-256`ED40E3F027E1A504FCD1C0A2991E06B0367D35EBB30474F47E4696BAA6A63472`), followed only by the provider's455-byte injection containing one loader. All36 non-HTML files matched their hashes; no stale HTML tail. HTTPS remained trusted, HTML`no-store`, no Last-Modified.
- Separate hosted checks passed12 login geometry/error cases at390x1000,390x667,768x1000,1440x1000; direct390x667 authentication/logout succeeded with the real API and token clearing. One provider loader and visible credits were retained; advertising loader responses were200, with zero page/unexpected console errors. Seven health/security boundary checks passed, including anonymous`/api/org/employees`401 and unknown/config/source/static404. Error-layout responses were intercepted fixtures, not real bad-password attempts.
- **The rollout was not accepted:** the fuller hosted regression reproduced the provider's fixed banner covering “Lưu dự án” at1440x1000. The modal's save button occupied918–958px while the mandatory banner occupied the bottom65px; its wrapper had no scroll range and a real wheel action could not expose the button. The original frontend HTML/SVGs were restored privately and its exact4096-byte HTML prefix verified over HTTPS. New hashed assets were retained; no backend/DB rollback was attempted.
- `scripts/test-modal-layout.cjs` reproduced the same pointer interception RED against the built application and a local65px slot fixture. Application-owned dialogs now start higher and scroll their body within the viewport, retaining space for the unchanged provider banner; confirmation dialogs keep their own positioning. Regression GREEN at1440x1000,768x1000,390x667, including required errors, actual pointer hit-testing, no writes and Escape. Screenshots inspected. Frontend42/42, build, login-layout regression and full local75-check three-role rerun pass; lint has only the existing AuthContext warning. This fix was committed as `ae618ab`; its clean-candidate rollout and successful hosted re-verification are recorded above.

| Area | Evidence |
| --- | --- |
| Daily peak / average | Allocation and Reporting regressions; disjoint 60% assignments do not become 120% |
| Suggestion rules | 45/25/20/10, level/5, required-skill selection, leave exclusion and tie-break tests |
| Approved skills | Full-host SQL/API test: unapproved skill excluded, approval admits candidate, profile access remains forbidden |
| Assignment integrity | SQL concurrency: existing40 + two40 requests gives one success / one rejection and final80; audit failure rolls back data |
| Scope / session | Real login/JWT: account lock401; changed current role403; employee/PM scope matrix; unlinked PM403 |
| Workload privacy | Global80% retained; foreign assignment/project IDs removed from PM response; interval-scoped membership |
| Manual selection | Independent project-scoped, paginated company candidate search; no contact, assignment or audit fields |
| Employee management | Admin-only create/update; duplicate, invalid department/date/contact rejected; future live work blocks deactivation |
| Project management | Admin/current PM create/update; valid active linked PM required; requirements validated; live work blocks incompatible status/date changes |
| Audit | Organization contact/skill approval/rejection and project changes include actor, UTC, scalar before/after snapshots; no audit write API; ORM append-only guards and SQL rollback tests |
| Ownership change | Previous PM loses history access; new current PM gains access; assignment service rechecks owner under write locks |
| UI workflows | Browser on isolated SQL: employee201, project201, requirements200, manual allocation201; missing leave reason blocked; accepted leave returns LEAVE_OVERLAP; read-only audit shows actor/time/reason/snapshots |
| Responsive / roles | Local Playwright smoke: Admin11 + PM9 + Employee5 routes at 1440/1280/768/390 (100 route/viewport checks); no page-wide overflow, mobile Drawer opens/closes, Employee menu excludes user administration |
| Session cache | Regression observed RED then GREEN: logout removes previously scoped React Query data; login also clears cache |
| Explicit demo seed | 6 real-SQL/pure regressions: deterministic valid dataset, idempotent across months preserving unrelated data/user edits, collision/overload/target refusal, separate linked Identity accounts without password resets; local allocation 8 MB data + 8 MB log |

Latest local backend command: `dotnet test Hrms.sln --configuration Release --nologo --verbosity minimal`.
Result after CI test-target fix: **247 passed, 0 failed**, including 25 full-host API/seeder/hosting and 7 SQL integration tests.
Test databases are generated `Hrms_Test_<guid>` on local SQL Server, created/dropped by their fixture only.
SQL data/log and build caches are on E:. No hosted database was used by these tests.

Frontend: `npm test -- --run`: **13 files / 21 tests passed**; `npm run build` succeeds; `npm run lint` has no errors and the existing AuthContext fast-refresh warning.
Explicit logout navigation regression RED→GREEN: no previous-account protected destination retained for the next account. Final 100-check browser run also rejects unexpected API failures and passed without any.
Browser screenshots use fictional fixture data only, retained in the ignored release workspace. Browser evidence is local, not hosted acceptance.
Known non-blocking warnings: Ant Design static `message` calls cannot consume dynamic theme context; current theme is static.
Employee roster is `/employees`; the previous bench view remains available at `/employees/bench` through a visible link.

Production package validation passed: 99 files / 17,683,706 bytes before manifest; largest frontend asset 207,282 bytes. Source maps/debug/source/Development config are excluded; IIS forces Production. Hosting integration test observed RED404→GREEN200 for SPA routes, with unknown API/static/config/source paths remaining404, protected API401 and no startup admin seed. The published package on isolated local SQL passed another 100 three-role route/viewport checks without overflow or unexpected API failures. This artifact was built from a dirty source tree for local verification only; deployment requires a clean-candidate rebuild.

## Review fix verification

- Historical completed assignments remain intact when an employee becomes inactive or a project closes; seeder repeat/new-batch regression observed RED→GREEN.
- Admin/current PM can opt into inactive projects and retain edit/history actions; Employee cannot broaden project visibility. Real API regression and Admin/PM UI regressions observed RED→GREEN.
- Assignment history checks the referenced project's current PM, even when inactive; ownership transfer immediately revokes the former PM. API regression observed RED403→GREEN200/403.
- Full-suite first rerun exposed an outdated SQL-test lookup stub throwing on `GetAsync`; the stub now supplies a snapshot for the existing authorization matrix. Full solution subsequently passed 245/245.
- Verified Somee IIS pool is 32-bit; publish now targets `net9.0/win-x86/framework-dependent`. Architecture validator observed RED on x64 then GREEN on x86. Clean-candidate rebuild remains required before upload.
- Deferred minor: seeder preflight errors do not yet identify the offending rule/record IDs. It refuses invalid data without rewriting it; diagnosis currently requires read-only SQL review.

## Somee preparation

### Earlier rollout history (superseded by the current frontend rollout above)

- Secure SQL connectivity was verified using provider machine FQDN `vb4300.mgmt.somee.com`, normal trusted certificate validation and `Encrypt=true;TrustServerCertificate=false`; no TLS bypass. Explicit batch seed/account provisioning completed without changing original records. Counts after seed: **76 employees / 18 projects / 103 assignments / 6 accounts**.
- Guarded `refresh-presentation` changed **83 owned display labels** (60 employees, 6 departments, 12 projects, 5 account display names) to natural fictional names. IDs/codes, usernames/passwords, assignments and unrelated data were preserved.
- Enterprise UI `137f160` uses grouped role-aware navigation, breadcrumbs, roster/project identities and responsive tables; local verification: **249 backend tests**, **23 frontend tests**, build passed, existing lint warning only. Final hosted verification is recorded separately below.
- Backend `57c83a6` was uploaded with protected existing configuration after stopping the website; provider confirmed 100 extracted files. Website restarted; HTTPS health **200**, streamed `/login` has `Cache-Control: no-store` without Last-Modified. Normal headless Chrome now loads the login form, resolving the reproduced HTML HTTP/2 failure.
- Streaming also restores the provider's mandatory server-side advertising injection. The earlier bundled fallback loader now duplicates it: browser diagnostics found two loader scripts and `Do_se` recursion from the provider script. Publish validation observed RED for a bundled duplicate then GREEN after removing only the redundant bundled copy. Provider injection is untouched; visible hosted advertisements remain a required gate.
- Three-role hosted smoke is in progress. Initial Admin run completed 44 route/viewport checks without API failures/overflow but exposed the duplicate-provider-loader errors; it is **not a passing hosted smoke result**.
- Clean `a9af1dd` HTML overlay initially left a fragment of the previous longer HTML on the host. A 4096-byte trailing-whitespace HTML overlay removed the stale tail; HTTPS `/` and `/login` retain `no-store`, no Last-Modified and unchanged provider injection. Hosted Chrome then passed **100 checks** (Admin44 / PM36 / Employee20 at 1440/1280/768/390), zero API/asset failures and zero page errors. Exactly one loader and visible credit were verified for each role; desktop screenshot also shows the provider banner. This run authenticates at desktop width before resizing, so it does not establish direct mobile login usability.
- A separate direct 390px login test caught the provider's normal-flow credit intercepting the submit button: fixed-height `#root` ended at 1000px while the login page extended to 1166.5px. Changing only the application's root to `min-height: 100%` lets content expand before the credit without changing provider elements. Built-SPA regression `scripts/test-login-layout.cjs` observed RED overlap, then GREEN content/credit separation and button clickability at **390x1000, 390x667, 768x1000, 1440x1000**. Run after frontend build with `PLAYWRIGHT_MODULE` pointing to an installed `playwright-core` and optional `CHROME_PATH`. Full local backend249/frontend23/build passed; existing lint warning only. Hosted re-verification of this additional fix remains pending.
- GitHub inspection confirms PR [#49](https://github.com/son0778713447-beep/hrms/pull/49) was independently approved by `trannhatandeptraibodoiqua-boop` and merged by the repository owner at **2026-12-23T00:28:34Z**, producing `develop` commit `fe07dcd` with head `57c83a6`. The later loader/mobile fixes require a follow-up PR; no self-approval or protection bypass. CI [51211449777](https://github.com/son0778713447-beep/hrms/actions/runs/51211449777) for `a9af1dd` succeeded, as did the runs for `3191914`, `137f160` and `57c83a6`.

- Existing free subscription `SPID1411294`, website service `MPID5149316`, database service `MPID5149318`; no paid purchase.
- Free Let's Encrypt certificate activated with HTTP/HTTPS binding; HTTPS returned 200 with normal certificate validation (still default host page, not deployed HRMS).
- Certificate renews manually; provider indicates renewal after 2027-02-20.
- Before database mutations, provider Backup reported **“The database was successfully backed up.”** for `hrmsdemo-before-business-release-20261223.bak`. File inventory/download and restore validation are not yet claimed.
- Backup file manager independently lists that file at **6,052,352 bytes**. Remote read-only preflight: SQL Server `16.0.4335.5`, data allocated/used **8.00/5.56 MB**, log allocated/used **8.00/1.04 MB**; 16 employees, 6 projects, 3 assignments, 1 existing account. Allocation percentage/date/reference/lifecycle/duplicate/overload and employee department checks returned no offending IDs.
- Remote history includes data-only `ExpandDemoOrganizationData` and `ExpandDemoProjectData` migrations from commit `a549ff8`, absent from this branch. They must remain recorded and their existing rows preserved; no downgrade/reset is authorized. Existing columns/check constraints were inspected before preparing only the three new audit migrations.
- Clean local artifact: commit `2fcbf3065a980bb36ae47e8e26eaf73a9121b6a9`, `dirtySource=false`, x86, **17,594,835 bytes** before manifest. Build and publish validation passed. Not yet uploaded.
- Applied the three reviewed audit migrations through the authenticated HTTPS SQL console. Verified all three migration entries, preserved both extra data migrations, and retained **16 employees / 6 projects / 3 assignments**. Assignment audit contains **3 ImportedLegacy** snapshots; percentage constraint is enabled and trusted, including the multiple-of-five rule. Post-migration data allocated/used **8.00/5.875 MB**, log **8.00/1.125 MB**. Original default website page was backed up locally outside the repository; database restore has not been tested.
- PR [#49](https://github.com/son0778713447-beep/hrms/pull/49) is open. Initial remote frontend CI succeeded; backend failed because tests confirmed `localhost` while CI supplies `localhost,1433`. Tests now confirm the actual fixture DataSource, without changing production target checks. Collision/overload tests assert the specific refusal reason rather than accepting an unrelated target-validation error; wrong-host/port refusals cover both data and account commands. Local backend **247/247**, frontend **21/21**, lint/build passed (existing lint warning only). An explicit local TCP-port run could not connect to local SQL at port 1433; remote CI must verify that endpoint configuration.
- Direct remote SQL connection with encryption and certificate validation failed with a certificate principal-name mismatch. Validation has not been disabled; remote data/account seeding remains pending secure connectivity.
- The same read-only connection probe using **Microsoft.Data.SqlClient 5.1.6** (the application provider) reproduced SQL error `-2146893022`, certificate principal-name mismatch, with `Encrypt=true;TrustServerCertificate=false`. This is not limited to the earlier PowerShell/System.Data provider. No authenticated seed/upload will proceed until the provider supplies a correctly matching SQL certificate/endpoint or a documented authenticated certificate hostname; no guessed hostname or certificate-validation bypass.
- Rebuilt and validated clean candidate `f7bc3dfadaa9bea118f7eaace0ffed5bc9b6605a`: `artifacts/somee/20261222T223223230Z-f7bc3df`, `dirtySource=false`, `net9.0/win-x86/framework-dependent`, **17,594,835 bytes** before manifest. Manifest SHA-256: `546A83AA1C34939D315897C8E8F0B8AC443BD600B5EDE2D4022D6E4BDA16EAAA`. Candidate is not uploaded. HTTPS root recheck returns 200 and the provider's default page/ad script, not HRMS.
- Remote CI for `f7bc3df` is **green for backend and frontend**, both push run [51187140147](https://github.com/son0778713447-beep/hrms/actions/runs/51187140147) and PR run [51187150898](https://github.com/son0778713447-beep/hrms/actions/runs/51187150898). These results verify the actual Linux SQL TCP1433 fixture configuration. Subsequent evidence-only commits are not included in this candidate's CI/artifact claims.

## Audit boundaries

- Assignment migration imports existing current snapshots as `ImportedLegacy`, without inventing the original actor/history.
- Organization/project audit starts when their additive migrations are applied. No prior history is fabricated or claimed to have been reconstructed.
- Non-HTTP seed/tool writes are explicitly `ActorKind=System`, with empty actor GUID; normal authenticated writes use the account GUID.
- Audit protection covers application/ORM writes; a database administrator still has database-level privileges. No claim of tamper-proof external archival is made.
- Employee and project state changes share SQL application-lock resources with allocation writes; order for allocation writes is employee then project.

## Reproduction and remaining gates

### Reproduce the login browser regression (PowerShell)

Uses an isolated tool installation, not a production dependency. Requires Node20+ and installed Chrome; adjust its executable path for your OS. The fixture serves the real frontend build with a normal-flow provider credit, does not execute the provider's external advertising script, and never submits a login.

```powershell
npm --prefix frontend ci
npm --prefix frontend run build
$tools = Join-Path $env:TEMP 'hrms-browser-tests'
npm install --prefix $tools --no-save --no-audit --no-fund playwright-core@1.66.1
$env:PLAYWRIGHT_MODULE = Join-Path $tools 'node_modules/playwright-core'
$env:CHROME_PATH = 'C:\Program Files\Google\Chrome\Application\chrome.exe'
node scripts/test-login-layout.cjs
```

### Remaining release gates

- PR #50 is the follow-up to merged PR #49. Independent authorized approval and green checks for its final head are required before merge into `develop`; no self-approval or branch-protection bypass. The verified frontend deployment does not mean the feature is already on `develop`.
- After an approved merge, verify its returned SHA and `origin/develop`; compare the deployed application tree with the merged tree and redeploy/retest only if it differs. Only then ask collaborators to commit/stash their work and run `git fetch origin`, `git switch develop`, `git pull --ff-only origin develop`.
- Physical-phone verification remains unperformed; hosted 390px Chrome checks are browser simulations, not a real handset.
- Backup restore validation remains unperformed; no destructive restore was attempted. Final hosted write workflows/capacity checks are not claimed by read-only route smoke.

No production credential, backup, hosted connection string or demo administrator password belongs in this document.
