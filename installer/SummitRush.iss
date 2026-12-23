; Inno Setup script for the Windows installer (SummitRush-Setup.exe).
; Build:  iscc installer\SummitRush.iss

#define AppVersion "1.0.0"

[Setup]
AppId={{8C3F1D52-6A47-4E0B-B1C9-27D5A90E4F63}
AppName=Summit Rush
AppVersion={#AppVersion}
AppPublisher=WilBrown Creative
AppPublisherURL=https://wilbrown.net/summitrush/
AppSupportURL=https://github.com/willowbrown/SummitRush/issues
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\SummitRush
DefaultGroupName=Summit Rush
SetupIconFile=..\SummitRush.ico
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\Release
OutputBaseFilename=SummitRush-Setup
UninstallDisplayIcon={app}\SummitRush.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: unchecked

[Files]
Source: "..\Build\*"; DestDir: "{app}"; Excludes: "*_DoNotShip,*_BackUpThisFolder_ButDontShipItWithYourGame,UnityCrashHandler64.exe,\outputs"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
; Shortcuts start the game through cmd: a game started straight from a .lnk can freeze during start-up.
Name: "{autoprograms}\Summit Rush"; Filename: "{sys}\cmd.exe"; Parameters: "/c start """" ""{app}\SummitRush.exe"""; WorkingDir: "{app}"; IconFilename: "{app}\SummitRush.exe"; Flags: runminimized
Name: "{autodesktop}\Summit Rush"; Filename: "{sys}\cmd.exe"; Parameters: "/c start """" ""{app}\SummitRush.exe"""; WorkingDir: "{app}"; IconFilename: "{app}\SummitRush.exe"; Flags: runminimized; Tasks: desktopicon

[Run]
Filename: "{app}\SummitRush.exe"; Description: "Start Summit Rush"; Flags: nowait postinstall skipifsilent
