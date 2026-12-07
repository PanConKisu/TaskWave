#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish"
#endif

[Setup]
AppId={{3E0B6C52-9A47-4D1B-8F2E-6C1A7D5B9E04}
AppName=TaskWave
AppVersion={#AppVersion}
AppVerName=TaskWave {#AppVersion}
AppPublisher=Kiisum!
AppPublisherURL=https://github.com/PanConKisu/TaskWave
AppSupportURL=https://github.com/PanConKisu/TaskWave/issues
DefaultDirName={autopf}\Kiisum!\TaskWave
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=admin
OutputDir=output
OutputBaseFilename=TaskWave-Setup-{#AppVersion}
SetupIconFile=..\assets\icon.ico
UninstallDisplayIcon={app}\TaskWave.exe
UninstallDisplayName=TaskWave
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
AppMutex=Kiisum.TaskWave
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\TaskWave"; Filename: "{app}\TaskWave.exe"
Name: "{autodesktop}\TaskWave"; Filename: "{app}\TaskWave.exe"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "TaskWave"; Flags: uninsdeletevalue dontcreatekey

[Run]
Filename: "{app}\TaskWave.exe"; Description: "{cm:LaunchProgram,TaskWave}"; Flags: nowait postinstall skipifsilent
