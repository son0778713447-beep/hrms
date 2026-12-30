# TrioFlow HRMS Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Ship the approved navy/teal interface with the demo's motion, dimensional TrioFlow artwork and centered authentication feedback through the existing Chrome tab on Somee.

**Architecture:** Start from `d43c2cf`, the latest application and staffing UI. Share a brand component and notification surface. Use real authentication, scoped dashboard queries and existing features. Publish the frontend overlay only.

**Tech Stack:** React, TypeScript, Ant Design, React Router, Vitest, Chrome, Somee.

**Spec:** `docs/ui-screens.md`, `docs/business-release-evidence.md` (deployment procedure), the running preview (`../ui-preview/frontend/src/features/preview/PreviewPage.tsx`, `preview.css`) and the user's four corrections. The login artwork is the sole exception to the preview's flat-art direction.

## Global Constraints

Keep existing API, auth, role boundaries, aggregate-only overview, CRUD, portal credit and banner. No public preview fixtures. Preserve existing worktrees. No credentials in artifacts.

## Review Focus

- Success only after login resolves, no artificial navigation delay or duplicate submission.
- Wrong credentials differ from network failures and preserve a retryable form.
- Logout clears scoped cache and previous destination and gives immediate confirmation.
- Keyboard retry, mobile banner clearance, runtime reduced motion and navigation across different menus.
- Rollback copy and asset integrity before switching the production HTML.

### Task 1: Implement and verify the real UI

- [x] Inspect deployed version, API contracts and unmodified baseline (56 tests).
- [x] Add/run an auth journey regression before changing `frontend/src/features/auth/LoginPage.tsx` and `frontend/src/app/AppLayout.tsx`.
- [x] Share `frontend/src/shared/ui/Brand.tsx` and `AuthNotice.tsx`; adapt tokens, shell, dashboard and login surfaces. Retain live scoped queries, existing dialogs and routes.
- [x] Compare the reference and actual navigation: menu clicks currently bypass the router transition, leaving only a 5px entrance. Error toast overlaps the mobile brand.
- [x] Verify existing baseline build, 58 frontend tests and 249 backend tests. Save verified rollback HTML and 36 static files.

### Task 2: Reproduce the demo's page, selection and panel motion

**Files & interfaces:** `frontend/src/app/AppLayout.tsx` and dashboard links consume the existing `useReducedMotion(): boolean`. `frontend/src/shared/ui/WorkspaceMotion.tsx` and `frontend/src/shared/styles/motion.css` own page transitions; `frontend/src/app/app.css` and `frontend/src/features/dashboard/dashboard.css` own the matching UI states.

- [x] Add a built-SPA Chrome regression in `scripts/test-trioflow.cjs`: after a menu click `assert.deepEqual(durations, [160, 340, 300])` for exit, entry and menu selection. Confirm failure on the old build.
- [x] Opt into React Router View Transitions for internal navigation. Isolate login motion from page transitions, match `cubic-bezier(.2,.75,.25,1)` and -6px / 14px, avoid double entrance, preserve row and fallback motion. Match the preview's panel open/close and chart switch.
- [x] Build and run `node scripts/test-trioflow.cjs` in local Chrome; check repeated route changes, mobile, no double animation and reduced motion. Commit the real shell and dashboard.

### Task 3: Center the result and animate the three-part logo

**Files & interfaces:** `frontend/src/features/auth/{AuthNotice,LoginPage}.{tsx,css}`, `AuthContext.tsx`, `LoginArt.tsx` and `LoginArt.css`. `AuthNotice` takes `kind: 'in' | 'out' | 'error'`, existing title, detail and dismiss callback. `LoginArt()` renders decorative perspective layers only.

- [x] In `frontend/src/features/auth/AuthFeedback.test.tsx` test `expect(document.activeElement).toBe(screen.getByLabelText('Mật khẩu', { exact: true }))` after retry. In Chrome check the 3D scene, centered error and two distinct success states; reproduce the missing behaviors.
- [x] Use layered CSS 3D, SVG lighting and pointer tilt with a static reduced-motion pose. Keep submit above the 65px host slot at 390x667. Use centered feedback with animated result symbols, keyboard dismissal, immediate route changes, and error retry focused on the form.
- [x] Run `npm --prefix frontend test -- --reporter=dot`, `npm --prefix frontend run lint`, `npm --prefix frontend run build`, Chrome motion and modal checks. Inspect desktop and mobile captures. Commit reviewed frontend and regression files.

### Task 4: Release via the hosting panel

