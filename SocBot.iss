#define AppVersion "0.3.0"
[Setup]
AppId={{A72B22F9-5C80-49C4-9C2F-BF50180D7318}
AppName=SocBot
AppVersion={#AppVersion}
AppPublisher=SocBot
DefaultDirName={autopf}\SocBot
DefaultGroupName=SocBot
UninstallDisplayIcon={app}\SocBot.exe
SetupIconFile=src\SocBot.ico
OutputDir=dist
OutputBaseFilename=SocBot-Setup-{#AppVersion}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
Compression=lzma2/fast
SolidCompression=no
CloseApplications=yes

[Tasks]
Name: "startup"; Description: "Start SocBot when users sign in"; Flags: unchecked

[Files]
Source: "SocBot.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "Start-SocBot.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "src\WindowsAudio.cs"; DestDir: "{app}\src"; Flags: ignoreversion
Source: "src\SocBot.psm1"; DestDir: "{app}\src"; Flags: ignoreversion
Source: "src\AiClient.psm1"; DestDir: "{app}\src"; Flags: ignoreversion
Source: "config\commands.json"; DestDir: "{app}\config"; Flags: onlyifdoesntexist uninsneveruninstall
Source: "scripts\*.ps1"; DestDir: "{app}\scripts"; Flags: onlyifdoesntexist uninsneveruninstall
Source: "tools\nemo\nemo-speech-0.3.1-windows-x86_64-cpu\bin\*"; DestDir: "{app}\tools\nemo\nemo-speech-0.3.1-windows-x86_64-cpu\bin"; Flags: ignoreversion recursesubdirs
Source: "tools\nemo\nemo-speech-0.3.1-windows-x86_64-cpu\share\licenses\*"; DestDir: "{app}\licenses\NeMo-Speech"; Flags: ignoreversion recursesubdirs
Source: "tools\models\nvidia\parakeet-tdt-0.6b-v3\541d1f99c6b0c3cd0b11a95167540bb8edefd82b\parakeet-tdt-0.6b-v3.q8_0.gguf"; DestDir: "{app}\tools\models"; Flags: ignoreversion nocompression
Source: "THIRD-PARTY-NOTICES.md"; DestDir: "{app}\licenses"; Flags: ignoreversion
Source: "README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "docs\*.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "docs\screenshots\*.png"; DestDir: "{app}\docs\screenshots"; Flags: ignoreversion
Source: "SECURITY.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "CONTRIBUTING.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "CHANGELOG.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\SocBot"; Filename: "{app}\SocBot.exe"
Name: "{commonstartup}\SocBot"; Filename: "{app}\SocBot.exe"; Tasks: startup

[Run]
Filename: "{app}\SocBot.exe"; Description: "Launch SocBot"; Flags: nowait postinstall skipifsilent runasoriginaluser
