[CmdletBinding()]
param(
    [string]$ControlDirectory = (Join-Path $env:LOCALAPPDATA 'SocBot\runtime')
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
Import-Module (Join-Path $root 'src/SocBot.psm1') -Force
Import-Module (Join-Path $root 'src/AiClient.psm1') -Force
New-Item -ItemType Directory -Force -Path $ControlDirectory | Out-Null
$statusFile = Join-Path $ControlDirectory 'status.txt'
$controlFile = Join-Path $ControlDirectory 'control.txt'
function Set-SocStatus([string]$Value) {
    [IO.File]::WriteAllText($statusFile, $Value)
}
function Write-SocDiagnostic([string]$Message) {
    Add-Content -LiteralPath (Join-Path $ControlDirectory 'host.log') -Value ("{0:o} {1}" -f (Get-Date), $Message) -Encoding UTF8
}
function Get-SocRuntime {
    $exe = Get-ChildItem -LiteralPath (Join-Path $root 'tools/nemo') -Recurse -Filter 'nemo-speech.exe' | Select-Object -First 1
    $model = Get-ChildItem -LiteralPath (Join-Path $root 'tools/models') -Recurse -Filter 'parakeet-tdt-0.6b-v3.q8_0.gguf' | Select-Object -First 1
    if (-not $exe -or -not $model) { throw 'Native runtime or Parakeet model missing. See README.md.' }
    return @{ Exe = $exe.FullName; Model = $model.FullName }
}
function Invoke-Parakeet([string]$AudioPath, $Runtime) {
    $psi = New-Object Diagnostics.ProcessStartInfo
    $psi.FileName = $Runtime.Exe
    $psi.Arguments = 'transcribe "' + $AudioPath + '" --model "' + $Runtime.Model + '" --device cpu --format text'
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $p = New-Object Diagnostics.Process
    $p.StartInfo = $psi
    try {
        [void]$p.Start()
        $outTask = $p.StandardOutput.ReadToEndAsync()
        $errTask = $p.StandardError.ReadToEndAsync()
        if (-not $p.WaitForExit(120000)) { $p.Kill(); $p.WaitForExit(); throw 'Transcription timed out.' }
        if ($p.ExitCode -ne 0) { throw "Transcription failed: $($errTask.Result)" }
        return $outTask.Result.Trim()
    } finally { $p.Dispose() }
}
$listener = $null
$audio = $null
$mutex = New-Object Threading.Mutex($false, 'Local\SocBot.Listener')
$locked = $false
try {
    try { $locked = $mutex.WaitOne(0) } catch [Threading.AbandonedMutexException] { $locked = $true }
    if (-not $locked) { throw 'SocBot listener is already running.' }
    $store = Initialize-SocStore $root
    $manifestPath = Join-Path $store 'config/commands.json'
    $commands = Import-SocCommands $store
    $manifestText = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8
    $nextReloadCheck = [DateTime]::UtcNow
    $runtime = Get-SocRuntime
    Add-Type -Path (Join-Path $root 'src/WindowsAudio.cs') -ReferencedAssemblies System.Speech
    $aiEnabled = $false
    try { $initialAi = Get-SocAiSettings; if ($initialAi) { $aiEnabled = [bool]$initialAi.enabled } } catch { Write-SocDiagnostic 'Could not read AI settings.' }
    $phrases = [string[]]@($commands.Keys)
    $muted = $false
    Set-SocStatus 'Starting'
    while ($true) {
        $mode = 'listening'
        if (Test-Path -LiteralPath $controlFile) {
            try { $mode = (Get-Content -LiteralPath $controlFile -Raw).Trim().ToLowerInvariant() } catch { continue }
        }
        if ($mode -eq 'stop') { break }
        if ($mode -eq 'muted') {
            if ($listener) { $listener.Dispose(); $listener = $null }
            if ($audio) { $audio.Dispose(); $audio = $null }
            Set-SocStatus 'Muted'
            Start-Sleep -Milliseconds 250
            continue
        }
        if ([DateTime]::UtcNow -ge $nextReloadCheck) {
            $nextReloadCheck = [DateTime]::UtcNow.AddSeconds(1)
            try {
                $latestAi = Get-SocAiSettings
                $nextAiEnabled = $false
                if ($latestAi) { $nextAiEnabled = [bool]$latestAi.enabled }
                if ($nextAiEnabled -ne $aiEnabled) {
                    $aiEnabled = $nextAiEnabled
                    if ($listener) { $listener.Dispose(); $listener = $null }
                    if ($audio) { $audio.Dispose(); $audio = $null }
                }
                $currentText = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8
                if ($currentText -ne $manifestText) {
                    $updated = Import-SocCommands $store
                    $updatedPhrases = [string[]]@($updated.Keys)
                    if ($listener) { $listener.Dispose(); $listener = $null }
                    if ($audio) { $audio.Dispose(); $audio = $null }
                    # Create the new grammar before committing the new command map.
                    $listener = [SocBot.WakeListener]::new($updatedPhrases, $aiEnabled)
                    $audio = New-Object SocBot.AudioRecorder
                    $commands = $updated
                    $phrases = $updatedPhrases
                    $manifestText = $currentText
                    Set-SocStatus 'Listening'
                    Write-SocDiagnostic 'Command registry reloaded.'
                }
            } catch {
                if ($listener) { $listener.Dispose(); $listener = $null }
                if ($audio) { $audio.Dispose(); $audio = $null }
                Write-SocDiagnostic ('Command reload failed: ' + $_.Exception.Message)
            }
        }
        if (-not $listener) {
            $audio = New-Object SocBot.AudioRecorder
            $listener = [SocBot.WakeListener]::new($phrases, $aiEnabled)
            Set-SocStatus 'Listening'
        }
        if ($audio.Error) { throw $audio.Error }
        if ($listener.LastError) { throw $listener.LastError }
        if ($listener.TakeWake()) {
            $listener.SetArmed($false)
            $wav = Join-Path $ControlDirectory ([guid]::NewGuid().ToString() + '.wav')
            try {
                Set-SocStatus 'Capturing command'
                $audio.CaptureToFile($wav)
                $listener.Dispose(); $listener = $null
                $audio.Dispose(); $audio = $null
                Set-SocStatus 'Transcribing'
                $transcript = Invoke-Parakeet $wav $runtime
                $currentMode = 'listening'
                if (Test-Path -LiteralPath $controlFile) { $currentMode = (Get-Content -LiteralPath $controlFile -Raw).Trim() }
                if ($currentMode -ne 'listening') { continue }
                $command = Resolve-SocCommand $commands $transcript
                if ($command) {
                    Set-SocStatus ("Running " + $command.Id)
                    $result = Invoke-SocCommand $command $root
                    Write-Output ($result | ConvertTo-Json -Compress)
                } else {
                    $settings = Get-SocAiSettings
                    $prompt = Get-SocAiPrompt $transcript
                    if ($settings -and $settings.enabled -and $prompt) {
                        Set-SocStatus 'Requesting AI response'
                        $answer = Invoke-SocAi $prompt $settings
                        $currentMode = 'listening'
                        if (Test-Path -LiteralPath $controlFile) { $currentMode = (Get-Content -LiteralPath $controlFile -Raw).Trim() }
                        if ($currentMode -ne 'listening') { continue }
                        [IO.File]::WriteAllText((Join-Path $ControlDirectory 'ai-response.txt'), $answer)
                        if ($settings.speak) {
                            Add-Type -AssemblyName System.Speech
                            $voice = New-Object System.Speech.Synthesis.SpeechSynthesizer
                            try { $voice.SetOutputToDefaultAudioDevice(); $voice.Speak($answer) }
                            finally { $voice.Dispose() }
                        }
                    } else { Write-SocDiagnostic 'Unrecognized command; AI fallback unavailable.' }
                }
            } catch { Write-SocDiagnostic ("Command error: " + $_.Exception.Message) }
            finally {
                if (Test-Path -LiteralPath $wav) { Remove-Item -LiteralPath $wav -Force }
                if ($listener) { $listener.Dispose(); $listener = $null }
                if ($audio) { $audio.Dispose(); $audio = $null }
            }
        }
        Start-Sleep -Milliseconds 100
    }
} catch {
    if ($locked) { Set-SocStatus ("Error: " + $_.Exception.Message); Write-SocDiagnostic $_.Exception.Message }
    Write-Error $_ -ErrorAction Continue
    exit 1
} finally {
    if ($listener) { $listener.Dispose() }
    if ($audio) { $audio.Dispose() }
    if ($locked) {
        try {
            if ((Get-Content -LiteralPath $statusFile -Raw) -notlike 'Error:*') { Set-SocStatus 'Stopped' }
        } catch {}
        $mutex.ReleaseMutex()
    }
    $mutex.Dispose()
}