**Files & interfaces:** `scripts/publish-somee.ps1` produces `artifacts/somee/<id>/release-manifest.json` consumed by `scripts/test-publish-somee.ps1`. Upload only the frontend delta and padded HTML.

- [x] Check `git status --porcelain`, run publish and validate manifest (`dirtySource=false`, all hashes match). Done 24 Dec 2026 for artifact `20261224T062716509Z-5c5b42d` (commit `5c5b42d`, manifest `037509…f0596`); see `docs/business-release-evidence.md` → “TrioFlow frontend rollout”.
- [x] Recheck rollback HTML and static files. In the user's open Google Chrome tab, confirm `hrms-demo-son.somee.com` and `wwwroot`, upload new assets then compare bytes before switching `index.html`. On 24 Dec 2026 no upload or `index.html` switch was needed: hosted 10/10 non-HTML frontend files matched the artifact manifest hashes and live `/login` HTML began with the artifact `index.html` byte-for-byte; the File manager showed 69 hosted entries and nothing was overwritten, so no rollback restore was required.
- [x] Verify live HTTPS login, direct SPA route, health, brand, credit and single provider injection. Restore the verified HTML if cutover fails. Verified 24 Dec 2026 (HTTPS with default cert validation, routes `/`, `/login`, `/employees`, `/projects`, `/allocations`, `/reports`, `/staffing`, `/users` 200; `/api/health` 200; `/api/org/employees` 401; single provider loader, Somee credit, brand assets matched). Details and unclaimed checks (user visual acceptance, PM/Employee hosted matrix, physical phone, restore, independent PR approval/CI/merge) are recorded in `docs/business-release-evidence.md`.
- [x] User-required popup restoration `0d2a088`: restored and polished login/logout success popups (confetti, TrioFlow pill, gradient border/panel/heading, enhanced medallion/action, auto-dismiss/Escape/focus), keeping the unchanged login-failure error dialog/keyboard retry and the 409 deactivation warning modal. Targeted **3 files / 5 tests**, full frontend **20 files / 60 tests**, lint (existing warning only), build, native-Chrome `test-trioflow.cjs`/`test-login-layout.cjs` passed; pre-existing `test-azure-visual-fidelity.cjs` line-96 mobile login-art height failure (124 vs 174) remains unrelated. Clean artifact `20261224T092157744Z-0d2a088` (`dirtySource=false`, 73 files / 17,635,590 bytes, manifest SHA-256 `94667ac9…89996`); uploaded two new hashed assets first then `index.html` last, rollback copies retained under `artifacts/somee-upload-0d2a088/rollback/`. Live HTTPS verify passed (10/10 hashes, `/login` 200 `no-store`, one loader, Somee credit, new assets referenced, `/api/health` 200, `/api/org/employees` 401, config/source 404, TLS valid). Hosted UX at 1440x1000/390x667 passed: error dialog + Escape/Enter retry, attractive login/logout success popups with auto-dismiss, 409 warning modal + inline alert, employee remained `isActive: true`, zero page errors, 10 screenshots. PR #51 at head `0d2a088` had 4/4 green exact-head checks, zero reviews, `blocked` awaiting independent approval; no self-approval or merge.
- [x] Follow-up UX correction `84e5b06` (superseded for popups by `0d2a088`): removed login/logout success popups (error dialog and keyboard retry intact) and added the `LIVE_ASSIGNMENTS` deactivation warning modal with inline alert retained. Targeted **2 files / 9 tests**, full frontend **20 files / 60 tests**, lint (existing warning only), build and native-Chrome regressions passed. Clean artifact `20261224T084141889Z-84e5b06` (`dirtySource=false`, 73 files / 17,631,461 bytes, manifest SHA-256 `71990C…ED727`); uploaded only the two new hashed assets and `index.html` last, with rollback copies retained. Live HTTPS check passed (10/10 non-HTML hashes, `/login` 200 `no-store`, one provider loader, Somee credit, `/api/health` 200, `/api/org/employees` 401, unknown config/source/static 404, TLS valid). Hosted Admin acceptance passed at 1440x1000/390x667 with no overflow and 12 screenshots; hosted UX checks at both sizes verified error-dialog retry, zero success popups, exact 409 warning modal/`Đã hiểu`/inline alert and `isActive: true`. Exact-head mobile modal check: save button initially at 858–898, wheel scroll (`scrollTop` 345) brings it to 513–553 with real hit-test; desktop 850–890 hit-test passed. PR #51 on this head had green exact-head CI (4/4 checks), zero reviews and was blocked awaiting independent approval. Remaining unclaimed gates are listed in `docs/business-release-evidence.md`.
