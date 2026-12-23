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
