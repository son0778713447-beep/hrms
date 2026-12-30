# Azure Workspaces Release Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task, or superpowers:subagent-driven-development if explicitly selected by the user. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Ship the accepted readable Azure design with stronger transitions, summary-only overview, real business data, and a reviewed `develop` merge.

**Architecture:** Keep the existing React router and permission-filtered Ant Design workspaces. Share motion primitives rather than copying the static preview's DOM script; keep real APIs and authentication unchanged. Frontend-only deployment preserves the existing Somee backend/config/database.

**Tech Stack:** React 19, TypeScript, Vite, Ant Design 6, React Query, Vitest, Playwright core, ASP.NET Core 9, existing free Somee hosting.

**Spec:** `docs/superpowers/specs/2026-12-23-azure-workspaces-design.md`

## Global Constraints

- Preserve React/TypeScript/Vite/Ant Design and ASP.NET Core/SQL Server. No new animation dependency.
- Body and table data: 14–16px; navigation 15px; auxiliary text at least 12px; headings 27–29px desktop and 25–27px mobile.
- Overview contains four aggregate KPIs and two compact aggregate charts, no employee rows, project lists, editors, or staffing detail tables.
- Remove click ripples, press-scale, decorative click flashes/sweeps; disable Ant Design's click wave.
- Support `prefers-reduced-motion` initially and when changed at runtime; cancel animation work on unmount, route change, reduced-motion changes and superseding data.
- Login/logout: real authentication timing only, no artificial loading delays.
- Use the existing free Somee website only; preserve runtime configuration, secrets, database, mandatory advertisement and TLS verification.
- Preserve `#root { min-height: 100%; }`; provider credit must follow long mobile login content. No bundled second ad loader.
- Use PRs targeting `develop`; CI and independent review are required before merge. No force push, self-approval or branch-protection bypass.

## Review Focus

- Mixed-role accounts and Employee routes: links and navigation must not expose restricted destinations; add role-matrix assertions in Task 1/3.
- Rapid navigation/filtering while motion runs: no stale transforms, hidden content, duplicate frames or focus loss; Task 2 browser assertions.
- Reduced motion toggled during a counter/transition: cancel running work and show final data immediately; Task 2 assertions.
- Zero populations, API failures and utilization above 100%: truthful text and finite chart geometry; Task 3 assertions.
- Direct 390px login on Somee, including error messages: submit and provider credits do not overlap; Task 5 browser regression.

---

### Task 1: Readable Azure shell and theme

**Files:** Modify `frontend/src/shared/styles/tokens.css`, `frontend/src/shared/styles/theme.ts`, `frontend/src/app/app.css`, `frontend/src/app/AppLayout.tsx`, `frontend/src/app/providers.tsx`, `frontend/src/app/AppLayout.test.tsx`.

**Interfaces:** Consume the existing `useAuth()` session and role-filtered menu. Produce the existing `AppLayout` with the same nested routes, readable theme and disabled click wave; preserve its existing export/signature.

- [ ] Extend `AppLayout.test.tsx` to assert selected nested employee navigation, role-filtered destinations for Admin/PM/Employee and a functioning mobile drawer; retain mixed-role coverage. Update label assertions only when intentionally renaming navigation to “Nhân sự”.
- [ ] Run `npm test -- src/app/AppLayout.test.tsx` from `frontend`; verify new assertions fail for the intended design mismatch rather than missing test setup.
- [ ] Align theme/tokens and replace conflicting legacy shell overrides with the selected white/cyan shell, blue accents and specified typography. Configure `wave: { disabled: true }` through the existing Ant Design provider after checking its installed type. Do not change business authorization or remove destinations.
- [ ] Run the shell tests and `npm run build`. Browser-check computed content/table/navigation text sizes and focus on all three viewport widths.
- [ ] Commit only the task's explicit application/test files after reviewing `git diff`.

### Task 2: Cancellable shared motion without click effects

