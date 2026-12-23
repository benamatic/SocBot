# Development

## Prerequisites

Use 64-bit Windows, Windows PowerShell 5.1, .NET Framework 4.8 and its C# compiler. Installer builds also require Inno Setup 6.7. Review the tool's licensing terms for your use.

## Set up

From the repository root, run

~~~powershell
.\Initialize-SocBot.ps1
.\Build-SocBot.ps1
~~~

Initialization downloads the pinned Windows CPU runtime from NVIDIA and verifies its SHA-256. The native runtime downloads and verifies the Parakeet model. No Python is required. Downloads are stored under tools/ and are excluded from Git.

Run SocBot.exe to start the tray application. The launcher starts Start-SocBot.ps1 in a hidden PowerShell process.

## Test

~~~powershell
.\tests\Test-SocBot.ps1
.\tests\Test-SocBot.ps1 -TestScripts
~~~

The checks cover registry matching, compilation of the audio helper and dependency presence. The optional script tests execute the bundled read-only examples. tests/test-voice.wav is a synthetic speech fixture used for transcription checks.

For manual testing, verify tray behavior, microphone activation, script import and keyword reload. Check that an unrecognized phrase does not execute a script.

## Build the installer

~~~powershell
.\Build-Installer.ps1 -Compiler 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'
~~~

The build produces a versioned installer in dist/. The installer bundles the model and runtime. Its version is set in SocBot.iss. The launcher is rebuilt before packaging.

## Project layout

~~~text
src/                 C# launcher, manager, audio helper and PowerShell module
config/              Initial command registry
scripts/             Initial PowerShell scripts
tests/               Checks and synthetic speech fixture
docs/                Guides and release instructions
tools/               Downloaded dependencies, excluded from Git
dist/                Build outputs, excluded from Git
~~~

Windows execution policy remains in effect. Use your organization's approved approach for running or signing scripts.

## Additional checks and assets

Run the AI and model discovery checks separately in Windows PowerShell

~~~powershell
.\tests\Test-SocAi.ps1
.\tests\Test-OllamaModels.ps1
~~~

These tests use a local mock HTTP server. To regenerate the multi-resolution Windows icon, run `.\build\Build-SocBotIcon.ps1`. The editable mark is in `src/SocBot.svg`.
