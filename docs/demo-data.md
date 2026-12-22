# Explicit demo data

`tools/Hrms.DemoSeeder` is a privileged console tool, **not** an API endpoint or startup service. It does not migrate, reset, delete or repair an existing database. Back up and inspect the destination before use; do not run against a shared/live environment until the release preflight has passed.

## Contents and ownership

One batch adds 60 fictional employees (one inactive), 6 departments, 20 namespaced skills, 240 employee-skill entries (including unapproved), 12 projects with 3 distinct PM scopes, 36 requirements, 100 assignments (96 current, 4 cancelled historical) and 20 leave requests. Names explicitly say Demo/Giả lập; emails use `example.test`.

Current employee peaks include 90%, 100%, lower utilization and bench. No active allocation exceeds 100%; no employee/project pair is duplicated. Approved full-month and partial leave cases are included; system-seeded overlap acknowledgement is explicitly labelled, never attributed to a person. Closed/cancelled/draft/paused projects have no active allocations. Invalid overload is demonstrated by a rejected request, not persisted bad data.

IDs derive deterministically from batch/type/index (not security identifiers). Codes/catalog names are batch-prefixed to avoid adopting existing rows. The month anchor is persisted in `org.demo_seed_batches` on first successful application, together with version and completion time. Same batch is then a no-op even in another month, preserving user edits and audit counts. Never change the batch ID just to refresh dates on shared data: another batch adds another dataset and uses extra capacity.

Organization/project audit uses the existing automatic `ActorKind=System` mechanism. Assignment audit uses `SeedCreated`, empty actor GUID and a `System seed batch …` reason; there is no invented user action. Existing rows/history remain untouched.

## Run

Apply reviewed additive migrations separately first. Supply secrets through the process environment from a secure local source, not CLI arguments, source files or chat:

- `HRMS_SEED_CONNECTION`: SQL Server connection string, least privileges necessary for this approved bootstrap (including batch-table creation).
- Optional `HRMS_SEED_ANCHOR`: `yyyy-MM-dd`; defaults to current UTC month. Used only for a new batch.
- Account command only: `HRMS_DEMO_ADMIN_PASSWORD`, `HRMS_DEMO_PM_PASSWORD`, `HRMS_DEMO_EMP_PASSWORD`. At least 14 characters, Identity complexity policy; repository demo passwords refused. Use distinct strong passwords for public demos and provide them privately.

```powershell
dotnet run --project tools/Hrms.DemoSeeder -- data --server localhost --database Hrms_Test_YOUR_OWN_DATABASE --batch YOUR-STABLE-BATCH-GUID
dotnet run --project tools/Hrms.DemoSeeder -- accounts --server localhost --database Hrms_Test_YOUR_OWN_DATABASE --batch YOUR-STABLE-BATCH-GUID
```

Both server and database must exactly match the supplied connection target (case-insensitive); system databases are refused. The tool prints no connection strings/passwords. It prints batch/anchor/allocated data+log sizes and usernames only. Generic failure output intentionally suppresses provider exceptions that may contain secrets; diagnose locally without publishing secrets.

The separate `accounts` command creates one Admin, three ProjectManagers and one Employee linked to batch employee IDs, using established ASP.NET Identity. It requires a completed data batch. Existing matching accounts are verified only: no password reset, unlock, activation or privilege change. A conflicting existing account stops the transaction. Do not expose the demo application between data and account provisioning: projects need active linked PM accounts before normal management actions.

## Safety gates

- Pending migrations/missing schema stop the operation; no auto-migration.
- Existing invalid allocation range/pct, inactive/missing references, out-of-project dates, overlapping duplicate assignments or daily overload stop the seed. Existing incompatible data requires separate owner-approved remediation.
- All batch additions, audits and batch marker share one SQL transaction. The seed and account commands serialize against each other with a transaction-owned application lock. Run in a maintenance window with ordinary writes paused; it is not a replacement for live migration coordination.
- Identifier/code collisions stop rather than overwrite/adopt data. No broad reset or cleanup command exists.
- Data-file allocation must fit 30 MB, and used data must leave a conservative 5 MB pre-seed reserve. Size is checked again before commit. Log allocation is reported separately; verify the host's actual quota interpretation before deployment. No shrink or growth-limit changes are made.

## Local evidence

`DemoSeederTests` exercises a real isolated SQL database: deterministic counts/IDs, valid load, seed twice across months, unchanged unrelated rows, retained user edits, system audit, wrong-target refusal, collision/overload rejection, and separate idempotent account provisioning without resetting passwords. Hosted execution and capacity are separate deployment gates, not established by local tests.

Local run on 23 December 2026: all 6 seeder tests passed; complete backend solution **241 passed / 0 failed**. After seeding twice, isolated SQL reported **8.00 MB allocated data / 8.00 MB log**. Fixture database was dropped after the test. This is not a measurement of Somee's existing database.
# Presentation maintenance

`refresh-presentation --server <confirmed-server> --database <confirmed-db> --batch <guid>` is an explicit console-only maintenance command using `HRMS_SEED_CONNECTION`. It replaces the original artificial employee/project/department labels with natural fictional names and synchronizes only the five owned account display names. It requires an existing completed version1 batch, deterministic IDs/codes, and exact original or already-refreshed labels. Any missing/edited label or changed account ownership aborts the transaction. It does not change passwords, usernames, IDs, allocation values, or unrelated records. Normal `data` repeats still preserve user edits and do not perform this correction. Employee/project changes append system audit snapshots; existing history is not rewritten.
