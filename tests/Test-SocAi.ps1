$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Import-Module (Join-Path $root 'src/AiClient.psm1') -Force
Import-Module (Join-Path $root 'src/SocBot.psm1') -Force
function Assert-Ai([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw $Message }
}
Assert-Ai ((Get-SocAiPrompt 'Hey Soc Bot, explain this alert.') -eq 'explain this alert.') 'Wake prefix removal failed.'
Assert-Ai ((Get-SocAiPrompt 'Hey SocBot') -eq '') 'Wake-only input must be empty.'
$commands = Import-SocCommands $root
Assert-Ai ((Resolve-SocCommand $commands 'Hey SOC bot, check system status.').Id -eq 'system-status') 'Registered command matching failed.'
Assert-Ai ($null -eq (Resolve-SocCommand $commands 'explain this alert')) 'Unmatched command unexpectedly matched.'
$probe = New-Object Net.Sockets.TcpListener ([Net.IPAddress]::Loopback),0
$probe.Start()
$port = $probe.LocalEndpoint.Port
$probe.Stop()
$job = Start-Job -ArgumentList $port -ScriptBlock {
    param($port)
    $listener = New-Object Net.HttpListener
    $listener.Prefixes.Add("http://localhost:$port/")
    $listener.Start()
    try {
        Write-Output 'READY'
        $context = $listener.GetContext()
        $reader = New-Object IO.StreamReader($context.Request.InputStream)
        $body = $reader.ReadToEnd() | ConvertFrom-Json
        if ($context.Request.Url.AbsolutePath -ne '/api/chat' -or $body.model -ne 'test-model' -or
            $body.messages[1].content -ne 'explain this alert') { throw 'Unexpected request.' }
        $bytes = [Text.Encoding]::UTF8.GetBytes('{"message":{"content":"Alert explained."}}')
        $context.Response.OutputStream.Write($bytes,0,$bytes.Length)
        $context.Response.Close()
    } finally { $listener.Stop(); $listener.Close() }
}
try {
    $ready = $false
    for ($i=0; $i -lt 100; $i++) {
        if ((Receive-Job $job -Keep) -contains 'READY') { $ready=$true; break }
        if ($job.State -eq 'Failed') { break }
        Start-Sleep -Milliseconds 100
    }
    if (-not $ready) { throw 'Mock server failed to start.' }
    $settings = [pscustomobject]@{ enabled=$true; url="http://localhost:$port"; model='test-model'; token=''; speak=$false }
    Assert-Ai ((Invoke-SocAi 'explain this alert' $settings) -eq 'Alert explained.') 'AI response mismatch.'
    if (-not (Wait-Job $job -Timeout 5)) { throw 'Mock server timed out.' }
    if ($job.State -ne 'Completed') { Receive-Job $job; throw 'Mock server failed.' }
    $settings.enabled=$false
    $failed=$false
    try { Invoke-SocAi 'test' $settings | Out-Null } catch { $failed=$true }
    Assert-Ai $failed 'Disabled AI accepted a request.'
    Write-Output 'SocBot AI checks passed.'
} catch {
    Receive-Job $job -Keep -ErrorAction Continue | Out-Host
    throw
} finally { Stop-Job $job -ErrorAction SilentlyContinue; Remove-Job $job -Force }
