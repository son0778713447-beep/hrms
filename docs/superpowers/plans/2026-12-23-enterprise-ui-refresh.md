# Enterprise UI Refresh Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox syntax for tracking.

**Goal:** Deliver a coherent enterprise HRMS interface with realistic fictional data.
**Architecture:** Retain existing role-aware routes and Ant Design; improve shared presentation without changing business authorization. Correct seeded names separately from rendering.
**Tech Stack:** React, TypeScript, Ant Design, ASP.NET Core 9, SQL Server.
**Spec:** docs/superpowers/specs/2026-12-23-enterprise-ui-refresh-design.md

## Global Constraints
- Preserve unrelated data, existing permissions and mandatory Somee advertising.
- No fake metrics or decorative controls; no paid services.

## Review Focus
- Multi-role navigation must retain all authorized destinations.
- Nested employee routes must retain correct breadcrumb and selection.
- Long Vietnamese identities must truncate without breaking controls.
- Mobile navigation must preserve keyboard access and logout behavior.
- Data corrections must refuse edited or non-batch rows.

### Task 1: Shared navigation and visual hierarchy
Files: frontend/src/app/AppLayout.tsx, AppLayout.test.tsx, app.css; frontend/src/shared/ui/Icon.tsx.
- [x] Add regression asserting grouped navigation and nested employee breadcrumb; run and observe RED.
- [x] Add line icons, grouped role-filtered menus, breadcrumb and account avatar; style shell without adding dead controls.
- [ ] Run frontend suite, lint and build; inspect desktop/mobile screenshots before deployment.

### Task 2: Core data screens
Files: dashboard, employees, projects feature components/styles.
- [ ] Inspect actual rendered pages, add tests for changed behavior before implementation.
- [x] Align page headings, toolbars, identity cells and primary actions; retain existing API scope.
- [ ] Verify full frontend suite and responsive screenshots for three roles.

### Task 3: Realistic seeded data and hosted delivery
Files: tools/Hrms.DemoSeeder, seeder integration tests, release evidence.
- [x] Test natural unique names and meaningful projects; preserve deterministic IDs/counts.
- [x] Implement a guarded explicit batch correction with expected-value refusal tests; never silently change seed idempotency.
- [ ] Verify SQL tests, preview changed rows, back up and transactionally correct only owned seed records.
- [ ] Publish clean candidate, verify hosted roles/screens/ads and document exact deployment status; PR still needs independent approval.

## Execution evidence
- Frontend 13 files / 23 tests passed; build passed; lint retains only existing AuthContext fast-refresh warning.
- Backend 249 tests passed, including natural-name regression and explicit correction/idempotency/wrong-target/user-edit rollback regression, observed RED→GREEN.
- Local UI with real hosted API: six screenshots/checks at desktop1440/mobile390, zero page errors and zero document overflow. Inspected screenshots; narrowed table columns/actions identified and adjusted, final screenshots still required.
- Explicit remote correction succeeded: 83 labels (60 employees,6 departments,12 projects,5 account display names). Accounts, passwords, IDs, codes, assignments and original non-batch data unchanged. No startup reseeding or frontend label masking. Hosted UI refresh still pending upload.
