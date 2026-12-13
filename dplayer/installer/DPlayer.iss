#define AppVersion "0.1.0"
[Setup]
AppId=DPlayer.Daud.Windows
AppName=DPlayer
AppVersion={#AppVersion}
AppPublisher=Muhammad Daud
AppPublisherURL=https://www.ddownloader.tech/dplayer
AppSupportURL=https://www.ddownloader.tech/dplayer
AppUpdatesURL=https://www.ddownloader.tech/dplayer
DefaultDirName={localappdata}\Programs\DPlayer
DefaultGroupName=DPlayer
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\out\installer
OutputBaseFilename=DPlayer-Setup-{#AppVersion}-x64
SetupIconFile=..\src\DPlayer.ico
UninstallDisplayIcon={app}\DPlayer.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
WizardImageFile=..\out\branding\wizard.bmp
WizardSmallImageFile=..\out\branding\wizard-small.bmp
CloseApplications=yes
[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional icons:"
[Files]
Source: "..\out\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{userprograms}\DPlayer"; Filename: "{app}\DPlayer.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\DPlayer"; Filename: "{app}\DPlayer.exe"; WorkingDir: "{app}"; Tasks: desktopicon
[Run]
Filename: "{app}\DPlayer.exe"; Description: "Launch DPlayer"; Flags: nowait postinstall skipifsilent
