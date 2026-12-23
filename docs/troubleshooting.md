# Troubleshooting

## No tray icon

Check the Windows hidden-icons area. Launch SocBot from the Start menu or the project folder. Exit an existing instance before launching another.

## Listener reports an error

Check %LOCALAPPDATA%\SocBot\runtime\host.log and status.txt. Verify the default microphone, desktop microphone permission, en-US Windows speech recognizer and PowerShell execution policy. Development checkouts also need the native runtime and model from Initialize-SocBot.ps1.

## Wake phrase or keyword is missed

Try the default microphone in a quieter environment. Speak the wake phrase and an exact saved keyword clearly. Check the keyword spelling in Manage scripts. Restart SocBot after changing the default microphone.

## A saved command does not run

Allow the listener to finish any active transcription or script. Check host.log for reload or transcription errors. Confirm the script exists in the managed automation folder and can run under the signed-in account. Review commands.jsonl for output and errors.

## Slow responses

The CPU runtime loads the model for each command. Hardware and system load affect latency. The listener pauses during transcription and script execution.

## Logs and temporary files

Command results are in %LOCALAPPDATA%\SocBot\logs\commands.jsonl. Runtime diagnostics and temporary audio are in %LOCALAPPDATA%\SocBot\runtime. Audio is normally deleted after each attempt. A crash can leave a WAV file behind.

## Ollama connection problems

Verify the configured URL is reachable from the SocBot computer and that Ollama exposes its API. Use **Test connection** in Ollama settings. If no models appear, install a chat-capable model on the server. Check HTTPS and token configuration for authenticated remote endpoints. The saved model remains visible if the server is temporarily unavailable.
