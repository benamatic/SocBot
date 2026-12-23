# Configuration

## Managed files

SocBot creates %LOCALAPPDATA%\SocBot\automation on first use. It contains config/commands.json and scripts/. The bundled config/ and scripts/ directories provide the initial examples.

Use **Manage scripts** for ordinary edits. Imported scripts are copied into the managed scripts folder. Changes to the original file are not automatically copied. Select the script again in the manager to import a replacement.

## Registry format

The registry contains a commands array. Each entry has an id, an optional display name, a script filename relative to scripts/, and a list of phrases.

~~~json
{
  "commands": [
    {
      "id": "system-status",
      "name": "System Status",
      "script": "Get-SystemStatus.ps1",
      "phrases": ["check system status", "system status"]
    }
  ]
}
~~~

Phrases are normalized to lowercase letters, digits and spaces. Punctuation is removed and whitespace is collapsed. Each normalized phrase must be unique. Do not include the wake phrase.

The listener checks the registry for changes while idle. Invalid changes are logged and the previous command map remains active until a valid registry is loaded.

## Script execution

Scripts run in Windows PowerShell with the signed-in user's permissions, using the managed script directory as the working directory. The default timeout is 60 seconds. Scripts should produce output or errors on the standard streams for the command log.

The current interface passes no arguments. Scripts that depend on adjacent files need those files available in the managed directory.

## Ollama fallback

Open **Ollama settings** from the tray menu. Enter the server URL (for example
`http://localhost:11434` or an internal HTTPS endpoint), model name and optional
bearer token. The model dropdown loads chat-capable models from the server
when the window opens or the connection settings change. Use Test connection
to refresh it. Older servers that do not report capabilities may also list
other model types. Enable AI fallback and save.
The settings apply while the listener is running.

Registered phrases take precedence. An unmatched spoken request after the wake
phrase is sent to Ollama when fallback is enabled. The response is available
under **Last AI response** and can be read aloud using Windows Speech. The model
has no script execution capability. Existing commands continue to work when the
server is unavailable. Requests time out after 60 seconds.

Settings and the selected model persist across restarts in
`%LOCALAPPDATA%\SocBot\config\ai.json`. The saved selection remains visible
if the server is offline. Changing the server clears the token and model
selection until you reconnect. Bearer tokens
are protected with Windows DPAPI for the current user. Remote tokens require
HTTPS. Remote HTTP without a token is supported for trusted networks, but
transmits prompts in plaintext. Use an authenticated HTTPS reverse proxy for
remote Ollama deployments. Prompts are sent to the configured server; verify
its model and data-handling policy before sending incident information.
