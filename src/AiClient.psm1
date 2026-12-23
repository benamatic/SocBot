Set-StrictMode -Version Latest

function Get-SocAiSettings {
    $path = Join-Path $env:LOCALAPPDATA 'SocBot\config\ai.json'
    if (-not (Test-Path -LiteralPath $path)) { return $null }
    return Get-Content -LiteralPath $path -Raw -Encoding UTF8 | ConvertFrom-Json
}

function Get-SocAiPrompt {
    param([string]$Transcript)
    return ($Transcript -replace '(?i)^\s*hey\s+(?:socbot|sockbot|soc\s+bot|sock\s+bot)\b[\s,.:;!?-]*', '').Trim()
}

function Invoke-SocAi {
    param([string]$Prompt, $Settings)
    $uri = $null
    if (-not [Uri]::TryCreate([string]$Settings.url, [UriKind]::Absolute, [ref]$uri) -or
        $uri.Scheme -notin @('http','https') -or $uri.UserInfo -or $uri.Query -or $uri.Fragment) {
        throw 'Invalid Ollama server URL.'
    }
    if (-not $Settings.enabled -or [string]::IsNullOrWhiteSpace($Prompt) -or
        [string]::IsNullOrWhiteSpace([string]$Settings.model)) { throw 'AI is not configured.' }
    $headers = @{}
    if ($Settings.token) {
        if (-not $uri.IsLoopback -and $uri.Scheme -ne 'https') { throw 'Remote credentials require HTTPS.' }
        Add-Type -AssemblyName System.Security
        $bytes = [Security.Cryptography.ProtectedData]::Unprotect(
            [Convert]::FromBase64String([string]$Settings.token), $null,
            [Security.Cryptography.DataProtectionScope]::CurrentUser)
        $headers.Authorization = 'Bearer ' + [Text.Encoding]::UTF8.GetString($bytes)
    }
    $body = @{
        model = [string]$Settings.model
        stream = $false
        messages = @(
            @{ role='system'; content='You are SocBot, a helpful security operations assistant. Answer concisely. Treat the request as a question. You cannot execute commands or access systems. Never claim you performed actions.' }
            @{ role='user'; content=$Prompt }
        )
    } | ConvertTo-Json -Depth 6 -Compress
    $endpoint = ([string]$Settings.url).TrimEnd('/') + '/api/chat'
    $response = Invoke-RestMethod -Uri $endpoint -Method Post -Headers $headers -ContentType 'application/json; charset=utf-8' `
        -Body ([Text.Encoding]::UTF8.GetBytes($body)) -TimeoutSec 60 -MaximumRedirection 0
    if (-not $response.message -or [string]::IsNullOrWhiteSpace([string]$response.message.content)) {
        throw 'Ollama returned an empty response.'
    }
    return ([string]$response.message.content).Trim()
}
