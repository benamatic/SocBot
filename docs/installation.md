# Installation

## Requirements

- 64-bit Windows with Windows PowerShell 5.1 and .NET Framework 4.8.
- An installed en-US Windows speech recognizer.
- A working default microphone and desktop microphone permission.
- Space for the installer, installed runtime and approximately 681 MiB Parakeet model.

## Install

Download the SocBot-Setup.exe asset from the repository's GitHub release. Run it with the permissions required to install into Program Files. Setup offers an optional sign-in startup shortcut for all users and an option to launch SocBot.

The versioned installer in a local development build is under `dist/`. The launcher alone requires the rest of the application files and dependencies.

## Start and stop

Launch SocBot from the Start menu. The tray icon indicates that it is running. Select **Exit SocBot** from the tray menu to stop the listener.

## Upgrade or uninstall

Exit SocBot before upgrading or uninstalling. Run the new installer to upgrade, or use Windows Installed Apps to uninstall. Managed scripts, keywords and logs in the user's profile remain in place. Remove the %LOCALAPPDATA%\SocBot folder separately if those files are no longer needed.

Windows policy may require signed PowerShell scripts or restrict application execution. The generated installer and launcher are unsigned.
