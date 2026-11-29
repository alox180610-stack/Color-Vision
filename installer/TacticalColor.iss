; Installateur Inno Setup 6 (https://jrsoftware.org/isinfo.php)
; Prérequis : avoir exécuté build.ps1 (produit publish\TacticalColor.exe, autonome, .NET inclus).
#define AppName "Tactical Color"
#define AppVersion "1.0.0"
#define AppExe "TacticalColor.exe"

[Setup]
AppId={{B7C1E3A4-5D2F-4C0B-9E61-7A3F2D8C4E10}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Tactical Color
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir=..\dist
OutputBaseFilename=TacticalColor-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#AppExe}
CloseApplications=yes

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; Description: "Créer un raccourci sur le Bureau"; Flags: unchecked
Name: "autostart"; Description: "Lancer Tactical Color avec Windows (réduit dans la zone de notification)"; Flags: unchecked

[Files]
Source: "..\publish\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "TacticalColor"; ValueData: """{app}\{#AppExe}"" --minimized"; Flags: uninsdeletevalue; Tasks: autostart

[Run]
Filename: "{app}\{#AppExe}"; Description: "Lancer Tactical Color"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; Fermer l'application la restaure l'affichage (rampes gamma et saturation) avant suppression des fichiers.
Filename: "{cmd}"; Parameters: "/C taskkill /IM {#AppExe} /T"; Flags: runhidden; RunOnceId: "StopApp"

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usPostUninstall then
    if MsgBox('Supprimer aussi vos profils, LUT et réglages (%APPDATA%\TacticalColor) ?', mbConfirmation, MB_YESNO) = IDYES then
      DelTree(ExpandConstant('{userappdata}\TacticalColor'), True, True, True);
end;
