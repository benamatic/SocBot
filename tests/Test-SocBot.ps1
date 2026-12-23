[CmdletBinding()]
param([switch]$TestScripts)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Import-Module (Join-Path $root 'src/SocBot.psm1') -Force
$commands = Import-SocCommands $root
function Assert-True([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw $Message }
}
Assert-True ($commands.Count -eq 6) 'Expected six registered phrases.'
Assert-True ((Resolve-SocCommand $commands 'Hey SOC bot, check system status.').Id -eq 'system-status') 'Wake phrase matching failed.'
Assert-True ((Resolve-SocCommand $commands 'check service health').Id -eq 'service-health') 'Direct matching failed.'
Assert-True ($null -eq (Resolve-SocCommand $commands 'check system status and run anything')) 'Unapproved phrase accepted.'
Add-Type -Path (Join-Path $root 'src/WindowsAudio.cs') -ReferencedAssemblies System.Speech
$exe = Get-ChildItem (Join-Path $root 'tools/nemo') -Recurse -Filter nemo-speech.exe | Select-Object -First 1
$model = Get-ChildItem (Join-Path $root 'tools/models') -Recurse -Filter 'parakeet-tdt-0.6b-v3.q8_0.gguf' | Select-Object -First 1
Assert-True ([bool]$exe -and [bool]$model) 'Native runtime or model missing.'
if ($TestScripts) {
    foreach ($command in $commands.Values | Sort-Object Id -Unique) {
        $result = Invoke-SocCommand $command $root
        Assert-True ($result.ExitCode -eq 0) ("Script failed: " + $command.Id + ' ' + $result.Error)
    }
}
Write-Output 'SocBot checks passed.'
