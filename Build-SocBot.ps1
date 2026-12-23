[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf = Join-Path $framework 'WPF'
$icon = Join-Path $root 'src/SocBot.ico'
if (-not (Test-Path -LiteralPath $icon)) {
    & (Join-Path $root 'build/Build-SocBotIcon.ps1')
}
$refs = @(
    (Join-Path $framework 'System.dll'),
    (Join-Path $framework 'System.Core.dll'),
    (Join-Path $framework 'System.Drawing.dll'),
    (Join-Path $framework 'System.Xaml.dll'),
    (Join-Path $framework 'System.Web.Extensions.dll'),
    (Join-Path $framework 'System.Security.dll'),
    (Join-Path $framework 'System.Windows.Forms.dll'),
    (Join-Path $wpf 'WindowsBase.dll'),
    (Join-Path $wpf 'PresentationCore.dll'),
    (Join-Path $wpf 'PresentationFramework.dll')
)
$argsList = @('/nologo','/target:winexe','/optimize+',('/out:' + (Join-Path $root 'SocBot.exe')),('/win32icon:' + $icon),('/resource:' + $icon + ',SocBot.Mark.ico'))
$argsList += $refs | ForEach-Object { '/reference:' + $_ }
$argsList += (Join-Path $root 'src/TrayApp.cs')
$argsList += (Join-Path $root 'src/Theme.cs')
$argsList += (Join-Path $root 'src/ScriptManager.cs')
$argsList += (Join-Path $root 'src/AiSettings.cs')
& (Join-Path $framework 'csc.exe') @argsList
if ($LASTEXITCODE -ne 0) { throw "Launcher compilation failed ($LASTEXITCODE)." }
Write-Output 'Built SocBot.exe'
