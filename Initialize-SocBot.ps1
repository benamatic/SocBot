[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$tools = Join-Path $PSScriptRoot 'tools'
New-Item -ItemType Directory -Force -Path $tools | Out-Null
$runtime = Join-Path $tools 'nemo/nemo-speech-0.3.1-windows-x86_64-cpu/bin/nemo-speech.exe'
if (-not (Test-Path -LiteralPath $runtime)) {
    $zip = Join-Path $tools 'nemo.zip'
    $url = 'https://github.com/NVIDIA/NeMo-Speech.cpp/releases/download/v0.3.1/nemo-speech-0.3.1-windows-x86_64-cpu.zip'
    Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $zip
    $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
    if ($hash -ne '18B422ADC6866FCC0778C6505A5EA0BD5D4E10E4916CDE6B8687B63AC25AE3C8') { throw 'Native runtime checksum mismatch.' }
    Expand-Archive -LiteralPath $zip -DestinationPath (Join-Path $tools 'nemo') -Force
}
$modelRoot = Join-Path $tools 'models'
New-Item -ItemType Directory -Force -Path $modelRoot | Out-Null
$model = Get-ChildItem -LiteralPath $modelRoot -Recurse -Filter 'parakeet-tdt-0.6b-v3.q8_0.gguf' | Select-Object -First 1
if (-not $model) {
    $previous = $env:NEMO_SPEECH_MODEL_DIR
    try {
        $env:NEMO_SPEECH_MODEL_DIR = $modelRoot
        & $runtime pull parakeet-tdt
        if ($LASTEXITCODE -ne 0) { throw 'Parakeet download failed.' }
    } finally { $env:NEMO_SPEECH_MODEL_DIR = $previous }
}
Write-Output 'Native runtime and model are ready.'
