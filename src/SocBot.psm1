Set-StrictMode -Version Latest
function Initialize-SocStore {
    param([Parameter(Mandatory)][string]$Root)
    $store = Join-Path $env:LOCALAPPDATA 'SocBot\automation'
    $scripts = Join-Path $store 'scripts'
    $config = Join-Path $store 'config'
    New-Item -ItemType Directory -Force -Path $scripts,$config | Out-Null
    $manifest = Join-Path $config 'commands.json'
    if (-not (Test-Path -LiteralPath $manifest)) {
        Get-ChildItem -LiteralPath (Join-Path $Root 'scripts') -Filter '*.ps1' -File | ForEach-Object {
            $destination = Join-Path $scripts $_.Name
            if (-not (Test-Path -LiteralPath $destination)) {
                try { [IO.File]::Copy($_.FullName, $destination, $false) }
                catch { if (-not (Test-Path -LiteralPath $destination)) { throw } }
            }
        }
        $temp = $manifest + '.' + [guid]::NewGuid().ToString('N') + '.tmp'
        try {
            [IO.File]::Copy((Join-Path $Root 'config/commands.json'), $temp, $false)
            try { [IO.File]::Move($temp, $manifest) }
            catch { if (-not (Test-Path -LiteralPath $manifest)) { throw } }
        } finally { if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp -Force } }
    }
    return $store
}
function ConvertTo-SocPhrase {
    param([Parameter(Mandatory)][string]$Text)
    return (($Text.ToLowerInvariant() -replace '[^a-z0-9 ]', ' ' -replace '\s+', ' ').Trim())
}
function Import-SocCommands {
    param([Parameter(Mandatory)][string]$Root)
    $manifest = Get-Content -LiteralPath (Join-Path $Root 'config/commands.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    $map = @{}
    $scriptRoot = [IO.Path]::GetFullPath((Join-Path $Root 'scripts')).TrimEnd('\') + '\'
    foreach ($entry in $manifest.commands) {
        $path = [IO.Path]::GetFullPath((Join-Path $scriptRoot $entry.script))
        if (-not $path.StartsWith($scriptRoot, [StringComparison]::OrdinalIgnoreCase) -or
            [IO.Path]::GetExtension($path) -ne '.ps1' -or -not (Test-Path -LiteralPath $path -PathType Leaf)) {
            throw "Invalid script path for command $($entry.id)"
        }
        foreach ($phrase in $entry.phrases) {
            $key = ConvertTo-SocPhrase $phrase
            if (-not $key -or $map.ContainsKey($key)) { throw "Empty or duplicate phrase: $phrase" }
            $map[$key] = [pscustomobject]@{ Id = $entry.id; Path = $path }
        }
    }
    return $map
}
function Resolve-SocCommand {
    param([hashtable]$Commands, [string]$Transcript)
    $phrase = ConvertTo-SocPhrase $Transcript
    # Pre-roll may include the wake phrase. Only accept the text following its last occurrence.
    $matches = [regex]::Matches($phrase, '\bhey (?:socbot|sockbot|soc bot|sock bot)\b')
    if ($matches.Count) {
        $last = $matches[$matches.Count - 1]
        $phrase = $phrase.Substring($last.Index + $last.Length).Trim()
    }
    if ($Commands.ContainsKey($phrase)) { return $Commands[$phrase] }
    return $null
}
function Invoke-SocCommand {
    param($Command, [string]$Root, [int]$TimeoutSeconds = 60)
    $psi = New-Object Diagnostics.ProcessStartInfo
    $psi.FileName = Join-Path $PSHOME 'powershell.exe'
    $psi.Arguments = '-NoLogo -NoProfile -NonInteractive -File "' + $Command.Path + '"'
    $psi.WorkingDirectory = Split-Path -Parent $Command.Path
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $process = New-Object Diagnostics.Process
    $process.StartInfo = $psi
    $started = Get-Date
    $output = ''; $errorText = ''; $code = -1
    try {
        if (-not $process.Start()) { throw 'Could not start PowerShell' }
        $outTask = $process.StandardOutput.ReadToEndAsync()
        $errTask = $process.StandardError.ReadToEndAsync()
        if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
            $process.Kill()
            $process.WaitForExit()
            $errorText = 'Script timed out.'
        } else { $code = $process.ExitCode }
        $output = $outTask.Result
        $errorText += $errTask.Result
    } catch { $errorText += $_.Exception.Message }
    finally { $process.Dispose() }
    $result = [pscustomobject]@{
        Timestamp = $started.ToString('o'); Command = $Command.Id
        ExitCode = $code; Output = $output; Error = $errorText
    }
    $logDir = Join-Path $env:LOCALAPPDATA 'SocBot\logs'
    New-Item -ItemType Directory -Path $logDir -Force | Out-Null
    $result | ConvertTo-Json -Compress | Add-Content -LiteralPath (Join-Path $logDir 'commands.jsonl') -Encoding UTF8
    return $result
}
