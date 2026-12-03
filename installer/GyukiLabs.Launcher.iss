; Gyuki Labs Launcher - Inno Setup 6 script.
; Build (after `dotnet publish ... -o artifacts\portable`):
;   ISCC.exe /DRev=<short commit> installer\GyukiLabs.Launcher.iss
; Installs per user (no administrator rights) into %LOCALAPPDATA%\Programs\Gyuki Labs\Launcher.
; Uninstalling removes only the installed program files: backups, logs and settings under
; %LOCALAPPDATA%\GyukiLabs\Launcher stay (they are the user's data).

#define MyAppName "Gyuki Labs Launcher"
#define MyAppVersion "0.1.0"
#define MyAppPublisher "Gyuki Labs"
#define MyAppExeName "GyukiLabs.Launcher.exe"
#ifndef Rev
  #define Rev "local"
#endif

[Setup]
AppId={{A7E4D1E2-5F8A-4C3B-9D2E-1F6A7B8C9D0E}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion} ({#Rev})
AppPublisher={#MyAppPublisher}
AppPublisherURL=https://github.com/ImTaneax/gyuki-labs-launcher-public
AppSupportURL=https://github.com/ImTaneax/gyuki-labs-launcher-public/blob/main/docs/TROUBLESHOOTING.md
AppUpdatesURL=https://github.com/ImTaneax/gyuki-labs-launcher-public/releases
LicenseFile=..\LICENSE
VersionInfoVersion={#MyAppVersion}
VersionInfoDescription={#MyAppName} setup
DefaultDirName={autopf}\Gyuki Labs\Launcher
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=GyukiLabs.Launcher-setup-win-x64-{#Rev}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
SetupIconFile=..\src\GyukiLabs.Launcher\Assets\GyukiLabs.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
; A running launcher is closed (and restarted after an update) instead of files being left in use.
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\artifacts\portable\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
; AppUserModelID matches the one the launcher sets at start (App.xaml.cs), so a pinned or Start-menu shortcut and
; the running window share one taskbar button and one icon.
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"; AppUserModelID: "GyukiLabs.Launcher"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"; AppUserModelID: "GyukiLabs.Launcher"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
