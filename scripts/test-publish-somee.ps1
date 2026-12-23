$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$package = & (Join-Path $PSScriptRoot 'publish-somee.ps1')
if (-not $package -or -not (Test-Path -LiteralPath (Join-Path $package 'Hrms.Api.dll'))) { throw 'Missing API publish output' }
foreach ($relative in @('wwwroot/index.html','web.config','release-manifest.json','Hrms.Api.runtimeconfig.json')) {
    if (-not (Test-Path -LiteralPath (Join-Path $package $relative))) { throw "Missing $relative" }
}
$manifest = Get-Content (Join-Path $package 'release-manifest.json') -Raw | ConvertFrom-Json
if ($manifest.runtime -ne 'net9.0/win-x86/framework-dependent') { throw 'Package must match the verified Somee 32-bit IIS pool' }
if ($manifest.environment -ne 'Production' -or $manifest.totalBytes -gt 150MB) { throw 'Invalid production manifest/size' }
$html = Get-Content (Join-Path $package 'wwwroot/index.html') -Raw -Encoding UTF8
if ($html -notmatch '<script\s+src="https://ads\.mgmt\.somee\.com/serveimages/ad2/WholeInsert5\.js"\s+defer></script>') {
    throw 'Missing required Somee free-hosting advertising loader'
}
$forbidden = @(Get-ChildItem $package -Recurse -Force -File | Where-Object { $_.Name -match '\.(cs|tsx?|map|pdb|mdf|ldf|bak)$|^\.env|^appsettings\.(Development|.*\.local)\.json$' })
if ($forbidden.Count) { throw 'Forbidden publish files' }
if ((Get-ChildItem (Join-Path $package 'wwwroot') -File -Recurse | Sort-Object Length -Descending | Select-Object -First 1).Length -gt 500000) { throw 'Oversized frontend asset' }
[xml]$iis = Get-Content (Join-Path $package 'web.config') -Raw
$envNode = $iis.SelectSingleNode('//environmentVariable[@name="ASPNETCORE_ENVIRONMENT"]')
if (-not $envNode -or $envNode.value -ne 'Production') { throw 'IIS environment is not Production' }
foreach ($file in $manifest.files) {
    if ((Get-FileHash -Algorithm SHA256 (Join-Path $package $file.path)).Hash -ne $file.sha256) { throw "Hash mismatch $($file.path)" }
}
Write-Output "Publish validation passed: $package"
