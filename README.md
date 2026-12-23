# SocBot

SocBot is a Windows voice automation application for running PowerShell scripts from spoken keywords. It lives in the system tray and listens for **“Hey SocBot.”**

## Download

[**Download the Windows installer (.exe)**](https://github.com/benamatic/SocBot/releases/latest/download/SocBot-Setup.exe)

The installer includes the native speech runtime and Parakeet model. See [release publishing](docs/releases.md) for release details.

[Launcher executable](SocBot.exe?raw=1) · [Installation guide](docs/installation.md)

The launcher requires the application files and downloaded dependencies. Most users should install the full package.

## Quick start

1. Install SocBot on 64-bit Windows and allow microphone access for desktop applications.
2. Find the SocBot icon in the system tray.
3. Say **“Hey SocBot, check system status.”**
4. Right-click the icon and choose **Manage scripts** to import a PowerShell script and assign keywords. Saved changes reload automatically.

Closing the status window hides it in the tray. Use **Exit SocBot** from the tray menu to stop listening.

## How it works

~~~text
Microphone → Windows wake recognition → Parakeet transcription
           → keyword lookup → PowerShell script → result log
~~~

Speech is processed locally. Windows speech recognition detects the wake phrase, and NVIDIA Parakeet transcribes the captured command. SocBot matches the normalized text to a saved keyword and runs the associated script. Script selection is deterministic. No Python runtime or cloud API is used.

## Documentation

| Guide | Contents |
| --- | --- |
| [Installation](docs/installation.md) | Requirements, setup and removal |
| [User guide](docs/user-guide.md) | Tray controls, scripts and keywords |
| [Configuration](docs/configuration.md) | Registry format and script behavior |
| [Architecture](docs/architecture.md) | Components, audio flow and live reload |
| [Development](docs/development.md) | Build, dependencies and tests |
| [Troubleshooting](docs/troubleshooting.md) | Common errors and logs |
| [Release publishing](docs/releases.md) | Prepare GitHub releases and downloads |
| [Security notes](SECURITY.md) | Current permissions and limitations |
| [Contributing](CONTRIBUTING.md) | How to propose changes |
| [Changelog](CHANGELOG.md) | Version history |
| [Third-party notices](THIRD-PARTY-NOTICES.md) | Runtime and model attribution |

## Project status

Version 0.2.0 includes the script manager and live reload. Command matching, script execution and listener reload have been checked during development. Live voice accuracy depends on the microphone and environment.

SocBot is available under the [MIT License](LICENSE). Third-party components retain their respective licenses.
