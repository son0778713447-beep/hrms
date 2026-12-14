# scripts/kiem-thu-bao-mat.ps1
# Chay khi API dang mo o cong 5093 va da seed du lieu.
# Dang nhap lai sau moi lan merge develop: token cu khong co emp_id.
$ErrorActionPreference = 'Stop'
$base = 'http://localhost:5093'
$pass = 0
$fail = 0

$proj1 = '55555555-5555-5555-5555-555555555501'   # DA001, NV001 phu trach
$proj2 = '55555555-5555-5555-5555-555555555502'   # DA002, NV002 phu trach
$emp1  = '22222222-2222-2222-2222-222222222201'   # NV001 (admin)
$emp2  = '22222222-2222-2222-2222-222222222202'   # NV002 (pm)
$emp3  = '22222222-2222-2222-2222-222222222203'   # NV003 (emp)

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

function Get-Json([string] $path, [string] $token) {
    $headers = @{ Authorization = "Bearer $token" }
    $r = Invoke-RestMethod -Method Get -Uri "$base$path" -Headers $headers
    $list = New-Object System.Collections.ArrayList
    foreach ($x in $r) { [void] $list.Add($x) }
    return ,($list.ToArray())
}

function Post-Json([string] $path, [string] $token, [string] $json) {
    $headers = @{ Authorization = "Bearer $token" }
    try {
        $r = Invoke-WebRequest -Method Post -Uri "$base$path" -Headers $headers `
            -ContentType "application/json" -Body $json -UseBasicParsing
        return [int] $r.StatusCode
    } catch {
        return [int] $_.Exception.Response.StatusCode
    }
}

function Test-Case([string] $name, [string] $expected, [string] $actual) {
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
$who   = [guid]::NewGuid().ToString()
$span  = "from=2026-12-01&to=2026-12-31"

$bodyProj1 = @{ projectId = $proj1; employeeId = $emp3; allocationPct = 10;
                fromDate = "2026-12-16"; toDate = "2026-12-20" } | ConvertTo-Json

$bodyBadPct = @{ projectId = $proj2; employeeId = $emp3; allocationPct = 3;
                 fromDate = "2026-12-16"; toDate = "2026-12-20" } | ConvertTo-Json
# Doi mot ky tu trong phan chu ky, khong doi phan payload.
$sig = $admin.LastIndexOf(".") + 1
$old = $admin.Substring($sig, 1)
$new = if ($old -eq "A") { "B" } else { "A" }
$bad = $admin.Substring(0, $sig) + $new + $admin.Substring($sig + 1)

# --- Chieu 1: theo vai tro (tuan 3) ---
Test-Case "1  khong token, doc org"          "401" (Get-Status "/api/org/employees" $null)
Test-Case "2  token rac"                     "401" (Get-Status "/api/org/employees" "abc.def.ghi")
Test-Case "3  token bi sua chu ky"           "401" (Get-Status "/api/org/employees" $bad)
Test-Case "4  employee doc org"              "200" (Get-Status "/api/org/employees" $emp)
Test-Case "5  employee xem tai"              "403" (Get-Status "/api/alloc/workload?ids=$who&$span" $emp)
Test-Case "6  pm xem tai nguoi la (ngoai du an)" "403" (Get-Status "/api/alloc/workload?ids=$who&$span" $pm)
Test-Case "7  employee tao phan cong"        "403" (Get-Status "/api/alloc/assignments" $emp "POST")
Test-Case "8  pm tao phan cong dung du an, ty le sai" "400" (Post-Json "/api/alloc/assignments" $pm $bodyBadPct)

# --- Chieu 2: theo du lieu (tuan 4) ---
Test-Case "9  pm xem tai nguoi trong du an"  "200" (Get-Status "/api/alloc/workload?ids=$emp3&$span" $pm)
Test-Case "10 pm xem tai nguoi ngoai du an"  "403" (Get-Status "/api/alloc/workload?ids=$emp1&$span" $pm)
Test-Case "11 pm xem tai du an khong phai cua minh" "403" (Get-Status "/api/alloc/projects/$proj1/workload?$span" $pm)
Test-Case "12 pm tao phan cong vao du an khac" "403" (Post-Json "/api/alloc/assignments" $pm $bodyProj1)
Test-Case "13 emp hoi phan cong nguoi khac"  "403" (Get-Status "/api/alloc/assignments?employeeId=$emp1" $emp)

$pmRows = Get-Json "/api/alloc/assignments" $pm
$pmProj = @{}
foreach ($r in $pmRows) { $pmProj[[string]$r.projectId] = $true }
Test-Case "14 pm chi thay dung du an DA002" $proj2 (($pmProj.Keys | Sort-Object) -join ',')

# So dong ky vong lay tu admin, khong go cung (du lieu mau co the da them dong).
$adminRows = Get-Json "/api/alloc/assignments" $admin
$expectEmp = 0
foreach ($r in $adminRows) { if ([string]$r.employeeId -eq $emp3) { $expectEmp++ } }

$empRows = Get-Json "/api/alloc/assignments" $emp
$leak = 0
foreach ($r in $empRows) {
    if ($r.overrideNote -or $r.overrideBy -or $r.overrideAt) { $leak++ }
}
Test-Case "15 emp chi thay cua minh, khong thay override" "$expectEmp|0" ("{0}|{1}" -f $empRows.Count, $leak)

Write-Host ("Ket qua: {0} dat, {1} hong" -f $pass, $fail)
if ($fail -gt 0) { exit 1 }