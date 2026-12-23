[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$setup = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'SocBot.iss') -Raw
$match = [regex]::Match($setup, '#define AppVersion "([^"]+)"')
if (-not $match.Success) { throw 'Installer version was not found.' }
$version = $match.Groups[1].Value
$source = Join-Path $PSScriptRoot "dist/SocBot-Setup-$version.exe"
if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { throw "Build the installer first: $source" }
$folder = Join-Path $PSScriptRoot 'dist/release'
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$destination = Join-Path $folder 'SocBot-Setup.exe'
Copy-Item -LiteralPath $source -Destination $destination -Force
$hash = (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath ($destination + '.sha256') -Value "$hash  SocBot-Setup.exe" -Encoding ASCII
Write-Output "Release assets staged in $folder"
