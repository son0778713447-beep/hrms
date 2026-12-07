# scripts/kiem-thu-bao-mat.ps1
# Chay khi API dang mo o cong 5093 va da seed du lieu.
$ErrorActionPreference = 'Stop'
$base = 'http://localhost:5093'
$pass = 0
$fail = 0

function Get-Token([string] $user) {
    $body = @{ userName = $user; password = "Hrms@2026" }
    $res = Invoke-RestMethod -Method Post -Uri "$base/api/auth/login" `
        -ContentType "application/json" -Body ($body | ConvertTo-Json)
    $res.accessToken
}

function Get-Status([string] $path, [string] $token, [string] $method = "GET") {
    $headers = @{}
    if ($token) { $headers["Authorization"] = "Bearer $token" }
    try {
        if ($method -eq "POST") {
            $r = Invoke-WebRequest -Method Post -Uri "$base$path" -Headers $headers `
                -ContentType "application/json" -Body "{}" -UseBasicParsing
        } else {
            $r = Invoke-WebRequest -Method Get -Uri "$base$path" -Headers $headers `
                -UseBasicParsing
        }
        return [int] $r.StatusCode
    } catch {
        return [int] $_.Exception.Response.StatusCode
    }
}

function Test-Case([string] $name, [int] $expected, [int] $actual) {
    if ($actual -eq $expected) {
        $script:pass++
        Write-Host ("  OK    {0} -> {1}" -f $name, $actual)
    } else {
        $script:fail++
        Write-Host ("  FAIL  {0} -> {1}, mong doi {2}" -f $name, $actual, $expected)
    }
}

$admin = Get-Token "admin"
$pm    = Get-Token "pm"
$emp   = Get-Token "emp"

$who  = [guid]::NewGuid().ToString()
$span = "from=2026-12-01&to=2026-12-31"

# Doi mot ky tu trong phan chu ky, khong doi phan payload.
$sig  = $admin.LastIndexOf(".") + 1
$old  = $admin.Substring($sig, 1)
$new  = if ($old -eq "A") { "B" } else { "A" }
$bad  = $admin.Substring(0, $sig) + $new + $admin.Substring($sig + 1)

Test-Case "khong token, doc org"      401 (Get-Status "/api/org/employees" $null)
Test-Case "token rac"                 401 (Get-Status "/api/org/employees" "abc.def.ghi")
Test-Case "token bi sua chu ky"       401 (Get-Status "/api/org/employees" $bad)
Test-Case "employee doc org"          200 (Get-Status "/api/org/employees" $emp)
Test-Case "employee xem tai"          403 (Get-Status "/api/alloc/workload?ids=$who&$span" $emp)
Test-Case "pm xem tai"                200 (Get-Status "/api/alloc/workload?ids=$who&$span" $pm)
Test-Case "employee tao phan cong"    403 (Get-Status "/api/alloc/assignments" $emp "POST")
Test-Case "pm tao phan cong"          400 (Get-Status "/api/alloc/assignments" $pm "POST")

Write-Host ("Ket qua: {0} dat, {1} hong" -f $pass, $fail)
if ($fail -gt 0) { exit 1 }
