# SOCBOT

SocBot is a Windows tray-based voice automation assistant. Say **Hey SocBot** followed by a saved phrase to run a registered PowerShell script. Unmatched requests can optionally go to an Ollama server for a spoken or on-screen response.

![SocBot dark overview](https://raw.githubusercontent.com/benamatic/SocBot/main/docs/screenshots/socbot-dark.png)

## Get started

1. Install the [latest published Windows installer](https://github.com/benamatic/SocBot/releases/latest/download/SocBot-Setup.exe). The source on main may include changes newer than the published release.
2. Allow desktop microphone access and find the Command Mic icon in the Windows system tray.
3. Say **Hey SocBot, check system status**.
4. Open **Scripts** to import a PowerShell script and assign one or more keywords. Saved changes reload automatically.

Double-click the tray icon to open the overview. Use the tray menu to mute or resume listening, view the last AI response, or exit. Closing the overview leaves SocBot running in the tray.

## Features

- Local wake detection with Windows speech recognition and command transcription with NVIDIA Parakeet on the CPU.
- Exact, normalized keyword matching for registered PowerShell scripts.
- Optional Ollama fallback for unmatched requests, with server model discovery and persistent settings.
- Windows Speech reads AI responses aloud when enabled.
- Dark desktop interface with the Command Mic icon and SD State-inspired blue and yellow accents.

## Ollama setup

Open **Ollama settings**, enter the server URL (for example, `http://localhost:11434`), and select a model from the discovered list. Use **Test connection** to refresh models. Enable AI fallback and save. An optional bearer token is protected for the current Windows user. Remote tokens require HTTPS.

Registered scripts take priority. AI responses cannot execute scripts. Prompts are sent to the configured server, so check its data-handling policy before sending sensitive information. Settings persist in `%LOCALAPPDATA%\SocBot\config\ai.json`.

## How it works

~~~text
Microphone → Windows wake recognition → Parakeet transcription
           → registered keyword → PowerShell script → local log
           → no match → optional Ollama response → display / Windows Speech
~~~

Speech recognition runs locally. Ollama requests go to the configured host, which may be remote. Voice input does not authenticate the speaker. Review scripts and permissions before enabling automation.

## Build from source

On 64-bit Windows with Windows PowerShell 5.1 and .NET Framework 4.8:

~~~powershell
.\Initialize-SocBot.ps1
.\Build-SocBot.ps1
.\SocBot.exe
~~~

Initialization downloads the pinned native speech runtime and model under `tools/`. The launcher alone requires the application files and dependencies. See the [development guide](docs/development.md) for tests and installer builds.

## Documentation

| Guide | Contents |
| --- | --- |
| [Installation](docs/installation.md) | Requirements, setup and removal |
| [User guide](docs/user-guide.md) | Tray controls, scripts and AI responses |
| [Configuration](docs/configuration.md) | Script registry and Ollama settings |
| [Architecture](docs/architecture.md) | Audio flow, dispatch and persistence |
| [Development](docs/development.md) | Build, tests and project layout |
| [Troubleshooting](docs/troubleshooting.md) | Logs and common problems |
| [Release publishing](docs/releases.md) | Installer and GitHub release process |
| [Security](SECURITY.md) | Permissions and data handling |

[Contributing](CONTRIBUTING.md) · [Changelog](CHANGELOG.md) · [Third-party notices](THIRD-PARTY-NOTICES.md)

Licensed under the [MIT License](LICENSE). Third-party components retain their respective licenses.
