# Azure Visual Fidelity Implementation Plan

> **For agentic workers:** Use `executing-plans` inline; no repeated feature work from the earlier release. Track checklist evidence here and in this plan's ignored ledger.

**Goal:** Correct the rejected chart density and login layout/motion against the existing approved visual reference.
**Architecture:** Keep React, real auth/API and role routes. Bound aggregate chart presentation and replace the old login presentation; use the data router's native view transition for successful login with immediate fallback.
**Tech Stack:** Existing React/TypeScript/Vite/Ant Design, CSS/Web Animations/View Transitions, Vitest, external Playwright/Chrome.
**Spec:** `docs/superpowers/specs/2026-12-23-azure-visual-fidelity-design.md`.

## Global Constraints

- No new dependency, auth delay, mock production values, backend/DB/permissions changes or provider-ad mutation.
- Four aggregate KPIs/two charts; composition at most four groups with exact totals.
- Preserve `#root { min-height: 100%; }`, normal-flow errors/credit, reduced motion and immediate logout.
- User rejected visual acceptance; hold merge/redeployment pending the corrected running-app visual check.

## Review Focus

- Many/tied/shuffled department values: deterministic top-three plus exact remainder; small/empty inputs stay truthful (Task 1).
- Direct 390x667 login: compact artwork, readable controls and reachable submit; errors grow before provider credit (Task 2/3).
- Success/failure/slow auth: no fake timers, duplicate submit or lost redirect; animation follows successful auth only (Task 2).
- Runtime reduced motion/unsupported transitions: visible final UI, no retained frames or blocked inputs (Task 2/3).
- Visual evidence: compare the actual app with the selected reference, not just assertions on geometry (Task 3).

### Task 1: Bound the composition chart

**Files:** `frontend/src/features/dashboard/DashboardPage.tsx`, `dashboard.css`, `DashboardPage.test.tsx`.
**Interfaces:** Unchanged `DashboardSummary`; output at most four `[data-segment]` circles and `.dash-legend li` entries; `Khác` is the sum of the remainder, center remains full population.

- [x] Add a shuffled eight-department fixture expecting largest populations30/20/15 and remainder35, exactly four rows/slices, population100, no lost employees. Cover ties and exactly four groups.
- [x] Run `npm --prefix frontend test -- src/features/dashboard/DashboardPage.test.tsx`; expect crowding regression RED.
- [x] Implement sorted/capped presentation, clear grouping note and balanced legend typography; no data/API changes.
- [x] Rerun targeted and full frontend tests; expect GREEN including empty/overload/role links.

### Task 2: Restore reference login and transition

**Files:** `frontend/src/features/auth/LoginPage.tsx`, `LoginPage.css`, new `LoginPage.test.tsx`, `frontend/src/app/app.css`; browser regression in `scripts/test-login-layout.cjs`.
**Interfaces:** Keep `login(userName, password): Promise<void>`, existing labels/button/redirect. Real request pending disables submit; navigate on success immediately with optional data-router view transition.

- [x] Add actual login-component tests for real validation, pending, error, password reveal and safe redirect. Add built-SPA geometric tests for centered960px blue/white card, mobile compact header, animation entry and no delay; run before changes and inspect expected RED.
- [x] Replace old dark marketing markup/styles with the reference composition, adapting only real fields/copy/accessibility. Keep credit outside expandable root and no ad code.
- [x] Enable successful login card exit/workspace entry via router `viewTransition`; CSS disables root/ad snapshot animation and pointer interception, reduced motion disables named animations. Unsupported browsers keep normal navigation; no timers.
- [x] Run unit suite/build/lint plus login normal/required/long-error cases at four viewports. Verify success/failure/no-preference/reduced-motion in a real browser.

### Task 3: Inspect corrected app and retain honest gates

**Files:** `scripts/test-login-layout.cjs`, release evidence as needed; ignored screenshots/ledger.
**Interfaces:** Actual built application and existing local API; no hosted business writes.

- [x] Inspect reference vs before/after login and dashboard at1440/768/390, many-department chart and reduced motion. Show the corrected running app, not another throwaway promise.
- [x] Run existing modal regression and local three-role workspace regression; record any infrastructure blocker separately from application failures.
- [x] Record actual tests, screenshots, deployed-vs-local state and unresolved visual acceptance. Do not merge or redeploy the rejected version; no self-approval/protection bypass.

Local correction checkpoint: 18 frontend files / 48 tests, build, lint (existing warning), 249 backend tests with isolated outputs, 75 local API/SQL workspace checks, 4 login sizes, 3 modal sizes, 5 authentication-motion modes and 3 chart sizes pass. Independent read-only review's Important duplicate-submit finding reproduced RED and fixed GREEN. Actual reference/corrected app comparison is available under ignored `artifacts/azure-visual-fidelity/compare.html`; local app at `http://127.0.0.1:5173`. User visual acceptance, corrected hosted rollout and authorized PR approval remain separate pending gates.
