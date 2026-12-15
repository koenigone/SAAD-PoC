# Stops the windows that scripts\start-poc.ps1 opened (and everything running inside them).
$root = Split-Path $PSScriptRoot -Parent
$pidFile = Join-Path $root '.tools\poc-pids.json'
if (-not (Test-Path $pidFile)) { Write-Host 'Nothing to stop.'; return }
foreach ($id in (Get-Content $pidFile -Raw | ConvertFrom-Json)) {
    if (Get-Process -Id $id -ErrorAction SilentlyContinue) { taskkill /T /F /PID $id | Out-Null }
}
Remove-Item $pidFile
Write-Host 'Stopped.'
