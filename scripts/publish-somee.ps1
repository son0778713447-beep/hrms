# Builds a fresh, secret-free IIS artifact. No upload, migration, overwrite or remote access.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if ([IO.Path]::GetPathRoot($root) -ne 'E:\') { throw 'This release workspace must remain on E:' }
$cache = Join-Path (Split-Path $root -Parent) '.cache'
$env:TEMP = Join-Path $cache 'temp'
$env:TMP = $env:TEMP
$env:NUGET_PACKAGES = Join-Path $cache 'nuget'
$env:NUGET_HTTP_CACHE_PATH = Join-Path $cache 'nuget-http'
$env:DOTNET_CLI_HOME = Join-Path $cache 'dotnet'
$env:npm_config_cache = Join-Path $cache 'npm'
New-Item -ItemType Directory -Force -Path $env:TEMP | Out-Null
$commit = (git -C $root rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0) { throw 'Cannot determine source commit' }
$dirty = [bool](git -C $root status --porcelain)
$id = (Get-Date).ToUniversalTime().ToString('yyyyMMddTHHmmssfffZ') + '-' + $commit.Substring(0,7)
$output = Join-Path $root "artifacts\somee\$id"
if (Test-Path -LiteralPath $output) { throw 'Refusing to overwrite an existing artifact' }
Push-Location (Join-Path $root 'frontend')
try {
    npm ci --no-audit --no-fund | Out-Host
    if ($LASTEXITCODE -ne 0) { throw 'npm ci failed' }
    npm run build | Out-Host
    if ($LASTEXITCODE -ne 0) { throw 'Frontend build failed' }
} finally { Pop-Location }
$assets = @(Get-ChildItem (Join-Path $root 'frontend\dist') -Recurse -File)
if (($assets | Where-Object { $_.Length -gt 500000 }).Count) { throw 'Frontend asset exceeds conservative 500 KB package budget' }
dotnet publish (Join-Path $root 'src\Hrms.Api\Hrms.Api.csproj') -c Release -r win-x86 --self-contained false -p:UseAppHost=false -p:DebugType=None -p:DebugSymbols=false -o $output --nologo | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'API publish failed; partial artifact must not be uploaded' }
Copy-Item (Join-Path $root 'frontend\dist') (Join-Path $output 'wwwroot') -Recurse
# Preserve the free provider's required advertising even when IIS does not inject it into SPA responses.
$indexPath = Join-Path $output 'wwwroot\index.html'
$indexHtml = [IO.File]::ReadAllText($indexPath, [Text.Encoding]::UTF8)
$advertising = '<script src="https://ads.mgmt.somee.com/serveimages/ad2/WholeInsert5.js" defer></script>'
[IO.File]::WriteAllText($indexPath, $indexHtml.Replace('</body>', "    $advertising`n  </body>"), [Text.UTF8Encoding]::new($false))
$webConfig = Join-Path $output 'web.config'
[xml]$iis = Get-Content $webConfig -Raw
$aspnet = $iis.SelectSingleNode('//aspNetCore')
if (-not $aspnet) { throw 'Missing IIS ASP.NET Core handler' }
$variables = $aspnet.SelectSingleNode('environmentVariables')
if (-not $variables) { $variables = $iis.CreateElement('environmentVariables'); [void]$aspnet.AppendChild($variables) }
$environment = $iis.CreateElement('environmentVariable')
$environment.SetAttribute('name','ASPNETCORE_ENVIRONMENT')
$environment.SetAttribute('value','Production')
[void]$variables.AppendChild($environment)
$aspnet.SetAttribute('stdoutLogEnabled','false')
$iis.Save($webConfig)
$files = @(Get-ChildItem $output -Recurse -Force -File)
$forbidden = @($files | Where-Object { $_.Name -match '\.(cs|tsx?|map|pdb|mdf|ldf|bak)$|^\.env|^appsettings\.(Development|.*\.local)\.json$' -or $_.FullName -match '[\\/](\.git|node_modules|Properties|tools|tests)[\\/]' })
if ($forbidden.Count) { throw 'Forbidden source/config/debug file in artifact; do not upload' }
foreach ($file in ($files | Where-Object { $_.Extension -in @('.json','.config','.html','.js','.css') })) {
    $text = Get-Content $file.FullName -Raw
    if ($text -match '(?i)((?:Server|Data Source)\s*=[^"\r\n]{0,500};[^"\r\n]{0,500}\b(?:Password|Pwd)\s*=\s*[^;\s"<]+|"SigningKey"\s*:\s*"[^"\s]+"|-----BEGIN .*PRIVATE KEY-----)') { throw 'Potential embedded secret in artifact; do not upload' }
    foreach ($secretName in @('HRMS_SEED_CONNECTION','HRMS_DEMO_ADMIN_PASSWORD','HRMS_DEMO_PM_PASSWORD','HRMS_DEMO_EMP_PASSWORD','Jwt__SigningKey','ConnectionStrings__Hrms')) {
        $secret = [Environment]::GetEnvironmentVariable($secretName)
        if ($secret -and $secret.Length -ge 8 -and $text.Contains($secret)) { throw 'External secret appears in artifact; do not upload' }
    }
}
$bytes = ($files | Measure-Object Length -Sum).Sum
if ($bytes -gt 150MB) { throw 'Artifact exceeds 150 MB hosting budget' }
$manifest = [ordered]@{
    commit = $commit; dirtySource = $dirty; environment = 'Production'; runtime = 'net9.0/win-x86/framework-dependent';
    builtAtUtc = (Get-Date).ToUniversalTime().ToString('o'); totalBytes = $bytes;
    files = @($files | Sort-Object FullName | ForEach-Object { [ordered]@{path=$_.FullName.Substring($output.Length+1).Replace('\','/'); bytes=$_.Length; sha256=(Get-FileHash $_.FullName -Algorithm SHA256).Hash} })
}
$manifest | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $output 'release-manifest.json') -Encoding UTF8
Write-Output $output