**Files:** Create `frontend/src/shared/ui/WorkspaceMotion.tsx`, `frontend/src/shared/ui/WorkspaceMotion.test.tsx`, `frontend/src/shared/ui/AnimatedNumber.tsx`, `frontend/src/shared/ui/AnimatedNumber.test.tsx`, `frontend/src/shared/styles/motion.css`; modify `frontend/src/app/AppLayout.tsx`, `frontend/src/features/auth/LoginPage.css`, `frontend/src/features/employees/EmployeeManagementPage.tsx`, `frontend/src/features/projects/ProjectsPage.tsx`, `frontend/src/features/allocation/AllocationPage.tsx`, `frontend/src/shared/ui/HistoryDrawer.tsx`.

**Interfaces:** `WorkspaceMotion({ children, motionKey }: { children: ReactNode; motionKey: string }): ReactElement` wraps routed content; existing pathname is its key. `AnimatedNumber({ value, decimals = 0 }: { value: number; decimals?: number }): ReactElement` renders localized stable accessible final text and an aria-hidden animated visual value.

- [ ] Write tests for counter final values, value changes mid-animation, unmount cleanup, initial/runtime reduced motion and route key replacement. Test that clicks do not create ripple DOM; preserve existing logout-navigation regressions.
- [ ] Run `npm test -- src/shared/ui/WorkspaceMotion.test.tsx src/shared/ui/AnimatedNumber.test.tsx src/app/LogoutNavigation.test.tsx` and capture expected failing cases.
- [ ] Implement motion using CSS and the Web Animations/requestAnimationFrame APIs with cancellation, caps and durations from the spec. Scope row/surface animations to intended data/route identities; do not observe or mutate provider-ad DOM. Preserve Ant Design drawer focus management. Keep logout synchronous and do not add fake loading waits.
- [ ] Run the tests, then browser-check repeated fast route changes, filtering/pagination mid-entry, replay through re-entry, drawer Escape/focus, and reduced motion toggled during an animation. Check animations with `document.getAnimations()` rather than relying only on screenshots.
- [ ] Commit reviewed task files.

### Task 3: Real-data summary-only overview

**Files:** Modify `frontend/src/features/dashboard/DashboardPage.tsx`, `frontend/src/features/dashboard/dashboard.css`; create `frontend/src/features/dashboard/DashboardPage.test.tsx`. Consume unchanged `frontend/src/features/dashboard/api.ts`.

**Interfaces:** Keep `DashboardPage()` and `fetchDashboard(from: string, to: string): Promise<DashboardSummary>`. Use Task 2's `AnimatedNumber` for KPIs. No API/schema changes.

- [ ] Add tests using a mocked `DashboardSummary`: exactly four aggregate KPI articles; no employee/project detail tables; no names from `topOverloaded` rendered; all links valid for each role; loading/error/retry/zero states. Assert utilization `125` remains `125%` in text while gauge drawing is clamped; empty department totals create no NaN/Infinity or fabricated chart slices.
- [ ] Run `npm test -- src/features/dashboard/DashboardPage.test.tsx` and verify intended failures against the old detail-heavy overview.
- [ ] Replace detail tables and long department bars with KPI strip, department-population donut and truthful utilization gauge. Keep source range/calculated timestamp, retry/refresh and scope notice. Use overloaded count rather than inventing a global shortage count from the truncated shortage list. Link real detail routes according to roles.
- [ ] Run dashboard tests and the full frontend suite. Inspect rendered zero/overload/error and ordinary overview screenshots.
- [ ] Commit reviewed task files.

### Task 4: Full application regression and independent review

**Files:** Extend `scripts/test-login-layout.cjs` if required; add `scripts/test-azure-workspaces.cjs` for reproducible local browser checks; update `docs/business-release-evidence.md` with measured results.

**Interfaces:** Browser runner uses `PLAYWRIGHT_MODULE`, `CHROME_PATH` and a documented local base URL. Do not commit credentials or machine-private session files.

