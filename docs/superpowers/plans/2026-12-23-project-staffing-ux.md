# Project staffing UX implementation plan

**Goal:** Make staffing decisions understandable from navigation through skill setup and candidate selection. Work in the existing React app on local SQL; keep the visual hold on PR #50.

**Design:** Keep the selected Azure login and use its wordmark, light blue and ink in the shell. Instead of another hierarchy of menu groups, use a short role-aware sidebar and contextual project views ([Linear](https://linear.app/docs/custom-views)). Compare actual assignment with plan and let users drill down ([Asana](https://help.asana.com/s/article/workload-compare-mode?language=en_US)). Keep skill and proficiency together ([Dynamics](https://learn.microsoft.com/en-us/dynamics365/project-operations/resource-management/add-team-members-grid)). Distinguish priority for ranking from a mandatory search criterion. Prefer short changes to indicators and detail content over sweeping row effects. No new dependencies, API, role, CRUD or hosting changes.

## Review focus and steps

- [x] `AppLayout` and tests: managers have five primary work links; users only for admins, profile and notifications in header. Project subviews stay directly addressable; nested employee routes retain selection. Check mobile drawer focus.
- [x] `StaffingPage` and tests: compare assigned and planned headcounts separately from per-skill matches. Cover enough people but missing skills, surplus, no requirements, empty filters, errors, search and scoped links. Show one detailed project at a time.
- [x] `ProjectsPage`, `RequirementsEditor`, `SuggestionPage` and tests: readable project rows; reusable skill dialog with counts, live wording and clear ranking rules. Pass selected skill to search, clear when switching projects. Preserve weight decimals, duplicate validation, authorized actions and pagination.
- [x] `WorkspaceMotion`, dashboard and CSS: replace long lateral stagger and zoom with brief fades and purposeful data highlighting. Check runtime reduced motion, keyboard and stale frames.
- [x] Verify failing tests before implementation, then `npm --prefix frontend test`, lint/build, local three-role and focused browser checks, inspect desktop/mobile and leave the actual app open. No upload or merge.

## Verification and handoff

See [local staffing UX evidence](../../business-release-evidence.md#local-navigation-and-project-staffing-ux--23-december-2026). The final review's important findings (stale candidate results and dialog focus restoration) were reproduced with failing tests, fixed and rechecked. Deferred minors: the required-skill selector has a fixed minimum width on unusually narrow viewports; a visual counter can briefly show its previous rendered value when reduced motion is turned off. Accessible final values stay correct. Visual acceptance, deployment and merge remain on hold.
