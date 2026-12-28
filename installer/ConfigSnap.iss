#define ProductName "Tesselware ConfigSnap"
#define ProductPublisher "Tesselware Labs"
#define ProductExe "ConfigSnap.exe"

#ifndef AppVersion
  #define AppVersion "0.2.0"
#endif

#ifndef SourceDir
  #define SourceDir "..\release\portable\Tesselware-ConfigSnap-0.2.0-win-x64"
#endif

#ifndef OutputDir
  #define OutputDir "..\release\installer"
#endif

[Setup]
AppId={{B830DA1B-5C4E-4F91-B5C8-1E9B0E8A6C41}
AppName={#ProductName}
AppVersion={#AppVersion}
AppPublisher={#ProductPublisher}
DefaultDirName={localappdata}\Programs\Tesselware\ConfigSnap
DefaultGroupName={#ProductName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesInstallIn64BitMode=x64
OutputDir={#OutputDir}
OutputBaseFilename=Tesselware-ConfigSnap-{#AppVersion}-win-x64-setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName={#ProductName} {#AppVersion}
VersionInfoVersion={#AppVersion}.0
VersionInfoCompany={#ProductPublisher}
VersionInfoDescription={#ProductName} installer
VersionInfoProductName={#ProductName}

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\ConfigSnap"; Filename: "{app}\{#ProductExe}"
Name: "{group}\Uninstall ConfigSnap"; Filename: "{uninstallexe}"

[Run]
Filename: "{app}\{#ProductExe}"; Description: "Запустить ConfigSnap"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}"

