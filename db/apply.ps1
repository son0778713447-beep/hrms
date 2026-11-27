<#
  Ap dung toan bo db/*.sql len SQL Server trong container.
  Quy tac: moi file .sql PHAI idempotent (IF NOT EXISTS / IF SCHEMA_ID ... IS NULL).
  Nho vay chay lai bao nhieu lan cung khong loi.
#>
[CmdletBinding()]
param(
    [string]$Container  = 'hrms-db',
    [string]$Database   = 'hrms',
    [string]$SaPassword = 'Hrms!Dev2026'   # dev only, khop docker-compose.yml
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$SqlCmd = $null
$state  = ''

function Invoke-Sql {
    param(
        [Parameter(Mandatory)][string]$Query,
        [string]$TargetDb = 'master'
    )

    $output = $Query | docker exec -i $Container $script:SqlCmd `
        -S localhost -U sa -P $SaPassword -C -b -h -1 -W -d $TargetDb -i /dev/stdin 2>&1

    if ($LASTEXITCODE -ne 0) {
        throw "sqlcmd that bai (db=$TargetDb):`n$output"
    }

    return $output
}

# 1. Container phai ton tai
docker inspect --format '{{.State.Status}}' $Container 2>$null | Out-Null
if ($LASTEXITCODE -ne 0) {
    throw "Container '$Container' khong ton tai. Chay truoc: docker compose up -d db"
}

# 2. Cho healthcheck xanh
$deadline = (Get-Date).AddSeconds(180)
while ((Get-Date) -lt $deadline) {
    $state = (docker inspect --format '{{.State.Health.Status}}' $Container 2>$null | Out-String).Trim()
    if ($state -eq 'healthy') { break }
    Start-Sleep -Seconds 3
}
if ($state -ne 'healthy') {
    throw "Container chua healthy (trang thai: $state). Xem: docker logs $Container"
}

# 3. Tim sqlcmd trong container - duong dan doi theo ban image
foreach ($candidate in '/opt/mssql-tools18/bin/sqlcmd', '/opt/mssql-tools/bin/sqlcmd') {
    docker exec $Container sh -c "test -x $candidate" 2>$null | Out-Null
    if ($LASTEXITCODE -eq 0) { $SqlCmd = $candidate; break }
}
if (-not $SqlCmd) { throw "Khong tim thay sqlcmd trong container '$Container'." }

# 4. Tao database neu chua co
Invoke-Sql -Query "IF DB_ID(N'$Database') IS NULL CREATE DATABASE [$Database];" -TargetDb 'master'
Write-Host "Database '$Database' san sang."

# 5. Chay tung file .sql theo thu tu ten
$scripts = @(Get-ChildItem -Path $PSScriptRoot -Filter '*.sql' | Sort-Object Name)
if ($scripts.Count -eq 0) { throw "Khong co file .sql nao trong $PSScriptRoot" }

foreach ($file in $scripts) {
    Write-Host "  -> $($file.Name)"
    $sql = Get-Content -Path $file.FullName -Raw -Encoding UTF8
    Invoke-Sql -Query $sql -TargetDb $Database | Out-Null
}

Write-Host "Xong: $($scripts.Count) file da ap dung len '$Database'."