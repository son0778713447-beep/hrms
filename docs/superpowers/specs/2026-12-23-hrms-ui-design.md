# HRMS UI implementation direction

The user delegated visual choices and explicitly asked to continue without more questions.
Implementation choice: retain React/Ant Design and existing reusable page/card/status primitives; connect the existing visual shell styles instead of replacing the UI stack.

## Direction and alternatives

- **Chosen:** bright operational dashboard, navy navigation/text, teal accent, restrained borders, consistent forms/tables, responsive drawer navigation.
- A separate UI kit would duplicate the existing Ant Design accessibility/form work and increase deployment size.
- A visual-only polish would leave disabled creation and missing manual allocation workflows; not sufficient for the requested demo.

## Screen structure

```
HRMS / Workforce       | Section / current page       account / logout
Overview               | Page title + short scope note       primary action
People / Bench         | Search / filters / refresh
Projects / Staffing    | Real API data table, loading/empty/error/retry states
Allocation / Suggest   | Edit/create modal; scoped read-only history drawer
Reports / Profile      |
```

On smaller screens the sidebar becomes a labeled navigation drawer. Content stays within viewport; wide tables scroll inside their cards. Forms keep visible labels and keyboard-operable controls.

## Workflows

- Employees: separate roster management from bench, Admin create/edit, scoped profile links, Admin history.
- Projects: Admin/current PM create/edit, requirements editor using real skill catalog, scoped history. Employee read-only.
- Allocation: project/date search against the independent manual candidate endpoint, load and missing-skill/leave warnings, explicit leave acknowledgement reason, final server validation, edit/cancel/history.
- Every successful write invalidates affected React Query data; no fake totals or decorative controls.
- Dashboard/report labels distinguish peak daily load from interval average.

No new brand imagery, service, account or external assets are required. Browser checks cover 1440/1280/768/390 and all three roles on isolated fictional data.
