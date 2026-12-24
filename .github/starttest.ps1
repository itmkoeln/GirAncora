# Startet das Dock auf dem Build-Rechner, öffnet in jeder Sprache App-Liste, Einstellungen und
# Lizenzen und schlägt fehl, wenn das Programm abstürzt oder ein Fenster nicht aufgeht.
# Achtung: löscht %APPDATA%\GirAncora, also nicht auf dem eigenen Rechner ausführen.
param([Parameter(Mandatory)][string]$Exe, [Parameter(Mandatory)][string]$Setup, [string]$Bilder = 'starttest')
$ErrorActionPreference = 'Stop'
if (-not $env:GITHUB_ACTIONS) { throw 'Nur für GitHub Actions: Der Test löscht %APPDATA%\GirAncora.' }
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -Namespace Test -Name Maus -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(int flags, int dx, int dy, int data, System.IntPtr extra);
[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern System.IntPtr FindWindow(string klasse, string titel);
[DllImport("user32.dll")] public static extern bool IsWindowVisible(System.IntPtr fenster);
[DllImport("user32.dll")] public static extern System.IntPtr SendMessage(System.IntPtr fenster, int msg, System.IntPtr w, System.IntPtr l);
public struct RECT { public int L, T, R, B; }
[DllImport("user32.dll")] public static extern bool GetWindowRect(System.IntPtr fenster, out RECT r);
[DllImport("user32.dll", EntryPoint = "GetWindowLongW")] public static extern int GetWindowLong(System.IntPtr fenster, int index);
[DllImport("user32.dll")] public static extern System.IntPtr GetWindow(System.IntPtr fenster, int art);
[DllImport("user32.dll")] public static extern System.IntPtr GetForegroundWindow();
[DllImport("user32.dll")] public static extern void keybd_event(byte taste, byte scan, int flags, System.IntPtr extra);
public static bool LiegtUnter(System.IntPtr unten, System.IntPtr oben) {
    for (System.IntPtr f = GetWindow(oben, 2); f != System.IntPtr.Zero; f = GetWindow(f, 2)) if (f == unten) return true;
    return false;
}
public static void Kuerzel(params byte[] tasten) {
    foreach (byte t in tasten) keybd_event(t, 0, 0, System.IntPtr.Zero);
    System.Array.Reverse(tasten);
    foreach (byte t in tasten) keybd_event(t, 0, 2, System.IntPtr.Zero);
}
public static string Lage(System.IntPtr fenster) { RECT r; GetWindowRect(fenster, out r); return (r.L + r.R) / 2 + "," + (r.T + r.B) / 2; }
public delegate bool FensterProc(System.IntPtr fenster, System.IntPtr l);
[DllImport("user32.dll")] public static extern bool EnumWindows(FensterProc f, System.IntPtr l);
[DllImport("user32.dll")] public static extern bool EnumChildWindows(System.IntPtr eltern, FensterProc f, System.IntPtr l);
[DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(System.IntPtr fenster, out int prozess);
[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(System.IntPtr fenster, System.Text.StringBuilder name, int laenge);
public static int SichtbareFenster(int prozess) {
    int n = 0;
    EnumWindows((f, l) => { int p; GetWindowThreadProcessId(f, out p); if (p == prozess && IsWindowVisible(f)) n++; return true; }, System.IntPtr.Zero);
    return n;
}
public static int Listeneintraege(System.IntPtr dialog) {
    int n = -1;
    EnumChildWindows(dialog, (f, l) => {
        var name = new System.Text.StringBuilder(200); GetClassName(f, name, 200);
        if (name.ToString().Contains("SysListView32")) n = (int)SendMessage(f, 0x1004, System.IntPtr.Zero, System.IntPtr.Zero);
        return true; }, System.IntPtr.Zero);
    return n;
}
'@
New-Item -ItemType Directory -Force $Bilder | Out-Null
$flaeche = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$arbeit = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea
$mitteX = $arbeit.X + [int]($arbeit.Width / 2); $mitteY = $arbeit.Y + [int]($arbeit.Height / 2)
Write-Host "Windows $([Environment]::OSVersion.Version), Bildschirm $flaeche"

function Bild($name) {
    $bmp = [System.Drawing.Bitmap]::new($flaeche.Width, $flaeche.Height)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($flaeche.Location, [System.Drawing.Point]::Empty, $flaeche.Size)
    $bmp.Save((Join-Path (Resolve-Path $Bilder) "$name.png"))
    $g.Dispose(); $bmp.Dispose()
}
function Pruefen($schritt) {
    Bild $schritt
    if ($prozess.HasExited) {
        Get-WinEvent -LogName Application -MaxEvents 30 | Where-Object ProviderName -in '.NET Runtime', 'Application Error' | Select-Object -First 3 | ForEach-Object { Write-Host $_.Message }
        throw "GirAncora ist bei '$schritt' beendet worden (Code $($prozess.ExitCode))."
    }
    if ([Test.Maus]::FindWindow('#32770', 'GirAncora') -ne [IntPtr]::Zero) { throw "GirAncora zeigt bei '$schritt' eine Fehlermeldung (siehe Bild)." }
    Write-Host "OK: $schritt"
}
function Fenster($titel) {
    $f = [Test.Maus]::FindWindow([NullString]::Value, $titel)
    if ($f -eq [IntPtr]::Zero -or -not [Test.Maus]::IsWindowVisible($f)) { throw "Das Fenster '$titel' ist nicht aufgegangen." }
    $f
}
# Menü über der Dockmitte öffnen; $eintrag zählt ab 0, Trennlinien nicht mitgezählt
function Menue([int]$eintrag = -1) {
    [Test.Maus]::SetCursorPos($mitteX, $mitteY) | Out-Null; Start-Sleep -Milliseconds 400
    [Test.Maus]::mouse_event(8, 0, 0, 0, 0); [Test.Maus]::mouse_event(16, 0, 0, 0, 0); Start-Sleep 1
    if ($eintrag -ge 0) {
        [System.Windows.Forms.SendKeys]::SendWait('{HOME}' + '{DOWN}' * $eintrag); Start-Sleep -Milliseconds 300
        [System.Windows.Forms.SendKeys]::SendWait('{ENTER}'); Start-Sleep 3
    }
}
function Zu { [System.Windows.Forms.SendKeys]::SendWait('{ESC}'); Start-Sleep 1 }
function Starten {
    [Test.Maus]::SetCursorPos($mitteX, $mitteY) | Out-Null
    $script:prozess = Start-Process (Resolve-Path $Exe) -PassThru
    Start-Sleep 8
}
function Text($sprache, $name) {
    $datei = Join-Path $PSScriptRoot "../GirAncora/Texte/Strings$(if ($sprache -ne 'en') { ".$sprache" }).resx"
    ([xml](Get-Content $datei -Raw -Encoding utf8)).root.data | Where-Object name -eq $name | ForEach-Object { [string]$_.value }
}
$daten = Join-Path $env:APPDATA 'GirAncora'

# 1. Erststart mit Standardeinträgen in der Sprache von Windows
Remove-Item $daten -Recurse -Force -ErrorAction Ignore
Starten; Start-Sleep 4
Pruefen 'start-1-dock'
$vorher = [Test.Maus]::SichtbareFenster($prozess.Id)
if ($vorher -lt 1) { throw 'Das Dock ist nicht sichtbar.' }
Menue; Pruefen 'start-2-menue'
if ([Test.Maus]::SichtbareFenster($prozess.Id) -le $vorher) { throw 'Das Kontextmenü ist nicht aufgegangen.' }
Zu
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if (-not (Get-ItemProperty $run -ErrorAction Ignore).GirAncora) { throw 'Der Autostart wurde beim ersten Start nicht eingeschaltet.' }

# Windows Terminal: im Dock, wenn installiert; ältere Konfiguration bekommt es einmalig ergänzt
$terminal = [bool](Get-StartApps | Where-Object AppID -eq 'Microsoft.WindowsTerminal_8wekyb3d8bbwe!App')
function TerminalImDock { ([regex]::Matches((Get-Content (Join-Path $daten 'GirAncora.xml') -Raw), 'WindowsTerminal_8wekyb3d8bbwe!App')).Count }
Write-Host "Windows Terminal installiert: $terminal, im Dock: $(TerminalImDock)"
if ((TerminalImDock) -ne [int]$terminal) { throw 'Windows Terminal: Dock passt nicht zur Installation.' }

# Andere App öffnen: Dock bleibt sichtbar und oberstes Fenster
$dock = [Test.Maus]::FindWindow([NullString]::Value, 'GirAncora')
$andere = Start-Process notepad.exe -PassThru; Start-Sleep 5; Bild 'start-3-mit-anderer-app'
if (-not [Test.Maus]::IsWindowVisible($dock)) { throw 'Das Dock ist nach dem Öffnen einer App verschwunden.' }
if (-not ([Test.Maus]::GetWindowLong($dock, -20) -band 8)) { throw 'Das Dock ist nicht mehr im Vordergrund.' }
Get-Process notepad -ErrorAction Ignore | Stop-Process -Force; Start-Sleep 1

# Verschieben, beenden, neu starten: gleiche Position
[Test.Maus]::SetCursorPos($mitteX, $mitteY) | Out-Null; Start-Sleep -Milliseconds 300
[Test.Maus]::mouse_event(2, 0, 0, 0, 0)
foreach ($i in 1..6) { [Test.Maus]::SetCursorPos($mitteX + 15 * $i, $mitteY + 5 * $i) | Out-Null; Start-Sleep -Milliseconds 80 }
[Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 1
$lage = [Test.Maus]::Lage($dock)
if ($lage -eq "$mitteX,$mitteY") { throw 'Das Dock ließ sich nicht verschieben.' }
Start-Process (Resolve-Path $Exe) -ArgumentList '--quit' -Wait
if (-not $prozess.WaitForExit(6000)) { throw '--quit hat das Dock nicht beendet.' }
Starten; Pruefen 'start-4-letzte-position'
$neu = [Test.Maus]::Lage([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora'))
if ($neu -ne $lage) { throw "Position nicht gemerkt: vorher $lage, nachher $neu." }
Write-Host "Position gemerkt: $lage"
Stop-Process $prozess; $prozess.WaitForExit()

# Desktop-Ebene: hinter anderen Fenstern, aber vor dem Desktop
$datei = Join-Path $daten 'GirAncora.xml'
(Get-Content $datei -Raw) -replace '<Layer>Front</Layer>', '<Layer>Desktop</Layer>' | Set-Content $datei -Encoding utf8
Starten
$dock = [Test.Maus]::FindWindow([NullString]::Value, 'GirAncora')
function Oberstes { [bool]([Test.Maus]::GetWindowLong($dock, -20) -band 8) }
Start-Process notepad.exe; Start-Sleep 5
$andere = [Test.Maus]::GetForegroundWindow()
Bild 'ebene-1-hinter-app'
if ($andere -eq $dock) { throw 'Die geöffnete App hat den Fokus nicht bekommen.' }
if (-not [Test.Maus]::IsWindowVisible($dock)) { throw 'Das Dock ist auf der Desktop-Ebene nicht sichtbar.' }
if (Oberstes) { throw 'Das Dock liegt noch über allen Fenstern.' }
if (-not [Test.Maus]::LiegtUnter($dock, $andere)) { throw 'Das Dock liegt nicht hinter der anderen App.' }
[Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x20)); Start-Sleep 2; Bild 'ebene-2-nach-vorn'
if (-not (Oberstes)) { throw 'Die Tastenkombination holt das Dock nicht nach vorn.' }
[Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x20)); Start-Sleep 2
if (Oberstes) { throw 'Die Tastenkombination schickt das Dock nicht wieder nach hinten.' }
(New-Object -ComObject Shell.Application).ToggleDesktop(); Start-Sleep 3; Bild 'ebene-3-desktop-anzeigen'
Write-Host "Desktop anzeigen: aktiv ist $([Test.Maus]::GetForegroundWindow()), Dock sichtbar $([Test.Maus]::IsWindowVisible($dock)), oberstes $(Oberstes)"
if (-not [Test.Maus]::IsWindowVisible($dock)) { throw 'Das Dock verschwindet bei "Desktop anzeigen".' }
Get-Process notepad -ErrorAction Ignore | Stop-Process -Force
Stop-Process $prozess; $prozess.WaitForExit()
Write-Host 'OK: Desktop-Ebene'

# Dock aus 1.2.0 ohne Terminal: wird ergänzt, Autostart bleibt wie vom Benutzer gewählt (aus)
Remove-ItemProperty $run GirAncora -ErrorAction Ignore
Set-Content (Join-Path $daten 'GirAncora.xml') '<GirAncora><Settings><Revision>2</Revision></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="Shortcut" Name="cmd"><Target>%windir%\System32\cmd.exe</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; Pruefen 'terminal-1-ergaenzt'
if ((TerminalImDock) -ne [int]$terminal) { throw 'Windows Terminal wurde beim Update nicht ergänzt.' }
if ((Get-ItemProperty $run -ErrorAction Ignore).GirAncora) { throw 'Das Update hat den abgeschalteten Autostart wieder eingeschaltet.' }
if ($terminal) {
    # Per Suche starten, wie es ein Benutzer täte. Der Build-Rechner benutzt evtl. selbst ein Terminal: nur neue Prozesse zählen.
    $vorhanden = @(Get-Process WindowsTerminal -ErrorAction Ignore | ForEach-Object Id)
    [Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x20)); Start-Sleep 1; [Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x20)); Start-Sleep 2
    [System.Windows.Forms.SendKeys]::SendWait('terminal'); Start-Sleep 1; Bild 'terminal-2-suche'
    [System.Windows.Forms.SendKeys]::SendWait('{ENTER}'); Start-Sleep 8; Pruefen 'terminal-3-gestartet'
    $neue = @(Get-Process WindowsTerminal -ErrorAction Ignore | Where-Object Id -notin $vorhanden)
    $klasse = [System.Text.StringBuilder]::new(200); [Test.Maus]::GetClassName([Test.Maus]::GetForegroundWindow(), $klasse, 200) | Out-Null
    Write-Host "Terminal: vorher $($vorhanden.Count) Prozesse, neu $($neue.Count), aktives Fenster '$klasse'"
    if (-not $neue -and "$klasse" -notlike 'CASCADIA_HOSTING*') { throw 'Windows Terminal ist nicht gestartet.' }
    $neue | Stop-Process -Force
}
Stop-Process $prozess; $prozess.WaitForExit()

# 2. Jede Sprache: App-Liste, Einstellungen, Info und Lizenzen
foreach ($sprache in 'de', 'en', 'it', 'es', 'pt', 'tr') {
    Set-Content (Join-Path $daten 'GirAncora.xml') "<GirAncora><Settings><Language>$sprache</Language></Settings></GirAncora>" -Encoding utf8
    Starten
    Menue 0; Pruefen "$sprache-1-app-liste"
    $apps = [Test.Maus]::Listeneintraege((Fenster (Text $sprache 'AddApp')))
    if ($apps -lt 1) { throw 'Die Liste der installierten Apps ist leer.' }
    Zu
    Menue 7; Pruefen "$sprache-2-einstellungen"; Fenster (Text $sprache 'SettingsTitle') | Out-Null; Zu
    Menue 8; Pruefen "$sprache-3-lizenzen"; Fenster (Text $sprache 'AboutTitle') | Out-Null; Zu
    Stop-Process $prozess; $prozess.WaitForExit()
}
Write-Host "Alle Sprachen geprüft, $apps Apps gefunden."

# 3. Installer: ansehen, installieren, über die laufende Version drüber installieren, deinstallieren
$assistent = Start-Process (Resolve-Path $Setup) -ArgumentList '/CURRENTUSER', '/LANG=de' -PassThru
Start-Sleep 8; Bild 'setup-1-willkommen'
if ($assistent.HasExited) { throw 'Der Installer ist sofort beendet worden.' }
Get-Process 'GirAncora-Setup-*' -ErrorAction Ignore | Stop-Process -Force
Start-Sleep 2

function Still($datei, $argumente) {
    $p = Start-Process $datei -ArgumentList (@('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART') + $argumente) -PassThru -Wait
    if ($p.ExitCode) { throw "$datei meldet Fehler $($p.ExitCode)." }
}
$ordner = Join-Path $env:LOCALAPPDATA 'Programs\GirAncora'
Still (Resolve-Path $Setup) '/CURRENTUSER', '/TASKS=autostart'
foreach ($datei in 'GirAncora.exe', 'LICENSE.txt', 'THIRD-PARTY-NOTICES.txt', 'Licenses\Inno Setup *.txt') {
    if (-not (Test-Path (Join-Path $ordner $datei))) { throw "Nach der Installation fehlt $datei." }
}
if (-not (Get-ItemProperty $run).GirAncora) { throw 'Der Autostart-Eintrag fehlt.' }
$Exe = Join-Path $ordner 'GirAncora.exe'
Starten; Menue 8; Pruefen 'setup-2-installiert'
Still (Resolve-Path $Setup) '/CURRENTUSER'
if (-not $prozess.WaitForExit(3000)) { throw 'Das laufende Dock wurde beim Update nicht beendet.' }
Starten; Pruefen 'setup-3-nach-update'
Still (Join-Path $ordner 'unins000.exe')
Start-Sleep 3
if (Test-Path (Join-Path $ordner 'GirAncora.exe')) { throw 'Die Deinstallation hat GirAncora.exe nicht entfernt.' }
if ((Get-ItemProperty $run).GirAncora) { throw 'Die Deinstallation hat den Autostart-Eintrag nicht entfernt.' }
Write-Host 'Installer geprüft: Installation, Update bei laufendem Dock, Deinstallation.'
