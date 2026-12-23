[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent
$target = Join-Path $root 'src/SocBot.ico'

function New-MicrophoneIconFrame([int]$size) {
    # Render at high resolution before downsampling for small taskbar sizes.
    $scale = [Math]::Max(2, [int][Math]::Ceiling(512 / $size))
    $large = New-Object Drawing.Bitmap ($size * $scale), ($size * $scale), ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [Drawing.Graphics]::FromImage($large)
    try {
        $graphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $graphics.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $graphics.ScaleTransform(($size * $scale / 256.0), ($size * $scale / 256.0))
        $path = New-Object Drawing.Drawing2D.GraphicsPath
        $path.AddArc(78,16,100,100,180,180)
        $path.AddLine(178,66,178,106)
        $path.AddArc(78,56,100,100,0,180)
        $path.CloseFigure()
        $fill = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(0,51,160))
        $outline = New-Object Drawing.Pen ([Drawing.Color]::FromArgb(203,211,235)),3
        $prompt = New-Object Drawing.Pen ([Drawing.Color]::FromArgb(242,244,248)),10
        $mic = New-Object Drawing.Pen ([Drawing.Color]::FromArgb(255,209,0)),14
        foreach ($pen in @($prompt,$mic)) {
            $pen.StartCap = [Drawing.Drawing2D.LineCap]::Round
            $pen.EndCap = [Drawing.Drawing2D.LineCap]::Round
            $pen.LineJoin = [Drawing.Drawing2D.LineJoin]::Round
        }
        try {
            $graphics.FillPath($fill,$path)
            $graphics.DrawPath($outline,$path)
            $graphics.DrawLines($prompt, [Drawing.Point[]]@(
                (New-Object Drawing.Point 98,61), (New-Object Drawing.Point 115,78), (New-Object Drawing.Point 98,95)))
            $graphics.DrawLine($prompt,129,96,153,96)
            $arc = New-Object Drawing.Drawing2D.GraphicsPath
            try {
                $arc.AddLine(53,111,53,119)
                $arc.AddBezier(53,119,53,160,85,191,128,191)
                $arc.AddBezier(128,191,171,191,203,160,203,119)
                $arc.AddLine(203,119,203,111)
                $graphics.DrawPath($mic,$arc)
            } finally { $arc.Dispose() }
            $graphics.DrawLine($mic,128,191,128,222)
            $graphics.DrawLine($mic,87,226,169,226)
        } finally {
            $path.Dispose(); $fill.Dispose(); $outline.Dispose(); $prompt.Dispose(); $mic.Dispose()
        }
    } finally { $graphics.Dispose() }
    $small = New-Object Drawing.Bitmap $size,$size,([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $resize = [Drawing.Graphics]::FromImage($small)
    $memory = New-Object IO.MemoryStream
    try {
        $resize.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $resize.DrawImage($large,0,0,$size,$size)
        $small.Save($memory,[Drawing.Imaging.ImageFormat]::Png)
        return ,$memory.ToArray()
    } finally { $memory.Dispose(); $resize.Dispose(); $small.Dispose(); $large.Dispose() }
}

$sizes = @(16,20,24,32,48,64,128,256)
$frames = @{}
foreach ($size in $sizes) { $frames[$size] = New-MicrophoneIconFrame $size }
$stream = [IO.File]::Create($target)
$writer = New-Object IO.BinaryWriter $stream
try {
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    foreach ($size in $sizes) {
        $dimension = if ($size -eq 256) { 0 } else { $size }
        $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
        $writer.Write([byte]0); $writer.Write([byte]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([uint32]$frames[$size].Length); $writer.Write([uint32]$offset)
        $offset += $frames[$size].Length
    }
    foreach ($size in $sizes) { $writer.Write([byte[]]$frames[$size]) }
} finally { $writer.Dispose(); $stream.Dispose() }
Write-Output "Built $target"
