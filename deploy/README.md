# Somee release runbook

Target: existing free `hrms-demo-son.somee.com`, SQL database `hrmsdemo`. No new account, purchase, paid upgrade or domain. Keep ASP.NET Core 9, React and SQL Server.

## Build and validate locally

From the E: worktree, run `powershell -File scripts/test-publish-somee.ps1`. It invokes the reproducible publish script and validates the package. Dependencies use the committed npm lockfile; .NET publishes Release `win-x86` matching the verified 32-bit Somee pool, framework-dependent, with no apphost/debug symbols. Build/cache output remains on E:.

Each run creates a fresh ignored `artifacts/somee/<UTC timestamp>-<commit>/` directory, never overwriting an older package. Upload **the contents of one validated directory**, not the parent, source tree, backups or seeder executable. `release-manifest.json` records commit, dirty-source status, file sizes and SHA-256 hashes. A dirty-source artifact is for local testing only: rebuild from the clean final candidate commit before deployment.

The script places React in `wwwroot`, forces IIS `Production`, disables stdout logging, excludes Development/local configuration and rejects source/maps/debug files, obvious secrets, frontend files over a conservative 500 KB budget, or total output over 150 MB. These are package checks, not a replacement for the host's actual accepted limits. No migration or seed runs at startup. There is no seed/reset API.

The Somee-only publish step includes the provider's existing HTTPS advertising loader in the HTML shell. Hosted inspection found no automatic ad injection for this ASP.NET Core SPA. The loader is not modified or hidden; verify its visible banner in a normal browser. API JSON and JavaScript assets must remain unmodified. Local/non-Somee frontend builds do not include the provider loader.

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
