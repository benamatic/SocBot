# User guide

## Tray controls

Double-click the tray icon to open the status window. Closing that window hides it. Right-click the icon to manage scripts, mute or resume the microphone, or exit SocBot. Muting takes effect after any active capture or transcription finishes.

## Speak a command

Say “Hey SocBot, check system status” in one sentence. You can also say the wake phrase, pause briefly and speak the command. Initial commands are

- Check system status
- Check service health
- Generate daily report

The listener is temporarily unavailable while it transcribes or runs a script. Command results are recorded in the local command log.

## Add a script

1. Right-click the tray icon and select **Manage scripts**.
2. Select **Add script**, enter a name and browse to a .ps1 file.
3. Enter one keyword or phrase per line.
4. Select **Save**. The script is copied into the per-user automation folder and the listener reloads the registry, normally within a second.

Keywords are matched as complete phrases after case and punctuation normalization. A keyword can belong to only one command. Do not include “Hey SocBot” in the keyword field.

## Edit or remove

Select an existing command in **Manage scripts** to edit its name or keywords. Browse to replace its script, then save. **Remove** deletes the command registration. Imported script files remain in the automation folder.

## Files and results

The managed registry and scripts live in %LOCALAPPDATA%\SocBot\automation. Results are in %LOCALAPPDATA%\SocBot\logs\commands.jsonl. Scripts run as the signed-in user in a separate Windows PowerShell process with a 60-second timeout. The script directory is the working directory.

Voice is not identity verification. Use scripts appropriate for the current user's permissions and review the [security notes](../SECURITY.md).

## Ask Ollama

Open **Ollama settings** from the sidebar or tray menu. Enter the server URL, select a discovered model, enable fallback and save. Use **Test connection** to refresh the list. If the server requires authentication, enter a bearer token over HTTPS for remote hosts.

Say **Hey SocBot** followed by a question that does not match a saved keyword. Open **Last AI response** to read the result. Enable **Read AI responses aloud** in settings for Windows Speech playback. Responses cannot run scripts. Review the [configuration guide](configuration.md) before sending sensitive information to a remote server.
