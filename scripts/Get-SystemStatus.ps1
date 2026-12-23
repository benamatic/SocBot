[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$os = Get-CimInstance Win32_OperatingSystem
$uptime = (Get-Date) - $os.LastBootUpTime
[pscustomobject]@{
    Computer = $env:COMPUTERNAME
    OS = $os.Caption
    UptimeHours = [math]::Round($uptime.TotalHours, 1)
    FreeMemoryGB = [math]::Round(($os.FreePhysicalMemory * 1KB / 1GB), 2)
} | Format-List | Out-String
