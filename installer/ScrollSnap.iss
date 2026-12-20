[Setup]
AppId=ScrollSnap
AppName=ScrollSnap
AppVersion={#Version}
DefaultDirName={localappdata}\Programs\ScrollSnap
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
MinVersion=10.0.18362
OutputDir=..\artifacts
OutputBaseFilename=ScrollSnap-Setup-{#Version}
SetupIconFile=..\app\ScrollSnap.App\snap.ico
UninstallDisplayIcon={app}\ScrollSnap.App.exe
Compression=lzma2/fast
SolidCompression=yes
[Files]
Source: "..\artifacts\publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion
[Icons]
Name: "{userprograms}\ScrollSnap"; Filename: "{app}\ScrollSnap.App.exe"
[Tasks]
Name: startup; Description: "Start with Windows"; Flags: unchecked
[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "ScrollSnap"; ValueData: """{app}\ScrollSnap.App.exe"""; Tasks: startup
[UninstallDelete]
Type: files; Name: "{app}\ScrollSnap.App.pdb"
[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "ScrollSnap"; Flags: uninsdeletevalue
[Run]
Filename: "{app}\ScrollSnap.App.exe"; Description: "Launch ScrollSnap"; Flags: postinstall nowait skipifsilent
