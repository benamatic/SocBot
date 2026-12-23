# Architecture

## Components

| Component | Responsibility |
| --- | --- |
| SocBot.exe / src/TrayApp.cs | WPF status window, tray controls and PowerShell listener process |
| src/ScriptManager.cs | Script import, keyword editing and per-user registry persistence |
| Start-SocBot.ps1 | Listener lifecycle, transcription, registry reload and execution dispatch |
| src/WindowsAudio.cs | Windows speech wake grammar and WinMM audio capture |
| Native NeMo-Speech runtime | Runs the NVIDIA Parakeet model locally |
| src/SocBot.psm1 | Registry validation, phrase matching and PowerShell execution |
| config/ and scripts/ | Bundled initial command definitions and sample scripts |

## Audio and command flow

The Windows speech recognizer watches for the wake phrase and configured phrase variants. A short in-memory history preserves speech immediately following the wake phrase. The recorder captures until a silence threshold or a seven-second limit, then writes a temporary WAV. Parakeet transcribes it through the native executable.

SocBot normalizes the transcript, looks up an exact keyword and invokes its registered script. A command result is logged. The WAV is removed after each attempt, and listening resumes. A crash can leave a temporary WAV behind.

## Live reload

On first use, bundled commands are copied into the user's automation folder. The manager writes the registry using a file replacement. The listener checks for changes about once a second, validates the new registry and rebuilds the Windows speech grammar. A failed reload is logged and the previous command map remains in use while SocBot retries.

Saving during transcription or script execution takes effect when the listener returns to its loop. Muting releases the microphone after active work finishes.

## Boundaries

The current application supports exact phrases and scripts without dynamic arguments. The speech model uses machine learning for transcription. Command selection and execution use the saved registry. The CPU runtime loads the model per command, so latency varies by machine.

## AI fallback

After transcription, an exact registered phrase is dispatched first. When no phrase matches and Ollama fallback is enabled, the listener sends the request to the configured Ollama /api/chat endpoint. The response is saved locally for the UI and optionally spoken using Windows Speech. AI output is never dispatched as a PowerShell script.

The settings window discovers models through /api/tags and /api/show. It stores the URL, selected model, playback preference and encrypted bearer token under the current user's local application data. The listener reads these settings at request time. Remote prompts cross the network to the configured host.
