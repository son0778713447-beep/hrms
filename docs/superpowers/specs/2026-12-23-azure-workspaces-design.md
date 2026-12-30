# Azure HRMS workspaces — release design

## Intent and decision record

The user selected the light white/cyan/blue direction inspired by their Kyra reference, then requested larger, higher-contrast text, a summary-only overview, separate detailed workspaces, and stronger transitions. They accepted the expressive mockup with one correction: remove click effects, retaining transitions. They now request deployment to the existing Somee site and a merge so collaborators can pull the code.

Visual reference: `.superpowers/brainstorm/1821-1797990079/content/azure-expressive-motion.html`, building on `azure-readable-workspaces.html`. These are throwaway visual references, not production documents or deployable application files. The earlier enterprise refresh spec is superseded for visual treatment; its data/hosting safeguards remain in force.

## Approaches

1. CSS-only recolor: low effort but leaves the overloaded overview and does not implement the selected transitions.
2. Rebuild the reference as a separate static website: reproduces the mockup but loses real data, authorization, CRUD, and collaboration. Rejected.
3. Adapt the existing React/Ant Design app: chosen implementation approach. Retain routes, API contracts and business features while replacing shell styling, simplifying the overview, and sharing cancellable motion behavior. This is the builder's technical decision, not a request to copy the mockup implementation.

## Visual system

- Preserve React/TypeScript/Vite/Ant Design and ASP.NET Core/SQL Server. No new animation dependency.
- White workspace, pale cyan outer canvas, bright blue primary accents, navy text. Use `#087df5` as an accent; primary text/buttons may use a darker blue where necessary for accessible contrast.
- Body and table data: 14–16px; navigation 15px; auxiliary text at least 12px; headings 27–29px desktop and 25–27px mobile. Do not reproduce the original reference's tiny typography.
- Readable Vietnamese text, visible focus, consistent icons, ample spacing, horizontal overflow contained inside wide tables only.
- Existing role-filtered destinations remain available, including staffing, suggestions, notifications and administration; do not discard real features merely because the preview omitted them.

## Information architecture and real data

Overview contains four aggregate KPIs and two compact aggregate charts, no employee rows, project lists, editors, or staffing detail tables. Keep detail at the existing employee/project/staffing/allocation/report routes.

Use only `DashboardSummary` values: active employees, overloaded employees, mean utilization, active projects; charts may summarize department employee counts and mean utilization. The mockup's project shortages count and department populations are not live values. Do not count the top-N `projectsShortOfPeople` list as the total number of short-staffed projects. Use the existing overloaded KPI rather than fabricate a missing total. Label the chosen KPIs truthfully. A gauge clamps only its drawing to 0–100%; numeric text must still show an actual value above 100% and explain overload. Empty/zero denominators, API errors and missing departments get explicit readable states, never NaN or fake slices.

Employee, project, allocation, staffing, suggestions and reports keep their existing functional queries, filters, validation, pagination and authorized mutations. The redesign must not turn real controls into preview toasts. No new database writes or backend contracts are required for this release.

## Motion contract

- Route entry: directional translate/fade with a small scale, 450–650ms, immediately interactive. Animate entering content, never delay authorization/navigation waiting for an exit animation.
- Employee rows: staggered entrance up to 700ms, approximately 65–85ms increments, capped after eight rows. Animate filtered results and pagination without replaying on every unrelated render.
- Project surfaces/rows: staggered entrance, subtle optional hover lift, 600–850ms maximum. Retain current project management actions rather than replacing them with incomplete static cards.
- Allocation: staggered rows and growing utilization bars where the current view exposes numeric utilization; no invented bars or mock values.
- Drawers/modals: preserve Ant Design focus trapping and close behavior, with layered content entry.
- Overview: animate numbers to actual API values over about 1200ms; draw and lightly rotate ring once, then settle. Screen readers get stable final values, not repeated counter announcements.
- Login/logout: real authentication timing only, no artificial loading delays. Preserve immediate session/cache clearing and cross-account isolation. New-page entry provides the transition rather than keeping protected content mounted after logout.
- Remove click ripples, press-scale, decorative click flashes/sweeps; disable Ant Design's click wave. Keep selected/focus/pressed semantic feedback.
- Support `prefers-reduced-motion` initially and when changed at runtime; cancel animation work on unmount, route change, reduced-motion changes and superseding data. Rapid navigation must not leave hidden or blocked content.

## Hosting, source control and limits

- Use the existing free Somee website only; preserve runtime configuration, secrets, database, mandatory advertisement and TLS verification.
- Preserve `#root { min-height: 100%; }`; provider credit must follow long mobile login content. No bundled second ad loader.
- Build a versioned artifact from committed application source. Retain known-good deployment files privately for rollback. Do not overwrite backend/config for a frontend-only change.
- Somee overlay HTML must be padded to at least the known 4096-byte previous file size; verify no stale tail after upload. Recheck destination size before overwriting.
- Use PRs targeting `develop`; CI and independent review are required before merge. No force push, self-approval or branch-protection bypass. PR #50 currently has passing frontend/backend checks but no review (checked 2026-12-23); it is not merged.
- Deployment and GitHub merge are separate operations. Report actual deployed source SHA and actual merge state; do not claim completion based on local build or HTTP 200 alone.
- Browser checks at 390/768/1440px are not physical-phone verification. Do not claim instructor acceptance or a tested backup restore.

## Release acceptance

Existing tests plus new overview/motion regressions pass; production build and artifact validator pass. Inspect screenshots and real navigation for all roles, verify no JS/API/asset errors, exactly one provider loader and visible required credits, direct mobile login with accessible submit, authentication/logout, and error/empty/reduced-motion states. Verify the final deployed CSS/JS hashes match the release artifact. Publish evidence with limitations and collaborator pull instructions after the merge exists.
