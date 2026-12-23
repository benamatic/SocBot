[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf = Join-Path $framework 'WPF'
$icon = Join-Path $root 'src/SocBot.ico'
if (-not (Test-Path -LiteralPath $icon)) {
    Add-Type -AssemblyName System.Drawing
    Add-Type 'using System; using System.Runtime.InteropServices; public class IconHandle { [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h); }'
    $bitmap = New-Object Drawing.Bitmap 32,32
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.Clear([Drawing.Color]::FromArgb(20,35,48))
    $font = New-Object Drawing.Font 'Segoe UI',19,([Drawing.FontStyle]::Bold)
    $brush = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(50,220,190))
    $graphics.DrawString('S',$font,$brush,2,0)
    $handle = $bitmap.GetHicon()
    $ico = [Drawing.Icon]::FromHandle($handle)
    $stream = [IO.File]::Create($icon)
    try { $ico.Save($stream) } finally {
        $stream.Dispose(); $ico.Dispose(); [IconHandle]::DestroyIcon($handle) | Out-Null
        $brush.Dispose(); $font.Dispose(); $graphics.Dispose(); $bitmap.Dispose()
    }
}
$refs = @(
    (Join-Path $framework 'System.dll'),
    (Join-Path $framework 'System.Core.dll'),
    (Join-Path $framework 'System.Drawing.dll'),
    (Join-Path $framework 'System.Xaml.dll'),
    (Join-Path $framework 'System.Web.Extensions.dll'),
    (Join-Path $framework 'System.Windows.Forms.dll'),
    (Join-Path $wpf 'WindowsBase.dll'),
    (Join-Path $wpf 'PresentationCore.dll'),
    (Join-Path $wpf 'PresentationFramework.dll')
)
$argsList = @('/nologo','/target:winexe','/optimize+',('/out:' + (Join-Path $root 'SocBot.exe')),('/win32icon:' + $icon))
$argsList += $refs | ForEach-Object { '/reference:' + $_ }
$argsList += (Join-Path $root 'src/TrayApp.cs')
$argsList += (Join-Path $root 'src/ScriptManager.cs')
& (Join-Path $framework 'csc.exe') @argsList
if ($LASTEXITCODE -ne 0) { throw "Launcher compilation failed ($LASTEXITCODE)." }
Write-Output 'Built SocBot.exe'
