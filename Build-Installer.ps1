[CmdletBinding()]
param([string]$Compiler)
$ErrorActionPreference = 'Stop'
if (-not $Compiler) { $Compiler = Join-Path $PSScriptRoot 'tools/inno/tools/ISCC.exe' }
if (-not (Test-Path -LiteralPath $Compiler)) { throw 'Provide the path to Inno Setup 6.7 ISCC.exe with -Compiler.' }
& (Join-Path $PSScriptRoot 'Build-SocBot.ps1')
& $Compiler (Join-Path $PSScriptRoot 'SocBot.iss')
if ($LASTEXITCODE -ne 0) { throw "Installer compilation failed ($LASTEXITCODE)." }
