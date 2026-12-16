# Runs the NFR02 Register-peak load test against the running PoC (Keycloak 8180, API 5227, Worker).
# Creates the load-test students, runs k6, saves the results in tests\load\results and removes the students.
param([int]$Students = 200)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$k6 = (Get-Command k6 -ErrorAction SilentlyContinue).Source
if (-not $k6) { $k6 = 'C:\Program Files\k6\k6.exe' }
if (-not (Test-Path $k6)) { throw 'k6 not found. Install it with: winget install GrafanaLabs.k6' }

$results = Join-Path $PSScriptRoot 'results'
New-Item -ItemType Directory -Force $results | Out-Null
$stamp = Get-Date -Format 'yyyy-MM-dd_HHmm'

node (Join-Path $PSScriptRoot 'load-users.mjs') prepare $Students
if ($LASTEXITCODE -ne 0) { throw 'Preparing the load-test students failed.' }
try {
    $env:TEST_USER_PASSWORD = (Get-Content (Join-Path $root '.tools\poc-secrets.json') -Raw | ConvertFrom-Json).testUserPassword
    $env:STUDENTS = $Students
    $json = Join-Path $results "register-peak_$stamp.json"
    $ErrorActionPreference = 'Continue' # k6 reports crossed thresholds on stderr; keep them in the log
    $output = & $k6 run --quiet --summary-export $json (Join-Path $PSScriptRoot 'register-peak.js') 2>&1 | ForEach-Object { "$_" }
    $exitCode = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    $output
    $output | Out-File (Join-Path $results "register-peak_$stamp.txt") -Encoding utf8
    # The export includes setup() data, which holds the students' sign-in tokens: never keep those.
    $summary = Get-Content $json -Raw | ConvertFrom-Json
    $summary.PSObject.Properties.Remove('setup_data')
    $summary | ConvertTo-Json -Depth 20 | Out-File $json -Encoding utf8
}
finally {
    Remove-Item Env:TEST_USER_PASSWORD -ErrorAction SilentlyContinue
    node (Join-Path $PSScriptRoot 'load-users.mjs') cleanup
}
exit $exitCode
