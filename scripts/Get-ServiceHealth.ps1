[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$names = @('EventLog', 'Winmgmt', 'Schedule')
Get-Service -Name $names | Select-Object Name, Status | Format-Table -AutoSize | Out-String
