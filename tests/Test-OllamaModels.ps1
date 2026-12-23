$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Add-Type -AssemblyName System.Windows.Forms,System.Drawing,System.Web.Extensions,System.Security
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Xaml
Add-Type -Path @((Join-Path $root 'src/AiSettings.cs'), (Join-Path $root 'src/Theme.cs')) -ReferencedAssemblies System.Windows.Forms,System.Drawing,System.Web.Extensions,System.Security,System,System.Core,PresentationFramework,PresentationCore,WindowsBase,System.Xaml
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
        for ($i=0; $i -lt 3; $i++) {
            $context = $listener.GetContext()
            $body = switch ($context.Request.Url.AbsolutePath) {
                '/api/tags' { '{"models":[{"name":"chat:latest"},{"name":"embed:latest"}]}' }
                '/api/show' {
                    $reader = New-Object IO.StreamReader($context.Request.InputStream)
                    $model = ($reader.ReadToEnd() | ConvertFrom-Json).model
                    if ($model -eq 'chat:latest') { '{"capabilities":["completion"]}' }
                    else { '{"capabilities":["embedding"]}' }
                }
                default { throw 'Unexpected endpoint.' }
            }
            $bytes = [Text.Encoding]::UTF8.GetBytes($body)
            $context.Response.ContentType='application/json'
            $context.Response.ContentLength64=$bytes.Length
            $context.Response.OutputStream.Write($bytes,0,$bytes.Length)
            $context.Response.Close()
        }
    } finally { $listener.Stop(); $listener.Close() }
}
try {
    $ready=$false
    for ($i=0; $i -lt 100; $i++) {
        if ((Receive-Job $job -Keep) -contains 'READY') { $ready=$true; break }
        if ($job.State -eq 'Failed') { break }
        Start-Sleep -Milliseconds 100
    }
    if (-not $ready) { throw 'Mock server did not start.' }
    $models = [SocBot.Launcher.OllamaModels]::Discover("http://localhost:$port",'')
    if ($models.Count -ne 1 -or $models[0] -ne 'chat:latest') { throw 'Chat model filtering failed.' }
    if (-not (Wait-Job $job -Timeout 5)) { throw 'Mock server timed out.' }
    if ($job.State -ne 'Completed') { throw 'Mock server failed.' }
    $token = [SocBot.Launcher.AiSettings]::Protect('test-token')
    if ([SocBot.Launcher.AiSettings]::Unprotect($token) -ne 'test-token') { throw 'Token round trip failed.' }
    Write-Output 'Ollama model discovery checks passed.'
} catch {
    Receive-Job $job -Keep -ErrorAction Continue | Out-Host
    throw
} finally { Stop-Job $job -ErrorAction SilentlyContinue; Remove-Job $job -Force }
