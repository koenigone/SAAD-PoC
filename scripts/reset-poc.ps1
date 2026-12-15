# Resets the PoC to its seed state: stops everything, drops the attendance_poc database
# (it is recreated and re-seeded when the API starts) and re-imports the Keycloak realm.
# Local passwords in .tools\poc-secrets.json and the user-secret are kept.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
& (Join-Path $PSScriptRoot 'stop-poc.ps1')

Push-Location $root
dotnet tool restore | Out-Null
dotnet ef database drop --force --project backend/Modules/AttendanceMonitoring.IdentityAccess `
    --startup-project backend/AttendanceMonitoring.Api --context IdentityAccessDbContext
Pop-Location

$keycloak = Get-ChildItem (Join-Path $root '.tools') -Directory -Filter 'keycloak-*' | Select-Object -First 1
if ($keycloak) { Remove-Item (Join-Path $keycloak.FullName 'data\h2') -Recurse -Force -ErrorAction SilentlyContinue }
& (Join-Path $PSScriptRoot 'setup-keycloak.ps1')
Write-Host 'Reset done. Start again with: scripts\start-poc.ps1'