- [ ] Add browser assertions for 390/768/1440px: no document overflow; min 14px body/table data; no click ripple/press scale; keyboard navigation; real route entry; all roles and existing CRUD/read-only boundaries. Verify charts and counters settle to final real data values.
- [ ] Run `npm test`, `npm run lint`, `npm run build` in `frontend`; run existing backend test project(s) from the solution. Record actual totals, failures and pre-existing warnings rather than assuming prior counts remain current.
- [ ] Run `scripts/test-login-layout.cjs` and the new browser suite using documented external Playwright/Chrome paths. Inspect screenshots, including login errors and long table data. Exercise relevant empty/error cases without mutating hosted records.
- [ ] Obtain one independent code review of application changes; fix findings and rerun affected checks. Do not equate an AI code review with an independent GitHub approval.
- [ ] Commit tests/evidence and push the feature branch. Update existing PR #50 if keeping its branch, expanding title/body to accurately cover the UI release; otherwise open a dedicated PR whose base includes the required hosting fixes. Do not duplicate or lose `ba2c072`.

### Task 5: Versioned Somee frontend rollout

**Files:** Reuse `scripts/publish-somee.ps1`, `scripts/test-publish-somee.ps1`; update `docs/business-release-evidence.md`. Private rollback/upload/evidence files stay outside version control.

**Interfaces:** Existing deployment package validator and existing Somee site; release source SHA is recorded. Do not change remote database, configuration, TLS, runtime or provider advertising.

- [ ] Build from the committed source with `scripts/publish-somee.ps1`; run `scripts/test-publish-somee.ps1` using its actual parameter contract. Verify manifest SHA/dirty state and no secrets or duplicate loader.
- [ ] Preserve currently deployed frontend files privately for rollback. Prepare a frontend-only overlay with HTML padded to at least 4096 bytes and larger if the current remote file requires it. Keep the existing backend/config files untouched.
- [ ] Upload through the established Somee control panel workflow. Check fetched login HTML and asset hashes against the candidate; verify no stale tail or missing assets. Roll back frontend files if smoke checks fail.
- [ ] Run hosted three-role smoke and direct mobile login tests. For expected 401/404 responses use `context.request.get(..., { failOnStatusCode: false })` instead of `page.goto`; do not suppress TLS validation. Record exactly one loader, visible required ads/credits, no console/API/asset failures, no submit/credit overlap and actual deployed SHA.
- [ ] Save inspected screenshots and measured results. Explicitly leave physical-phone verification and backup-restore verification unclaimed unless separately performed.

### Task 6: Reviewed merge and collaborator handoff

**Files:** Update `docs/business-release-evidence.md` with PR, CI, approval, merge and rollout results; no secrets.

**Interfaces:** Existing GitHub repository `son0778713447-beep/hrms`, PR base `develop`. Use GitHub API if GitHub CLI is unavailable; credentials remain in memory, never logs or files.

- [ ] Check CI for the final head SHA, not the previous `ba2c072` checks. Request an independent authorized review. If no reviewer approval is available, stop at this gate and report the exact open PR; do not self-approve or bypass protection.
- [ ] Once required checks/review pass, merge through the normal PR API and verify returned merge SHA plus `origin/develop`. Retain branch/user changes; no force push or destructive resets.
- [ ] If merge changes the deployed tree, rebuild/redeploy and repeat Task 5 verification; otherwise explicitly record the feature source SHA and merge SHA equivalence for the shipped tree.
- [ ] Tell collaborators to commit/stash their own work, then run `git fetch origin`, `git switch develop`, `git pull --ff-only origin develop`. Do not tell them a merely pushed feature branch is already available on `develop`.

## Plan self-review and execution gate

- Spec mapped to Tasks 1–6; no mockup constants, artificial auth delay, database migration or provider bypass included.
- Existing draft work is under `.superpowers/` and must not be accidentally committed. Do not discard it to obtain a clean package manifest; use an isolated tracked release worktree if needed.
- Recommended execution: native implementation in this session, then one fresh independent review, because the changes share theme/routing/auth interfaces. Review this plan before application edits; visual approval does not mean existing React already matches the prototype.
- Current progress: design/plan recorded; no production UI implementation, upload, new merge or completion claim yet.
