# Somee release runbook

Target: existing free `hrms-demo-son.somee.com`, SQL database `hrmsdemo`. No new account, purchase, paid upgrade or domain. Keep ASP.NET Core 9, React and SQL Server.

## Build and validate locally

From the E: worktree, run `powershell -File scripts/test-publish-somee.ps1`. It invokes the reproducible publish script and validates the package. Dependencies use the committed npm lockfile; .NET publishes Release `win-x86` matching the verified 32-bit Somee pool, framework-dependent, with no apphost/debug symbols. Build/cache output remains on E:.

Each run creates a fresh ignored `artifacts/somee/<UTC timestamp>-<commit>/` directory, never overwriting an older package. Upload **the contents of one validated directory**, not the parent, source tree, backups or seeder executable. `release-manifest.json` records commit, dirty-source status, file sizes and SHA-256 hashes. A dirty-source artifact is for local testing only: rebuild from the clean final candidate commit before deployment.

The script places React in `wwwroot`, forces IIS `Production`, disables stdout logging, excludes Development/local configuration and rejects source/maps/debug files, obvious secrets, frontend files over a conservative 500 KB budget, or total output over 150 MB. These are package checks, not a replacement for the host's actual accepted limits. No migration or seed runs at startup. There is no seed/reset API.

Somee injects its required advertising into the streamed HTML shell. Do not bundle a second loader: that duplicates the provider's handlers. Do not modify or hide provider elements; verify exactly one loader and visible banner/credits in a normal hosted browser. API JSON and JavaScript assets must remain unmodified.

Application UI routes are explicitly allowlisted (including `/employees/bench`). Refreshing `/projects` returns the SPA; unknown API/static/source paths stay 404 instead of HTML. The SPA is public, but all data operations continue to require current server-side role/scope checks.

## Remote gates — before any mutation

1. Use the existing authenticated dashboard to verify the actual free subscription, ASP.NET Core 9 runtime, IIS application root, storage/transfer/DB+log limits and required ads. Public plan page checked 23 December 2026 advertises 150 MB storage, 5 GB/month transfer, 30 MB data and 30 MB log, with forced ads; dashboard/terms prevail. Sources: <https://somee.com/FreeAspNetHosting.aspx>, <https://somee.com/Legal/138>.
2. Verify HTTPS with a trusted certificate matching this exact hostname. Do not submit login credentials over HTTP or disable certificate validation to pass the check. If free hosting/subdomain cannot provide this, stop public authenticated deployment and report the blocker; do not buy a domain/certificate.
3. Inspect remote schema/migration history, row counts and incompatible data read-only. Securely back up the existing DB and website/config and verify backup availability **before** applying anything. Preserve current data and unrelated files. Missing access/backup is a blocker, not permission to reset.
4. Review additive migration SQL. Resolve incompatible records only with explicit owner approval. Do not restore/reset/shrink or silently rewrite data. Apply migrations in module order Identity → Organization → Projects → Allocation → Notifications.
5. Run the [explicit data/account commands](../docs/demo-data.md) with the confirmed target and stable batch ID, in a maintenance window. Re-check data/log capacity and preserve required ads.

## Secure configuration and upload

`appsettings.Production.example.json` contains only nonsecret examples. Supply `ConnectionStrings__Hrms`, `Jwt__SigningKey` (at least 32 characters), `Jwt__Issuer`, `Jwt__Audience`, `ASPNETCORE_ENVIRONMENT=Production` via the host's protected configuration; allowlist `AllowedHosts` for the deployed hostname. If Somee requires `web.config` environment variables, edit only the private upload copy and never commit or print it. Do not put configuration under `wwwroot`.

Upload only after the above gates pass, using an encrypted management/transfer channel. Preserve required hosting ads; no CSS/JS to hide them, no response manipulation to bypass free-plan restrictions. Never upload database backups or SQL scripts into the public website root. Keep the previous working package/config for rollback. If schema has already changed, rollback application only after compatibility review; no destructive DB restore without separate approval.

## Public verification

