[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$')]
    [string]$Repository
)
$ErrorActionPreference = 'Stop'
$readme = Join-Path $PSScriptRoot 'README.md'
$text = Get-Content -LiteralPath $readme -Raw -Encoding UTF8
$pattern = 'https://github\.com/[^/\s]+/[^/\s]+/releases/latest/download/SocBot-Setup\.exe'
if (-not [regex]::IsMatch($text, $pattern)) { throw 'Download URL was not found in README.md.' }
$url = "https://github.com/$Repository/releases/latest/download/SocBot-Setup.exe"
$text = [regex]::Replace($text, $pattern, $url)
Set-Content -LiteralPath $readme -Value $text -Encoding UTF8
Write-Output "Updated README download URL to $url"
