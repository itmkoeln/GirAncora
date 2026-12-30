; Installer für GirAncora (Inno Setup 6.7 oder neuer)
; ISCC.exe Installer\GirAncora.iss /DArch=x64 /DVersion=1.1.0 /DExe=pfad\GirAncora.exe /DNotices=pfad\THIRD-PARTY-NOTICES.txt

#ifndef Arch
  #define Arch "x64"
#endif
#ifndef Version
  #define Version "0.0.0-test"
#endif
#ifndef Exe
  #define Exe "..\Veroeffentlicht\Eigenstaendig-" + Arch + "\GirAncora.exe"
#endif
#ifndef Notices
  #define Notices "..\THIRD-PARTY-NOTICES.txt"
#endif
#ifndef Inno
  #define Inno DecodeVer(PREPROCVER, 3)
#endif
#define Zahl Pos("-", Version) > 0 ? Copy(Version, 1, Pos("-", Version) - 1) : Version

[Setup]
AppId={{8B2C6E0D-6B0F-4B0B-9C57-6E1B7C2F5A41}
AppName=GirAncora
AppVersion={#Version}
AppVerName=GirAncora {#Version}
AppPublisher=Thomas Müller (itm)
AppCopyright=Copyright © 2026 Thomas Müller (itm)
AppPublisherURL=https://github.com/itmkoeln/GirAncora
AppSupportURL=https://github.com/itmkoeln/GirAncora/issues
AppUpdatesURL=https://github.com/itmkoeln/GirAncora-Releases/releases/latest
VersionInfoVersion={#Zahl}
VersionInfoTextVersion={#Version}
VersionInfoProductName=GirAncora
VersionInfoProductVersion={#Zahl}
VersionInfoProductTextVersion={#Version}
VersionInfoDescription=GirAncora {#Version} Setup
DefaultDirName={autopf}\GirAncora
DefaultGroupName=GirAncora
DisableProgramGroupPage=yes
DisableWelcomePage=no
UninstallDisplayIcon={app}\GirAncora.exe
UninstallDisplayName=GirAncora
LicenseFile=..\LICENSE.txt
OutputDir=..\ausgabe
OutputBaseFilename=GirAncora-Setup-{#Version}-{#Arch}
; Windows 10 1607 bzw. Server 2016
MinVersion=10.0.14393
#if Arch == "ARM64"
ArchitecturesAllowed=arm64
ArchitecturesInstallIn64BitMode=arm64
#else
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#endif
; Fragt: nur für mich (ohne Administratorrechte) oder für alle Benutzer
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog commandline
Compression=lzma2/ultra64
SolidCompression=yes
CloseApplications=no
; Immer dunkel, in den Farben der Dialoge im Programm
WizardStyle=modern dark windows11 hidebevels includetitlebar
WizardBackColor=#0a0a0b
WizardImageBackColor=#0a0a0b
WizardSmallImageBackColor=#0a0a0b
WizardImageFile=Bilder\Seite-*.png
WizardSmallImageFile=Bilder\Symbol-*.png
SetupIconFile=..\GirAncora\GirAncora.ico

[Languages]
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "pt"; MessagesFile: "compiler:Languages\Portuguese.isl"
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "nl"; MessagesFile: "compiler:Languages\Dutch.isl"
Name: "pl"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "uk"; MessagesFile: "compiler:Languages\Ukrainian.isl"
Name: "da"; MessagesFile: "compiler:Languages\Danish.isl"
Name: "sv"; MessagesFile: "compiler:Languages\Swedish.isl"
Name: "no"; MessagesFile: "compiler:Languages\Norwegian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "autostart"; Description: "{cm:AutoStartProgram,GirAncora}"; GroupDescription: "{cm:AutoStartProgramGroupDescription}"; Check: not IsAdminInstallMode

[Files]
Source: "{#Exe}"; DestDir: "{app}"; DestName: "GirAncora.exe"; Flags: ignoreversion
Source: "..\LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Notices}"; DestDir: "{app}"; DestName: "THIRD-PARTY-NOTICES.txt"; Flags: ignoreversion
; Lizenz der Inno-Setup-Version, mit der dieser Installer gebaut wurde; erscheint auch unter "Info und Lizenzen"
Source: "{#CompilerPath}\license.txt"; DestDir: "{app}\Licenses"; DestName: "Inno Setup {#Inno} (Installer).txt"; Flags: ignoreversion

[InstallDelete]
; Lizenzdatei früherer Inno-Versionen ersetzen
Type: files; Name: "{app}\Licenses\Inno Setup*.txt"

[Icons]
Name: "{autoprograms}\GirAncora"; Filename: "{app}\GirAncora.exe"
Name: "{autodesktop}\GirAncora"; Filename: "{app}\GirAncora.exe"; Tasks: desktopicon

[Registry]
; Derselbe Eintrag wie "Mit Windows starten" in den Einstellungen des Programms
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "GirAncora"; ValueData: """{app}\GirAncora.exe"" --tray"; Tasks: autostart
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "GirAncora"; Flags: uninsdeletevalue; Check: not IsAdminInstallMode

; Anmeldung der girancora://-Links, falls eingeschaltet, beim Entfernen mitnehmen
Root: HKCU; Subkey: "Software\Classes\girancora"; ValueType: none; Flags: dontcreatekey uninsdeletekey; Check: not IsAdminInstallMode

; Der Installer hat nach dem Autostart gefragt: Die Einrichtung des Programms übernimmt diese Antwort.
Root: HKCU; Subkey: "Software\GirAncora"; ValueType: dword; ValueName: "AutostartAsked"; ValueData: 1; Flags: uninsdeletekey; Check: not IsAdminInstallMode

[Run]
Filename: "{app}\GirAncora.exe"; Description: "{cm:LaunchProgram,GirAncora}"; Flags: nowait postinstall skipifsilent
; Update aus dem Programm heraus (/SILENT /UPDATE=1): danach wieder starten, nicht als Administrator
Filename: "{app}\GirAncora.exe"; Flags: nowait runasoriginaluser; Check: IstUpdate

[UninstallRun]
Filename: "{app}\GirAncora.exe"; Parameters: "--quit"; RunOnceId: "Beenden"; Flags: waituntilterminated
; Nur wenn das Prüfen der Festplatten benutzt wurde: Aufgabe und smartctl entfernen (fragt dann nach Administratorrechten)
Filename: "{app}\GirAncora.exe"; Parameters: "--disks-uninstall"; RunOnceId: "Festplatten"; Flags: waituntilterminated; Check: DirExists(ExpandConstant('{commonpf}\GirAncora-smartctl'))

[Code]
function IstUpdate: Boolean;
begin
  Result := WizardSilent and (ExpandConstant('{param:UPDATE|0}') = '1');
end;

{ Laufendes Dock vor einem Update beenden, sonst ist die EXE gesperrt }
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Ergebnis: Integer;
begin
  Result := '';
  if FileExists(ExpandConstant('{app}\GirAncora.exe')) then
    Exec(ExpandConstant('{app}\GirAncora.exe'), '--quit', '', SW_HIDE, ewWaitUntilTerminated, Ergebnis);
end;