Check trusted HTTPS first, then `/api/health`, all built asset requests (including ad-injection effects), refresh deep links, unknown API404, source/config404, anonymous401, three-role workflows and out-of-scope403. Confirm accounts can create/update/cancel allocations, acknowledge leave with reason and see scoped audit/notifications. Verify required ads are present and do not break API JSON/JS. Record URL, time, candidate commit, clean-source manifest hash, DB/log size, backup evidence and actual test results in `docs/business-release-evidence.md`.

Local green tests are not proof of hosted HTTPS/runtime/ads/quotas or instructor acceptance. Do not mark deployment done until those independent gates pass.

Visual acceptance is a separate gate: compare the **running built application** with the selected reference at the same viewport, including login appearance and successful transition, normal/error/mobile states and a realistic number of departments. Passing asset hashes or layout bounds does not prove the selected design was implemented. Do not promote a user-rejected appearance as accepted.

## Azure workspace browser regression

Build the real frontend (`npm --prefix frontend ci`, then `npm --prefix frontend run build`). Install `playwright-core@1.66.1` outside the application and set `PLAYWRIGHT_MODULE` to its absolute module directory, plus `CHROME_PATH` to an installed Chrome executable. No browser dependency or account credential belongs in production source.

`node scripts/test-login-layout.cjs` serves the build with a simulated normal-flow provider credit. It checks390/768/1440px, required-field and mocked long login errors, no press-scale, submit clickability and content/credit separation. It never sends a real login. This does not validate the actual provider injection.

`node scripts/test-azure-visual-fidelity.cjs` serves the real build with local-only API/ad-slot fixtures. It checks the reference960x580px blue/white login card, compact174px mobile artwork, direct390x667 submit above a65px slot, card entry and successful login exit/workspace entry, reduced-motion/runtime-change/unsupported-browser fallback and four-group department totals at1440/768/390px. It holds the mocked auth response to verify that navigation follows success without an added animation delay, and attempts a second submit at the native transition boundary to prevent duplicate authentication. No real account/API/ad loader is used. `HRMS_BROWSER_OUTPUT` controls screenshots/results (default `artifacts/azure-visual-fidelity`); if the ignored approved reference exists locally, before/reference images are captured too. Inspect these alongside actual local API/SQL screenshots and obtain visual acceptance separately; fixture results are not hosted verification.

`node scripts/test-modal-layout.cjs` serves the build with a fixed65px advertising-layout fixture and intercepted local API data. It checks the real project editor's save button, required-field errors, contained scrolling and Escape at1440x1000,768x1000 and390x667. It never contacts a real business API or loads/changes provider advertising. Application dialogs reserve bottom space and scroll their own body; required ads remain untouched. Hosted pointer checks are still required before accepting a rollout.

`node scripts/test-azure-workspaces.cjs` requires `HRMS_BROWSER_ACCOUNTS` as a JSON array supplied securely in the process environment, each with `role` (`Admin`, `ProjectManager`, `Employee`), `userName`, and `password`. It never logs those credentials or sends write requests other than login. By default it serves the built frontend and proxies `/api` to local `http://127.0.0.1:5093`; override with `HRMS_BROWSER_API_URL` for another **local** isolated SQL/API fixture. The application must already be running and seeded separately; this script cannot reset or seed a database.

Set `HRMS_BROWSER_BASE_URL` to test an existing same-origin site instead (HTTPS required for remote authentication). This mode checks application behavior only: provider-loader/visible-credit/asset-hash checks remain additional hosted gates. Browser contexts are isolated per role. The suite measures75 role/route/viewport combinations at1440/768/390px, counters against actual scoped API data, rapid navigation, runtime reduced motion, keyboard/Drawer focus, required-form validation without writes, user-confirmation cancellation, and logout. Additional intercepted responses exercise empty,125% and retryable API-error views without modifying the server. Screenshots are fake data only; save reports under ignored `artifacts/` using `HRMS_BROWSER_OUTPUT` (default `artifacts/azure-browser`).
