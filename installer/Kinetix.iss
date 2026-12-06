#define PublishDir AddBackslash(SourcePath) + "..\artifacts\publish"

[Setup]
AppId={{1D246ABC-10F7-4A10-B775-2D7357B8DA55}
AppName=Kinetix
AppVersion=0.1.0-beta
AppPublisher=SyzygySoftwareEngineering
AppPublisherURL=https://github.com/SyzygySoftwareEngineering/Kinetix
AppSupportURL=https://github.com/SyzygySoftwareEngineering/Kinetix/issues
DefaultDirName={localappdata}\Programs\Kinetix
DefaultGroupName=Kinetix
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19045
UninstallDisplayIcon={app}\Kinetix.exe
SetupIconFile=..\src\Kinetix.App\Resources\Brand\kinetix-app.ico
OutputDir=..\artifacts\installer
OutputBaseFilename=Kinetix-Setup
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
WizardStyle=modern

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: unchecked

[Icons]
Name: "{autoprograms}\Kinetix"; Filename: "{app}\Kinetix.exe"
Name: "{autodesktop}\Kinetix"; Filename: "{app}\Kinetix.exe"; Tasks: desktopicon
