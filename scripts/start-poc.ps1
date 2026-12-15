# Starts the whole PoC on this computer, each part in its own window:
# Keycloak (sign-in, port 8180), API (5227), Background Worker, and the web front end (5173).
# Needs: PostgreSQL running, the AttendanceDb user-secret set, and scripts\setup-keycloak.ps1 run once.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$tools = Join-Path $root '.tools'
$pidFile = Join-Path $tools 'poc-pids.json'

if (Test-Path $pidFile) { & (Join-Path $PSScriptRoot 'stop-poc.ps1') }
if (-not (Test-Path (Join-Path $tools 'poc-secrets.json'))) { & (Join-Path $PSScriptRoot 'setup-keycloak.ps1') }
$keycloak = Get-ChildItem $tools -Directory -Filter 'keycloak-*' | Select-Object -First 1
$secrets = Get-Content (Join-Path $tools 'poc-secrets.json') -Raw | ConvertFrom-Json

$javaHome = [Environment]::GetEnvironmentVariable('JAVA_HOME', 'Machine')
if (-not $javaHome) { $javaHome = (Get-ChildItem 'C:\Program Files\Microsoft' -Directory -Filter 'jdk-21*' | Select-Object -First 1).FullName }
if (-not $javaHome) { throw 'Java 21 not found. Install it with: winget install Microsoft.OpenJDK.21' }

Write-Host 'Building the backend...'
dotnet build (Join-Path $root 'AttendanceMonitoring.slnx') --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
if (-not (Test-Path (Join-Path $root 'frontend\node_modules'))) { Push-Location (Join-Path $root 'frontend'); npm install; Pop-Location }

function Start-PocWindow($title, $command) {
    $script = "`$Host.UI.RawUI.WindowTitle = '$title'; Set-Location '$root'; $command"
    Start-Process powershell -ArgumentList '-NoExit', '-NoProfile', '-Command', $script -PassThru
}

$env:JAVA_HOME = $javaHome
$env:KC_BOOTSTRAP_ADMIN_USERNAME = 'admin'
$env:KC_BOOTSTRAP_ADMIN_PASSWORD = $secrets.keycloakAdminPassword
$processes = @(
    Start-PocWindow 'PoC Keycloak' "& '$($keycloak.FullName)\bin\kc.bat' start-dev --http-port=8180 --import-realm"
    Start-PocWindow 'PoC API' 'dotnet run --no-build --project backend/AttendanceMonitoring.Api --launch-profile http'
    Start-PocWindow 'PoC Worker' 'dotnet run --no-build --project backend/AttendanceMonitoring.Worker'
    Start-PocWindow 'PoC Web' 'Set-Location frontend; npm run dev -- --port 5173 --strictPort'
)
Remove-Item Env:KC_BOOTSTRAP_ADMIN_PASSWORD
$processes.Id | ConvertTo-Json | Set-Content $pidFile

Write-Host ''
Write-Host 'Started. Give Keycloak about 20 seconds, then open http://localhost:5173'
Write-Host 'Stop everything with: scripts\stop-poc.ps1'
