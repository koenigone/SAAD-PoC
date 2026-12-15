# One-time setup of the local Keycloak that stands in for the University Identity Provider (ADR04).
# Downloads Keycloak (checksum verified), creates local passwords in .tools\poc-secrets.json
# (git-ignored, never committed) and prepares the realm import with the test users.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$version = '26.8.3'
$tools = Join-Path $root '.tools'
$keycloak = Join-Path $tools "keycloak-$version"
New-Item -ItemType Directory -Force $tools | Out-Null

if (-not (Test-Path $keycloak)) {
    $zip = Join-Path $tools "keycloak-$version.zip"
    $url = "https://github.com/keycloak/keycloak/releases/download/$version/keycloak-$version.zip"
    Write-Host "Downloading Keycloak $version..."
    Invoke-WebRequest $url -OutFile $zip
    $expected = (Invoke-WebRequest "$url.sha1").Content.Trim()
    $actual = (Get-FileHash $zip -Algorithm SHA1).Hash.ToLower()
    if ($actual -ne $expected) { throw "Keycloak download checksum does not match." }
    Expand-Archive $zip -DestinationPath $tools
}

$secretsFile = Join-Path $tools 'poc-secrets.json'
if (-not (Test-Path $secretsFile)) {
    function New-Password { -join ((48..57) + (65..90) + (97..122) | Get-Random -Count 16 | ForEach-Object { [char]$_ }) }
    $json = @{ keycloakAdminPassword = New-Password; testUserPassword = New-Password } | ConvertTo-Json
    [IO.File]::WriteAllText($secretsFile, $json)
    Write-Host "Created local passwords in $secretsFile"
}
$secrets = Get-Content $secretsFile -Raw | ConvertFrom-Json

# Realm import = committed realm (no passwords) + the local test user password.
$realm = Get-Content (Join-Path $root 'keycloak\attendance-realm.json') -Raw | ConvertFrom-Json
foreach ($user in $realm.users) {
    $user | Add-Member -NotePropertyName credentials -Force -NotePropertyValue @(
        @{ type = 'password'; value = $secrets.testUserPassword; temporary = $false })
}
$import = Join-Path $keycloak 'data\import'
New-Item -ItemType Directory -Force $import | Out-Null
[IO.File]::WriteAllText((Join-Path $import 'attendance-realm.json'), ($realm | ConvertTo-Json -Depth 10))
Write-Host "Keycloak is ready. Start it with scripts\start-poc.ps1"
