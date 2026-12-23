[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
# Read-only report printed to the caller; the runner records the output in its log.
$os = Get-CimInstance Win32_OperatingSystem
[pscustomobject]@{
    Date = Get-Date -Format 'yyyy-MM-dd'
    Computer = $env:COMPUTERNAME
    OS = $os.Caption
    RunningServices = @(Get-Service | Where-Object Status -eq 'Running').Count
} | Format-List | Out-String
