# Startet das Dock auf dem Build-Rechner, öffnet in jeder Sprache App-Liste, Einstellungen und
# Lizenzen und schlägt fehl, wenn das Programm abstürzt oder ein Fenster nicht aufgeht.
# Achtung: löscht %APPDATA%\GirAncora und %LOCALAPPDATA%\GirAncora, also nicht auf dem eigenen Rechner ausführen.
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
[StructLayout(LayoutKind.Sequential)] struct PTI { public int type; public uint id, frame; public int flags; public System.IntPtr dev, wnd; public int x, y, hx, hy, rx, ry, hrx, hry; public uint time, hist; public int input; public uint keys; public ulong perf; public int change; }
[StructLayout(LayoutKind.Sequential)] struct TI { public PTI p; public int flags, mask; public RECT contact, raw; public uint orient, pressure; }
[DllImport("user32.dll", SetLastError = true)] static extern bool InitializeTouchInjection(uint n, uint mode);
[DllImport("user32.dll", SetLastError = true)] static extern bool InjectTouchInput(uint n, [In] TI[] c);
static bool Finger(int x, int y, int flags) { var t = new TI(); t.p.type = 2; t.p.id = 0; t.p.x = x; t.p.y = y; t.p.flags = flags; t.mask = 7; t.contact = new RECT { L = x - 2, T = y - 2, R = x + 2, B = y + 2 }; t.orient = 90; t.pressure = 32000; return InjectTouchInput(1, new[] { t }); }
public static string Wischen(int cx, int cy, int radius, double von, double bis) {
    if (!InitializeTouchInjection(1, 1)) return "kein Touch (" + Marshal.GetLastWin32Error() + ")";
    for (int i = 0; i <= 24; i++) { double w = von + (bis - von) * i / 24; if (!Finger(cx + (int)(System.Math.Cos(w) * radius), cy + (int)(System.Math.Sin(w) * radius), i == 0 ? 0x10006 : 0x20006)) return "Fehler " + Marshal.GetLastWin32Error() + " bei " + i; System.Threading.Thread.Sleep(25); }
    return Finger(cx + (int)(System.Math.Cos(bis) * radius), cy + (int)(System.Math.Sin(bis) * radius), 0x40000) ? "" : "Fehler beim Abheben";
}
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(System.IntPtr fenster);
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct DD { public int cb; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string n; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string s; public int f; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string id; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string k; }
[DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "EnumDisplayDevicesW")] static extern bool EnumDisplayDevices(string d, int i, ref DD x, int f);
public static string Monitorkennung(string d) { var x = new DD(); x.cb = Marshal.SizeOf(typeof(DD)); return EnumDisplayDevices(d, 0, ref x, 1) ? x.id : ""; }
public struct PUNKT { public int X, Y; }
[DllImport("user32.dll")] static extern System.IntPtr WindowFromPoint(PUNKT p);
[DllImport("user32.dll")] static extern System.IntPtr GetAncestor(System.IntPtr fenster, int art);
public static System.IntPtr Oben(int x, int y) { return GetAncestor(WindowFromPoint(new PUNKT { X = x, Y = y }), 2); }
[DllImport("user32.dll")] public static extern bool ShowWindow(System.IntPtr fenster, int art);
[DllImport("user32.dll")] public static extern bool FlashWindow(System.IntPtr fenster, bool an);
[DllImport("user32.dll")] public static extern bool IsIconic(System.IntPtr fenster);
[DllImport("user32.dll")] public static extern void keybd_event(byte taste, byte scan, int flags, System.IntPtr extra);
// Macht, was beim Arbeiten mit Fenstern passiert, und zählt, wie oft dabei das Dock zu sehen ist. Beide Fenster sind maximiert.
[DllImport("user32.dll")] public static extern bool MoveWindow(System.IntPtr fenster, int x, int y, int b, int h, bool neu);
public static void AnDenRand(System.IntPtr f) {
    ShowWindow(f, 9); System.Threading.Thread.Sleep(200); MoveWindow(f, 150, 120, 600, 400, true); SetForegroundWindow(f); System.Threading.Thread.Sleep(200);
    SetCursorPos(450, 136); System.Threading.Thread.Sleep(80); mouse_event(2, 0, 0, 0, System.IntPtr.Zero);
    for (int s = 0; s <= 30; s++) { SetCursorPos(450 - 15 * s, 136 + 8 * s); System.Threading.Thread.Sleep(20); }
    System.Threading.Thread.Sleep(500); mouse_event(4, 0, 0, 0, System.IntPtr.Zero); System.Threading.Thread.Sleep(1200);
}
public static string Blitzen(int art, System.IntPtr dock, System.IntPtr a, System.IntPtr b, int x, int y) {
    int oben = 0, gesamt = 0, male = 0; bool vorher = false, ende = false;
    var t = new System.Threading.Thread(() => { while (!ende) { bool jetzt = Oben(x, y) == dock; gesamt++; if (jetzt) { oben++; if (!vorher) male++; } vorher = jetzt; } });
    t.Start();
    for (int i = 0; i < 12; i++) {
        bool g = i % 2 == 0;
        if (art == 0) SetForegroundWindow(g ? a : b);
        if (art == 1) SetForegroundWindow(g ? dock : b);
        if (art == 2) SetForegroundWindow(g ? FindWindow("Progman", null) : b);
        if (art == 3) SetForegroundWindow(g ? FindWindow("Shell_TrayWnd", null) : b);
        if (art == 4) { if (g) SetForegroundWindow(a); System.Threading.Thread.Sleep(100); Kuerzel(0x5B, g ? (byte)0x25 : (byte)0x26); }
        if (art == 5) ShowWindow(a, g ? 6 : 3);
        if (art == 6) { if (g) AnDenRand(b); else SetForegroundWindow(a); }
        System.Threading.Thread.Sleep(art == 4 ? 900 : 330);
    }
    ende = true; t.Join(); return male + "x sichtbar (" + oben + " von " + gesamt + " Proben)";
}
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
public static string Fensterliste(int prozess) {
    var t = new System.Text.StringBuilder();
    EnumWindows((f, l) => { int p; GetWindowThreadProcessId(f, out p); if (p == prozess) {
        var n = new System.Text.StringBuilder(200); GetClassName(f, n, 200); RECT r; GetWindowRect(f, out r);
        t.AppendFormat("[{0} {1} sichtbar={2} minimiert={3} Besitzer={4} ex={5:X} {6},{7},{8},{9}] ", f, n, IsWindowVisible(f), IsIconic(f), GetWindow(f, 4), GetWindowLong(f, -20), r.L, r.T, r.R, r.B); } return true; }, System.IntPtr.Zero);
    return t.ToString();
}
public static string TextIn(System.IntPtr dialog) {
    string t = "";
    EnumChildWindows(dialog, (f, l) => { var n = new System.Text.StringBuilder(200); GetClassName(f, n, 200);
        if (n.ToString().ToUpper().Contains("EDIT")) { var b = new System.Text.StringBuilder(9000); SendText(f, 0xD, new System.IntPtr(9000), b); t += b; } return true; }, System.IntPtr.Zero);
    return t;
}
[DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)] static extern System.IntPtr SendText(System.IntPtr f, int m, System.IntPtr w, System.Text.StringBuilder l);
public static string Beschriftungen(System.IntPtr dialog) {
    string t = "";
    EnumChildWindows(dialog, (f, l) => { var b = new System.Text.StringBuilder(300); SendText(f, 0xD, new System.IntPtr(300), b); t += b + " | "; return true; }, System.IntPtr.Zero);
    return t;
}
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
    if ([Test.Maus]::FindWindow('#32770', 'GirAncora') -ne [IntPtr]::Zero -or ('Hinweis', 'Notice', 'Avviso', 'Aviso', 'Uyarı' | Where-Object { [Test.Maus]::FindWindow([NullString]::Value, $_) -ne [IntPtr]::Zero })) { throw "GirAncora zeigt bei '$schritt' eine Fehlermeldung (siehe Bild)." }
    Write-Host "OK: $schritt"
}
function Fenster($titel) {
    foreach ($i in 1..20) { $f = [Test.Maus]::FindWindow([NullString]::Value, $titel); if ($f -ne [IntPtr]::Zero -and [Test.Maus]::IsWindowVisible($f)) { return $f }; Start-Sleep -Milliseconds 500 } # der Build-Rechner ist mal schneller, mal langsamer
    if ($f -eq [IntPtr]::Zero -or -not [Test.Maus]::IsWindowVisible($f)) { throw "Das Fenster '$titel' ist nicht aufgegangen." }
    $f
}
# Menü über der Dockmitte öffnen; $eintrag zählt ab 0, Trennlinien nicht mitgezählt
# 59 bis 69: Untermenü Hilfe, 59 = Handbuch
function Menue([int]$eintrag = -1) {
    if ($eintrag -ge 3 -and $eintrag -lt 59) { $eintrag++ } # Fensterlayouts
    [Test.Maus]::SetCursorPos($mitteX, $mitteY) | Out-Null; Start-Sleep -Milliseconds 400
    [Test.Maus]::mouse_event(8, 0, 0, 0, 0); [Test.Maus]::mouse_event(16, 0, 0, 0, 0); Start-Sleep 1
    if ($eintrag -ge 0) {
        [System.Windows.Forms.SendKeys]::SendWait($(if ($eintrag -ge 59) { '{END}{UP}{UP}{RIGHT}' + '{DOWN}' * ($eintrag - 59) } elseif ($eintrag) { '{HOME}' + '{DOWN}' * $eintrag } else { '{HOME}{RIGHT}' })); Start-Sleep -Milliseconds 300 # 0 = Hinzufügen > Installierte App
        [System.Windows.Forms.SendKeys]::SendWait('{ENTER}'); Start-Sleep 3
    }
}
function Zu { [System.Windows.Forms.SendKeys]::SendWait('{ESC}'); Start-Sleep 1 }
function Starten {
    Get-Process msedge -ErrorAction Ignore | Stop-Process -Force -ErrorAction Ignore # die Edge-Begrüßung nimmt sonst mitten im Test den Fokus
    [Test.Maus]::SetCursorPos($mitteX, $mitteY) | Out-Null
    $script:prozess = Start-Process (Resolve-Path $Exe) -PassThru
    Start-Sleep 8
}
function Text($sprache, $name) {
    $datei = Join-Path $PSScriptRoot "../GirAncora/Texte/Strings$(if ($sprache -ne 'en') { ".$sprache" }).resx"
    ([xml](Get-Content $datei -Raw -Encoding utf8)).root.data | Where-Object name -eq $name | ForEach-Object { [string]$_.value }
}
$daten = Join-Path $env:APPDATA 'GirAncora'
$lokal = Join-Path $env:LOCALAPPDATA 'GirAncora'
$datei = Join-Path $daten 'GirAncora.xml'
# Mängel sammeln, damit ein Lauf alle zeigt
$maengel = @()
function Mangel($text) { $script:maengel += $text; Write-Host "MANGEL: $text"; Bild "mangel-$($maengel.Count)"; InsLog "mangel-$($maengel.Count)" }
# Verkleinertes Bild als Text im Protokoll, falls die Artefakte nicht erreichbar sind
function InsLog($name) {
    trap { Write-Host "InsLog: $_"; return }
    $gross = [System.Drawing.Image]::FromFile((Join-Path (Resolve-Path $Bilder) "$name.png")); $klein = [System.Drawing.Bitmap]::new($gross, 640, 480); $strom = [IO.MemoryStream]::new()
    $klein.Save($strom, [System.Drawing.Imaging.ImageFormat]::Jpeg); $gross.Dispose(); $klein.Dispose()
    $text = [Convert]::ToBase64String($strom.ToArray())
    for ($i = 0; $i -lt $text.Length; $i += 900) { Write-Host "BILD $name $($text.Substring($i, [Math]::Min(900, $text.Length - $i)))" }
}
function Beenden { if (-not $prozess.HasExited) { Stop-Process $prozess; $prozess.WaitForExit() } }
function DockNachVorn { [Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x20)); Start-Sleep 1; [Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x20)); Start-Sleep 2; [Test.Maus]::Kuerzel([byte[]](0x11, 0x10, 0x46)); Start-Sleep 1 } # holen und Suche öffnen
function Tippen($text) { [System.Windows.Forms.SendKeys]::SendWait($text); Start-Sleep 2 }
function Lokal($inhalt) { New-Item -ItemType Directory -Force $lokal | Out-Null; Set-Content (Join-Path $lokal 'Local.xml') "<LocalState><SetupDone>true</SetupDone><TourSeen>1.12</TourSeen><FeaturesSeen>1.77</FeaturesSeen>$inhalt</LocalState>" -Encoding utf8 }

# 1. Erststart mit Standardeinträgen in der Sprache von Windows
Remove-Item $daten, $lokal -Recurse -Force -ErrorAction Ignore
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
Starten; Start-Sleep 4
$windows = (Get-UICulture).TwoLetterISOLanguageName
if ($windows -notin 'de', 'en', 'it', 'es', 'pt', 'tr', 'fr') { $windows = 'en' }
Pruefen 'start-0-einrichtung'
Fenster (Text $windows 'SetupTitle') | Out-Null
if ((Get-ItemProperty $run -ErrorAction Ignore).GirAncora) { throw 'Der Autostart ist schon vor der Antwort eingeschaltet.' }
Tippen '{ENTER}'; Start-Sleep 2; Pruefen 'start-0-tour'; InsLog 'start-0-tour'; Fenster (Text $windows 'TourTitle') | Out-Null; Tippen '{ENTER}{ENTER}{ENTER}{ENTER}'; Bild 'start-0-tour-ende'; Tippen '{ENTER}'
Pruefen 'start-0-funktionen'; InsLog 'start-0-funktionen'; Fenster (Text $windows 'TopicFirst') | Out-Null; 1..19 | ForEach-Object { [System.Windows.Forms.SendKeys]::SendWait('{ENTER}'); Start-Sleep -Milliseconds 700 }; Start-Sleep 2
if ((Get-Content (Join-Path $daten 'GirAncora.xml') -Raw) -notmatch '<FeaturesOff>[^<]*Safety') { Mangel 'Das Dock startet beim ersten Mal nicht schlank.' }
$antworten = Get-Content (Join-Path $lokal 'Local.xml') -Raw
if ($antworten -notmatch '<FeaturesSeen>1.77' -or $antworten -notmatch '<TourSeen>1.12' -or $antworten -notmatch '<SetupDone>true' -or $antworten -notmatch '<CheckUpdates>false') { throw "Einrichtung nicht wie erwartet gespeichert: $antworten" }
$sicherung = [regex]::Match($antworten, '<BackupFolder>(.+?)</BackupFolder>').Groups[1].Value
if (-not (Get-ChildItem $sicherung -Filter '*.girancora' -ErrorAction Ignore)) { throw "Keine Sicherung in '$sicherung'." }
Write-Host "Einrichtung geprüft, Sicherung in $sicherung"
Pruefen 'start-1-dock'
$vorher = [Test.Maus]::SichtbareFenster($prozess.Id)
if ($vorher -lt 1) { throw 'Das Dock ist nicht sichtbar.' }
Menue; Pruefen 'start-2-menue'
if ([Test.Maus]::SichtbareFenster($prozess.Id) -le $vorher) { throw 'Das Kontextmenü ist nicht aufgegangen.' }
Zu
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
# Verschwindet eine Benachrichtigung, ist kurz der Desktop aktiv; auch ein ungefragter Fokus darf das Dock nicht über andere Programme heben.
[Test.Maus]::ShowWindow($andere, 3) | Out-Null; [Test.Maus]::SetForegroundWindow($andere) | Out-Null; Start-Sleep 2
[Test.Maus]::SetForegroundWindow([Test.Maus]::FindWindow('Progman', [NullString]::Value)) | Out-Null
foreach ($i in 1..12) { Start-Sleep -Milliseconds 250; if (Oberstes -or -not [Test.Maus]::LiegtUnter($dock, $andere)) { Bild 'ebene-2b-draengelt'; InsLog 'ebene-2b-draengelt'; Mangel "Bei aktivem Desktop legt sich das Dock über ein offenes Programm (nach $($i * 250) ms)."; break } }
[Test.Maus]::SetForegroundWindow($andere) | Out-Null; Start-Sleep 1; [Test.Maus]::SetForegroundWindow($dock) | Out-Null; Start-Sleep 2
if (Oberstes -or -not [Test.Maus]::LiegtUnter($dock, $andere)) { Bild 'ebene-2c-fokus'; InsLog 'ebene-2c-fokus'; Mangel 'Nach ungefragtem Fokus bleibt das Dock über dem Programm.' } else { Write-Host 'OK: Dock drängelt sich nicht vor' }
[Test.Maus]::SetForegroundWindow($andere) | Out-Null; Start-Sleep 1
(New-Object -ComObject Shell.Application).ToggleDesktop(); foreach ($i in 1..12) { Start-Sleep -Milliseconds 250; Write-Host "  nach $($i * 250) ms: oben $([Test.Maus]::Oben($mitteX, $mitteY)), aktiv $([Test.Maus]::GetForegroundWindow()), Dock $dock oberstes $(Oberstes)" }; Bild 'ebene-3-desktop-anzeigen'; InsLog 'ebene-3-desktop-anzeigen'
$oben = [Test.Maus]::Oben($mitteX, $mitteY); if ($oben -ne $dock) { Mangel "Bei 'Desktop anzeigen' liegt etwas anderes über dem Dock."; $n = [Text.StringBuilder]::new(200); [Test.Maus]::GetClassName($oben, $n, 200) | Out-Null; Write-Host "  oben: $oben $n, aktiv: $([Test.Maus]::GetForegroundWindow())"; $h = [Test.Maus]::GetWindow($dock, 0); foreach ($i in 1..400) { if ($h -eq [IntPtr]::Zero) { break }; if ([Test.Maus]::IsWindowVisible($h)) { [Test.Maus]::GetClassName($h, $n, 200) | Out-Null; Write-Host "    $h $n$(if ($h -eq $dock) { ' <- Dock' })" }; $h = [Test.Maus]::GetWindow($h, 2) }; throw 'Das Dock liegt bei "Desktop anzeigen" unter dem Desktop.' } else { Write-Host 'OK: Desktop anzeigen' }
(New-Object -ComObject Shell.Application).ToggleDesktop(); Start-Sleep 3; if (Oberstes) { Bild 'ebene-4-zurueck'; InsLog 'ebene-4-zurueck'; Mangel 'Nach dem Zurückholen der Fenster bleibt das Dock oben.' }
(New-Object -ComObject Shell.Application).ToggleDesktop(); Start-Sleep 3
Write-Host "Desktop anzeigen: aktiv ist $([Test.Maus]::GetForegroundWindow()), Dock sichtbar $([Test.Maus]::IsWindowVisible($dock)), oberstes $(Oberstes)"
if (-not [Test.Maus]::IsWindowVisible($dock)) { throw 'Das Dock verschwindet bei "Desktop anzeigen".' }
Get-Process notepad -ErrorAction Ignore | Stop-Process -Force
Stop-Process $prozess; $prozess.WaitForExit()
Write-Host 'OK: Desktop-Ebene'

# Beim Fensterwechsel darf das Dock auch nicht für ein einzelnes Bild aufblitzen
$eigene = $Exe; $ganzalt = Join-Path $env:TEMP 'GirAncora-1.18.0-x64.exe'; Invoke-WebRequest 'https://github.com/itmkoeln/GirAncora-Releases/releases/download/v1.18.0/GirAncora-1.18.0-x64.exe' -OutFile $ganzalt # Gegenprobe: 1.18.0 blitzt noch auf
foreach ($wer in $ganzalt, $eigene) {
    if ($wer -eq $eigene) { Lokal '' } # 1.18.0 kennt die Frage nach den Funktionen nicht und vergisst, dass sie beantwortet ist
    $Exe = $wer; Starten; $dock = [Test.Maus]::FindWindow([NullString]::Value, 'GirAncora')
    Start-Process notepad.exe; Start-Sleep 4; $a = [Test.Maus]::GetForegroundWindow(); [Test.Maus]::ShowWindow($a, 3) | Out-Null
    $f = Start-Process powershell.exe -WindowStyle Hidden -PassThru -ArgumentList '-NoProfile', '-Command', "Add-Type -AssemblyName System.Windows.Forms; `$f = New-Object Windows.Forms.Form; `$f.WindowState = 'Maximized'; `$f.Text = 'Wechselfenster'; `$f.ShowDialog()"
    foreach ($i in 1..30) { Start-Sleep 1; $b = [Test.Maus]::FindWindow([NullString]::Value, 'Wechselfenster'); if ($b -ne [IntPtr]::Zero) { break } }; [Test.Maus]::ShowWindow($b, 3) | Out-Null; Start-Sleep 2
    $art = -1; foreach ($name in 'Fensterwechsel', 'Fokus aufs Dock', 'Desktop aktiv', 'Taskleiste aktiv', 'Anheften', 'Minimieren', 'An den Rand ziehen') {
        $art++; $erg = [Test.Maus]::Blitzen($art, $dock, $a, $b, $mitteX, $mitteY); Write-Host "Blitzen $(Split-Path $wer -Leaf), ${name}: $erg"
        if ($art -eq 6) { Write-Host "  angeheftet: $([Test.Maus]::Lage($b))"; Bild 'blitzen-rand' }
        if ($wer -eq $eigene -and $erg -notlike '0x*') { Mangel "Das Dock blitzt auf bei ${name}: $erg" }
        [System.Windows.Forms.SendKeys]::SendWait('{ESC}'); Start-Sleep 1; [Test.Maus]::ShowWindow($a, 3) | Out-Null; [Test.Maus]::ShowWindow($b, 3) | Out-Null; Start-Sleep 1
    }
    Stop-Process $f -Force; Get-Process notepad -ErrorAction Ignore | Stop-Process -Force; Stop-Process $prozess; $prozess.WaitForExit(); Start-Sleep 1
}
$Exe = $eigene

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
    [Test.Maus]::Kuerzel([byte[]](0x11, 0x10, 0x46)); Start-Sleep 1
    [System.Windows.Forms.SendKeys]::SendWait('terminal'); Start-Sleep 1; Bild 'terminal-2-suche'
    [System.Windows.Forms.SendKeys]::SendWait('{ENTER}'); Start-Sleep 8; Pruefen 'terminal-3-gestartet'
    $neue = @(Get-Process WindowsTerminal -ErrorAction Ignore | Where-Object Id -notin $vorhanden)
    $klasse = [System.Text.StringBuilder]::new(200); [Test.Maus]::GetClassName([Test.Maus]::GetForegroundWindow(), $klasse, 200) | Out-Null
    Write-Host "Terminal: vorher $($vorhanden.Count) Prozesse, neu $($neue.Count), aktives Fenster '$klasse'"
    if (-not $neue -and "$klasse" -notlike 'CASCADIA_HOSTING*') { throw 'Windows Terminal ist nicht gestartet.' }
    $neue | Stop-Process -Force
}
Stop-Process $prozess; $prozess.WaitForExit()

# Fenster wechseln: ein Fenster direkt, mehrere als Ring; neues Fenster nur auf Wunsch
Lokal ''
Set-Content $datei '<GirAncora><Settings><Revision>3</Revision></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="Shortcut" Name="Zeichentabelle"><Target>%windir%\System32\charmap.exe</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten
function Zeichentabellen { @(Get-Process charmap -ErrorAction Ignore | Where-Object MainWindowHandle -ne 0) }
function Vorn { $n = 0; [Test.Maus]::GetWindowThreadProcessId([Test.Maus]::GetForegroundWindow(), [ref]$n) | Out-Null; $n }
DockNachVorn; Tippen 'zeichent'; Tippen '{ENTER}'; foreach ($i in 1..15) { Start-Sleep 1; if ((Zeichentabellen).Count) { break } }; Start-Sleep 2
if ((Zeichentabellen).Count -ne 1) { Mangel 'Die Zeichentabelle wurde nicht gestartet.' }
$eins = (Zeichentabellen)[0]
[Test.Maus]::ShowWindow($eins.MainWindowHandle, 6) | Out-Null; Start-Sleep 1
Write-Host "Nach dem Minimieren: vorn $((Get-Process -Id (Vorn)).Name), $([Test.Maus]::Fensterliste($eins.Id))"
DockNachVorn; Tippen 'zeichent'; Write-Host "Vor Eingabe: vorn $((Get-Process -Id (Vorn)).Name)"; Bild 'fenster-1-suche'; Tippen '{ENTER}'; Bild 'fenster-1-wechsel'
Write-Host "Zeichentabellen: $((Zeichentabellen).Count) (alle $(@(Get-Process charmap).Count)), minimiert $([Test.Maus]::IsIconic($eins.MainWindowHandle)), vorn $(Vorn) = $((Get-Process -Id (Vorn)).Name), Fenster $($eins.MainWindowHandle), Besitzer $([Test.Maus]::GetWindow($eins.MainWindowHandle, 4))"
if ((Zeichentabellen).Count -ne 1 -or [Test.Maus]::IsIconic($eins.MainWindowHandle) -or (Vorn) -ne $eins.Id) { Mangel 'Der Klick auf ein laufendes Programm wechselt nicht zu dessen Fenster.' }
Start-Process charmap.exe; Start-Sleep 3
DockNachVorn; Tippen 'zeichent'; Tippen '{ENTER}'; Bild 'fenster-2-ring'
Write-Host "Zeichentabellen: $((Zeichentabellen).Count) (alle $(@(Get-Process charmap).Count)), vorn $((Get-Process -Id (Vorn)).Name)"
if ((Zeichentabellen).Count -ne 2 -or (Vorn) -ne $prozess.Id) { Mangel 'Mehrere Fenster erscheinen nicht als Ring im Dock.' }
Tippen '{TAB}'; Tippen '{ENTER}'; Pruefen 'fenster-3-gewaehlt'
if ((Zeichentabellen).Count -ne 2 -or (Vorn) -notin (Zeichentabellen).Id) { Mangel 'Die Auswahl im Fensterring holt das Fenster nicht nach vorn.' }
Get-Process charmap | Stop-Process -Force; Start-Sleep 1
Write-Host 'OK: Fensterwechsel'

# Suche rechnet und findet Windows-Einstellungen; Ergebnis landet in der Zwischenablage
Set-Clipboard 'leer'; DockNachVorn; Tippen '12*7'; Bild 'rechnen-1'; Tippen '{ENTER}'; $ab = Get-Clipboard
if ($ab -ne '84') { Mangel "Rechnen: '$ab' statt 84." } else { Write-Host 'OK: Rechnen' }
DockNachVorn; Tippen '10 eur in usd'; Bild 'rechnen-2-waehrung'; Tippen '{ESC}'
if (Test-Path (Join-Path $lokal 'Kurse.xml')) { Mangel 'Kurse wurden ohne Zustimmung geladen.' }

# Zuletzt benutzte Dateien: mit Notepad öffnen, dann langer Druck auf das Symbol
$notizen = Join-Path $env:TEMP 'girancora notiz.txt'; Set-Content $notizen 'Hallo'
Beenden
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="Shortcut" Name="Editor"><Target>%windir%\System32\notepad.exe</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
(New-Object -ComObject Shell.Application).ShellExecute($notizen); Start-Sleep 4
$link = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path ([Environment]::GetFolderPath('Recent')) 'girancora notiz.txt.lnk')); $link.TargetPath = $notizen; $link.Save()
Get-Process notepad -ErrorAction Ignore | Stop-Process -Force; Start-Sleep 1
Starten
[Test.Maus]::SetCursorPos($mitteX, $mitteY - 120) | Out-Null; Start-Sleep 1
[Test.Maus]::mouse_event(2, 0, 0, 0, 0); Start-Sleep 1; [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 4; Bild 'dateien-1-ring'; InsLog 'dateien-1-ring'
if (Get-Process notepad -ErrorAction Ignore) { Mangel 'Langer Druck startet das Programm, statt die Dateien zu zeigen.' }
[Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 5; Bild 'dateien-2-offen'
if (-not (Get-Process notepad -ErrorAction Ignore | Where-Object MainWindowTitle -like '*girancora notiz*')) { Mangel 'Die zuletzt benutzte Datei wurde nicht geöffnet.' } else { Write-Host 'OK: Zuletzt benutzte Dateien' }
Get-Process notepad -ErrorAction Ignore | Stop-Process -Force; Start-Sleep 1
Beenden
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="Shortcut" Name="Zeichentabelle"><Target>%windir%\System32\charmap.exe</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten

# Fokus: nie von selbst. Ein Fenster schließt, ein Symbol wird angeklickt: Das Dock bleibt inaktiv, Tippen löst nichts aus.
$alt = Start-Process charmap.exe -PassThru; Start-Sleep 3
[Test.Maus]::SetForegroundWindow($alt.MainWindowHandle) | Out-Null; Start-Sleep 1; Write-Host "Vorn vor dem Schließen: $((Get-Process -Id (Vorn)).Name)"
Stop-Process $alt -Force; Start-Sleep 2; Bild 'fokus-1'; Write-Host "Vorn danach: $((Get-Process -Id (Vorn)).Name)"
if ((Vorn) -eq $prozess.Id) { Mangel 'Das Dock bekommt den Fokus, wenn ein Fenster schließt.' }
[Test.Maus]::SetCursorPos($mitteX + 100, $mitteY + 30) | Out-Null; Start-Sleep 1
[Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 1
if ((Vorn) -eq $prozess.Id) { Mangel 'Ein Klick neben die Symbole gibt dem Dock den Fokus.' }
[Test.Maus]::SetCursorPos($mitteX, $mitteY) | Out-Null; Start-Sleep 1
[Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 1; Bild 'fokus-2-mitte'
if ((Vorn) -ne $prozess.Id) { Mangel 'Ein Klick in die Mitte holt das Dock nicht.' }
Tippen 'zeichent'; Tippen '{ENTER}'; Start-Sleep 3
if ((Zeichentabellen).Count -ne 1) { Mangel 'Suche nach Klick in die Mitte startet nichts.' }
Get-Process charmap -ErrorAction Ignore | Stop-Process -Force; Start-Sleep 1
Write-Host 'OK: Fokus'

# Suche findet installierte Apps, die nicht im Dock sind, und bietet danach das Anheften an
$vorhanden = @(Get-Process msinfo32 -ErrorAction Ignore).Count
$app = (Get-StartApps | Where-Object AppID -like '*msinfo32.exe' | Select-Object -First 1).Name
if ($app) {
    DockNachVorn; Tippen $app.ToLower().Substring(0, 9); Bild 'suche-1-app'; Tippen '{RIGHT}'; Bild 'suche-2-ergaenzt'; Tippen '{ENTER}'; Start-Sleep 4; Pruefen 'suche-3-anheften'
    if (@(Get-Process msinfo32 -ErrorAction Ignore).Count -le $vorhanden) { Mangel "Die Suche hat '$app' nicht gestartet." }
    Get-Process msinfo32 | Stop-Process -Force; Start-Sleep 1
    [Test.Maus]::SetCursorPos($mitteX, $mitteY) | Out-Null; Start-Sleep -Milliseconds 400
    [Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 2; Pruefen 'suche-4-angeheftet'
    foreach ($i in 1..16) { if ((Get-Content $datei -Raw) -match 'msinfo32') { break }; Start-Sleep -Milliseconds 500 }
    if ((Get-Content $datei -Raw) -notmatch 'msinfo32') { Mangel "'$app' wurde nach dem Klick auf die Mitte nicht angeheftet." }
    Write-Host "OK: Suche startet '$app' und heftet es an"
}

# Vollbild: Dock verschwindet und kommt danach zurück
$dock = [Test.Maus]::FindWindow([NullString]::Value, 'GirAncora')
$voll = Start-Process powershell.exe -WindowStyle Hidden -PassThru -ArgumentList '-NoProfile', '-Command', "Add-Type -AssemblyName System.Windows.Forms; `$f = New-Object Windows.Forms.Form; `$f.FormBorderStyle = 'None'; `$f.StartPosition = 'Manual'; `$f.Bounds = [Windows.Forms.Screen]::PrimaryScreen.Bounds; `$f.Text = 'Vollbild'; `$f.Add_Shown({ `$f.Activate() }); `$f.ShowDialog()"
foreach ($i in 1..30) { Start-Sleep 1; $f = [Test.Maus]::FindWindow([NullString]::Value, 'Vollbild'); if ($f -ne [IntPtr]::Zero) { break } }
Start-Sleep 3; Write-Host "Vollbildfenster $f, vorn $([Test.Maus]::GetForegroundWindow())"
if ([Test.Maus]::GetForegroundWindow() -ne $f) { [Test.Maus]::SetCursorPos(5, 5) | Out-Null; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 3 }
Bild 'vollbild-1'
if ([Test.Maus]::IsWindowVisible($dock)) { Mangel 'Das Dock bleibt bei Vollbild sichtbar.' }
Stop-Process $voll -Force; Start-Sleep 4; Pruefen 'vollbild-2-danach'
if (-not [Test.Maus]::IsWindowVisible($dock)) { Mangel 'Das Dock kommt nach dem Vollbild nicht zurück.' }
Beenden
Write-Host 'OK: Vollbild'

# Volles Dock: Gruppieren oder größerer Kreis wird angeboten
$viele = 1..40 | ForEach-Object { "<DockItem Kind=`"Shortcut`" Name=`"App $_`"><Target>%windir%\System32\cmd.exe</Target></DockItem>" }
Set-Content $datei "<GirAncora><Settings><Revision>3</Revision><Language>de</Language></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$viele</Children></Root></GirAncora>" -Encoding utf8
Starten; Menue 1; Pruefen 'voll-1-gruppieren'; Fenster (Text 'de' 'GroupTitle') | Out-Null; Zu
Beenden

# Zwei PCs: fremde Änderung wird still übernommen, bei eigener Änderung wird gefragt
Set-Content $datei '<GirAncora SavedBy="LAPTOP"><Settings><Revision>3</Revision><Language>de</Language></Settings></GirAncora>' -Encoding utf8
Starten
Set-Content $datei '<GirAncora SavedBy="LAPTOP"><Settings><Revision>3</Revision><Language>it</Language></Settings></GirAncora>' -Encoding utf8
Start-Sleep 9
Menue 4; Fenster (Text 'it' 'SettingsTitle') | Out-Null; Pruefen 'daten-1-uebernommen'; Zu
Menue
Set-Content $datei '<GirAncora SavedBy="LAPTOP"><Settings><Revision>3</Revision><Language>es</Language></Settings></GirAncora>' -Encoding utf8
Tippen ('{HOME}' + '{DOWN}' * 4 + '{ENTER}'); Start-Sleep 8; Bild 'daten-2-konflikt'
foreach ($i in 1..12) { $frage = [Test.Maus]::FindWindow([NullString]::Value, (Text 'it' 'ConflictTitle')); if ($frage -ne [IntPtr]::Zero) { break }; Start-Sleep 1 }
if ($frage -eq [IntPtr]::Zero) {
    Bild 'daten-2b'; InsLog 'daten-2-konflikt'; InsLog 'daten-2b'; Write-Host "Datei: $((Get-Content $datei -Raw) -replace '\s+', ' ')"; Write-Host "Lokal: $((Get-Content (Join-Path $lokal 'Local.xml') -Raw) -replace '\s+', ' ')"
    Get-Content (Join-Path $lokal 'Fehler.log') -ErrorAction Ignore | Select-Object -Last 12 | Write-Host; Write-Host "Fenster: $([Test.Maus]::Fensterliste($prozess.Id))"
    Mangel 'Die Rückfrage bei zwei geänderten Ständen fehlt.'
}
if ((Get-Content $datei -Raw) -notmatch '<Language>es<') { Mangel 'Der fremde Stand wurde ohne Rückfrage überschrieben.' }
Tippen '{ENTER}'; Pruefen 'daten-3-entschieden'
$jetzt = Get-Content $datei -Raw
if ($jetzt -notmatch '<Language>it<' -or $jetzt -notmatch '<Layer>Desktop<') { Mangel 'Der eigene Stand wurde nach der Entscheidung nicht gespeichert.' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
function Stand($zip) { $z = [IO.Compression.ZipFile]::OpenRead($zip); try { [IO.StreamReader]::new($z.GetEntry('GirAncora.xml').Open()).ReadToEnd() } finally { $z.Dispose() } }
$staende = @(Get-ChildItem (Join-Path $lokal 'Backup') -Filter '*.girancora')
if (-not ($staende | Where-Object { (Stand $_.FullName) -match '<Language>es<' })) { Mangel 'Der abgelehnte Stand fehlt in der Sicherung.' }
if ($staende.Count -gt 5) { Mangel "Zu viele Sicherungen: $($staende.Count)." }

# Import über den Dialog: Sicherung des spanischen Stands zurückholen
$export = Join-Path $lokal 'import.girancora'
Copy-Item ($staende | Where-Object { (Stand $_.FullName) -match '<Language>es<' } | Select-Object -First 1).FullName $export
[Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x20)); Start-Sleep 2 # liegt jetzt auf der Desktop-Ebene: nach vorn holen
Menue 5; Bild 'daten-4-dialog'; Fenster (Text 'it' 'DataTitle') | Out-Null
Tippen '+{TAB}'; Tippen ' '; Start-Sleep 2; Bild 'daten-4-oeffnen'
Tippen ($export -replace '([+^%~(){}\[\]])', '{$1}'); Tippen '{ENTER}'; Start-Sleep 2; Bild 'daten-5-rueckfrage'; Tippen '{ENTER}'; Bild 'daten-6-importiert'
if ((Get-Content $datei -Raw) -notmatch '<Language>es<') { Mangel 'Der Import hat das Dock nicht ersetzt.' }
Beenden
Write-Host 'OK: Abgleich, Konflikt, Sicherung, Import'

# Datenordner nicht erreichbar: weiterarbeiten mit dem letzten Stand, nichts Neues anlegen; später abgleichen
$wolke = Join-Path $env:TEMP 'GirAncora-Wolke'; $weg = "$wolke-weg"
Remove-Item $wolke, $weg -Recurse -Force -ErrorAction Ignore; New-Item -ItemType Directory $wolke | Out-Null
Set-Content (Join-Path $wolke 'GirAncora.xml') '<GirAncora SavedBy="LAPTOP"><Settings><Revision>3</Revision><Language>pt</Language></Settings></GirAncora>' -Encoding utf8
Lokal "<DataFolder>$wolke</DataFolder>"
Starten; Beenden
Rename-Item $wolke $weg
Starten; Bild 'daten-7-ohne-ordner'
if (Test-Path (Join-Path $wolke 'GirAncora.xml')) { Mangel 'Im fehlenden Datenordner wurde ein neues Dock angelegt.' }
Menue 4; Fenster (Text 'pt' 'SettingsTitle') | Out-Null; Zu
Menue 3
if (Test-Path $wolke) { Remove-Item $wolke -Recurse }
Rename-Item $weg $wolke; Start-Sleep 9
if ((Get-Content (Join-Path $wolke 'GirAncora.xml') -Raw) -notmatch '<Layer>Desktop<') { Mangel 'Offline Geändertes wurde nach der Rückkehr des Ordners nicht nachgetragen.' }
Beenden; Lokal ''
Write-Host 'OK: Datenordner nicht erreichbar'


# Update-Hinweis: ohne Zustimmung keine Abfrage, mit Zustimmung steht die neueste Version im Menü
Set-Content $datei '<GirAncora><Settings><Revision>3</Revision><Language>de</Language></Settings></GirAncora>' -Encoding utf8
Lokal '<CheckUpdates>false</CheckUpdates>'; Starten; Start-Sleep 3; Beenden
if ((Get-Content (Join-Path $lokal 'Local.xml') -Raw) -match 'LatestVersion|<LastCheck>2') { Mangel 'Ohne Zustimmung wurde nach neuen Versionen gesucht.' }
Lokal '<CheckUpdates>true</CheckUpdates>'; Starten; Start-Sleep 5
$neueste = [regex]::Match((Get-Content (Join-Path $lokal 'Local.xml') -Raw), '<LatestVersion>(.+?)<').Groups[1].Value
Write-Host "Neueste Version laut GitHub: '$neueste'"
if ($neueste) { Menue; Pruefen 'update-hinweis'; InsLog 'update-hinweis'; Zu } else { Write-Host '::warning::Update-Abfrage ohne Ergebnis (GitHub begrenzt Abfragen je Adresse).' }
Beenden; Lokal ''

# Mehrere Docks: Mausrad, eigene Taste, Bedingungen
function AktivesDock { [regex]::Match((Get-Content (Join-Path $lokal 'Local.xml') -Raw), '<ActiveDock>(.*?)</ActiveDock>').Groups[1].Value }
function DockIst($id, $was) { $ist = AktivesDock; if ($ist -ne $id) { Mangel "${was}: Dock '$ist' statt '$id'." } else { Write-Host "OK: $was" } }
$merker = Join-Path $env:TEMP 'girancora-merker.txt'; Remove-Item $merker -ErrorAction Ignore
$netz = @(Get-NetConnectionProfile -ErrorAction Ignore)[0].Name
$notiz = '<DockItem Kind="Shortcut" Name="Zeichentabelle"><Target>%windir%\System32\charmap.exe</Target></DockItem>'
$ablauf = '<DockItem Kind="Sequence" Name="Ablauftest"><Children><DockItem Kind="Shortcut" Name="a"><Target>%windir%\System32\charmap.exe</Target></DockItem><DockItem Kind="Shortcut" Name="b" Delay="2"><Target>%windir%\System32\msinfo32.exe</Target></DockItem></Children></DockItem>'
$system = (('Lock', 'SignOut', 'Restart', 'Shutdown', 'VolumeUp', 'Mute', 'PlayPause', 'NextTrack', 'RecycleBin', 'Screenshot') | ForEach-Object { "<DockItem Kind=`"System`" Name=`"$_`"><Target>$_</Target></DockItem>" }) -join ''
function Seite($id, $name, $attribute, $regeln, $inhalt) { "<DockPage Id=`"$id`" $attribute><Rules>$regeln</Rules><Root Kind=`"Group`" Name=`"$name`"><Children>$inhalt</Children></Root></DockPage>" }
$docks = (Seite 'sys' 'System' "Keys=`"$(0x20000 + 0x10000 + 0x78)`"" '' $system) +
    (Seite 'datei' 'Datei' '' "<DockRule Kind=`"FileExists`" Value=`"$merker`" />" $notiz) +
    (Seite 'prog' 'Programm' 'All="true"' '<DockRule Kind="Program" Value="msinfo32.exe" /><DockRule Kind="Monitors" Value="1" />' $notiz)
Lokal ''
Set-Content $datei "<GirAncora><Settings><Revision>3</Revision><Language>de</Language></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$notiz$ablauf</Children></Root><Docks>$docks</Docks></GirAncora>" -Encoding utf8
Starten
[Test.Maus]::SetCursorPos($mitteX, $mitteY) | Out-Null; Start-Sleep 1
[Test.Maus]::mouse_event(0x800, 0, 0, -120, 0); Start-Sleep 2; Bild 'docks-1-mausrad'; DockIst 'sys' 'Mausrad auf der Mitte wechselt'
[Test.Maus]::mouse_event(0x800, 0, 0, 120, 0); Start-Sleep 2; DockIst '' 'Mausrad zurück'
[Test.Maus]::SetCursorPos(5, 5) | Out-Null
[Test.Maus]::Kuerzel([byte[]](0x11, 0x10, 0x78)); Start-Sleep 2; DockIst 'sys' 'Eigene Taste Strg+Umschalt+F9'
Set-Content $merker 'da'; Start-Sleep 5; Bild 'docks-2-datei'; DockIst 'datei' 'Bedingung Datei vorhanden'
Remove-Item $merker; Start-Sleep 5; DockIst '' 'Ohne Bedingung zurück zum Standard'
Start-Process msinfo32.exe; Start-Sleep 7; DockIst 'prog' 'Bedingung Programm und Monitor'
Get-Process msinfo32 -ErrorAction Ignore | Stop-Process -Force; Start-Sleep 5

# Ablauf: startet beide, beim zweiten Mal nichts doppelt
DockNachVorn; Tippen 'ablauft'; Tippen '{ENTER}'; Start-Sleep 7; Pruefen 'ablauf-1'
$eins = @(Get-Process charmap -ErrorAction Ignore).Count; $zwei = @(Get-Process msinfo32 -ErrorAction Ignore).Count
if ($eins -ne 1 -or $zwei -ne 1) { Mangel "Ablauf: charmap $eins, msinfo32 $zwei statt je 1." }
DockNachVorn; Tippen 'ablauft'; Tippen '{ENTER}'; Start-Sleep 7
$drei = @(Get-Process charmap -ErrorAction Ignore).Count + @(Get-Process msinfo32 -ErrorAction Ignore).Count
if ($drei -ne 2) { Mangel "Ablauf startet Laufendes noch einmal ($drei Prozesse)." } else { Write-Host 'OK: Ablauf' }
Get-Process charmap, msinfo32 -ErrorAction Ignore | Stop-Process -Force; Start-Sleep 5

# Herunterfahren fragt immer nach (hier wird abgebrochen)
DockNachVorn; Tippen 'shutdown'; Tippen '{ENTER}'; Bild 'system-1-rueckfrage'
Fenster (Text 'de' 'SysShutdown') | Out-Null; Zu
Write-Host 'OK: Rückfrage vor dem Herunterfahren'
Beenden

# Bedingungen mischen: falsch und wahr oder wahr = wahr; wahr und falsch = falsch. Regel schlägt den Ablauf vor, der Klick startet ihn.
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Lokal '<AutoRules><AutoRule Name="Regeltest" Do="Sequence" What="abl1"><When Kind="FileExists" Value="C:\gibtsnicht" /><When Kind="FileExists" Value="C:\Windows" Join="Or" /></AutoRule><AutoRule Name="Nie" Do="Sequence" What="abl1"><When Kind="FileExists" Value="C:\Windows" /><When Kind="FileExists" Value="C:\gibtsnicht" Join="And" /></AutoRule></AutoRules>'
$misch = (Seite 'nein' 'Nein' '' '<DockRule Kind="FileExists" Value="C:\Windows" /><DockRule Kind="FileExists" Value="C:\gibtsnicht" Join="And" />' $notiz) + (Seite 'ja' 'Ja' '' '<DockRule Kind="FileExists" Value="C:\gibtsnicht" /><DockRule Kind="FileExists" Value="C:\Windows" Join="And" /><DockRule Kind="Monitors" Value="1" Join="Or" />' $notiz)
Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language><OwnNotices>true</OwnNotices></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$($ablauf.Replace('Name="Ablauftest"', 'Name="Ablauftest" Uid="abl1"'))</Children></Root><Docks>$misch</Docks></GirAncora>" -Encoding utf8
Starten; [Test.Maus]::SetCursorPos(5, 5) | Out-Null
$toast = [IntPtr]::Zero; foreach ($i in 1..20) { $toast = [Test.Maus]::FindWindow([NullString]::Value, 'Regeltest'); if ($toast -ne [IntPtr]::Zero) { break }; Start-Sleep 1 }
Bild 'regel-1-vorschlag'; InsLog 'regel-1-vorschlag'
if ($toast -eq [IntPtr]::Zero) { Mangel 'Die Regel schlägt den Ablauf nicht vor.' } else {
    if (@(Get-Process charmap -ErrorAction Ignore).Count -ne 0) { Mangel 'Die Regel startet den Ablauf ungefragt.' }
    $k = [Windows.Automation.AutomationElement]::FromHandle($toast).FindFirst('Descendants', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty, (Text 'de' 'Open'))); $r = $k.Current.BoundingRectangle
    [Test.Maus]::SetCursorPos([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) | Out-Null; Start-Sleep -Milliseconds 300; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 6
    if (@(Get-Process charmap -ErrorAction Ignore).Count -ne 1) { Mangel 'Der Klick auf den Vorschlag startet den Ablauf nicht.' } else { Write-Host 'OK: Regel mit Vorschlag' }
}
if ([Test.Maus]::FindWindow([NullString]::Value, 'Nie') -ne [IntPtr]::Zero) { Mangel 'Eine Regel mit unerfüllter Bedingung meldet sich.' }
[Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 8; DockIst 'ja' 'Bedingungen mit und/oder'
Get-Process charmap, msinfo32 -ErrorAction Ignore | Stop-Process -Force; Beenden; Lokal ''; Start-Sleep 2

# Profile: eigener Ordner, Wechsel von selbst und zurück, Timer zieht mit um
$pdaten = Join-Path $lokal 'Profiles'; Remove-Item $merker, $pdaten, (Join-Path $lokal 'Profiles.xml*') -Recurse -Force -ErrorAction Ignore
New-Item -ItemType Directory -Force (Join-Path $pdaten 'privat1\Local'), (Join-Path $pdaten 'privat1\Data') | Out-Null
$fertig = '<LocalState><SetupDone>true</SetupDone><TourSeen>1.12</TourSeen><FeaturesSeen>1.77</FeaturesSeen></LocalState>'
Set-Content (Join-Path $pdaten 'privat1\Local\Local.xml') $fertig -Encoding utf8
Set-Content (Join-Path $pdaten 'privat1\Data\GirAncora.xml') '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Nur privat"><Target>Notes</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Set-Content (Join-Path $lokal 'Profiles.xml') "<Profiles Active=`"`"><Profile Id=`"`" Name=`"Arbeit`" /><Profile Id=`"privat1`" Name=`"Privat`"><When Kind=`"FileExists`" Value=`"$merker`" /></Profile></Profiles>" -Encoding utf8
$bald = (Get-Date).ToUniversalTime().AddHours(5).ToString('yyyy-MM-ddTHH:mm:ssZ'); Lokal "<Alarms><Alarm Due=`"$bald`" Text=`"Umzug`" /></Alarms>"
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Nur Arbeit"><Target>Timer</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
function DockNamen { $h = [Test.Maus]::FindWindow([NullString]::Value, 'GirAncora'); if ($h -eq [IntPtr]::Zero) { return @() }; try { @([Windows.Automation.AutomationElement]::FromHandle($h).FindAll('Children', [Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $_.Current.Name }) } catch { @() } } # beim Wechsel geht das Fenster gerade zu
function WarteDock($name) { foreach ($i in 1..40) { Start-Sleep 1; if ((DockNamen) -contains $name) { return $true } }; $false }
Starten; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; if (-not (WarteDock 'Nur Arbeit')) { Mangel 'Das erste Profil zeigt nicht das bisherige Dock.' }
Start-Sleep 8; Set-Content $merker 'da'
if (-not (WarteDock 'Nur privat')) { Mangel "Kein Wechsel in das andere Profil: $((DockNamen) -join ', ')" } else { Write-Host 'OK: Profil wechselt von selbst' }
Bild 'profil-1-privat'; InsLog 'profil-1-privat'
if ((Get-Content (Join-Path $pdaten 'privat1\Local\Local.xml') -Raw) -notmatch 'Umzug') { Mangel 'Der laufende Timer ist nicht mit umgezogen.' }
if ((Get-Content $datei -Raw) -match 'Nur privat') { Mangel 'Das andere Profil hat in das Dock des ersten geschrieben.' }
Start-Sleep 5; Remove-Item $merker
if (-not (WarteDock 'Nur Arbeit')) { Mangel 'Kein Wechsel zurück in das erste Profil.' } else { Write-Host 'OK: Profil zurück' }
Get-Process | Where-Object ProcessName -like 'GirAncora*' | Stop-Process -Force -ErrorAction Ignore; Start-Sleep 2; Remove-Item $pdaten, (Join-Path $lokal 'Profiles.xml*') -Recurse -Force -ErrorAction Ignore; Lokal ''

# Profil mit Kennwort: festlegen, beim Beenden verschlossen, falsch und richtig entsperren, Absturz
Remove-Item $pdaten, (Join-Path $lokal 'Profiles.xml*') -Recurse -Force -ErrorAction Ignore; New-Item -ItemType Directory -Force (Join-Path $pdaten 'privat1\Local'), (Join-Path $pdaten 'privat1\Data') | Out-Null
Set-Content (Join-Path $pdaten 'privat1\Local\Local.xml') $fertig -Encoding utf8
Set-Content (Join-Path $pdaten 'privat1\Data\GirAncora.xml') '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Streng geheim"><Target>Notes</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Set-Content (Join-Path $lokal 'Profiles.xml') '<Profiles Active="privat1"><Profile Id="" Name="Arbeit" /><Profile Id="privat1" Name="Privat" /></Profiles>' -Encoding utf8
function Ueberall($name) { try { [Windows.Automation.AutomationElement]::RootElement.FindFirst('Descendants', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty, $name)) } catch { } }
function Drauf($k) { $r = $k.Current.BoundingRectangle; [Test.Maus]::SetCursorPos([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) | Out-Null; Start-Sleep -Milliseconds 300; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 2 }
$box = Join-Path $pdaten 'privat1.dock'; $offen = Join-Path $pdaten 'privat1'; $zu = (Text 'de' 'ProfileLocked') -f 'Privat'
Starten; WarteDock 'Streng geheim' | Out-Null; Menue; $m = Ueberall (Text 'de' 'Profiles'); if ($m) { Drauf $m; $m = Ueberall (Text 'de' 'ProfilesEdit'); if ($m) { Drauf $m } }
Bild 'profil-2-verwalten'; InsLog 'profil-2-verwalten'; $k = Ueberall (Text 'de' 'ProfPassSet')
if (-not $k) { Mangel 'Das Kennwort lässt sich nicht festlegen: Fenster fehlt.' } else {
    Drauf $k; Tippen 'geheim-geheim{TAB}geheim-geheim'; Drauf (Ueberall (Text 'de' 'ProfPassSure')); Bild 'profil-3-kennwort'; InsLog 'profil-3-kennwort'; Tippen '{ENTER}'; Start-Sleep 3; Bild 'profil-4-gesetzt'
    if ((Get-Content (Join-Path $lokal 'Profiles.xml') -Raw) -notmatch '<Secret') { Mangel 'Das Kennwort wurde nicht gespeichert.' }
    Tippen '{ESC}'; Start-Process (Resolve-Path $Exe) '--quit' -Wait; Start-Sleep 3
    if ((Test-Path $offen) -or -not (Test-Path $box)) { Mangel "Das Profil wird beim Beenden nicht verschlossen: $((Get-ChildItem $pdaten).Name -join ', ')"; Get-Content (Join-Path $lokal 'Profile.log') -ErrorAction Ignore } else { Write-Host 'OK: Profil verschlossen' }
    Start-Process (Resolve-Path $Exe); Start-Sleep 7; $f = [Test.Maus]::FindWindow([NullString]::Value, $zu); Bild 'profil-5-gesperrt'; InsLog 'profil-5-gesperrt'
    if ($f -eq [IntPtr]::Zero) { Mangel 'Das Fenster zum Entsperren fehlt.' } else {
        [Test.Maus]::SetForegroundWindow($f) | Out-Null; Tippen 'falsch-falsch{ENTER}'; Start-Sleep 4; if (Test-Path $offen) { Mangel 'Ein falsches Kennwort öffnet das Profil.' }
        Tippen 'geheim-geheim{ENTER}'; if (-not (WarteDock 'Streng geheim')) { Bild 'profil-6-offen'; Mangel 'Das richtige Kennwort öffnet das Profil nicht.' } else { Write-Host 'OK: Profil entsperrt' }
        # Absturz: Der offene Ordner wird beim nächsten Start ohne Kennwort verschlossen, nichts geht verloren
        Get-Process | Where-Object ProcessName -like 'GirAncora*' | Stop-Process -Force; Start-Sleep 2; Set-Content (Join-Path $offen 'Data\Probe.txt') 'neuester Stand'
        Start-Process (Resolve-Path $Exe); Start-Sleep 8; if (Test-Path $offen) { Mangel 'Nach einem Absturz bleibt das Profil offen liegen.' }
        $f = [Test.Maus]::FindWindow([NullString]::Value, $zu); if ($f -ne [IntPtr]::Zero) { [Test.Maus]::SetForegroundWindow($f) | Out-Null; Tippen 'geheim-geheim{ENTER}' }
        if (-not (WarteDock 'Streng geheim') -or (Get-Content (Join-Path $offen 'Data\Probe.txt') -ErrorAction Ignore) -ne 'neuester Stand') { Mangel 'Nach einem Absturz fehlt der neueste Stand des Profils.' } else { Write-Host 'OK: Profil nach Absturz' }
        # Sicherung beim Verschließen in einen Ordner und als weiteres Profil wieder öffnen
        $sich = 'C:\sicherung'; Remove-Item $sich -Recurse -Force -ErrorAction Ignore; New-Item -ItemType Directory $sich | Out-Null
        Start-Process (Resolve-Path $Exe) '--quit' -Wait; Start-Sleep 3; $pl = Join-Path $lokal 'Profiles.xml'; Set-Content $pl ((Get-Content $pl -Raw) -replace '<Profile Id="privat1"', "<Profile BackupFolder=`"$sich`" Id=`"privat1`"") -Encoding utf8
        Start-Process (Resolve-Path $Exe); Start-Sleep 7; $f = [Test.Maus]::FindWindow([NullString]::Value, $zu); if ($f -ne [IntPtr]::Zero) { [Test.Maus]::SetForegroundWindow($f) | Out-Null; Tippen 'geheim-geheim{ENTER}' }
        WarteDock 'Streng geheim' | Out-Null; Start-Process (Resolve-Path $Exe) '--quit' -Wait; Start-Sleep 4; $da = @(Get-ChildItem $sich -Filter *.girprofil)
        if ($da.Count -ne 1) { Mangel "Die Sicherung beim Verschließen fehlt: $((Get-ChildItem $sich).Name -join ', ')"; Get-Content (Join-Path $lokal 'Profile.log') -ErrorAction Ignore } else {
            Write-Host "OK: Sicherung $($da[0].Name) $($da[0].Length)"; Copy-Item $da[0].FullName 'C:\sicherung\a.girprofil'
            Set-Content $pl ((Get-Content $pl -Raw) -replace 'Active="privat1"', 'Active=""') -Encoding utf8; Start-Process (Resolve-Path $Exe); WarteDock 'Nur Arbeit' | Out-Null; Start-Sleep 2
            Menue; $m = Ueberall (Text 'de' 'Profiles'); if ($m) { Drauf $m; $m = Ueberall (Text 'de' 'ProfilesEdit'); if ($m) { Drauf $m } }
            $k = Ueberall (Text 'de' 'ProfRestore'); if (-not $k) { Bild 'profil-7-wieder'; Mangel 'Der Knopf für die Sicherung fehlt.' } else {
                Drauf $k; Start-Sleep 2; Tippen 'C:\sicherung\a.girprofil{ENTER}'; Start-Sleep 2; Tippen 'geheim-geheim{ENTER}'; Start-Sleep 5; Bild 'profil-7-wieder'; InsLog 'profil-7-wieder'
                $boxen = @(Get-ChildItem $pdaten -Filter *.dock); if ($boxen.Count -ne 2 -or (Get-Content $pl -Raw) -notmatch 'Privat 2') { Mangel "Die Sicherung lässt sich nicht öffnen: $($boxen.Name -join ', ')"; Get-Content (Join-Path $lokal 'Fehler.log') -ErrorAction Ignore | Select-Object -Last 20 } else { Write-Host 'OK: Sicherung geöffnet' }
                if (Get-ChildItem $pdaten -Filter *.tmp) { Mangel 'Beim Öffnen der Sicherung bleibt etwas Unverschlüsseltes liegen.' }; Tippen '{ENTER}'
            }
        }
    }
}
Get-Process | Where-Object ProcessName -like 'GirAncora*' | Stop-Process -Force -ErrorAction Ignore; Start-Sleep 2; Remove-Item $pdaten, (Join-Path $lokal 'Profiles.xml*') -Recurse -Force -ErrorAction Ignore; Lokal ''

# Netzwerk
if ($netz) {
    Lokal ''
    $seite = Seite 'netz' 'Netz' '' ('<DockRule Kind="Network" Value="' + $netz + '" />') $notiz
    Set-Content $datei ('<GirAncora><Settings><Revision>3</Revision></Settings><Root Kind="Group" Name="Dock" /><Docks>' + $seite + '</Docks></GirAncora>') -Encoding utf8
    Starten; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 5; DockIst 'netz' "Bedingung Netzwerk '$netz'"; Get-Content (Join-Path $lokal 'Fehler.log') -ErrorAction Ignore | Select-Object -Last 25 | Write-Host; Beenden
}

# Vorgaben für Firmen: Datei neben dem Programm verweist aufs "Netzlaufwerk", Gruppen, Sperren, offline, Richtlinie
$neben = Join-Path (Split-Path (Resolve-Path $Exe)) 'GirAncora.policy.xml'; $netzdatei = Join-Path $env:TEMP 'girancora-vorgabe.xml'
$ich = [Security.Principal.WindowsIdentity]::GetCurrent().Groups | Where-Object { $_.Value -eq 'S-1-5-32-544' } | Select-Object -First 1
Set-Content $neben "<GirAncoraPolicy Source=`"$netzdatei`" />" -Encoding utf8
Set-Content $netzdatei ('<GirAncoraPolicy OwnDocks="false" Disable="System:Mute"><Setting Name="Design" Value="Flat" /><Setting Name="Language" Value="es" /><Docks><Dock Id="fremd" Groups="S-1-5-21-1-2-3-4"><Root Kind="Group" Name="Fremd"><Children>' + $notiz + '</Children></Root></Dock><Dock Id="alle" Groups="Administrators;S-1-5-32-544"><Root Kind="Group" Name="Firma"><Children>' + $notiz + '<DockItem Kind="System" Name="Stumm"><Target>Mute</Target></DockItem></Children></Root></Dock></Docks></GirAncoraPolicy>') -Encoding utf8
Lokal ''; Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Design>Glow</Design></Settings><Root Kind="Group" Name="Dock" /></GirAncora>' -Encoding utf8
Starten; Bild 'firma-1'; InsLog 'firma-1'
$bericht = ''; Menue 61; $titel = Text 'es' 'ReportTitle'
if ([Test.Maus]::FindWindow([NullString]::Value, $titel) -ne [IntPtr]::Zero) { $bericht = [Test.Maus]::TextIn((Fenster $titel)) } else { Mangel 'Firma: Menü oder Sprache nicht wie vorgegeben.' }
Zu; Write-Host ([regex]::Match($bericht, 'Policy: .*').Value)
if ($bericht -notmatch 'Flat') { Mangel 'Firma: vorgegebenes Design gilt nicht.' }
DockNachVorn; Tippen 'zeichent'; Tippen '{ENTER}'; Start-Sleep 3
if ((Zeichentabellen).Count -ne 1) { Mangel 'Firma: Das Firmen-Dock startet nichts.' } else { Write-Host 'OK: Firmen-Dock nach Gruppe' }
Get-Process charmap -ErrorAction Ignore | Stop-Process -Force
Beenden
if ((Get-Content $datei -Raw) -match 'Firma') { Mangel 'Firma: Das Firmen-Dock wurde beim Benutzer gespeichert.' }
Remove-Item $netzdatei; Starten; Bild 'firma-2-offline'; Menue 61
$da = [Test.Maus]::FindWindow([NullString]::Value, $titel); if ($da -eq [IntPtr]::Zero -or [Test.Maus]::TextIn($da) -notmatch 'offline') { Mangel 'Firma: Ohne Netzlaufwerk gilt der letzte Stand nicht.' } else { Write-Host 'OK: Vorgaben offline' }
Zu; Beenden
# Richtlinie gewinnt vor der Datei
$rl = 'HKCU:\Software\Policies\itmkoeln\GirAncora'
New-Item "$rl\Settings" -Force | Out-Null; Set-ItemProperty "$rl\Settings" Language 'it'; Set-ItemProperty $rl DisableUpdates 1 -Type DWord
Starten; Menue 61
if ([Test.Maus]::FindWindow([NullString]::Value, (Text 'it' 'ReportTitle')) -eq [IntPtr]::Zero) { Mangel 'Firma: Die Gruppenrichtlinie gewinnt nicht vor der Datei.' } else { Write-Host 'OK: Gruppenrichtlinie' }
# ohne Hinzufügen ist 3 = Einstellungen; das zeigt zugleich, dass sich das Firmen-Dock nicht ändern lässt
Zu; Menue 3; if ([Test.Maus]::FindWindow([NullString]::Value, (Text 'it' 'SettingsTitle')) -eq [IntPtr]::Zero) { Mangel 'Firma: Das Firmen-Dock lässt sich ändern.' } else { Write-Host 'OK: Firmen-Dock gesperrt' }
Pruefen 'firma-3-einstellungen'; InsLog 'firma-3-einstellungen'; Zu
Beenden
Remove-Item 'HKCU:\Software\Policies\itmkoeln' -Recurse -Force; Remove-Item $neben -Force; Remove-Item $lokal -Recurse -Force

# Anzeigen: Punkte bei laufenden Programmen, Uhr, Status, Vorschau im Fensterring
Lokal ''
Set-Content $datei ('<GirAncora><Settings><Revision>4</Revision><Language>de</Language><HubClock>true</HubClock><HubDate>true</HubDate><HubNetwork>true</HubNetwork><HubVolume>true</HubVolume><HubBattery>true</HubBattery><ShowPreviews>true</ShowPreviews><MiddleMouse>Gesture</MiddleMouse></Settings><Root Kind="Group" Name="Dock"><Children>' + $notiz + '<DockItem Kind="Shortcut" Name="Info"><Target>%windir%\System32\msinfo32.exe</Target></DockItem><DockItem Kind="Shortcut" Name="Rechner"><Target>%windir%\regedit.exe</Target></DockItem><DockItem Kind="Shortcut" Name="Paint"><Target>%windir%\System32\cmd.exe</Target></DockItem></Children></Root></GirAncora>') -Encoding utf8
Start-Process charmap.exe; Start-Process charmap.exe; Start-Sleep 3
Starten; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 5; Pruefen 'anzeige-1-punkte'; InsLog 'anzeige-1-punkte'

# Screenreader: Einträge, Zustand und Starten über UI Automation
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$ui = [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora'))
$teile = @($ui.FindAll('Children', [Windows.Automation.Condition]::TrueCondition)); $namen = $teile | ForEach-Object { $_.Current.Name }
Write-Host "Screenreader: '$($ui.Current.Name)' $($ui.Current.FrameworkId) $($ui.Current.ControlType.ProgrammaticName) mit: $($namen -join ' | ')"
if ($namen -notcontains 'Zeichentabelle' -or $namen -notcontains 'Info') { Mangel 'Screenreader sieht die Einträge nicht.' } else { Write-Host 'OK: Screenreader' }

DockNachVorn; Tippen 'zeichent'; Tippen '{ENTER}'; Start-Sleep 2; Pruefen 'anzeige-2-vorschau'; InsLog 'anzeige-2-vorschau'
Get-Process charmap | Stop-Process -Force; Start-Sleep 1; Zu

# Mausgeste: mittlere Taste halten, nach rechts zum zweiten Eintrag ziehen, loslassen
[Test.Maus]::SetCursorPos(400, 420) | Out-Null; Start-Sleep 1
[Test.Maus]::mouse_event(0x20, 0, 0, 0, 0); Start-Sleep 1; Bild 'geste-1'; InsLog 'geste-1'
[Test.Maus]::SetCursorPos(515, 420) | Out-Null; Start-Sleep 1; [Test.Maus]::mouse_event(0x40, 0, 0, 0, 0); Start-Sleep 6
if (-not (Get-Process msinfo32 -ErrorAction Ignore)) { Mangel 'Die Mausgeste hat nichts gestartet.' } else { Write-Host 'OK: Mausgeste' }
Get-Process msinfo32 -ErrorAction Ignore | Stop-Process -Force; Start-Sleep 1
$ort = [Test.Maus]::Lage([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora')); if ($ort -ne "$mitteX,$mitteY") { Mangel "Nach der Geste steht das Dock bei $ort statt $mitteX,$mitteY." }

# Touch: Wischen auf dem Ring dreht ihn um etwa ein Viertel, das Dock bleibt stehen
$vorher = $ui.FindFirst('Children', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty, 'Info')).Current.BoundingRectangle
$touch = [Test.Maus]::Wischen($mitteX, $mitteY, 120, 0.4, 2.0); Start-Sleep 2; Bild 'touch-1'
$danach = $ui.FindFirst('Children', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty, 'Info')).Current.BoundingRectangle
Write-Host "Touch: '$touch', Info vorher $vorher, danach $danach"
if ($touch) { Write-Host "::warning::Touch auf dem Build-Rechner nicht prüfbar: $touch" } elseif (-not $vorher -or -not $danach -or $vorher -eq $danach) { Mangel 'Wischen dreht den Ring nicht.' } else { Write-Host 'OK: Touch' }
Menue 4; Pruefen 'extras-1'; Zu
Beenden

# Zahlen am Symbol, Blinken und Fensterplätze
function WartenAuf($titel) { foreach ($i in 1..30) { Start-Sleep 1; $f = [Test.Maus]::FindWindow([NullString]::Value, $titel); if ($f -ne [IntPtr]::Zero) { [Test.Maus]::ShowWindow($f, 5) | Out-Null; Write-Host "Fenster $titel nach $i s, sichtbar $([Test.Maus]::IsWindowVisible($f))"; return $f } }; Write-Host "Fenster $titel fehlt" }
function Eintrag($name) { $ui.FindFirst('Children', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty, $name)) }
function Rahmen($titel) { $f = [Test.Maus]::FindWindow([NullString]::Value, $titel); $r = [Test.Maus+RECT]::new(); [Test.Maus]::GetWindowRect($f, [ref]$r) | Out-Null; $r }
$flaeche = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea; $halb = [int]($flaeche.Width / 2)
Lokal ''
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="Shortcut" Name="Post"><Target>%windir%\System32\WindowsPowerShell\v1.0\powershell.exe</Target></DockItem><DockItem Kind="Shortcut" Name="Info"><Target>%windir%\System32\msinfo32.exe</Target><Place Monitor="1" Left="50" Top="0" Width="50" Height="100" /></DockItem><DockItem Kind="Sequence" Name="Arbeitsplatz"><Children><DockItem Kind="Shortcut" Name="Info"><Target>%windir%\System32\msinfo32.exe</Target><Place Monitor="1" Left="0" Top="0" Width="50" Height="100" /></DockItem></Children></DockItem><DockItem Kind="Group" Name="Gruppe"><Children><DockItem Kind="Shortcut" Name="Post2"><Target>%windir%\System32\WindowsPowerShell\v1.0\powershell.exe</Target></DockItem></Children></DockItem></Children></Root></GirAncora>' -Encoding utf8
$post = Start-Process powershell.exe -WindowStyle Hidden -PassThru -ArgumentList '-NoProfile', '-Command', "Add-Type -AssemblyName System.Windows.Forms; `$f = New-Object Windows.Forms.Form; `$f.StartPosition = 'Manual'; `$f.SetBounds(700, 40, 260, 160); `$f.Text = '(7) Posteingang'; `$f.ShowDialog()"
$h = WartenAuf '(7) Posteingang'
Starten; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 4
[Test.Maus]::SetForegroundWindow([Test.Maus]::FindWindow('Shell_TrayWnd', [NullString]::Value)) | Out-Null; [Test.Maus]::FlashWindow($h, $true) | Out-Null; Start-Sleep 3
$ui = [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora'))
$hilfe = (Eintrag 'Post').Current.HelpText; Write-Host "Post: '$hilfe'"; Pruefen 'zahlen-1'; InsLog 'zahlen-1'
if ($hilfe -notmatch '7') { Mangel 'Ungelesenes aus dem Fenstertitel fehlt.' } else { Write-Host 'OK: Ungelesenes' }
if ($hilfe -notmatch 'Aufmerksamkeit') { Mangel 'Blinken in der Taskleiste wird nicht gemeldet.' } else { Write-Host 'OK: Blinken' }
Stop-Process $post -Force
$ort = (Eintrag 'Info').Current.BoundingRectangle
[Test.Maus]::SetCursorPos([int]($ort.X + $ort.Width / 2), [int]($ort.Y + $ort.Height / 2)) | Out-Null; Start-Sleep 1; Bild 'hover-1'; InsLog 'hover-1'; [Test.Maus]::SetCursorPos(5, 5) | Out-Null
(Eintrag 'Info').GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep 9
$r = Rahmen 'System Information'; Write-Host "Fensterplatz rechts: $($r.L),$($r.T) bis $($r.R),$($r.B) bei $flaeche"; Bild 'platz-1'; InsLog 'platz-1'
if ([Math]::Abs($r.L - $flaeche.Left - $halb) -gt 12 -or [Math]::Abs($r.R - $flaeche.Right) -gt 12 -or [Math]::Abs($r.B - $flaeche.Bottom) -gt 12) { Mangel 'Das Fenster steht nicht in der rechten Hälfte.' } else { Write-Host 'OK: Fester Fensterplatz' }
(Eintrag 'Arbeitsplatz').GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep 5
$r = Rahmen 'System Information'; Write-Host "Fensterplatz links: $($r.L),$($r.T) bis $($r.R),$($r.B)"
if ([Math]::Abs($r.L - $flaeche.Left) -gt 12 -or [Math]::Abs($r.R - $flaeche.Left - $halb) -gt 12 -or @(Get-Process msinfo32).Count -ne 1) { Mangel 'Der Ablauf stellt den Arbeitsplatz nicht her.' } else { Write-Host 'OK: Arbeitsplatz im Ablauf' }
Get-Process msinfo32 -ErrorAction Ignore | Stop-Process -Force
foreach ($name in 'Info', 'Arbeitsplatz') {
    $ort = (Eintrag $name).Current.BoundingRectangle; [Test.Maus]::SetCursorPos([int]($ort.X + $ort.Width / 2), [int]($ort.Y + $ort.Height / 2)) | Out-Null; Start-Sleep 1
    [Test.Maus]::mouse_event(8, 0, 0, 0, 0); [Test.Maus]::mouse_event(16, 0, 0, 0, 0); Start-Sleep 1; Tippen '{END}{UP}{ENTER}'; Pruefen "dialog-$name"; InsLog "dialog-$name"; Zu
}
[Test.Maus]::mouse_event(8, 0, 0, 0, 0); [Test.Maus]::mouse_event(16, 0, 0, 0, 0); Start-Sleep 1; Tippen '{END}{ENTER}'; Bild 'rueckfrage'; InsLog 'rueckfrage'
if ([Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'Remove')) -eq [IntPtr]::Zero) { Mangel 'Die Rückfrage beim Entfernen fehlt.' }; Zu
if ((Get-Content $datei -Raw) -notmatch 'Name="Arbeitsplatz"') { Mangel 'Esc in der Rückfrage entfernt den Eintrag trotzdem.' } else { Write-Host 'OK: Rückfrage' }
Beenden

# Fensterlayouts: per Taste (fehlendes Programm starten), per Symbol, neu über das Menü, automatisch nach Monitoren nur zuordnen
Get-Process msinfo32, regedit -ErrorAction Ignore | Stop-Process -Force
Lokal '<Layouts><WindowLayout Id="buero" Name="Büro" Keys="458828"><Window Name="Info" Target="C:\Windows\System32\msinfo32.exe"><Place Monitor="1" Left="0" Top="0" Width="50" Height="100" /></Window><Window Name="Registry" Target="C:\Windows\regedit.exe"><Place Monitor="1" Left="50" Top="0" Width="50" Height="100" /></Window></WindowLayout></Layouts>'
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Büro"><Target>Layout:buero</Target></DockItem><DockItem Kind="System" Name="Lineal"><Target>Ruler</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Start-Process msinfo32.exe; WartenAuf 'System Information' | Out-Null; Starten
function MenueMitte2($tasten) { Menue; [System.Windows.Forms.SendKeys]::SendWait($tasten); Start-Sleep 3 }
function Seiten($wann) {
    $i = Rahmen 'System Information'; $g = Rahmen 'Registry Editor'; Write-Host "Layout ${wann}: Info $($i.L)-$($i.R), Registry $($g.L)-$($g.R)"
    [Math]::Abs($i.L - $flaeche.Left) -le 12 -and [Math]::Abs($i.R - $flaeche.Left - $halb) -le 12 -and [Math]::Abs($g.L - $flaeche.Left - $halb) -le 12 -and [Math]::Abs($g.R - $flaeche.Right) -le 12
}
[Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x10, 0x4C)); Start-Sleep 9; Bild 'layout-1-taste'; InsLog 'layout-1-taste'
if (-not (Seiten 'per Taste')) { Mangel 'Das Layout ordnet die Fenster nicht oder startet das fehlende Programm nicht.' } else { Write-Host 'OK: Layout per Taste' }
[Test.Maus]::ShowWindow([Test.Maus]::FindWindow([NullString]::Value, 'System Information'), 3) | Out-Null; [Test.Maus]::ShowWindow([Test.Maus]::FindWindow([NullString]::Value, 'Registry Editor'), 6) | Out-Null; Start-Sleep 1
$ui = [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora')); (Eintrag 'Büro').GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep 5
if (-not (Seiten 'per Symbol') -or @(Get-Process msinfo32, regedit).Count -ne 2) { Bild 'layout-2-symbol'; InsLog 'layout-2-symbol'; Mangel 'Das Layout-Symbol stellt die Fenster nicht wieder her.' } else { Write-Host 'OK: Layout per Symbol' }
Menue; Tippen '{HOME}{DOWN}{DOWN}{RIGHT}'; Bild 'layout-3-menue'; InsLog 'layout-3-menue'; Tippen '{UP}{UP}{ENTER}'; Start-Sleep 3; Tippen 'Werkstatt'; Pruefen 'layout-4-fenster'; InsLog 'layout-4-fenster'; Tippen '{ENTER}'; Start-Sleep 1
$neu = ([xml](Get-Content (Join-Path $lokal 'Local.xml') -Raw)).LocalState.Layouts.WindowLayout | Where-Object Name -eq 'Werkstatt'
if (@($neu.Window.Name) -match '\\') { Mangel "Im Layout steht ein Fenstertitel: $($neu.Window.Name -join ', ')" }
if (-not $neu -or @($neu.Window | Where-Object Target -match 'msinfo32|regedit').Count -ne 2) { Mangel 'Das neue Layout wurde nicht gespeichert.' } else { Write-Host 'OK: Layout gespeichert' }
# Inhalte: Der Explorer mit dem falschen Ordner bleibt, der richtige kommt dazu; Zeitplan startet von selbst
$soll = Join-Path $env:PUBLIC 'Layoutordner'; New-Item -ItemType Directory -Force $soll | Out-Null; Beenden
$um = (Get-Date).AddMinutes(1).ToString('HH:mm'); $explorerZahl = { @((New-Object -ComObject Shell.Application).Windows()).Count }
Lokal "<Layouts><WindowLayout Id=`"buero`" Name=`"Büro`" Time=`"$um`" Days=`"127`" AutoStart=`"true`"><Window Name=`"Explorer`" Target=`"C:\Windows\explorer.exe`"><Place Monitor=`"1`" Left=`"0`" Top=`"0`" Width=`"50`" Height=`"100`" /><Open>$soll</Open></Window><Window Name=`"Registry`" Target=`"C:\Windows\regedit.exe`"><Place Monitor=`"1`" Left=`"50`" Top=`"0`" Width=`"50`" Height=`"100`" /></Window></WindowLayout><WindowLayout Id=`"werk`" Name=`"Werkstatt`"><Window Name=`"Info`" Target=`"C:\Windows\System32\msinfo32.exe`"><Place Monitor=`"1`" Left=`"0`" Top=`"0`" Width=`"50`" Height=`"100`" /></Window><Window Name=`"Registry`" Target=`"C:\Windows\regedit.exe`"><Place Monitor=`"1`" Left=`"50`" Top=`"0`" Width=`"50`" Height=`"100`" /></Window></WindowLayout></Layouts>"
Start-Process explorer.exe $env:windir; Start-Sleep 4; $vorher = & $explorerZahl; Starten; Start-Sleep 95; Bild 'layout-5-zeitplan'; InsLog 'layout-5-zeitplan'
$ordner1 = @((New-Object -ComObject Shell.Application).Windows() | Where-Object { $_.Document.Folder.Self.Path -eq $soll })
if ($ordner1.Count -ne 1 -or (& $explorerZahl) -ne $vorher + 1) { Mangel "Der Zeitplan öffnet den Ordner nicht genau einmal ($($ordner1.Count), Fenster $vorher -> $(& $explorerZahl))." } else {
    $r = [Test.Maus+RECT]::new(); [Test.Maus]::GetWindowRect([IntPtr]$ordner1[0].HWND, [ref]$r) | Out-Null; Write-Host "Layout Ordner: $($r.L)-$($r.R)"
    if ([Math]::Abs($r.L - $flaeche.Left) -gt 12 -or [Math]::Abs($r.R - $flaeche.Left - $halb) -gt 12) { Mangel 'Der Ordner steht nicht in der linken Hälfte.' } else { Write-Host 'OK: Layout nach Zeitplan mit Ordner' } }
MenueMitte2 '{HOME}{DOWN}{DOWN}{RIGHT}{UP}{ENTER}'; Bild 'layout-6-verwalten'; $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'LayoutsTitle')); if ($h -eq [IntPtr]::Zero) { Mangel 'Die Layout-Verwaltung geht nicht auf.' }
InsLog 'layout-6-verwalten'; Zu; if ([Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'LayoutsTitle')) -ne [IntPtr]::Zero) { Mangel 'Esc schließt die Layout-Verwaltung nicht.' }
(New-Object -ComObject Shell.Application).Windows() | ForEach-Object { $_.Quit() }; Start-Sleep 1
# Suche: Layout als Treffer, Anfangsbuchstaben; das Gewählte wird gemerkt
[Test.Maus]::ShowWindow([Test.Maus]::FindWindow([NullString]::Value, 'System Information'), 3) | Out-Null
DockNachVorn; Tippen 'werks'; Bild 'suche-1-layout'; InsLog 'suche-1-layout'; Tippen '{ENTER}'; foreach ($i in 1..12) { Start-Sleep 2; if (Seiten "per Suche nach $($i * 2) s") { break } }
if (-not (Seiten 'per Suche')) { InsLog 'suche-1-layout'; Bild 'suche-2-danach'; InsLog 'suche-2-danach'; Get-Content (Join-Path $lokal 'Fehler.log') -ErrorAction Ignore | Select-Object -Last 15 | Write-Host; Write-Host ((Get-Content (Join-Path $lokal 'Local.xml') -Raw) -replace '\s+', ' '); Mangel 'Die Suche findet das Layout nicht.' } else { Write-Host 'OK: Layout per Suche' }
if ((Get-Content (Join-Path $lokal 'Local.xml') -Raw) -notmatch '<SearchUse Key="Layout:') { Mangel 'Die Suche merkt sich die Wahl nicht.' }
# Einstellungen durchsuchen
Menue 4; $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'SettingsTitle'))
if ($h -ne [IntPtr]::Zero) { Tippen '^f'; Tippen 'Mauszeiger'; Bild 'einstellungen-suche'; InsLog 'einstellungen-suche'; Zu; Zu }; if ([Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'SettingsTitle')) -ne [IntPtr]::Zero) { Mangel 'Die Einstellungen lassen sich nach der Suche nicht mit Esc schließen.' } else { Write-Host 'OK: Einstellungen durchsucht' }
Get-Process msinfo32, regedit -ErrorAction Ignore | Stop-Process -Force
Beenden

# Mini-Helfer und Medien in der Mitte
function Druecken($name) { (Eintrag $name).GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep 2 }
Lokal "<Alarms><Alarm Due=`"$((Get-Date).ToUniversalTime().AddSeconds(28).ToString('yyyy-MM-ddTHH:mm:ssZ'))`" Text=`"Tee ist fertig`" /></Alarms>"
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language><Opening>Fan</Opening><AnimationLevel>Lively</AnimationLevel><HubClock>true</HubClock></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Uhr"><Target>Timer</Target></DockItem><DockItem Kind="System" Name="Zettel"><Target>Notes</Target></DockItem><DockItem Kind="System" Name="Pipette"><Target>ColorPicker</Target></DockItem><DockItem Kind="System" Name="Lineal"><Target>Ruler</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
$medien = Start-Process powershell.exe -WindowStyle Hidden -PassThru -RedirectStandardError (Join-Path $env:TEMP 'medien.txt') -ArgumentList '-NoProfile', '-Command', @'
[void][Windows.Media.Playback.MediaPlayer,Windows.Media,ContentType=WindowsRuntime]
$p = [Windows.Media.Playback.MediaPlayer]::new(); $p.CommandManager.IsEnabled = $false; $s = $p.SystemMediaTransportControls
$s.IsEnabled = $true; $s.IsPlayEnabled = $true; $s.IsPauseEnabled = $true; $s.IsNextEnabled = $true; $s.IsPreviousEnabled = $true
$u = $s.DisplayUpdater; $u.Type = [Windows.Media.MediaPlaybackType]::Music; $u.MusicProperties.Title = 'Testlied'; $u.MusicProperties.Artist = 'Die Probeband'
try { $datei = Get-ChildItem C:\Windows\Web\Wallpaper -Recurse -Filter *.jpg | Select-Object -First 1
  [void][Windows.Storage.Streams.RandomAccessStreamReference,Windows.Storage.Streams,ContentType=WindowsRuntime]; [void][Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime]
  Add-Type -AssemblyName System.Runtime.WindowsRuntime
  $art = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' } | Select-Object -First 1
  $t = $art.MakeGenericMethod([Windows.Storage.StorageFile]).Invoke($null, @([Windows.Storage.StorageFile]::GetFileFromPathAsync($datei.FullName))); $t.Wait()
  $u.Thumbnail = [Windows.Storage.Streams.RandomAccessStreamReference]::CreateFromFile($t.Result) } catch { [Console]::Error.WriteLine($_) }
$u.Update(); $s.PlaybackStatus = [Windows.Media.MediaPlaybackStatus]::Playing; Start-Sleep 120
'@.Replace('"', '\"')
Starten; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 5
$ui = [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora'))
$mitte = @($ui.FindAll('Children', [Windows.Automation.Condition]::TrueCondition))[0].Current.HelpText; Write-Host "Mitte: '$mitte'"; Get-Content (Join-Path $env:TEMP 'medien.txt') -ErrorAction Ignore | Select-Object -First 6 | Write-Host
Pruefen 'medien-1'; InsLog 'medien-1'
if ($mitte -match 'Testlied' -and $mitte -match 'Die Probeband') { Write-Host 'OK: Medien' } else { Mangel 'Die Mitte zeigt nicht, was gerade spielt.' }
foreach ($i in 1..20) { $klingel = [Test.Maus]::FindWindow([NullString]::Value, 'Timer'); if ($klingel -ne [IntPtr]::Zero) { break }; Start-Sleep 1 }
Bild 'helfer-1-timer'; InsLog 'helfer-1-timer'
if ($klingel -eq [IntPtr]::Zero) { Mangel 'Der Timer klingelt nicht.' } else { Write-Host 'OK: Timer'; [Test.Maus]::SendMessage($klingel, 0x10, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null }
Get-Process msedge -ErrorAction Ignore | Stop-Process -Force -ErrorAction Ignore; Druecken 'Zettel'; Tippen 'Milch{ENTER}Brot'; Druecken 'Lineal'; Bild 'helfer-2-zettel'; InsLog 'helfer-2-zettel'
if ([Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'HelperRuler')) -eq [IntPtr]::Zero) { Mangel 'Das Lineal erscheint nicht.' }
Druecken 'Lineal'
if ((Get-Content (Join-Path $lokal 'Notes.xml') -Raw -ErrorAction Ignore) -notmatch 'Milch\s+Brot') { Mangel 'Der Notizzettel wurde nicht gespeichert.' } else { Write-Host 'OK: Notizzettel' }
$f = Start-Process powershell.exe -WindowStyle Hidden -PassThru -ArgumentList '-NoProfile', '-Command', "Add-Type -AssemblyName System.Windows.Forms; `$f = New-Object Windows.Forms.Form; `$f.StartPosition = 'Manual'; `$f.SetBounds(20, 40, 200, 200); `$f.TopMost = `$true; `$f.BackColor = 'Lime'; `$f.Text = 'Farbfeld'; `$f.ShowDialog()"
$h = WartenAuf 'Farbfeld'; Start-Sleep 2; Set-Clipboard 'leer'; Druecken 'Pipette'; [Test.Maus]::SetCursorPos(110, 150) | Out-Null; Start-Sleep 1; Bild 'helfer-3-pipette'; InsLog 'helfer-3-pipette'
[Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 1; $farbe = Get-Clipboard; Write-Host "Pipette: $farbe"
if ($farbe -ne '#00FF00') { Mangel "Die Farbpipette kopiert '$farbe' statt #00FF00." } else { Write-Host 'OK: Farbpipette' }
Pruefen 'helfer-4-danach'; Stop-Process $f -Force; Stop-Process $medien -Force -ErrorAction Ignore; Beenden; Remove-Item (Join-Path $lokal 'Notes.xml*') -Force -ErrorAction Ignore

# Wetter und Kalender
Add-Type -AssemblyName System.Security
$ics = Join-Path $env:TEMP 'girancora-test.ics'; $utc = { param($min) (Get-Date).ToUniversalTime().AddMinutes($min).ToString('yyyyMMddTHHmmssZ') }
Set-Content $ics (@('BEGIN:VCALENDAR', 'VERSION:2.0', 'BEGIN:VEVENT', 'UID:a', "DTSTART:$(& $utc 8)", "DTEND:$(& $utc 38)", 'SUMMARY:Geheimes Treffen', 'DESCRIPTION:Los: https://teams.microsoft.com/l/meetup-join/abc', 'END:VEVENT', 'BEGIN:VEVENT', 'UID:b', "DTSTART;TZID=Europe/Berlin:$((Get-Date).AddDays(-20).ToString('yyyyMMdd'))T093000", 'DURATION:PT1H', 'RRULE:FREQ=DAILY', 'SUMMARY:Runde', 'END:VEVENT', 'BEGIN:VEVENT', 'UID:c', "DTSTART;VALUE=DATE:$((Get-Date).ToString('yyyyMMdd'))", 'SUMMARY:Feiertag', 'END:VEVENT', 'END:VCALENDAR') -join "`r`n") -Encoding utf8
$geheim = [Convert]::ToBase64String([Security.Cryptography.ProtectedData]::Protect([Text.Encoding]::UTF8.GetBytes($ics), $null, 'CurrentUser'))
$agendadock = '<GirAncora><Settings><Revision>4</Revision><Language>de</Language><HubClock>true</HubClock><HubDate>true</HubDate><CalendarDays>7</CalendarDays></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Wetter"><Target>Weather</Target></DockItem><DockItem Kind="System" Name="Kalender"><Target>Calendar</Target></DockItem><DockItem Kind="System" Name="Lineal"><Target>Ruler</Target></DockItem></Children></Root></GirAncora>'
Lokal ''; Set-Content $datei $agendadock -Encoding utf8
Starten; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 1
$ui = [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora')); Druecken 'Wetter'
$titel = Text 'de' 'SettingsTitle'; $uhr = [Diagnostics.Stopwatch]::StartNew(); while ($uhr.Elapsed.TotalSeconds -lt 10 -and [Test.Maus]::FindWindow([NullString]::Value, $titel) -eq [IntPtr]::Zero) { Start-Sleep -Milliseconds 200 }; Write-Host "Einstellungen offen nach 2 s + $([int]$uhr.ElapsedMilliseconds) ms"; if ([Test.Maus]::FindWindow([NullString]::Value, $titel) -eq [IntPtr]::Zero) { Mangel 'Ohne Ort öffnet das Wetter nicht die Einstellungen.' }
Pruefen 'agenda-1-einstellungen'; InsLog 'agenda-1-einstellungen'
$seite = [Windows.Automation.AutomationElement]::FromHandle((Fenster $titel)); $knopf = $seite.FindFirst('Descendants', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty, (Text 'de' 'PlaceChoose')))
if ($knopf) {
    $r = $knopf.Current.BoundingRectangle; [Test.Maus]::SetCursorPos([int]($r.X + 20), [int]($r.Y + 10)) | Out-Null; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 2
    Tippen 'giessen'; Pruefen 'agenda-2-ort'; InsLog 'agenda-2-ort'; Tippen '{ENTER}'
    $ok = $seite.FindFirst('Descendants', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty, (Text 'de' 'Ok'))); $ok.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep 6
    $stand = Get-Content (Join-Path $lokal 'Local.xml') -Raw; Write-Host ([regex]::Match($stand, '<Place [^>]*>').Value)
    if ($stand -notmatch '<WeatherOn>true' -or $stand -notmatch 'Lat="50\.5[0-9]" Lon="8\.6[0-9]"') { Mangel 'Die Ortswahl wird nicht übernommen.' } else { Write-Host 'OK: Ortswahl' }
} else { Mangel 'Der Knopf für den Ort fehlt.' }
Beenden
Lokal "<WeatherOn>true</WeatherOn><Place Name=`"Köln, Deutschland`" Lat=`"50.93`" Lon=`"6.95`" /><Calendars><CalendarSource Kind=`"Link`" Name=`"Test`" Secret=`"$geheim`" /></Calendars>"
Starten; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 12
$ui = [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora'))
$erinnerung = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'ReminderTitle')); Pruefen 'agenda-3-mitte'; InsLog 'agenda-3-mitte'
if ($erinnerung -ne [IntPtr]::Zero) { $texte = [Test.Maus]::Beschriftungen($erinnerung); Write-Host "Erinnerung: $texte"; if ($texte -match 'Geheimes') { Mangel 'Die Erinnerung verrät den Titel ohne Maus.' } }
if ($erinnerung -eq [IntPtr]::Zero) { Mangel 'Die Erinnerung an den Termin fehlt.' } else { Write-Host 'OK: Erinnerung'; [Test.Maus]::SendMessage($erinnerung, 0x10, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null }
Druecken 'Kalender'; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 1; $termine = @($ui.FindAll('Children', [Windows.Automation.Condition]::TrueCondition)) | ForEach-Object { $_.Current.Name }; Write-Host "Termine: $($termine -join ' | ')"; Bild 'agenda-4-termine'; InsLog 'agenda-4-termine'
if ($termine -notcontains 'Geheimes Treffen' -or $termine -notcontains 'Feiertag' -or @($termine -eq 'Runde').Count -lt 6) { Mangel 'Im Kalender-Ring fehlen Termine.' } else { Write-Host 'OK: Kalender' }
Zu; DockNachVorn; Tippen '{ESC}'
$wetterdatei = Join-Path $lokal 'Wetter.json'
if (-not (Test-Path $wetterdatei)) { Write-Host '::warning::MET Norway war vom Build-Rechner aus nicht erreichbar, Wetter ungeprüft.' } else {
    Druecken 'Wetter'; $tage = @($ui.FindAll('Children', [Windows.Automation.Condition]::TrueCondition)) | ForEach-Object { $_.Current.Name }; Write-Host "Wetter: $($tage -join ' | ')"; Bild 'agenda-5-wetter'; InsLog 'agenda-5-wetter'
    if ($tage.Count -ne 8) { Mangel 'Der Wetter-Ring zeigt nicht sieben Tage.' } else { Write-Host 'OK: Wetter'; Druecken $tage[2]; Pruefen 'agenda-6-fenster'; InsLog 'agenda-6-fenster' }
}
Beenden; Remove-Item $ics, $wetterdatei -Force -ErrorAction Ignore

# Aufgaben: per Suche eintragen, Zahl am Symbol, im Ring abhaken, Erinnerung, gemeinsame Liste, CalDAV
Add-Type -Name Gdi -Namespace Test -MemberDefinition '[DllImport("user32.dll")] public static extern int GetGuiResources(IntPtr p, int kind);' -ErrorAction Ignore
function Namen { @($ui.FindAll('Children', [Windows.Automation.Condition]::TrueCondition)) | ForEach-Object { $_.Current.Name } }
function Oberflaeche { [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora')) }
function Knopf($fenster, $name) { $fenster.FindFirst('Descendants', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty, $name)) }
function Klick($k) { $r = $k.Current.BoundingRectangle; [Test.Maus]::SetCursorPos([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) | Out-Null; Start-Sleep -Milliseconds 300; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 2 }
$aufgabendock = $agendadock.Replace('Name="Lineal"><Target>Ruler', 'Name="Aufgaben"><Target>Tasks')
Lokal ''; Remove-Item (Join-Path $daten 'Tasks.xml'), (Join-Path $lokal 'LocalTasks.xml') -Force -ErrorAction Ignore
$gemeinsam = '<Tasks><List Id="g" Name="Familie" Place="Shared" Changed="2026-01-01T00:00:00Z" /><Task Id="g1" List="g" HasTime="false" Done="false" Changed="2026-01-01T00:00:00Z"><Title>Baum kaufen</Title></Task></Tasks>'
Set-Content (Join-Path $daten 'Tasks.xml') $gemeinsam -Encoding utf8; Set-Content $datei $aufgabendock -Encoding utf8
Set-Content (Join-Path $lokal 'LocalTasks.xml') '<Tasks><List Id="l" Name="Aufgaben" Place="Local" Changed="2026-01-01T00:00:00Z" /></Tasks>' -Encoding utf8
Starten; $gleich = (Get-Date).AddMinutes(2).ToString('HH:mm')
DockNachVorn; Tippen "{+} Ofen aus $gleich"; Bild 'aufgabe-1-suche'; InsLog 'aufgabe-1-suche'; Tippen '{ENTER}'
$ui = Oberflaeche; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 2; Druecken 'Aufgaben'; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 1
$offen = Namen; Write-Host "Aufgaben: $($offen -join ' | ')"; Bild 'aufgabe-2-ring'; InsLog 'aufgabe-2-ring'
if (-not ($offen -like 'Ofen aus*') -or $offen -notcontains 'Baum kaufen') { Mangel 'Im Aufgaben-Ring fehlt etwas.' } else { Write-Host 'OK: Aufgabe über die Suche' }
if ($offen -contains 'Baum kaufen') { Druecken 'Baum kaufen'; Start-Sleep 2; Bild 'aufgabe-3-erledigt'; InsLog 'aufgabe-3-erledigt'
    if ((Get-Content (Join-Path $daten 'Tasks.xml') -Raw) -notmatch 'Id="g1"[^>]*Done="true"') { Mangel 'Abhaken im Ring kommt nicht im Datenordner an.' } else { Write-Host 'OK: Abhaken im Datenordner' } }
$h = [IntPtr]::Zero; foreach ($i in 1..80) { $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'TaskDueTitle')); if ($h -ne [IntPtr]::Zero) { break }; Start-Sleep 2 }
if ($h -eq [IntPtr]::Zero) { Mangel 'Die Erinnerung an die Aufgabe fehlt.' } else { Start-Sleep 1; Bild 'aufgabe-4-erinnerung'; InsLog 'aufgabe-4-erinnerung'; if ([Test.Maus]::Beschriftungen($h) -match 'Ofen') { Mangel 'Die Erinnerung verrät die Aufgabe ohne Maus.' } else { Write-Host 'OK: Aufgaben-Erinnerung' }
    Klick (Knopf ([Windows.Automation.AutomationElement]::FromHandle($h)) (Text 'de' 'TaskDone')); Start-Sleep 1
    if ((Get-Content (Join-Path $lokal 'LocalTasks.xml') -Raw) -notmatch 'Done="true"') { Mangel 'Erledigt in der Erinnerung wirkt nicht.' } }
[Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x10, 0x54)); Start-Sleep 2; Tippen 'Blumen giessen morgen 8:00{ENTER}'; Pruefen 'aufgabe-5-fenster'; InsLog 'aufgabe-5-fenster'; Fenster (Text 'de' 'HelperTasks') | Out-Null
if ((Get-Content (Join-Path $lokal 'LocalTasks.xml') -Raw) -notmatch 'Blumen giessen</Title>\s*<Due>') { Mangel 'Die Tastenkombination führt nicht in das Eingabefeld.' } else { Write-Host 'OK: Aufgabe per Tastenkombination' }
Beenden

# CalDAV gegen einen eigenen Radicale-Server auf dem Build-Rechner
$rad = Join-Path $env:TEMP 'radicale-test'; Remove-Item $rad -Recurse -Force -ErrorAction Ignore; New-Item -ItemType Directory -Force "$rad/col" | Out-Null
python -m pip install --quiet --disable-pip-version-check 'radicale==3.5.4' 2>&1 | Select-Object -Last 2 | Out-Host
Set-Content "$rad/users" 'itm:geheim' -Encoding ascii -NoNewline
Set-Content "$rad/config" "[server]`nhosts = 127.0.0.1:5232`n[auth]`ntype = htpasswd`nhtpasswd_filename = $($rad -replace '\\','/')/users`nhtpasswd_encryption = plain`n[storage]`nfilesystem_folder = $($rad -replace '\\','/')/col" -Encoding ascii
$server = Start-Process python -ArgumentList '-m', 'radicale', '--config', "$rad/config" -PassThru -WindowStyle Hidden; Start-Sleep 5
$kopf = @{ Authorization = 'Basic ' + [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes('itm:geheim')) }; $u = 'http://127.0.0.1:5232/itm'
function Dav($art, $pfad, $inhalt, $typ) { Invoke-WebRequest "$u/$pfad" -CustomMethod $art -Headers $kopf -Body $inhalt -ContentType $typ -SkipHttpErrorCheck -TimeoutSec 10 }
$da = $false; try { $da = (Dav 'PROPFIND' '' '' 'application/xml').StatusCode -lt 500 } catch { Write-Host $_ }
if (-not $da) { Write-Host '::warning::Der CalDAV-Testserver läuft nicht, CalDAV ungeprüft.' } else {
    foreach ($p in @('kal', 'Privat', 'VEVENT'), @('auf', 'Einkauf', 'VTODO')) { Dav 'MKCALENDAR' "$($p[0])/" "<C:mkcalendar xmlns:D=`"DAV:`" xmlns:C=`"urn:ietf:params:xml:ns:caldav`"><D:set><D:prop><D:displayname>$($p[1])</D:displayname><C:supported-calendar-component-set><C:comp name=`"$($p[2])`"/></C:supported-calendar-component-set></D:prop></D:set></C:mkcalendar>" 'application/xml' | Out-Null }
    Dav 'PUT' 'kal/a.ics' (@('BEGIN:VCALENDAR', 'VERSION:2.0', 'PRODID:x', 'BEGIN:VEVENT', 'UID:a', "DTSTAMP:$(& $utc 0)", "DTSTART:$(& $utc 60)", "DTEND:$(& $utc 90)", 'SUMMARY:Vom Server', 'END:VEVENT', 'END:VCALENDAR', '') -join "`r`n") 'text/calendar' | Out-Null
    Dav 'PUT' 'auf/b.ics' (@('BEGIN:VCALENDAR', 'VERSION:2.0', 'PRODID:x', 'BEGIN:VTODO', 'UID:b', "DTSTAMP:$(& $utc 0)", 'SUMMARY:Brot kaufen', 'END:VTODO', 'END:VCALENDAR', '') -join "`r`n") 'text/calendar' | Out-Null
    Lokal ''; Remove-Item (Join-Path $daten 'Tasks.xml') -Force -ErrorAction Ignore; Starten
    [Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x10, 0x54)); Start-Sleep 2
    $f = [Windows.Automation.AutomationElement]::FromHandle((Fenster (Text 'de' 'HelperTasks'))); Klick (Knopf $f (Text 'de' 'TaskLists')); Tippen '{DOWN}{DOWN}{DOWN}{ENTER}'
    Klick (Knopf ([Windows.Automation.AutomationElement]::FromHandle((Fenster (Text 'de' 'DavTitle')))) 'Nextcloud')
    Tippen '^a'; Tippen 'http://127.0.0.1:5232/{TAB}itm{TAB}geheim{ENTER}'; Start-Sleep 3; Pruefen 'aufgabe-6-verbinden'; InsLog 'aufgabe-6-verbinden'; Tippen '{ENTER}'; Start-Sleep 5
    Pruefen 'aufgabe-7-server'; InsLog 'aufgabe-7-server'; $f = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'HelperTasks')); if ($f -ne [IntPtr]::Zero) { [Test.Maus]::SendMessage($f, 0x10, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null }
    $ui = Oberflaeche; Druecken 'Aufgaben'; $offen = Namen; Write-Host "Vom Server: $($offen -join ' | ')"
    if ($offen -notcontains 'Brot kaufen') { Mangel 'Die Aufgabe vom CalDAV-Server fehlt.' } else {
        Druecken 'Brot kaufen'; Start-Sleep 3
        if ((Dav 'GET' 'auf/b.ics' $null 'text/calendar').Content -notmatch 'STATUS:COMPLETED') { Mangel 'Abhaken kommt nicht auf dem CalDAV-Server an.' } else { Write-Host 'OK: CalDAV-Aufgaben' } }
    Zu; DockNachVorn; Tippen '{ESC}'; $ui = Oberflaeche; Druecken 'Kalender'; $termine = Namen
    if ($termine -notcontains 'Vom Server') { Mangel "Der Termin vom CalDAV-Server fehlt: $($termine -join ' | ')" } else { Write-Host 'OK: CalDAV-Kalender' }
    if ((Get-Content (Join-Path $lokal 'Local.xml') -Raw) -match 'geheim') { Mangel 'Das Kennwort steht im Klartext in der Datei.' }
    Beenden
}
if ($server -and -not $server.HasExited) { Stop-Process $server -Force }; Remove-Item (Join-Path $daten 'Tasks.xml'), (Join-Path $lokal 'LocalTasks.xml') -Force -ErrorAction Ignore

# Notizzettel: Datenordner in beide Richtungen, Konflikt, Nextcloud gegen einen nachgebauten Server
Lokal ''; Remove-Item (Join-Path $lokal 'Notes.xml*'), (Join-Path $daten 'SharedNotes.xml*') -Force -ErrorAction Ignore
$zetteldock = $agendadock.Replace('Name="Lineal"><Target>Ruler', 'Name="Zettel"><Target>Notes'); Set-Content $datei $zetteldock -Encoding utf8
$ordner = Join-Path $daten 'SharedNotes.xml'
Set-Content $ordner '<SharedNotes><Note Id="a" Color="1" Changed="2026-01-01T00:00:00Z" Rev="r1"><Text>Vom Laptop</Text></Note></SharedNotes>' -Encoding utf8
Starten; Start-Sleep 3; $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'HelperNotes')); Bild 'zettel-1-ordner'; InsLog 'zettel-1-ordner'
if ($h -eq [IntPtr]::Zero) { Mangel 'Der Zettel aus dem Datenordner erscheint nicht.' } else {
    $feld = [Windows.Automation.AutomationElement]::FromHandle($h).FindFirst('Descendants', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Document))
    if (-not $feld) { $feld = [Windows.Automation.AutomationElement]::FromHandle($h).FindFirst('Descendants', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Edit)) }
    Klick $feld; Tippen '^{END}{ENTER}und zurück'; Start-Sleep 5
    $stand = Get-Content $ordner -Raw; if ($stand -notmatch 'Vom Laptop\s+und zurück' -or $stand -notmatch 'Past="r1"') { Mangel "Die Änderung am Zettel kommt nicht im Datenordner an: $stand" } else { Write-Host 'OK: Zettel im Datenordner' }
    Tippen ' von hier'; Set-Content $ordner '<SharedNotes><Note Id="a" Color="1" Changed="2026-01-02T00:00:00Z" Rev="r2" Past="r1"><Text>Andere Fassung</Text></Note></SharedNotes>' -Encoding utf8; Start-Sleep 6
    $eigene = Get-Content (Join-Path $lokal 'Notes.xml') -Raw; Bild 'zettel-2-konflikt'; InsLog 'zettel-2-konflikt'
    if ($eigene -notmatch 'Andere Fassung' -or $eigene -notmatch 'zurück von hier') { Mangel "Beim Konflikt geht eine Fassung verloren: $eigene" } else { Write-Host 'OK: Zettel-Konflikt' }
}
Beenden
$server = Start-Process python -ArgumentList (Join-Path $PSScriptRoot 'notizen-testserver.py') -PassThru -WindowStyle Hidden; Start-Sleep 4
$nc = 'http://127.0.0.1:5240/nc/index.php/apps/notes/api/v1/notes'
Invoke-RestMethod $nc -Method Post -Headers $kopf -ContentType 'application/json' -Body '{"title":"Handy","content":"Vom Handy","category":"GirAncora"}' | Out-Null
Invoke-RestMethod $nc -Method Post -Headers $kopf -ContentType 'application/json' -Body '{"title":"Tagebuch","content":"Geht niemanden an","category":"Privat"}' | Out-Null
Lokal ''; Remove-Item (Join-Path $lokal 'Notes.xml*'), (Join-Path $daten 'SharedNotes.xml*') -Force -ErrorAction Ignore
Set-Content (Join-Path $lokal 'Notes.xml') '<NoteFile Visible="true"><Note X="600" Y="60" Width="260" Height="220" Color="0"><Text>Vom PC</Text></Note></NoteFile>' -Encoding utf8
Starten; $f = [Windows.Automation.AutomationElement]::FromHandle((Fenster (Text 'de' 'HelperNotes')))
$ort = @($f.FindAll('Descendants', [Windows.Automation.Condition]::TrueCondition)) | Where-Object { $_.Current.Name -like "$(Text 'de' 'NotePlace')*" } | Select-Object -First 1
if (-not $ort) { Mangel 'Am Zettel fehlt der Knopf für den Ablageort.' } else {
    Klick $ort; Tippen '{DOWN}{DOWN}{DOWN}{ENTER}'; Fenster (Text 'de' 'NoteCloudTitle') | Out-Null
    Tippen '^a'; Tippen 'http://127.0.0.1:5240/nc/{TAB}itm{TAB}falsch{ENTER}'; Start-Sleep 2; Pruefen 'zettel-3-anmeldung'; InsLog 'zettel-3-anmeldung'
    Tippen 'geheim{ENTER}'; Start-Sleep 6; Bild 'zettel-4-nextcloud'; InsLog 'zettel-4-nextcloud'
    $dort = Invoke-RestMethod $nc -Headers $kopf; $eigene = Get-Content (Join-Path $lokal 'Notes.xml') -Raw
    if (-not ($dort | Where-Object { $_.content -eq 'Vom PC' -and $_.category -eq 'GirAncora' })) { Mangel 'Der Zettel kommt nicht auf Nextcloud an.' } else { Write-Host 'OK: Zettel zu Nextcloud' }
    if ($eigene -notmatch 'Vom Handy' -or $eigene -match 'niemanden') { Mangel 'Von Nextcloud kommen nicht genau die Zettel der Kategorie.' } else { Write-Host 'OK: Zettel von Nextcloud' }
    if ((Get-Content (Join-Path $lokal 'Local.xml') -Raw) -match 'geheim') { Mangel 'Das Nextcloud-Kennwort steht im Klartext in der Datei.' }
}
Beenden; if (-not $server.HasExited) { Stop-Process $server -Force }; Remove-Item (Join-Path $lokal 'Notes.xml*'), (Join-Path $daten 'SharedNotes.xml*') -Force -ErrorAction Ignore

# Monitore: auf dem Build-Rechner gibt es nur einen, also Verteilung mit fehlenden Monitoren, Gast und Einstellungsseite
$kennung = '\\?\DISPLAY#WEG#1'
$seiten = "<Docks>$(Seite 'm' 'Medien' '' '' '<DockItem Kind="System" Name="Lineal"><Target>Ruler</Target></DockItem>')</Docks>"
Set-Content $datei $agendadock.Replace('</GirAncora>', "$seiten</GirAncora>") -Encoding utf8
Lokal "<Monitors>All</Monitors><MonitorDocks><MonitorDock Key=`"$kennung`" On=`"true`" Dock=`"m`" X=`"50`" Y=`"50`" /></MonitorDocks>"
Starten; Bild 'monitor-1-alle'; $stand = Get-Content (Join-Path $lokal 'Local.xml') -Raw; Write-Host ([regex]::Match($stand, '(?s)<MonitorDocks>.*</MonitorsSeen>').Value)
$echt = [regex]::Matches($stand, '<string>(.*?)</string>') | ForEach-Object { $_.Groups[1].Value }
if (@($echt).Count -ne [System.Windows.Forms.Screen]::AllScreens.Count -or $echt -notlike '*DISPLAY#*') { Mangel "Kennung des Monitors fehlt oder ist unbrauchbar: $echt" } else { Write-Host 'OK: Kennung des Monitors' }
if ([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora 2') -ne [IntPtr]::Zero) { Mangel 'Ein nie gesehener Monitor bringt ein zweites Dock.' }
Beenden
Lokal "<Monitors>Chosen</Monitors><MonitorDocks><MonitorDock Key=`"$echt`" On=`"true`" Dock=`"`" X=`"30`" Y=`"45`" /><MonitorDock Key=`"$kennung`" On=`"true`" Dock=`"m`" X=`"50`" Y=`"50`" /></MonitorDocks><MonitorsSeen><string>$echt</string><string>$kennung</string></MonitorsSeen>"
Starten; Bild 'monitor-2-gast'; InsLog 'monitor-2-gast'
$zwei = [Test.Maus]::FindWindow([NullString]::Value, 'GirAncora 2')
if ($zwei -eq [IntPtr]::Zero) { Mangel 'Das Dock des abgesteckten Monitors ist nicht auf dem Hauptmonitor.' } else {
    $r = [Test.Maus+RECT]::new(); [Test.Maus]::GetWindowRect($zwei, [ref]$r) | Out-Null; [Test.Maus]::SetCursorPos([int](($r.L + $r.R) / 2), [int](($r.T + $r.B) / 2)) | Out-Null; Start-Sleep 1
    Write-Host 'OK: Dock eines abgesteckten Monitors' }
$ui = Oberflaeche; $r = $ui.Current.BoundingRectangle; [Test.Maus]::SetCursorPos([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) | Out-Null; Start-Sleep 1
[Test.Maus]::mouse_event(8, 0, 0, 0, 0); [Test.Maus]::mouse_event(16, 0, 0, 0, 0); Start-Sleep 1; Bild 'monitor-3-menue'; [System.Windows.Forms.SendKeys]::SendWait('{HOME}{DOWN}{DOWN}{DOWN}{DOWN}{DOWN}{DOWN}{ENTER}'); Start-Sleep 3
$f = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'SettingsTitle'))
if ($f -eq [IntPtr]::Zero) { Bild 'monitor-4-fehlt'; InsLog 'monitor-4-fehlt'; Mangel 'Die Einstellungen gehen bei verteilten Docks nicht auf.' } else {
    Klick (Knopf ([Windows.Automation.AutomationElement]::FromHandle($f)) (Text 'de' 'PageLayout')); Pruefen 'monitor-4-einstellungen'; InsLog 'monitor-4-einstellungen'; Tippen '{ENTER}'; Start-Sleep 2
    $stand = Get-Content (Join-Path $lokal 'Local.xml') -Raw; if ($stand -notmatch '<Monitors>Chosen' -or $stand -notmatch 'Dock="m"') { Mangel 'Die Monitor-Einstellungen gehen beim Speichern verloren.' } else { Write-Host 'OK: Monitor-Einstellungen' } }
Beenden

# Docks teilen: speichern, prüfen, was drinsteht, und eine fremde Datei einfügen
function MenueMitte($tasten) { [Test.Maus]::SetCursorPos($mitteX, $mitteY) | Out-Null; Start-Sleep -Milliseconds 400; [Test.Maus]::mouse_event(8, 0, 0, 0, 0); [Test.Maus]::mouse_event(16, 0, 0, 0, 0); Start-Sleep 1; [System.Windows.Forms.SendKeys]::SendWait($tasten); Start-Sleep 3 }
Lokal ''; $unter = Join-Path $env:USERPROFILE 'Documents'; $geteilt = Join-Path $env:TEMP 'Mein Dock.girdock'; Remove-Item $geteilt -Force -ErrorAction Ignore
Set-Content $datei $agendadock.Replace('<DockItem Kind="System" Name="Lineal">', "<DockItem Kind=`"LiveFolder`" Name=`"Dokumente`"><Target>$unter</Target></DockItem><DockItem Kind=`"System`" Name=`"Lineal`">") -Encoding utf8
Starten; MenueMitte '{HOME}{DOWN}{DOWN}{RIGHT}'; Bild 'teilen-1-menue'; InsLog 'teilen-1-menue'; [System.Windows.Forms.SendKeys]::SendWait('{UP}{UP}{ENTER}'); Start-Sleep 4
Tippen ('^a' + ($geteilt -replace '([+^%~(){}\[\]])', '{$1}')); Tippen '{ENTER}'; Start-Sleep 3
if (-not (Test-Path $geteilt)) { Bild 'teilen-2-fehlt'; InsLog 'teilen-2-fehlt'; Mangel 'Das Dock ließ sich nicht als Datei speichern.' } else {
    $z = [IO.Compression.ZipFile]::OpenRead($geteilt); $inhalt = [IO.StreamReader]::new($z.GetEntry('Dock.xml').Open()).ReadToEnd(); $z.Dispose()
    if ($inhalt -match [regex]::Escape($env:USERNAME) -or $inhalt -notmatch '%USERPROFILE%') { Mangel "In der geteilten Datei steht der Benutzername: $inhalt" } else { Write-Host 'OK: Dock geteilt' }
    Get-Process explorer -ErrorAction Ignore | Where-Object MainWindowTitle | ForEach-Object { $_.CloseMainWindow() | Out-Null }; Start-Sleep 1
    MenueMitte '{HOME}{DOWN}{DOWN}{RIGHT}{UP}{ENTER}'; Start-Sleep 1; Tippen ('^a' + ($geteilt -replace '([+^%~(){}\[\]])', '{$1}')); Tippen '{ENTER}'; Start-Sleep 2
    $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'DockImport')); Bild 'teilen-3-einfuegen'; InsLog 'teilen-3-einfuegen'
    if ($h -eq [IntPtr]::Zero) { Mangel 'Die Übersicht vor dem Einfügen fehlt.' } else { Tippen '{ENTER}'; Start-Sleep 3
        if (([regex]::Matches((Get-Content $datei -Raw), 'Name="Dokumente"')).Count -ne 2) { Mangel 'Das eingefügte Dock fehlt in der Konfiguration.' } else { Write-Host 'OK: Dock eingefügt' } } }
Beenden

# Update per Klick: von dieser Testversion (0.0.0) auf das echte Release 1.18.0. Ein Build mit echter Version ist schon neuer und bietet es zu Recht nicht an.
$aelter = (Split-Path $Exe -Leaf) -match '0\.0\.0'; if (-not $aelter) { Write-Host 'Update per Klick: übersprungen, dieser Build ist neuer als 1.18.0' }
function Aktualisieren($exe) {
    Lokal "<CheckUpdates>true</CheckUpdates><LastCheck>$((Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ'))</LastCheck><LatestVersion>1.18.0</LatestVersion>"
    Set-Content $datei $agendadock -Encoding utf8
    $script:prozess = Start-Process $exe -PassThru; Start-Sleep 8; MenueMitte '{HOME}{ENTER}'
    $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'UpdateTitle')); if ($h -eq [IntPtr]::Zero) { Bild 'update-fehlt'; InsLog 'update-fehlt'; Mangel 'Das Update-Fenster geht nicht auf.'; return $false }
    Bild 'update-1-fenster'; InsLog 'update-1-fenster'; Klick (Knopf ([Windows.Automation.AutomationElement]::FromHandle($h)) (Text 'de' 'UpdateNow'))
    if (-not $prozess.WaitForExit(120000)) { Bild 'update-haengt'; InsLog 'update-haengt'; Mangel 'Das Update beendet die alte Version nicht.'; return $false }
    return $true
}
$tragbar = Join-Path $env:TEMP 'GirAncora portabel'; Remove-Item $tragbar -Recurse -Force -ErrorAction Ignore; New-Item -ItemType Directory $tragbar | Out-Null
$alteExe = Join-Path $tragbar (Split-Path $Exe -Leaf); Copy-Item $Exe $alteExe
if ($aelter -and (Aktualisieren $alteExe)) {
    foreach ($i in 1..20) { Start-Sleep 2; if (Get-Process 'GirAncora*' -ErrorAction Ignore) { break } }; Write-Host "  neue Version nach $($i * 2) s"; Start-Sleep 4; $neueExe = Join-Path $tragbar ((Split-Path $Exe -Leaf) -replace '0\.0\.0', '1.18.0'); Get-ChildItem $tragbar | ForEach-Object { Write-Host "  $($_.Name) $($_.VersionInfo.FileVersion)" }
    $laeuft = Get-Process | Where-Object Path -eq $neueExe
    if (-not (Test-Path $neueExe) -or (Get-Item $neueExe).VersionInfo.FileVersion -notlike '1.18.0*' -or -not $laeuft -or (Test-Path $alteExe)) { Get-Process 'GirAncora*' -ErrorAction Ignore | ForEach-Object { Write-Host "  läuft: $($_.Id) $($_.Path)" }; Get-WinEvent -LogName Application -MaxEvents 40 | Where-Object ProviderName -in '.NET Runtime', 'Application Error' | Select-Object -First 3 | ForEach-Object { Write-Host $_.Message }; Get-Content (Join-Path $lokal 'Fehler.log') -ErrorAction Ignore | Select-Object -Last 70 | Write-Host; Bild 'update-2-portabel'; InsLog 'update-2-portabel'; Mangel 'Das portable Update hat die EXE nicht ausgetauscht.' } else { Write-Host 'OK: Update portabel' }
    $laeuft | Stop-Process -Force; Start-Sleep 2 }
Beenden; Get-Process 'GirAncora*' -ErrorAction Ignore | Stop-Process -Force; Start-Sleep 1

# Tempo und Speicher, zum Vergleich auch die vorige Version und andere Einstellungen der Laufzeit
function Messen($name, $programm, $umgebung) {
    Lokal ''; Set-Content $datei $agendadock -Encoding utf8
    foreach ($e in $umgebung.Keys) { Set-Item "env:$e" $umgebung[$e] }
    $uhr = [Diagnostics.Stopwatch]::StartNew(); $script:prozess = Start-Process (Resolve-Path $programm) -PassThru
    foreach ($e in $umgebung.Keys) { Remove-Item "env:$e" }
    while ([Test.Maus]::SichtbareFenster($prozess.Id) -lt 1 -and $uhr.ElapsedMilliseconds -lt 30000) { Start-Sleep -Milliseconds 20 }
    $start = $uhr.ElapsedMilliseconds; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 12
    $prozess.Refresh(); $m1 = $prozess.PrivateMemorySize64 / 1MB; $g1 = [Test.Gdi]::GetGuiResources($prozess.Handle, 0); $c = $prozess.TotalProcessorTime; Start-Sleep 20; $prozess.Refresh(); $cpu = ($prozess.TotalProcessorTime - $c).TotalMilliseconds / 200
    foreach ($i in 1..15) { [Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x20)); Start-Sleep -Milliseconds 700 }; [Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x20)); Start-Sleep 2
    foreach ($i in 1..3) { Menue 3; Zu; Zu }; Start-Sleep 12
    $prozess.Refresh(); $m2 = $prozess.PrivateMemorySize64 / 1MB; $g2 = [Test.Gdi]::GetGuiResources($prozess.Handle, 0)
    Write-Host ("MESSUNG {0,-22} Start {1,5} ms | Speicher {2,4:N0} MB, nach Benutzung {3,4:N0} MB | GDI {4} -> {5} | Leerlauf {6:N2} % eines Kerns | Threads {7} | Handles {8}" -f $name, $start, $m1, $m2, $g1, $g2, $cpu, $prozess.Threads.Count, $prozess.HandleCount)
    if ($name -eq 'diese Version' -and $m2 -gt 100) { Mangel ('GirAncora braucht {0:N0} MB, vereinbart sind höchstens 100.' -f $m2) }
    Beenden; [pscustomobject]@{ Speicher = $m2; Leerlauf = $cpu; Gdi = $g2 - $g1 }
}
$jetzt = Messen 'diese Version' $Exe @{}
$protokoll = Get-Content (Join-Path $lokal 'Fehler.log') -Raw -ErrorAction Ignore; if ($protokoll) { Mangel "Im Fehlerprotokoll steht etwas: $protokoll" }
$inst = Join-Path $PWD 'publish/Installiert-x64/GirAncora.exe'; if (Test-Path $inst) { $env:GIRANCORA_STARTLOG = Join-Path $env:TEMP 'startzeiten.txt'; $m = Messen 'im Installer' $inst @{}; Write-Host "Startzeiten: $(Get-Content $env:GIRANCORA_STARTLOG -Raw -ErrorAction Ignore)"; $env:GIRANCORA_STARTLOG = $null; if ($m.Speicher -gt 60) { Mangel ('Die installierte Fassung braucht {0:N0} MB.' -f $m.Speicher) } }
if ($jetzt.Leerlauf -gt 3 -or $jetzt.Gdi -gt 60) { Mangel 'Zu viel Last im Leerlauf oder GDI-Objekte bleiben liegen.' }
if ($env:MESSREIHE) {
try {
    $alt = Join-Path $env:TEMP 'alt.exe'; Invoke-WebRequest 'https://github.com/itmkoeln/GirAncora-Releases/releases/download/v1.15.0/GirAncora-1.15.0-x64.exe' -OutFile $alt -TimeoutSec 120
    Messen '1.15.0' $alt @{} | Out-Null
} catch { Write-Host "Vergleich mit 1.15.0 nicht möglich: $_" }
Messen 'ohne parallelen GC' $Exe @{ DOTNET_gcConcurrent = '0' } | Out-Null
Messen 'sparsam 5' $Exe @{ DOTNET_gcConcurrent = '0'; DOTNET_GCConserveMemory = '5' } | Out-Null
Messen 'ohne PGO' $Exe @{ DOTNET_gcConcurrent = '0'; DOTNET_TieredPGO = '0' } | Out-Null
Messen 'alles' $Exe @{ DOTNET_gcConcurrent = '0'; DOTNET_TieredPGO = '0'; DOTNET_GCConserveMemory = '5'; DOTNET_GCgen0size = '400000' } | Out-Null
}

# Glas: was sich hinter dem Dock ändert, scheint unscharf durch, und das Dock bleibt auf Bildschirmfotos
function Farbe($x, $y) { $b = [System.Drawing.Bitmap]::new(1, 1); $g = [System.Drawing.Graphics]::FromImage($b); $g.CopyFromScreen($x, $y, 0, 0, $b.Size); $c = $b.GetPixel(0, 0); $g.Dispose(); $b.Dispose(); $c }
function Flaeche($farbe) { Start-Process powershell.exe -WindowStyle Hidden -PassThru -ArgumentList '-NoProfile', '-Command', "Add-Type -AssemblyName System.Windows.Forms; `$f = New-Object Windows.Forms.Form; `$f.StartPosition = 'Manual'; `$f.SetBounds(60, 20, 900, 680); `$f.BackColor = '$farbe'; `$f.Text = 'Flaeche'; `$f.Add_Shown({ `$f.Activate() }); `$f.ShowDialog()" }
Lokal ''
Set-Content $datei "<GirAncora><Settings><Revision>3</Revision><Design>Windows11</Design><Theme>Light</Theme><BackOpacity>40</BackOpacity></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$notiz</Children></Root></GirAncora>" -Encoding utf8
Starten; [Test.Maus]::SetCursorPos(5, 5) | Out-Null
$gruen = Flaeche 'Lime'; $h = WartenAuf 'Flaeche'; Start-Sleep 4; Bild 'glas-1-gruen'; $a = Farbe ($mitteX + 100) ($mitteY + 20)
Stop-Process $gruen -Force; Start-Sleep 2; $rot = Flaeche 'Red'; $h = WartenAuf 'Flaeche'; Start-Sleep 4; Bild 'glas-2-rot'; $b = Farbe ($mitteX + 100) ($mitteY + 20)
Stop-Process $rot -Force
Write-Host "Glas: vor Grün $a, vor Rot $b"
if ($a.G -le $a.R + 40 -or $b.R -le $b.G + 40) { InsLog 'glas-1-gruen'; InsLog 'glas-2-rot'; Mangel 'Das Glas zeigt nicht, was hinter dem Dock liegt.' }
if ($a.R -lt 60) { Mangel 'Die helle Tönung fehlt, das Dock ist auf dem Bildschirmfoto nicht zu sehen.' }

# Animation: drehen und die Zeichenzeit aus dem Fehlerbericht lesen
[Test.Maus]::SetCursorPos($mitteX + 100, $mitteY + 20) | Out-Null
foreach ($i in 1..12) { [Test.Maus]::mouse_event(0x800, 0, 0, -120, 0); Start-Sleep -Milliseconds 150 }
Start-Sleep 1; Menue 61
$bericht = [Test.Maus]::TextIn((Fenster (Text $windows 'ReportTitle'))); Zu
Write-Host ([regex]::Match($bericht, 'Frame: .*').Value)
Beenden

# Server: Haken und Kreuz, Wechsel bei Ausfall, offene Sitzung statt neuer, Eintragen über den Dialog, Galerie der Designs
$lauscher = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 8765); $lauscher.Start()
$attrappe = Join-Path $env:TEMP 'attrappe'; New-Item -ItemType Directory -Force $attrappe | Out-Null
Set-Content (Join-Path $attrappe 'm.cs') 'class M { static void Main() { var f = new System.Windows.Forms.Form { Text = "srvtest - Remotedesktopverbindung", Width = 420, Height = 200 }; System.Windows.Forms.Application.Run(f); } }'
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe "/out:$attrappe\mstsc.exe" (Join-Path $attrappe 'm.cs') | Write-Host
Lokal ''
$web = '<DockItem Kind="Shortcut" Name="Netz da" Check="127.0.0.1:8765"><Target>http://127.0.0.1:8765</Target></DockItem><DockItem Kind="Shortcut" Name="Netz weg" Check="127.0.0.1:9"><Target>http://127.0.0.1:9</Target></DockItem>'
Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$web<DockItem Kind=`"Shortcut`" Name=`"Sitzung`"><Target>%windir%\System32\mstsc.exe</Target><Arguments>/v:srvtest /f</Arguments></DockItem><DockItem Kind=`"Group`" Name=`"Alle`"><Children>$web</Children></DockItem></Children></Root></GirAncora>" -Encoding utf8
$sitzung = Start-Process "$attrappe\mstsc.exe" -PassThru; WartenAuf 'srvtest - Remotedesktopverbindung' | Out-Null
Starten; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 14; Pruefen 'server-1'; InsLog 'server-1'
$ui = [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora'))
$da = (Eintrag 'Netz da').Current.HelpText; $weg = (Eintrag 'Netz weg').Current.HelpText; Write-Host "Server: '$da' / '$weg'"
if ($da -ne (Text 'de' 'ServerUp') -or $weg -ne (Text 'de' 'ServerDown')) { Mangel 'Die Erreichbarkeit der Server stimmt nicht.' } else { Write-Host 'OK: Server erreichbar oder nicht' }
$lauscher.Stop(); foreach ($i in 1..50) { Start-Sleep 1; if ((Eintrag 'Netz da').Current.HelpText -eq (Text 'de' 'ServerDown')) { break } }
if ((Eintrag 'Netz da').Current.HelpText -ne (Text 'de' 'ServerDown')) { Mangel 'Ein ausgefallener Server wird nicht gemeldet.' } else { Write-Host "OK: Ausfall nach $i s" }
$vorher = @(Get-Process mstsc -ErrorAction Ignore).Count; Klick (Eintrag 'Sitzung'); Start-Sleep 2; $nachher = @(Get-Process mstsc -ErrorAction Ignore).Count; Write-Host "Sitzung: $vorher, danach $nachher, vorn $(Vorn) von $($sitzung.Id)"
if ($nachher -ne $vorher -or (Vorn) -ne $sitzung.Id) { Bild 'server-2-sitzung'; InsLog 'server-2-sitzung'; Mangel 'Die offene Remotedesktop-Sitzung wird nicht nach vorn geholt.' } else { Write-Host 'OK: offene Sitzung' }
Get-Process mstsc -ErrorAction Ignore | Stop-Process -Force
# Server-Ansicht, beschädigte Einstellungen, Funktion abgeschaltet, Hinweise auf fremde Server im Import
Beenden; Lokal '<WatchServers>true</WatchServers>'
$lauscher = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 8765); $lauscher.Start()
$kunde = '<DockItem Kind="Shortcut" Name="Alpha" Check="127.0.0.1:8765" Site="Hamburg" Note="Ansprechpartner Peters"><Target>http://127.0.0.1:8765</Target></DockItem><DockItem Kind="Shortcut" Name="Beta" Check="127.0.0.1:9" Site="Hamburg"><Target>http://127.0.0.1:9</Target></DockItem><DockItem Kind="Shortcut" Name="Gamma" Check="127.0.0.1:8765"><Target>http://127.0.0.1:8765/g</Target></DockItem>'
Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children><DockItem Kind=`"System`" Name=`"Server-Ansicht`"><Target>ServerView</Target></DockItem>$kunde<DockItem Kind=`"Shortcut`" Name=`"Rechner`"><Target>C:\Windows\System32\calc.exe</Target></DockItem></Children></Root></GirAncora>" -Encoding utf8
Starten; $ui = Oberflaeche; Druecken 'Server-Ansicht'; Start-Sleep 14
$h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'ServerView'))
if ($h -eq [IntPtr]::Zero) { Mangel 'Die Server-Ansicht geht nicht auf.' } else {
    Pruefen 'server-5-ansicht'; InsLog 'server-5-ansicht'
    $zeilen = @([Windows.Automation.AutomationElement]::FromHandle($h).FindAll('Descendants', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Button)) | ForEach-Object { $_.Current.Name })
    Write-Host "Server-Ansicht: $($zeilen -join ' | ')"
    if (-not ($zeilen -match "^Alpha, $([regex]::Escape((Text 'de' 'ServerUp'))), .* ms") -or -not ($zeilen -match "^Beta, $([regex]::Escape((Text 'de' 'ServerDown')))")) { Mangel 'Die Server-Ansicht zeigt den falschen Stand.' } else { Write-Host 'OK: Server-Ansicht' }
    if (-not ($zeilen -match 'Alle verbinden Hamburg')) { Mangel 'Die Gruppe in der Server-Ansicht fehlt.' }
    [Test.Maus]::SendMessage($h, 0x10, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null
}
Start-Process $prozess.Path -ArgumentList '--quit' -Wait; if (-not $prozess.WaitForExit(15000)) { Mangel 'GirAncora beendet sich nicht auf --quit.'; Beenden }
$verlauf = Join-Path $lokal 'Server.txt'
if (-not (Test-Path $verlauf) -or (Get-Content $verlauf -Raw) -notmatch "S\t127\.0\.0\.1:9\t[1-9]") { Mangel 'Der Verlauf der Server wurde nicht gespeichert.' } else { Write-Host 'OK: Verlauf gespeichert' }
$oertlich = Join-Path $lokal 'Local.xml'; Lokal '<ActiveDock>merker</ActiveDock>'; Copy-Item $oertlich "$oertlich.bak" -Force; Set-Content $oertlich '<LocalState><Setup' -Encoding utf8
$xml = (Get-Content $datei -Raw) -replace '<Language>de</Language>', '<Language>de</Language><FeaturesOff>Servers</FeaturesOff>'; Set-Content $datei $xml -Encoding utf8
Starten; $ui = Oberflaeche; $namen = Namen; Write-Host "Ohne Server: $($namen -join ' | ')"; Bild 'server-6-aus'
if (-not (Test-Path "$oertlich.defekt") -or (Get-Content $oertlich -Raw) -match '<Setup$') { Mangel 'Eine beschädigte Local.xml wird nicht aus der Sicherung wiederhergestellt.' } else { Write-Host 'OK: Local.xml aus der Sicherung' }
if (($namen -match 'Alpha|Beta|Gamma|Server-Ansicht') -or -not ($namen -match 'Rechner')) { Mangel 'Abgeschaltete Server stehen noch im Dock.' } else { Write-Host 'OK: Server abgeschaltet' }
Remove-Item "$oertlich.bak", "$oertlich.defekt", $verlauf -Force -ErrorAction Ignore; $lauscher.Stop(); Beenden; Lokal ''; Set-Content $datei ($xml -replace '<FeaturesOff>.*?</FeaturesOff>', '') -Encoding utf8; Starten
MenueMitte '{HOME}{RIGHT}{DOWN}{DOWN}{DOWN}{DOWN}{ENTER}'; $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'ServerTitle'))
if ($h -eq [IntPtr]::Zero) { Bild 'server-3-dialog'; InsLog 'server-3-dialog'; Mangel 'Der Dialog für Server geht nicht auf.'; Zu } else {
    Tippen 'srv77:3390'; Pruefen 'server-3-dialog'; InsLog 'server-3-dialog'; Tippen '{ENTER}'; Start-Sleep 2
    if ((Get-Content $datei -Raw) -notmatch 'Name="srv77" Check="srv77:3390"') { Bild 'server-4'; InsLog 'server-4'; Mangel 'Der neue Server wurde nicht gespeichert.' } else { Write-Host 'OK: Server eingetragen' }
}
Menue 5; $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'SettingsTitle'))
if ($h -ne [IntPtr]::Zero) {
    Klick (Knopf ([Windows.Automation.AutomationElement]::FromHandle($h)) 'Standard'); $g = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'GalleryTitle'))
    if ($g -eq [IntPtr]::Zero) { Bild 'galerie-1'; InsLog 'galerie-1'; Mangel 'Die Galerie geht nicht auf.' } else {
        $kachel = Knopf ([Windows.Automation.AutomationElement]::FromHandle($g)) 'BeOS'; $kachel.SetFocus(); Start-Sleep 1; Klick $kachel; Pruefen 'galerie-1'; InsLog 'galerie-1'; Tippen '{ENTER}'
        Klick (Knopf ([Windows.Automation.AutomationElement]::FromHandle($h)) 'OK'); Start-Sleep 1
        if ((Get-Content $datei -Raw) -notmatch '<Design>BeOS</Design>') { Bild 'galerie-2'; InsLog 'galerie-2'; Mangel 'Das Design aus der Galerie wird nicht übernommen.' } else { Write-Host 'OK: Galerie' }
    }
} else { Mangel 'Die Einstellungen gehen nicht auf (Galerie).' }
Beenden

# Eigenes Design: anlegen auf Grundlage von BeOS, speichern, nach dem Neustart noch da; Form der Symbole
Starten; Menue 5; $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'SettingsTitle')); $einst = [Windows.Automation.AutomationElement]::FromHandle($h)
Klick (Knopf $einst 'BeOS'); $g = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'GalleryTitle')); $gal = [Windows.Automation.AutomationElement]::FromHandle($g)
Klick (Knopf $gal (Text 'de' 'OwnDesignNew')); $e = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'OwnDesignTitle'))
if ($e -eq [IntPtr]::Zero) { Bild 'eigen-1'; InsLog 'eigen-1'; Mangel 'Der Editor für eigene Designs geht nicht auf.' } else {
    Tippen '^a'; Tippen 'Werft'; $ed = [Windows.Automation.AutomationElement]::FromHandle($e)
    Klick (Knopf $ed (Text 'de' 'OwnDesignBaseEdge')); Pruefen 'eigen-1'; InsLog 'eigen-1'
    Klick (Knopf $ed 'OK'); Start-Sleep 1; Pruefen 'eigen-2'; InsLog 'eigen-2'; Klick (Knopf $gal 'OK'); Klick (Knopf $einst 'OK'); Start-Sleep 1
    $x = ([xml](Get-Content $datei -Raw)).GirAncora.Settings; $o = @($x.OwnDesigns.OwnDesign)[0]
    if ($x.Design -ne 'BeOS' -or $x.OwnDesign -ne $o.Id -or $o.Name -ne 'Werft' -or $o.BaseEdge -ne 'false') { Mangel "Das eigene Design wird nicht gespeichert: $($x.Design) $($x.OwnDesign) $($o.OuterXml)" } else { Write-Host 'OK: eigenes Design' }
    Beenden; $rohtext = (Get-Content $datei -Raw) -replace 'Name="Werft"', 'Name="Werft" Icons="Circle"' -replace 'Back="\d+"', 'Back="6684672"'; Set-Content $datei $rohtext -Encoding utf8
    Starten; Pruefen 'eigen-3'; InsLog 'eigen-3'
}
Beenden; Set-Content $datei ((Get-Content $datei -Raw) -replace '(?s)<OwnDesigns>.*?</OwnDesigns>', '' -replace '<OwnDesign>\d+</OwnDesign>', '') -Encoding utf8

# Anzeigen: Auslastung, Weltuhr, Nicht stören, Pomodoro, Abdunkeln, Helligkeit
Lokal ''
$anzeigen = (('Auslastung', 'Load'), ('Akkus', 'Batteries'), ('Weltuhr', 'WorldClock'), ('Ruhe', 'Quiet'), ('Tomate', 'Pomodoro'), ('Tauschen', 'SwapWindows'), ('Dunkel', 'DimOthers'), ('Hell', 'Brightness') | ForEach-Object { "<DockItem Kind=`"System`" Name=`"$($_[0])`"><Target>$($_[1])</Target></DockItem>" }) -join ''
Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language><PomoWork>1</PomoWork><Clocks><ClockPlace Name=`"New York`" Zone=`"Eastern Standard Time`" /><ClockPlace Name=`"Tokio`" Zone=`"Tokyo Standard Time`" /></Clocks></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$anzeigen</Children></Root></GirAncora>" -Encoding utf8
Starten; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 7; $ui = [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora'))
Pruefen 'anzeige-1'; InsLog 'anzeige-1'
$last = (Eintrag 'Auslastung').Current.HelpText; $uhr = (Eintrag 'Weltuhr').Current.HelpText; Write-Host "Auslastung: $last | Weltuhr: $uhr | Akkus: $((Eintrag 'Akkus').Current.HelpText)"
if ($last -notmatch 'Prozessor \d+ %.*Speicher \d+ %') { Mangel "Die Auslastung wird nicht gemessen: $last" } else { Write-Host 'OK: Auslastung' }
$ny = [TimeZoneInfo]::ConvertTimeBySystemTimeZoneId([DateTime]::UtcNow, 'UTC', 'Eastern Standard Time'); $tokio = [TimeZoneInfo]::ConvertTimeBySystemTimeZoneId([DateTime]::UtcNow, 'UTC', 'Tokyo Standard Time')
if ($uhr -notmatch "New York  $($ny.ToString('HH:'))" -or $uhr -notmatch "Tokio  $($tokio.ToString('HH:'))") { Mangel "Die Weltuhr geht falsch: $uhr" } else { Write-Host 'OK: Weltuhr' }
[Test.Maus]::SetCursorPos([int]((Eintrag 'Weltuhr').Current.BoundingRectangle.X + 25), [int]((Eintrag 'Weltuhr').Current.BoundingRectangle.Y + 25)) | Out-Null; Start-Sleep 2; Bild 'anzeige-2'; InsLog 'anzeige-2'
foreach ($p in ('Auslastung', 'LoadTitle', 'anzeige-3'), ('Akkus', 'Batteries', 'anzeige-4'), ('Weltuhr', 'WorldClock', 'anzeige-5'), ('Hell', 'Brightness', 'anzeige-6')) {
    Klick (Eintrag $p[0]); Start-Sleep 6; $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' $p[1]))
    if ($h -eq [IntPtr]::Zero) { Bild $p[2]; InsLog $p[2]; Mangel "Das Fenster zu $($p[0]) geht nicht auf." } else { Pruefen $p[2]; InsLog $p[2]; [Test.Maus]::SendMessage($h, 0x10, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null; Start-Sleep 1 }
}
Klick (Eintrag 'Ruhe'); Start-Sleep 1; Tippen '{DOWN}{DOWN}{ENTER}'; $ruhe = (Eintrag 'Ruhe').Current.HelpText
if ($ruhe -notmatch 'bis \d') { Bild 'anzeige-7'; InsLog 'anzeige-7'; Mangel "Nicht stören geht nicht an: $ruhe" } else { Write-Host "OK: $ruhe" }
Klick (Eintrag 'Ruhe'); Start-Sleep 1; if ((Eintrag 'Ruhe').Current.HelpText -notmatch 'aus$') { Mangel 'Nicht stören geht nicht aus.' }
Klick (Eintrag 'Tomate'); Start-Sleep 2; $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'Pomodoro')); $f = [Windows.Automation.AutomationElement]::FromHandle($h)
Klick (Knopf $f (Text 'de' 'PomoStart')); Start-Sleep 3; Pruefen 'anzeige-8'; InsLog 'anzeige-8'
foreach ($i in 1..75) { Start-Sleep 1; if ((Eintrag 'Tomate').Current.HelpText -match 'Kurze Pause') { break } }
if ((Eintrag 'Tomate').Current.HelpText -notmatch 'Kurze Pause') { Mangel "Pomodoro wechselt nicht in die Pause: $((Eintrag 'Tomate').Current.HelpText)" } else { Write-Host "OK: Pomodoro, Pause nach $i s" }
Bild 'anzeige-9'; InsLog 'anzeige-9'; Beenden

# Stimmung: Nachtdesign, Schmuck, Hintergrundbild je Monitor
$bilder = Join-Path $env:TEMP 'bilder'; New-Item -ItemType Directory -Force $bilder | Out-Null
foreach ($b in ('tag', 'Goldenrod'), ('nacht', 'MidnightBlue')) { $m = [System.Drawing.Bitmap]::new(400, 300); $g = [System.Drawing.Graphics]::FromImage($m); $g.Clear([System.Drawing.Color]::FromName($b[1])); $g.Dispose(); $m.Save("$bilder\$($b[0]).png"); $m.Dispose() }
$schluessel = [Test.Maus]::Monitorkennung([System.Windows.Forms.Screen]::PrimaryScreen.DeviceName)
Lokal "<WallpaperOn>true</WallpaperOn><Wallpapers><MonitorWallpaper Key=`"$([Security.SecurityElement]::Escape($schluessel))`"><Day>$bilder\tag.png</Day><Night>$bilder\nacht.png</Night></MonitorWallpaper></Wallpapers>"
Remove-Item (Join-Path $lokal 'Fehler.log') -ErrorAction Ignore
$jetzt = (Get-Date).AddHours(-1).ToString('HH:mm') + '-' + (Get-Date).AddHours(2).ToString('HH:mm')
Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language><NightTime>$jetzt</NightTime><NightSwitch>true</NightSwitch><Seasons>true</Seasons><SeasonStrength>3</SeasonStrength><Sounds>true</Sounds></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children><DockItem Kind=`"Shortcut`" Name=`"Rechner`"><Target>C:\Windows\System32\calc.exe</Target></DockItem></Children></Root></GirAncora>" -Encoding utf8
Starten; Start-Sleep 5; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 2; Pruefen 'stimmung-1'; InsLog 'stimmung-1'
$bild = (Get-ItemProperty 'HKCU:\Control Panel\Desktop').WallPaper; Write-Host "Hintergrundbild: $bild ($schluessel)"; Get-Content (Join-Path $lokal 'Fehler.log') -ErrorAction Ignore | Select-Object -Last 6 | Write-Host
$b = [System.Drawing.Bitmap]::new(1, 1); $g = [System.Drawing.Graphics]::FromImage($b); $g.CopyFromScreen($mitteX, ($mitteY - 78), 0, 0, $b.Size); $c = $b.GetPixel(0, 0); $g.Dispose(); $b.Dispose(); Write-Host "Nachts: $($c.R) $($c.G) $($c.B)"
Menue 4; $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'SettingsTitle')); if ($h -ne [IntPtr]::Zero) { Klick (Knopf ([Windows.Automation.AutomationElement]::FromHandle($h)) (Text 'de' 'PageLook')); Pruefen 'stimmung-2'; InsLog 'stimmung-2'; Zu } else { Mangel 'Die Einstellungen gehen nicht auf (Stimmung).' }
if (-not $schluessel) { Write-Host '::warning::Der Bildschirm hat hier keine Kennung, Hintergrundbild ungeprüft.' } elseif ($bild -notmatch 'nacht\.png|TranscodedWallpaper') { Mangel "Das Hintergrundbild für die Nacht wird nicht gesetzt: $bild" } else { Write-Host 'OK: Hintergrundbild' }
Beenden

# Verlauf: Eintrag entfernen und mit eigenem Symbol zurückholen
Lokal ''; Remove-Item (Join-Path $lokal 'Verlauf') -Recurse -Force -ErrorAction Ignore
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="Shortcut" Name="Rechner"><Target>C:\Windows\System32\calc.exe</Target></DockItem><DockItem Kind="Shortcut" Name="Editor"><Target>C:\Windows\System32\notepad.exe</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; Start-Sleep 2; $ui = [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora'))
$r = (Eintrag 'Editor').Current.BoundingRectangle; [Test.Maus]::SetCursorPos([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) | Out-Null; Start-Sleep 1; [Test.Maus]::mouse_event(8, 0, 0, 0, 0); [Test.Maus]::mouse_event(16, 0, 0, 0, 0); Start-Sleep 1; Tippen '{UP}{ENTER}'; Start-Sleep 1; Bild 'verlauf-1'; InsLog 'verlauf-1'
$h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'ActionRemove')); if ($h -ne [IntPtr]::Zero) { Klick (Knopf ([Windows.Automation.AutomationElement]::FromHandle($h)) (Text 'de' 'Yes')) }; Start-Sleep 3
if ((Get-Content $datei -Raw) -match 'notepad') { Mangel 'Der Eintrag wurde nicht entfernt (Verlauf).' }
MenueMitte '{HOME}{DOWN}{DOWN}{DOWN}{DOWN}{DOWN}{DOWN}{DOWN}{ENTER}'; Start-Sleep 1; $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'HistoryTitle'))
if ($h -eq [IntPtr]::Zero) { Bild 'verlauf-2'; InsLog 'verlauf-2'; Mangel 'Der Verlauf geht nicht auf.'; Zu; Zu } else {
    Pruefen 'verlauf-2'; InsLog 'verlauf-2'; Klick (Knopf ([Windows.Automation.AutomationElement]::FromHandle($h)) (Text 'de' 'HistoryRestore')); Start-Sleep 3
    if ((Get-Content $datei -Raw) -notmatch 'notepad') { Mangel 'Der Verlauf holt den Eintrag nicht zurück.' } else { Write-Host 'OK: Verlauf' }
    Write-Host "Verlauf: $((([xml](Get-Content (Join-Path $lokal 'Verlauf\Verlauf.xml') -Raw)).ArrayOfHistoryEntry.HistoryEntry.Text) -join ' | ')"
}
Beenden

# Dateien: Ablagefach, Downloads, Drucker, Speicherfresser, Symbole nur bei Bedarf
$fach = Join-Path $env:TEMP 'fach'; New-Item -ItemType Directory -Force "$fach\unter" | Out-Null; Set-Content "$fach\Angebot.txt" 'a'; [IO.File]::WriteAllBytes("$fach\unter\gross.bin", [byte[]]::new(3MB))
$laden = Join-Path $env:USERPROFILE 'Downloads'; New-Item -ItemType Directory -Force $laden | Out-Null; Set-Content "$laden\alt.txt" 'a'; (Get-Item "$laden\alt.txt").LastWriteTime = (Get-Date).AddDays(-3); (Get-Item "$laden\alt.txt").CreationTime = (Get-Date).AddDays(-3); Set-Content "$laden\neu.txt" 'a'; Set-Content "$laden\halb.crdownload" 'a'
Lokal "<Shelf><ShelfEntry Path=`"$fach\Angebot.txt`" Added=`"$([DateTime]::UtcNow.ToString('s'))Z`" /><ShelfEntry Path=`"$fach\weg.txt`" Added=`"$([DateTime]::UtcNow.ToString('s'))Z`" /></Shelf>"
Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children><DockItem Kind=`"System`" Name=`"Ablagefach`"><Target>Shelf</Target></DockItem><DockItem Kind=`"System`" Name=`"Downloads`"><Target>Downloads</Target></DockItem><DockItem Kind=`"System`" Name=`"Drucker`"><Target>Printer</Target></DockItem><DockItem Kind=`"LiveFolder`" Name=`"Fachordner`"><Target>$fach</Target></DockItem><DockItem Kind=`"Shortcut`" Name=`"Nie`"><Target>C:\Windows\System32\calc.exe</Target><Rules><DockRule Kind=`"Monitors`" Value=`"9`" /></Rules></DockItem><DockItem Kind=`"Shortcut`" Name=`"Immer`"><Target>C:\Windows\System32\calc.exe</Target><Rules><DockRule Kind=`"Monitors`" Value=`"9`" Not=`"true`" /></Rules></DockItem></Children></Root></GirAncora>" -Encoding utf8
function Hier { $u = [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora')); $script:ui = $u; @($u.FindAll('Children', [Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $_.Current.Name }) }
Starten; Start-Sleep 3; $n = Hier; Write-Host "Dateien: $($n -join ' | ')"; Pruefen 'dateien-2-dock'; InsLog 'dateien-2-dock'
if ($n -contains 'Nie' -or $n -notcontains 'Immer') { Mangel 'Die Bedingung am Symbol wirkt nicht.' } else { Write-Host 'OK: Symbol nur bei Bedarf' }
Klick (Eintrag 'Ablagefach'); Start-Sleep 1; $n = Hier; if ($n -notcontains 'Angebot.txt' -or $n -contains 'weg.txt') { Bild 'dateien-3-fach'; InsLog 'dateien-3-fach'; Mangel "Das Ablagefach zeigt das Falsche: $($n -join ' | ')" } else { Write-Host 'OK: Ablagefach' }
Klick (Knopf $ui $n[0]); Start-Sleep 2; $n = Hier; if ($n -contains 'Downloads') { Klick (Eintrag 'Downloads'); Start-Sleep 2; $n = Hier }; Bild 'dateien-4-downloads'; InsLog 'dateien-4-downloads'
if (($n -notcontains 'neu.txt') -or ($n -contains 'halb.crdownload') -or ([array]::IndexOf($n, 'neu.txt') -gt [array]::IndexOf($n, 'alt.txt'))) { Mangel "Downloads stimmt nicht: $($n -join ' | ')" } else { Write-Host 'OK: Downloads' }
Beenden; Starten; Start-Sleep 2; Hier | Out-Null; $r = (Eintrag 'Fachordner').Current.BoundingRectangle
[Test.Maus]::SetCursorPos([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) | Out-Null; Start-Sleep 1; [Test.Maus]::mouse_event(8, 0, 0, 0, 0); [Test.Maus]::mouse_event(16, 0, 0, 0, 0); Start-Sleep 1; Tippen '{HOME}{DOWN}{DOWN}{ENTER}'; Start-Sleep 3
$h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'SpaceTitle')); if ($h -eq [IntPtr]::Zero) { Bild 'dateien-5-platz'; InsLog 'dateien-5-platz'; Mangel 'Der Speicherfresser geht nicht auf.' } else {
    Pruefen 'dateien-5-platz'; InsLog 'dateien-5-platz'; $zeilen = @([Windows.Automation.AutomationElement]::FromHandle($h).FindAll('Descendants', [Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $_.Current.Name }); if (-not ($zeilen -match '^unter, 3')) { Mangel "Der Speicherfresser rechnet falsch: $($zeilen -join ' | ')" } else { Write-Host 'OK: Speicherfresser' } }
Beenden

# Erinnerungen: Feiertage, Ferien (Hamburg, live), Geburtstag, Countdown, Unwetter (live)
$morgen = (Get-Date).Date.AddDays(1)
Lokal '<WeatherOn>true</WeatherOn><Place Name="Hamburg" Lat="53.55" Lon="9.99" /><StormsOn>true</StormsOn>'
Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language><AgendaRing>false</AgendaRing><CalendarDays>7</CalendarDays><StormLevel>1</StormLevel><HolidayState>HH</HolidayState><SchoolBreaks>true</SchoolBreaks><Birthdays><Birthday Name=`"Anna Beispiel`" Day=`"$($morgen.Day)`" Month=`"$($morgen.Month)`" Year=`"$($morgen.Year - 40)`" /></Birthdays></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children><DockItem Kind=`"System`" Name=`"Kalender`"><Target>Calendar</Target></DockItem><DockItem Kind=`"System`" Name=`"Wetter`"><Target>Weather</Target></DockItem><DockItem Kind=`"System`" Name=`"Urlaub`"><Target>Countdown:$($morgen.AddDays(9).ToString('yyyy-MM-dd'))</Target></DockItem></Children></Root></GirAncora>" -Encoding utf8
Starten; Start-Sleep 25; $n = Hier; Pruefen 'erinnern-1'; InsLog 'erinnern-1'
$c = (Eintrag 'Urlaub').Current.HelpText; if ($c -notmatch 'in 10 Tagen') { Mangel "Der Countdown zählt falsch: $c" } else { Write-Host 'OK: Countdown' }
Klick (Eintrag 'Kalender'); Start-Sleep 3; $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'HelperCalendar')); Bild 'erinnern-2'; InsLog 'erinnern-2'
$t = if ($h -ne [IntPtr]::Zero) { @([Windows.Automation.AutomationElement]::FromHandle($h).FindAll('Descendants', [Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $_.Current.Name }) -join ' | ' } else { '' }; Write-Host "Kalender: $t"
if ($t -notmatch 'Anna Beispiel wird 40') { Mangel 'Der Geburtstag fehlt im Kalender.' } else { Write-Host 'OK: Geburtstag' }
if ($h -ne [IntPtr]::Zero) { [Test.Maus]::SendMessage($h, 0x10, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null }
Menue 5; $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'SettingsTitle')); if ($h -ne [IntPtr]::Zero) { Klick (Knopf ([Windows.Automation.AutomationElement]::FromHandle($h)) (Text 'de' 'PageAgenda')); Pruefen 'erinnern-3'; InsLog 'erinnern-3'; Zu }
Beenden; $l = ([xml](Get-Content (Join-Path $lokal 'Local.xml') -Raw)).LocalState; $f = @($l.Breaks.SchoolBreak); Write-Host "Ferien $($l.BreaksFor): $(($f | ForEach-Object { "$($_.Name) $($_.From.Substring(0, 10))" }) -join ', ')"
if ($f.Count -eq 0) { Write-Host '::warning::Die Ferienquelle hat nicht geantwortet, Schulferien ungeprüft.' } elseif ($f.Count -lt 3 -or $l.BreaksFor -ne 'HH') { Mangel 'Die Schulferien für Hamburg stimmen nicht.' } else { Write-Host 'OK: Schulferien' }
try {
    $dwd = 'https://maps.dwd.de/geoserver/dwd/ows?service=WFS&version=2.0.0&request=GetFeature&typeName=dwd:Warnungen_Gemeinden&outputFormat=application/json&count=60&CQL_FILTER='
    $a = Invoke-WebRequest ($dwd + [Uri]::EscapeDataString('INTERSECTS(THE_GEOM, POINT(9.99 53.55))')) -TimeoutSec 25; $j = $a.Content | ConvertFrom-Json; Write-Host "DWD Hamburg: $($a.StatusCode), $(@($j.features).Count) Warnungen"
    $b = (Invoke-WebRequest ($dwd -replace 'count=60&CQL_FILTER=', 'count=1') -TimeoutSec 25).Content | ConvertFrom-Json; if (@($b.features).Count) { $e = $b.features[0].properties; Write-Host "DWD Felder: $(($e.PSObject.Properties | ForEach-Object { "$($_.Name)=$("$($_.Value)" -replace '\s+', ' ')".Substring(0, [Math]::Min(70, "$($_.Name)=$("$($_.Value)" -replace '\s+', ' ')".Length)) }) -join '; ')"
        foreach ($f in 'EVENT', 'SEVERITY', 'ONSET', 'EXPIRES', 'DESCRIPTION') { if ($e.PSObject.Properties.Name -notcontains $f) { Mangel "Der DWD liefert das Feld $f nicht." } } } else { Write-Host '::warning::Der DWD hat gerade keine einzige Warnung, Felder ungeprüft.' }
} catch { Write-Host "::warning::Der DWD antwortet nicht: $($_.Exception.Message)" }

# Formen: Cover Flow mit Rad und Klick, Halbkreis mit Symbolpaket und bewegtem Hintergrund
$zeug = (('Rechner|calc.exe', 'Dienste|services.msc', 'Editor|notepad.exe', 'Konsole|cmd.exe', 'Eigenes|mmc.exe') | ForEach-Object { $a = $_ -split '\|'; "<DockItem Kind=`"Shortcut`" Name=`"$($a[0])`"><Target>C:\Windows\System32\$($a[1])</Target></DockItem>" }) -join ''
function Form($einstellung) { Lokal ''; Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language>$einstellung</Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$zeug</Children></Root></GirAncora>" -Encoding utf8; Starten; Start-Sleep 3; Hier | Out-Null }
Get-Process notepad -ErrorAction Ignore | Stop-Process -Force
Form '<Shape>CoverFlow</Shape>'; $r = (Eintrag 'Editor').Current.BoundingRectangle; [Test.Maus]::SetCursorPos([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) | Out-Null; Start-Sleep 1; Pruefen 'form-1-cover'; InsLog 'form-1-cover'
[Test.Maus]::mouse_event(0x800, 0, 0, -120, 0); Start-Sleep 2; Hier | Out-Null; $n = (Eintrag 'Konsole').Current.BoundingRectangle; if ([math]::Abs($n.X + $n.Width / 2 - $r.X - $r.Width / 2) -gt 12) { Mangel 'Das Rad blättert im Cover Flow nicht.' } else { Write-Host 'OK: Cover Flow blättert' }
[Test.Maus]::mouse_event(0x800, 0, 0, 120, 0); Start-Sleep 2; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 4
if (-not (Get-Process notepad -ErrorAction Ignore)) { Bild 'form-2-klick'; InsLog 'form-2-klick'; Mangel 'Ein Klick auf das vordere Cover startet nicht.' } else { Write-Host 'OK: Cover Flow startet'; Get-Process notepad | Stop-Process -Force }
Beenden
foreach ($f in @('Up', 'Lines', 'Waves', 'Dark'), @('Right', 'Flat', 'Stars', 'Light'), @('Left', 'Glass', 'NeonGrid', 'Dark'), @('Down', 'Pixel', 'Gradient', 'Light')) {
    Form "<Shape>Half</Shape><HalfSide>$($f[0])</HalfSide><IconPack>$($f[1])</IconPack><LiveBack>$($f[2])</LiveBack><Theme>$($f[3])</Theme>"
    [Test.Maus]::mouse_event(1, 1, 1, 0, 0); $p = $script:prozess; $p.Refresh(); $vorher = $p.TotalProcessorTime.TotalSeconds; Start-Sleep 5; $p.Refresh()
    Write-Host ("Bewegter Hintergrund {0}: {1:0.0} % eines Kerns, {2:0} MB" -f $f[2], (($p.TotalProcessorTime.TotalSeconds - $vorher) * 20), ($p.PrivateMemorySize64 / 1MB)); Pruefen "form-3-$($f[0])"; InsLog "form-3-$($f[0])"; Beenden
}

# Symbole im Stil des Systems: je Stil ein Bild, Programme, Ordner und Dateien ersetzt
foreach ($d in 'Win1', 'Win31', 'Win95', 'Win2000', 'Luna', 'Phone8', 'System7', 'Platinum', 'Aqua', 'NextStep', 'BeOS', 'OS2', 'Amiga', 'Synthwave', 'Liquid') {
    Form "<Design>$d</Design><IconPack>System</IconPack><SystemIcons>Auto</SystemIcons>"; Pruefen "stil-$d"; InsLog "stil-$d"; Beenden
}

# Neue Designs samt Fenster und Menü; danach mit modernen Fenstern
foreach ($d in 'Win95', 'Win2000', 'System7', 'Plasma', 'Cde', 'Wood', 'Steampunk', 'Tube', 'Carnival') {
    Form "<Design>$d</Design><IconPack>System</IconPack>"; Pruefen "look-$d"; Menue 5; Start-Sleep 2; Pruefen "look-$d-fenster"; InsLog "look-$d-fenster"; Beenden
}
Form '<Design>Win95</Design><PlainWindows>true</PlainWindows>'; Menue 5; Start-Sleep 2; Pruefen 'look-modern'; InsLog 'look-modern'; Beenden

# Startbild, Überblenden und Bewegung unter dem Zeiger
Form '<Design>Steampunk</Design><Splash>true</Splash><StartSound>true</StartSound><DesignFade>true</DesignFade><HoverMotion>Turn</HoverMotion>'; Start-Sleep 3; Hier | Out-Null; Pruefen 'start-1-nach-bild'; InsLog 'start-1-nach-bild'
[Test.Maus]::SetCursorPos($mitteX, $mitteY - 100) | Out-Null; Start-Sleep -Milliseconds 250; Pruefen 'start-2-bewegung'; InsLog 'start-2-bewegung'; Beenden

# Neue Animationen: öffnen, klicken, Dock wechseln, schließen
foreach ($a in 'Spiral', 'Cards', 'Iris') { Form "<Opening>$a</Opening><Closing>Vortex</Closing><ClickStyle>Sparks</ClickStyle><DockTurn>Cube</DockTurn>"; Hier | Out-Null; Start-Sleep 1; Pruefen "oeffnen-$a"; InsLog "oeffnen-$a"; Beenden }
Form '<Design>Tube</Design><Opening>Design</Opening><Closing>Fall</Closing><ClickStyle>Snap</ClickStyle><DockTurn>Flip</DockTurn>'; Hier | Out-Null; Pruefen 'oeffnen-roehre'; InsLog 'oeffnen-roehre'; Beenden

# Bildschirmfoto: Bereich, Vorschau, Editor
Lokal ''; Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Foto"><Target>Snapshot</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; Hier | Out-Null
[Windows.Forms.SendKeys]::SendWait('^%+s'); Start-Sleep 2
[Test.Maus]::SetCursorPos(200, 200) | Out-Null; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); Start-Sleep -Milliseconds 200
foreach ($i in 1..6) { [Test.Maus]::SetCursorPos(200 + $i * 60, 200 + $i * 40) | Out-Null; Start-Sleep -Milliseconds 60 }
[Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 2; Bild 'foto-1-vorschau'; InsLog 'foto-1-vorschau'
$b = [Windows.Forms.Clipboard]::GetImage(); if (-not $b) { Mangel 'Das Bildschirmfoto liegt nicht in der Zwischenablage.' } elseif ([Math]::Abs($b.Width - 360) -gt 3 -or [Math]::Abs($b.Height - 240) -gt 3) { Mangel "Das Bildschirmfoto hat die falsche Größe: $($b.Width) x $($b.Height)" } else { Write-Host 'OK: Bildschirmfoto' }
$k = Ueberall (Text 'de' 'SnapEdit'); if (-not $k) { Mangel 'Die Vorschau bietet kein Bearbeiten an.' } else { Klick $k; Start-Sleep 2; Bild 'foto-2-editor'; InsLog 'foto-2-editor'; if ([Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'SnapEditTitle')) -eq [IntPtr]::Zero) { Mangel 'Der Editor geht nicht auf.' } }
Beenden

# Zeiterfassung: starten, stoppen, Stundenzettel als PDF
Lokal ''; Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Zeit"><Target>TimeTracking</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
$monat = (Get-Date).ToString('yyyy-MM')
Set-Content "$lokal\Times.xml" "<TimeBook><Clients><TimeClient Id=`"k1`" Changed=`"2026-01-01T00:00:00Z`"><Name>Probe GmbH</Name><Address>Köln</Address><Rate>80</Rate></TimeClient></Clients><Projects><TimeProject Id=`"p1`" Client=`"k1`" Changed=`"2026-01-01T00:00:00Z`"><Client>k1</Client><Name>Wartung</Name><Rate>-1</Rate><Match></Match></TimeProject></Projects><Entries><TimeEntry Id=`"e1`" Changed=`"2026-01-01T00:00:00Z`" Project=`"p1`" Start=`"$monat-05T08:00:00Z`" End=`"$monat-05T09:20:00Z`"><Note>Prüfung ąß</Note></TimeEntry></Entries></TimeBook>" -Encoding utf8
Set-Content "$lokal\Times.run" "p1`n$((Get-Date).ToUniversalTime().AddMinutes(-3).Ticks)`nTest" -NoNewline -Encoding ascii
Starten; Hier | Out-Null; Bild 'zeit-1-mitte'; InsLog 'zeit-1-mitte'
[Test.Maus]::SetCursorPos($mitteX, $mitteY - 100) | Out-Null; Start-Sleep 1; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 2; Bild 'zeit-2-ring'; InsLog 'zeit-2-ring'
[Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 2
if ((Get-Content "$lokal\Times.xml" -Raw) -notmatch '<Note>Test</Note>' -or (Test-Path "$lokal\Times.run")) { Mangel 'Die laufende Zeit wurde beim Stoppen nicht gebucht.' } else { Write-Host 'OK: Zeit gebucht' }
Beenden; Remove-Item "$lokal\Times.*" -ErrorAction SilentlyContinue

# Monatskalender, Urlaub, gemeinsame Zeit
Lokal ''; Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language><HolidayState>NW</HolidayState></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Monat"><Target>MonthView</Target></DockItem><DockItem Kind="System" Name="Urlaub"><Target>Vacation</Target></DockItem><DockItem Kind="System" Name="Zeit"><Target>MeetingTime</Target></DockItem><DockItem Kind="System" Name="Uhr"><Target>Timer</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; Hier | Out-Null
foreach ($p in @(0, -100, 'MonthView'), @(100, 0, 'Vacation'), @(0, 100, 'MeetingTime')) {
    [Test.Maus]::SetCursorPos($mitteX + $p[0], $mitteY + $p[1]) | Out-Null; Start-Sleep 1; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 3
    Bild "plan-$($p[2])"; InsLog "plan-$($p[2])"; $f = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' $p[2])); if ($f -eq [IntPtr]::Zero) { Mangel "Das Fenster $($p[2]) geht nicht auf." } else { Write-Host "OK: $($p[2])"; [System.Windows.Forms.SendKeys]::SendWait('{ESC}'); Start-Sleep 1 }
}
Beenden

# Papier: PDF ausfüllen, Druckaufträge, Scanner, Poster
$pdf = "$env:PUBLIC\probe.pdf"; # nicht unter TEMP: Die Tilde in RUNNER~1 wäre für SendKeys die Eingabetaste
 [IO.File]::WriteAllText($pdf, "%PDF-1.4`n1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj`n2 0 obj<</Type/Pages/Count 1/Kids[3 0 R]>>endobj`n3 0 obj<</Type/Page/Parent 2 0 R/MediaBox[0 0 595 842]/Contents 4 0 R/Resources<</Font<</F1 5 0 R>>>>>>endobj`n4 0 obj<</Length 58>>stream`nBT /F1 28 Tf 80 700 Td (Probeseite von GirAncora) Tj ET    `nendstream endobj`n5 0 obj<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>endobj`ntrailer<</Root 1 0 R/Size 6>>`n%%EOF")
Lokal ''; Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="PDF"><Target>PdfFill</Target></DockItem><DockItem Kind="System" Name="Druck"><Target>PrintJobs</Target></DockItem><DockItem Kind="System" Name="Scan"><Target>Scan</Target></DockItem><DockItem Kind="System" Name="Poster"><Target>DockPrint</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; Hier | Out-Null
function Dockklick($x, $y) { [Test.Maus]::SetCursorPos($mitteX + $x, $mitteY + $y) | Out-Null; Start-Sleep 1; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 3 }
Dockklick 100 0; Bild 'papier-1-druck'; InsLog 'papier-1-druck'; if ([Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'PrintJobs')) -eq [IntPtr]::Zero) { Mangel 'Die Druckaufträge gehen nicht auf.' }; Zu
Dockklick 0 100; Start-Sleep 3; Bild 'papier-2-scan'; InsLog 'papier-2-scan'; if ([Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'Scan')) -eq [IntPtr]::Zero) { Mangel 'Das Scanfenster geht nicht auf.' }; Zu
Dockklick -100 0; Start-Sleep 3; Bild 'papier-3-poster'; InsLog 'papier-3-poster'; if ([Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'DockPrint')) -eq [IntPtr]::Zero) { Mangel 'Das Poster geht nicht auf.' }; Zu
Dockklick 0 -100; [System.Windows.Forms.SendKeys]::SendWait($pdf); Start-Sleep 1; [System.Windows.Forms.SendKeys]::SendWait('{ENTER}'); Start-Sleep 7; Bild 'papier-4-pdf'; InsLog 'papier-4-pdf'
if ([Test.Maus]::FindWindow([NullString]::Value, ((Text 'de' 'PdfFill') + ': probe.pdf')) -eq [IntPtr]::Zero) { Mangel 'Das PDF geht zum Ausfüllen nicht auf.' } elseif (Ueberall (Text 'de' 'FillNoView')) { Mangel 'Windows zeigt die PDF-Seite nicht an.' } else { Write-Host 'OK: PDF ausfüllen' }
Beenden

# Festplatten: das mitgelieferte smartctl holt Berichte, die tägliche Aufgabe läuft, Aufräumen lässt nichts zurück
$smart = "$env:ProgramFiles\GirAncora-smartctl"
$p = Start-Process $Exe -ArgumentList '--disks', 'read' -Verb RunAs -PassThru; $p.WaitForExit(200000) | Out-Null
$berichte = @(Get-ChildItem $smart -Filter 'disk-*.json' -ErrorAction Ignore)
Write-Host "smartctl: Ende $($p.ExitCode), $($berichte.Count) Berichte"
if ($p.ExitCode -ne 0 -or $berichte.Count -eq 0) { Mangel 'smartctl liefert keine Berichte.' } else { $j = Get-Content $berichte[0].FullName -Raw | ConvertFrom-Json; Write-Host "OK: $($j.device.name) $($j.device.type) $($j.model_name)$($j.scsi_model_name)"; if (-not $j.smartctl) { Mangel 'Der Bericht von smartctl ist unvollständig.' } }
if ((Get-Acl $smart).Access | Where-Object { $_.IdentityReference -match 'Users|Benutzer' -and "$($_.FileSystemRights)" -match 'Write|Modify|FullControl' }) { Mangel 'Normale Benutzer dürfen im Ordner von smartctl schreiben.' }
$p = Start-Process $Exe -ArgumentList '--disks', 'test', 'short', '/dev/sda;calc', 'ata' -Verb RunAs -PassThru; $p.WaitForExit(60000) | Out-Null; if ($p.ExitCode -ne 2) { Mangel "Ein falscher Gerätename wird angenommen: $($p.ExitCode)" }
$p = Start-Process $Exe -ArgumentList '--disks', 'daily' -Verb RunAs -PassThru; $p.WaitForExit(200000) | Out-Null
$aufgabe = Get-ScheduledTask 'GirAncora Festplatten' -ErrorAction Ignore
if (-not $aufgabe) { Mangel 'Die tägliche Aufgabe fehlt.' } else {
  Remove-Item "$smart\disk-*.json"; Start-ScheduledTask 'GirAncora Festplatten'
  for ($i = 0; $i -lt 60 -and -not (Test-Path "$smart\disk-1.json"); $i++) { Start-Sleep 1 }
  if (Test-Path "$smart\disk-1.json") { Write-Host 'OK: tägliche Aufgabe' } else { Mangel "Die tägliche Aufgabe schreibt keine Berichte: $((Get-ScheduledTaskInfo 'GirAncora Festplatten').LastTaskResult)" }
}
Lokal ''; Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Platten"><Target>DiskHealth</Target></DockItem><DockItem Kind="System" Name="DNS"><Target>NetProbe</Target></DockItem><DockItem Kind="System" Name="Uhr"><Target>Timer</Target></DockItem><DockItem Kind="System" Name="Netz"><Target>Subnet</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; Hier | Out-Null
Dockklick 0 -100; Bild 'platten-1'; InsLog 'platten-1'; if ([Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'DiskHealth')) -eq [IntPtr]::Zero) { Mangel 'Das Fenster für die Festplatten geht nicht auf.' }; Zu
Dockklick 100 0; [System.Windows.Forms.SendKeys]::SendWait('github.com{ENTER}'); Start-Sleep 5; Bild 'platten-2-dns'; InsLog 'platten-2-dns'; if ([Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'NetProbe')) -eq [IntPtr]::Zero) { Mangel 'Das Fenster für DNS und Ping geht nicht auf.' }; Zu
Beenden
$p = Start-Process $Exe -ArgumentList '--disks-uninstall' -PassThru; $p.WaitForExit(60000) | Out-Null
if ((Test-Path $smart) -or (Get-ScheduledTask 'GirAncora Festplatten' -ErrorAction Ignore)) { Mangel 'smartctl oder die Aufgabe bleibt beim Entfernen zurück.' } else { Write-Host 'OK: smartctl entfernt' }

# Nachrichten, Wasserstand, amtliche Warnungen, Webseite als Fenster (echte Quellen)
Lokal '<Place Name="Köln" Lat="50.94" Lon="6.96" /><GadgetNotes><GadgetNote Key="News">https://www.tagesschau.de/index~rss2.xml</GadgetNote><GadgetNote Key="RiverLevel">a6ee8177-107b-47dd-bcfd-30960ccc6e9c|Köln|Rhein|2730010</GadgetNote><GadgetNote Key="NinaOn">1</GadgetNote></GadgetNotes>'
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="News"><Target>News</Target></DockItem><DockItem Kind="System" Name="Pegel"><Target>RiverLevel</Target></DockItem><DockItem Kind="System" Name="Warnungen"><Target>CivilWarnings</Target></DockItem><DockItem Kind="Shortcut" Name="Web" WebWindow="true"><Target>https://example.org/</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; Hier | Out-Null
Dockklick 0 -100; Start-Sleep 4; Bild 'netz-1-news'; InsLog 'netz-1-news'; Zu
Dockklick 100 0; Start-Sleep 4; Bild 'netz-2-pegel'; InsLog 'netz-2-pegel'; if (Ueberall (Text 'de' 'GitHubOffline')) { Write-Host '::warning::PEGELONLINE antwortet nicht.' } elseif (-not (Ueberall ' cm')) { Mangel 'Der Wasserstand fehlt.' } else { Write-Host 'OK: Wasserstand' }; Zu
Dockklick 0 100; Start-Sleep 12; Bild 'netz-3-warnungen'; InsLog 'netz-3-warnungen'; Zu
Dockklick -100 0; Start-Sleep 6; Bild 'netz-4-web'; $edge = Get-CimInstance Win32_Process -Filter "Name='msedge.exe'" | Where-Object CommandLine -match '--app='; if ($edge) { Write-Host 'OK: Webseite als Fenster' } else { Mangel 'Die Webseite öffnet sich nicht als eigenes Fenster.' }
Get-Process msedge -ErrorAction Ignore | Stop-Process -Force -ErrorAction Ignore
Beenden

# Uhren, Gerätetest, Augen schonen, Putzen
Lokal '<GadgetNotes><GadgetNote Key="NightLight">1|60|1200|420</GadgetNote></GadgetNotes>'
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Uhr"><Target>WallClock</Target></DockItem><DockItem Kind="System" Name="Test"><Target>DeviceTest</Target></DockItem><DockItem Kind="System" Name="Putzen"><Target>CleanMode</Target></DockItem><DockItem Kind="System" Name="Augen"><Target>EyeCare</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; Hier | Out-Null
Dockklick 100 0; Bild 'pflege-1-test'; InsLog 'pflege-1-test'; if ([Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'DeviceTest')) -eq [IntPtr]::Zero) { Mangel 'Der Gerätetest geht nicht auf.' }; Zu
Dockklick -100 0; Start-Sleep 2; Bild 'pflege-2-augen'; InsLog 'pflege-2-augen'; if (Ueberall (Text 'de' 'NightFailed')) { Write-Host '::warning::Nachtlicht geht auf diesem Rechner nicht.' } else { Write-Host 'OK: Nachtlicht' }; Zu
Dockklick 0 -100; [System.Windows.Forms.SendKeys]::SendWait('{TAB}{TAB} '); Start-Sleep 3; Bild 'pflege-3-uhr'; [System.Windows.Forms.SendKeys]::SendWait('{ESC}'); Start-Sleep 2; Bild 'pflege-4-danach'
Beenden

# Spiele, Würfel, Glücksrad
foreach ($satz in @(@('Snake', 'Mines', 'Pairs', 'Solitaire'), @('Dice', 'LuckyWheel', 'TalkClock', 'Subnet'))) {
  $eintraege = ($satz | ForEach-Object { '<DockItem Kind="System" Name="' + $_ + '"><Target>' + $_ + '</Target></DockItem>' }) -join ''
  Lokal ''; Set-Content $datei ('<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children>' + $eintraege + '</Children></Root></GirAncora>') -Encoding utf8
  Starten; Hier | Out-Null
  $orte = @(@(0, -100), @(100, 0), @(0, 100), @(-100, 0))
  for ($i = 0; $i -lt 4; $i++) {
    Dockklick $orte[$i][0] $orte[$i][1]; if ($satz[$i] -eq 'Snake') { [System.Windows.Forms.SendKeys]::SendWait('{UP}'); Start-Sleep -Milliseconds 700 }
    Bild "spiel-$($satz[$i])"; InsLog "spiel-$($satz[$i])"; if ([Test.Maus]::FindWindow([NullString]::Value, (Text 'de' $satz[$i])) -eq [IntPtr]::Zero) { Mangel "$($satz[$i]) geht nicht auf." }; Zu
  }
  Beenden
}

# Einstellungen: Übersicht und Vorschau am Dock
Form '<Design>Flat</Design><IconSize>70</IconSize>'; Menue 5; $w = [Windows.Automation.AutomationElement]::FromHandle((Fenster (Text 'de' 'SettingsTitle')))
Klick (Knopf $w (Text 'de' 'PageOverview')); Start-Sleep 1; Pruefen 'uebersicht-1'; InsLog 'uebersicht-1'
Klick (Knopf $w (Text 'de' 'PreviewStart')); Start-Sleep 1; Pruefen 'uebersicht-2-vorschau'; Klick (Knopf $w (Text 'de' 'PreviewBefore')); Start-Sleep 1; Tippen '{ESC}'; Start-Sleep 1; Pruefen 'uebersicht-3-zu'; Beenden

# Suche: Befehl, Emoji (farblos, aber als Zeichen statt Kästchen), Kontakt, Websuche
$vcf = Join-Path $env:TEMP 'kontakte.vcf'; Set-Content $vcf "BEGIN:VCARD`nFN:Anna Köster`nEMAIL:anna@example.org`nEND:VCARD" -Encoding utf8
Form '<SearchCommands>true</SearchCommands><SearchWeb>true</SearchWeb><SearchEmoji>true</SearchEmoji><SearchContacts>true</SearchContacts>'; Beenden
Lokal "<ContactsPath>$vcf</ContactsPath>"; Starten
foreach ($q in @('timer 3 Tee', 'befehl', 'Tee'), @(':lachen', 'emoji', 'Gesicht'), @('anna', 'kontakt', 'Anna Köster'), @('g Dom', 'web', 'google.com')) {
    DockNachVorn; Hier | Out-Null; Tippen $q[0]; Start-Sleep 2; if ($q[1] -eq 'kontakt') { Tippen '{BACKSPACE}'; Start-Sleep 1; Tippen 'a'; Start-Sleep 1 }
    $n = Hier; Bild "suche-$($q[1])"; InsLog "suche-$($q[1])"; if (-not ($n | Where-Object { $_ -like "*$($q[2])*" })) { Mangel "Suche '$($q[0])' findet nichts Passendes: $($n -join ' | ')" } else { Write-Host "OK: Suche $($q[1])" }
    Tippen '{ESC}'; Start-Sleep 1
}
Beenden; Remove-Item $vcf -ErrorAction Ignore

# Orte, Dinge, Feste: einige Designs, dazu der Strahl des Radars
foreach ($d in 'Cologne', 'Sydney', 'Rotary', 'Radar', 'StainedGlass', 'Chalkboard', 'DosText', 'Pride') { Form "<Design>$d</Design><IconPack>System</IconPack>"; Pruefen "szene-$d"; InsLog "szene-$d"; Beenden }

# Ton je Programm, Text lesen, durchsichtige Fenster, virtuelle Desktops
$neu = ('Mixer', 'ReadText', 'SeeThrough', 'Desktops' | ForEach-Object { "<DockItem Kind=`"System`" Name=`"$_`"><Target>$_</Target></DockItem>" }) -join ''
Lokal ''; Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$neu</Children></Root></GirAncora>" -Encoding utf8
Add-Type -AssemblyName System.Drawing; $f = [System.Windows.Forms.Form]::new(); $f.FormBorderStyle = 'None'; $f.StartPosition = 'Manual'; $f.Bounds = [System.Drawing.Rectangle]::new(40, 40, 520, 90); $f.BackColor = 'White'; $f.TopMost = $true; $l = [System.Windows.Forms.Label]::new(); $l.Text = 'Anker 4711 lichten'; $l.Font = [System.Drawing.Font]::new('Arial', 30); $l.AutoSize = $true; $f.Controls.Add($l); $f.Show(); [System.Windows.Forms.Application]::DoEvents()
[System.Windows.Forms.Clipboard]::Clear(); Starten; Hier | Out-Null; Druecken 'ReadText'; Start-Sleep 2
[Test.Maus]::SetCursorPos(45, 45) | Out-Null; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); foreach ($i in 1..8) { [Test.Maus]::SetCursorPos(45 + 62 * $i, 45 + 10 * $i) | Out-Null; Start-Sleep -Milliseconds 60 }; [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 6; $f.Close()
$gelesen = [System.Windows.Forms.Clipboard]::GetText(); Bild 'helfer-1-text'; InsLog 'helfer-1-text'; Write-Host "Gelesen: '$gelesen'"; if ($gelesen -notmatch '4711|\w{4,}') { Mangel "Die Texterkennung liest nicht: '$gelesen'" } else { Write-Host 'OK: Text vom Bildschirm' }
foreach ($h in 'Mixer', 'SeeThrough') { Hier | Out-Null; Druecken $h; Pruefen "helfer-2-$h"; InsLog "helfer-2-$h"; Tippen '{ESC}' }
Hier | Out-Null; Druecken 'Desktops'; $n = Hier; Write-Host "Desktops: $($n -join ' | ')"; Pruefen 'helfer-3-desktops'; InsLog 'helfer-3-desktops'; if ($n -notcontains 'Neuer Desktop') { Mangel 'Der Ring der virtuellen Desktops fehlt.' }
Beenden

# Technik: Netzwerk, Ports und Dienste geben etwas aus; GitHub fragt das eigene Projekt ab
$neu = ('NetInfo', 'Ports', 'Services', 'GitHub', 'Wsl', 'Docker', 'GitStatus' | ForEach-Object { "<DockItem Kind=`"System`" Name=`"$_`"><Target>$_</Target></DockItem>" }) -join ''
Lokal '<GadgetNotes><GadgetNote Key="Services">Spooler
EventLog</GadgetNote><GadgetNote Key="GitHub">itmkoeln/GirAncora</GadgetNote></GadgetNotes>'
Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$neu</Children></Root></GirAncora>" -Encoding utf8
foreach ($h in 'NetInfo', 'Ports', 'Services', 'GitHub', 'Wsl', 'Docker', 'GitStatus') {
    Starten; Hier | Out-Null; Druecken $h; Start-Sleep 4; $n = Hier; Write-Host "$h`: $($n -join ' | ')"; Pruefen "technik-$h"; InsLog "technik-$h"
    if ($h -eq 'NetInfo' -and -not ($n -match '\d+\.\d+\.\d+\.\d+')) { Mangel 'Netzwerk-Info zeigt keine Adresse.' }
    if ($h -eq 'Services' -and @($n -match 'läuft').Count -lt 1) { Mangel 'Der Ring der Dienste ist leer.' }
    if ($h -eq 'GitHub' -and -not ($n -match 'GirAncora')) { Mangel 'Der GitHub-Ring ist leer.' }
    Beenden
}

# Werkzeuge: jedes geht auf und wirft nichts
$werk = 'Password', 'QrCode', 'Stopwatch', 'TeaTimer', 'PowerTimer', 'Palette', 'Converter', 'TextCount', 'Subnet', 'CheatSheet', 'Magnifier', 'Terminal'
$neu = ($werk | ForEach-Object { "<DockItem Kind=`"System`" Name=`"$_`"><Target>$_</Target></DockItem>" }) -join ''
Lokal ''; Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$neu</Children></Root></GirAncora>" -Encoding utf8
foreach ($h in $werk) { Starten; Hier | Out-Null; Druecken $h; Start-Sleep 1; Pruefen "werkzeug-$h"; InsLog "werkzeug-$h"; Beenden }
Get-Process WindowsTerminal, powershell -ErrorAction Ignore | Where-Object { $_.MainWindowHandle -ne 0 -and $_.Id -ne $PID -and $_.StartTime -gt (Get-Date).AddMinutes(-2) } | Stop-Process -Force -ErrorAction Ignore

# Tag und Alltag: jedes Fenster geht auf; Gewohnheit, Frist und Karteikarte stehen darin
$werk = 'DayOverview', 'Habits', 'WeekReview', 'WorkEnd', 'DayRing', 'Water', 'Deadlines', 'Parcels', 'Flashcards', 'Budget', 'StudyTime', 'Shopping', 'Advent', 'BatteryCare'
$neu = ($werk | ForEach-Object { "<DockItem Kind=`"System`" Name=`"$_`"><Target>$_</Target></DockItem>" }) -join ''
Lokal "<GadgetNotes><GadgetNote Key=`"Habits`">Spazieren</GadgetNote><GadgetNote Key=`"Parcels`">DHL 00340434161094 Schuhe</GadgetNote><GadgetNote Key=`"Flashcards`">der Anker = the anchor</GadgetNote><GadgetNote Key=`"Deadlines`">Handyvertrag`t$((Get-Date).AddDays(20).ToString('yyyy-MM-dd'))`t30`t-</GadgetNote></GadgetNotes>"
Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$neu</Children></Root></GirAncora>" -Encoding utf8
foreach ($h in $werk) { Starten; Hier | Out-Null; Druecken $h; Start-Sleep 1; Pruefen "alltag-$h"; InsLog "alltag-$h"; if ($h -in 'Parcels', 'Shopping') { $n = Hier; Write-Host "$h`: $($n -join ' | ')"; if (-not ($n -match 'Schuhe|Hinzuf')) { Mangel "Der Ring $h ist leer." } }; Beenden }

# Vorführen, Gästemodus, gesperrte Gruppe, Verweilklick
$werk = 'Presenting', 'ShowKeys', 'Sketch', 'Spotlight', 'PointerHalo', 'BigCountdown', 'Signs', 'Switches', 'GuestMode'
$neu = ($werk | ForEach-Object { "<DockItem Kind=`"System`" Name=`"$_`"><Target>$_</Target></DockItem>" }) -join ''
Lokal ''; Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$neu</Children></Root></GirAncora>" -Encoding utf8
foreach ($h in $werk) { Starten; Hier | Out-Null; Druecken $h; Start-Sleep 1; Pruefen "vorfuehren-$h"; InsLog "vorfuehren-$h"; Beenden }
Lokal '<GadgetNotes><GadgetNote Key="Guest">1</GadgetNote></GadgetNotes>'
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="Shortcut" Name="Erlaubt" ForGuests="true"><Target>notepad.exe</Target></DockItem><DockItem Kind="Shortcut" Name="Geheim"><Target>cmd.exe</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; $n = Hier; if ($n -notcontains 'Erlaubt' -or $n -contains 'Geheim') { Mangel "Der Gästemodus zeigt das Falsche: $($n -join ' | ')" } else { Write-Host 'OK: Gästemodus' }; Pruefen 'gast'; InsLog 'gast'; Beenden
Lokal ''; Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language><DwellClick>8</DwellClick></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="Group" Name="Tresor" Locked="true"><Children><DockItem Kind="Shortcut" Name="Drinnen"><Target>notepad.exe</Target></DockItem></Children></DockItem><DockItem Kind="Group" Name="Offen"><Children><DockItem Kind="Shortcut" Name="Innen"><Target>notepad.exe</Target></DockItem></Children></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; Hier | Out-Null; $r = (Eintrag 'Offen').Current.BoundingRectangle; [Test.Maus]::SetCursorPos([int]($r.X + $r.Width / 2) - 3, [int]($r.Y + $r.Height / 2)) | Out-Null; Start-Sleep -Milliseconds 300; [Test.Maus]::SetCursorPos([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) | Out-Null; Start-Sleep 2
$n = Hier; if ($n -notcontains 'Innen') { Bild 'verweilen'; InsLog 'verweilen'; Mangel "Der Verweilklick öffnet nichts: $($n -join ' | ')" } else { Write-Host 'OK: Verweilklick' }; Beenden
(Get-Content $datei -Raw) -replace '<DwellClick>8</DwellClick>', '' | Set-Content $datei -Encoding utf8
Starten; Hier | Out-Null; Druecken 'Tresor'; Start-Sleep 3; $n = Hier; Bild 'tresor'; InsLog 'tresor'; if ($n -contains 'Drinnen') { Mangel 'Die gesperrte Gruppe geht ohne Bestätigung auf.' } else { Write-Host 'OK: gesperrte Gruppe' }; Beenden

# Weitere Ringe, Formen, Zeichen, zweites Ziel
$werk = 'Running', 'Browsers', 'ClosedApps', 'OfficeRecent', 'MailDraft', 'SendKeys'
$neu = ($werk | ForEach-Object { "<DockItem Kind=`"System`" Name=`"$_`"><Target>$_</Target></DockItem>" }) -join ''
Lokal '<GadgetNotes><GadgetNote Key="MailDraft">Chef; chef@example.com; Urlaub</GadgetNote><GadgetNote Key="SendKeys">Alles = Strg+A</GadgetNote></GadgetNotes>'
Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$neu</Children></Root></GirAncora>" -Encoding utf8
$np = Start-Process notepad.exe -PassThru; Start-Sleep 2
foreach ($h in $werk) { Starten; Hier | Out-Null; Druecken $h; Start-Sleep 2; $n = Hier; Write-Host "$h`: $($n -join ' | ')"; Pruefen "ringe2-$h"; InsLog "ringe2-$h"; if ($h -eq 'MailDraft' -and -not ($n -match 'Chef') -or $h -eq 'SendKeys' -and -not ($n -match 'Alles')) { Mangel "Der Ring $h ist leer." }; Beenden }
    if ($h -eq 'Browsers') { Starten; Hier | Out-Null; Druecken $h; Start-Sleep 2; $n = Hier; Write-Host "Browser: $($n -join ' | ')"; if (-not ($n -match 'Edge|Chrome|Firefox')) { Mangel 'Der Browser-Ring findet keinen Browser.' }; Beenden }
Stop-Process -Name notepad -Force -ErrorAction Ignore
foreach ($d in 'Honeycomb', 'Square', 'Quarter', 'Bar') { Form "<Shape>$d</Shape>"; Pruefen "form-$d"; InsLog "form-$d"; Beenden }

# Anzeigen, die beim Öffnen ins Netz gehen
$werk = 'NetSpeed', 'ScreenTime', 'SunMoon', 'Pollen', 'Rates', 'RainRadar', 'WeatherPlaces'
$neu = ($werk | ForEach-Object { "<DockItem Kind=`"System`" Name=`"$_`"><Target>$_</Target></DockItem>" }) -join ''
Lokal "<Place Name=`"Köln`" Lat=`"50.94`" Lon=`"6.96`" /><GadgetNotes><GadgetNote Key=`"WeatherPlaces`">Lissabon</GadgetNote><GadgetNote Key=`"ScreenTime.On`">1</GadgetNote><GadgetNote Key=`"ScreenTime`">$(Get-Date -Format 'yyyy-MM-dd')`t7200`tchrome</GadgetNote></GadgetNotes>"
Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$neu</Children></Root></GirAncora>" -Encoding utf8
foreach ($h in $werk) {
    Starten; Hier | Out-Null; Druecken $h; Start-Sleep 6
    if ($h -eq 'NetSpeed') { $w = [Windows.Automation.AutomationElement]::FromHandle((Fenster (Text 'de' 'NetSpeed'))); Klick (Knopf $w (Text 'de' 'SpeedStart')); Start-Sleep 14 }
    if ($h -eq 'RainRadar') {
        $w = [Windows.Automation.AutomationElement]::FromHandle((Fenster (Text 'de' 'RainRadar'))); $uhr = [Diagnostics.Stopwatch]::StartNew()
        do { Start-Sleep 2; $texte = @($w.FindAll('Descendants', [Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $_.Current.Name }) } while ($texte -contains '…' -and $uhr.Elapsed.TotalSeconds -lt 70)
        Write-Host "Regenradar nach $([int]$uhr.Elapsed.TotalSeconds) s: $($texte -join ' | ')"; if ($texte -contains (Text 'de' 'GitHubOffline')) { Write-Host '::warning::Der Dienst für das Regenradar antwortet nicht; das Fenster meldet es richtig.' } elseif ($texte -contains '…') { Mangel 'Das Regenradar lädt kein Bild.' }
    }
    Pruefen "anzeige-$h"; InsLog "anzeige-$h"; if ($h -eq 'WeatherPlaces') { $n = Hier; Write-Host "Orte: $($n -join ' | ')"; if (-not ($n -match '°')) { Mangel 'Das Wetter anderer Orte fehlt.' } }; Beenden
}

# Medien und Checkliste auf dem Zettel
$werk = 'Games', 'Radio', 'SleepTimer', 'VoiceMemo', 'Obs'
$neu = (($werk + 'Notes') | ForEach-Object { "<DockItem Kind=`"System`" Name=`"$_`"><Target>$_</Target></DockItem>" }) -join ''
Lokal ''; Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language><LiveBack>Music</LiveBack></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$neu</Children></Root></GirAncora>" -Encoding utf8
foreach ($h in 'Games', 'Radio', 'SleepTimer', 'VoiceMemo') { Starten; Hier | Out-Null; Druecken $h; Start-Sleep 2; $n = Hier; Write-Host "$h`: $($n -join ' | ')"; if ($h -eq 'Radio') { Druecken ($n | Where-Object { $_ -like 'Deutschlandfunk*' } | Select-Object -First 1); Start-Sleep 5; Write-Host "Radio danach: $((Hier) -join ' | ')" }; Pruefen "medien-$h"; InsLog "medien-$h"; Beenden }
Get-Content (Join-Path $lokal 'Fehler.log') -ErrorAction Ignore | Select-Object -Last 12 | Write-Host
Remove-Item (Join-Path $lokal 'Notes.xml') -ErrorAction Ignore; Starten; Hier | Out-Null; Druecken 'Notes'; Start-Sleep 1; Tippen 'Milch~Brot~Kaffee'
$w = [Windows.Automation.AutomationElement]::FromHandle((Fenster (Text 'de' 'HelperNotes'))); Klick (Knopf $w (Text 'de' 'NoteCheck')); Start-Sleep 1; Bild 'zettel-checkliste'; InsLog 'zettel-checkliste'; Start-Sleep 1; Beenden
if ((Get-Content (Join-Path $lokal 'Notes.xml') -Raw -Encoding utf8) -notmatch '☐ Milch\s+☐ Brot') { Mangel 'Die Checkliste auf dem Zettel fehlt.' } else { Write-Host 'OK: Checkliste' }
Remove-Item (Join-Path $lokal 'Notes.xml') -ErrorAction Ignore

# Sicherheit und Überblick
$werk = 'CameraMic', 'SecurityCheck', 'UsageStats', 'DockPicture', 'Rates', 'NetLog'
$neu = ($werk | ForEach-Object { "<DockItem Kind=`"System`" Name=`"$_`"><Target>$_</Target></DockItem>" }) -join ''
Lokal ''; Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language><Swing>true</Swing><Orbit>true</Orbit></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$neu</Children></Root></GirAncora>" -Encoding utf8
foreach ($h in 'CameraMic', 'SecurityCheck', 'UsageStats', 'DockPicture') { Starten; Hier | Out-Null; Druecken $h; Start-Sleep 2; Pruefen "sicher-$h"; InsLog "sicher-$h"; if ($h -eq 'DockPicture' -and -not [System.Windows.Forms.Clipboard]::ContainsImage()) { Mangel 'Das Bild des Docks fehlt.' }; Beenden }
Starten; Hier | Out-Null; Druecken 'Rates'; Start-Sleep 6; Tippen '{ESC}'; Hier | Out-Null; Druecken 'NetLog'; Start-Sleep 1; Pruefen 'sicher-NetLog'; InsLog 'sicher-NetLog'
$w = [Windows.Automation.AutomationElement]::FromHandle((Fenster (Text 'de' 'NetLog'))); [System.Windows.Forms.Clipboard]::Clear(); Klick (Knopf $w (Text 'de' 'PutCopy')); $t = [System.Windows.Forms.Clipboard]::GetText(); Write-Host "Verbindungen: $t"; if ($t -notmatch 'ecb\.europa\.eu') { Mangel 'Die eigene Verbindung steht nicht in der Liste.' } else { Write-Host 'OK: eigene Verbindungen' }; Beenden

# Zuhause, Firma, unterwegs
$meldung = Join-Path $env:TEMP 'meldung.txt'; Set-Content $meldung 'Mail fällt am Freitag aus' -Encoding utf8
$werk = 'FritzBox', 'HelpDesk', 'Announcements', 'WifiProfiles', 'Commute', 'ScreenMode', 'Switches'
$neu = ($werk | ForEach-Object { "<DockItem Kind=`"System`" Name=`"$_`"><Target>$_</Target></DockItem>" }) -join ''
Lokal "<GadgetNotes><GadgetNote Key=`"Announcements`">$meldung</GadgetNote><GadgetNote Key=`"Commute`">Arbeit = Köln &gt; Bonn</GadgetNote></GadgetNotes>"
Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$neu</Children></Root></GirAncora>" -Encoding utf8
foreach ($h in $werk) { Starten; Hier | Out-Null; Druecken $h; Start-Sleep 3; $n = Hier; Write-Host "$h`: $($n -join ' | ')"; Pruefen "ort-$h"; InsLog "ort-$h"; if ($h -eq 'HelpDesk') { [System.Windows.Forms.Clipboard]::Clear(); Druecken (Text 'de' 'HelpProfile'); $t = [System.Windows.Forms.Clipboard]::GetText(); Write-Host $t; if ($t -notmatch 'Windows') { Mangel 'Der PC-Steckbrief fehlt.' } }; Beenden }

# Hinweise, Besprechung, Fenster anordnen, PDF
$werk = 'NoticeLog', 'Meeting', 'SnapZones', 'PdfTool'
$neu = ($werk | ForEach-Object { "<DockItem Kind=`"System`" Name=`"$_`"><Target>$_</Target></DockItem>" }) -join ''
Lokal ''; Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$neu</Children></Root></GirAncora>" -Encoding utf8
$np = Start-Process charmap.exe -PassThru; Start-Sleep 2
foreach ($h in $werk) { Starten; Hier | Out-Null; Druecken $h; Start-Sleep 2; $n = Hier; Write-Host "$h`: $($n -join ' | ')"; Pruefen "tisch-$h"; InsLog "tisch-$h"; if ($h -eq 'SnapZones') { Druecken (Text 'de' 'ZoneTile'); Start-Sleep 2; Bild 'tisch-kacheln'; InsLog 'tisch-kacheln' }; Beenden }
Stop-Process -Id $np.Id -Force -ErrorAction Ignore

# Befehlszeile, Links, Erweiterungen
Lokal ''; Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language><OpenLinks>true</OpenLinks></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Name="Zeichen"><Target>charmap.exe</Target></DockItem><DockItem Kind="System" Name="Extensions"><Target>Extensions</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
$ext = Join-Path (Split-Path $datei) 'Extensions'; New-Item -ItemType Directory -Force $ext | Out-Null; Set-Content (Join-Path $ext 'a.json') '{"entries":[{"name":"Solar","value":"12,4 kWh","sign":"☀"}]}' -Encoding utf8
Starten; Hier | Out-Null
$ruf = (Get-Process GirAncora* | Select-Object -First 1).Path
$art = (Get-ItemProperty 'HKCU:\Software\Classes\girancora\shell\open\command' -ErrorAction Ignore).'(default)'
if ($art -notmatch 'GirAncora') { Mangel "girancora:// ist nicht angemeldet: $art" }
Start-Process $ruf 'girancora://open?name=Zeichen' -Wait; Start-Sleep 2; Bild 'befehl-frage'; InsLog 'befehl-frage'
if (Get-Process charmap -ErrorAction Ignore) { Mangel 'Ein Link startet ohne Rückfrage.' }
Tippen '{ESC}'; Start-Sleep 1
if (Get-Process charmap -ErrorAction Ignore) { Mangel 'Der Link startet trotz Nein.' }
Start-Process $ruf '--open Zeichen' -Wait; Start-Sleep 4
if (-not (Get-Process charmap -ErrorAction Ignore)) { Mangel 'Die Befehlszeile startet nichts.' }
Stop-Process -Name charmap -Force -ErrorAction Ignore
Start-Process $ruf '--timer 5 Tee' -Wait; Start-Sleep 2
if ((Get-Content (Join-Path $lokal 'Local.xml') -Raw) -notmatch 'Tee') { Mangel 'Der Timer über die Befehlszeile fehlt.' }
Hier | Out-Null; Druecken 'Extensions'; Start-Sleep 2; $n = Hier; Write-Host "Erweiterung: $($n -join ' | ')"; if (-not ($n -match 'Solar: 12,4 kWh')) { Mangel 'Die Erweiterung zeigt nichts.' }; Bild 'befehl-erweiterung'; InsLog 'befehl-erweiterung'
Beenden; Remove-Item $ext -Recurse -Force

# Tour nach dem Update: Themen, Gruppe ins Dock legen
Lokal ''; (Get-Content (Join-Path $lokal 'Local.xml') -Raw).Replace('<FeaturesSeen>1.77', '<FeaturesSeen>1.35') | Set-Content (Join-Path $lokal 'Local.xml') -Encoding utf8
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Name="Zeichen"><Target>charmap.exe</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; $w = [Windows.Automation.AutomationElement]::FromHandle((Fenster (Text 'de' 'TopicTour'))); Bild 'themen-1'; InsLog 'themen-1'
foreach ($i in 1..3) { Klick (Knopf $w (Text 'de' 'TourNext')); Start-Sleep 1 }
Klick (Knopf $w (Text 'de' 'TopicAdd')); Start-Sleep 1; Bild 'themen-4'; InsLog 'themen-4'
foreach ($i in 5..26) { Klick (Knopf $w (Text 'de' 'TourNext')); Start-Sleep -Milliseconds 700 }; Bild 'themen-13'; InsLog 'themen-13'
Klick (Knopf $w (Text 'de' 'SetupDone')); Start-Sleep 3; Pruefen 'themen-ende'
if ((Get-Content $datei -Raw) -notmatch [regex]::Escape((Text 'de' 'TopicTools'))) { Mangel 'Die Tour legt keine Gruppe ins Dock.' }
Beenden

# Steuerzeichen aus der Zwischenablage dürfen die Datei nicht unlesbar machen
Remove-Item (Join-Path $lokal 'Local.xml*') -Force -ErrorAction Ignore
Lokal '<GadgetNotes><GadgetNote Key="MailDraft">Che&#x1;fin; chef@example.com; Urlaub</GadgetNote></GadgetNotes>'
Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind=`"Group`" Name=`"Do&#xB;ck`"><Children><DockItem Kind=`"System`" Name=`"MailDraft`"><Target>MailDraft</Target></DockItem></Children></Root></GirAncora>" -Encoding utf8
Starten; Hier | Out-Null; Druecken 'MailDraft'; Start-Sleep 2; $n = Hier; Write-Host "Steuerzeichen: $($n -join ' | ')"
if (-not ($n -match 'fin') -or (Test-Path (Join-Path $lokal 'Local.xml.defekt'))) { Mangel 'Ein Steuerzeichen macht die gespeicherten Angaben unlesbar.' }
Beenden

# Virenscanner oder Cloud-Ordner halten die Dock-Datei beim Anmelden kurz fest: warten, nicht als beschädigt behandeln
Remove-Item (Join-Path $daten '*.defekt') -Force -ErrorAction Ignore; Lokal ''
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Gesperrte Datei"><Target>Timer</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
$fest = [IO.File]::Open($datei, 'Open', 'Read', 'None')
$prozess = Start-Process (Resolve-Path $Exe) -PassThru; Start-Sleep -Milliseconds 1800; $fest.Dispose(); Start-Sleep 8; $n = Hier; Write-Host "Gesperrt: $($n -join ' | ')"
if ($n -notcontains 'Gesperrte Datei' -or (Get-ChildItem $daten -Filter '*.defekt')) { Mangel 'Eine kurz gesperrte Dock-Datei wird für beschädigt gehalten.' } else { Write-Host 'OK: gesperrte Datei' }
Beenden

# Finger: Griff am Rand, größeres Dock, Zeichnen auf dem Zettel (Berührung wird eingespielt)
Add-Type -Namespace Test -Name Finger -MemberDefinition @'
[StructLayout(LayoutKind.Sequential)] public struct P { public int X, Y; }
[StructLayout(LayoutKind.Sequential)] public struct R { public int L, T, Rr, B; }
[StructLayout(LayoutKind.Sequential)] public struct Info { public int Type; public uint Id, Frame, Flags; public IntPtr Device, Target; public P Pixel, Hi, Raw, HiRaw; public uint Time, History; public int Input; public uint Keys; public ulong Counter; public int Change, Pad; public uint TouchFlags, Mask; public R Contact, ContactRaw; public uint Orientation, Pressure; }
[DllImport("user32.dll", SetLastError = true)] public static extern bool InitializeTouchInjection(uint max, uint mode);
[DllImport("user32.dll", SetLastError = true)] public static extern bool InjectTouchInput(uint count, [In] Info[] contacts);
public static bool Send(int x, int y, uint flags) { var i = new Info { Type = 2, Id = 0, Flags = flags, Mask = 7, Orientation = 90, Pressure = 32000 }; i.Pixel.X = x; i.Pixel.Y = y; i.Contact.L = x - 2; i.Contact.T = y - 2; i.Contact.Rr = x + 2; i.Contact.B = y + 2; return InjectTouchInput(1, new[] { i }); }
public static bool Tap(int x, int y) { bool ok = Send(x, y, 0x10006); System.Threading.Thread.Sleep(60); Send(x, y, 0x40000); return ok; }
'@
$finger = [Test.Finger]::InitializeTouchInjection(1, 1)
Lokal '<Grip>Right</Grip><GripAt>0.4</GripAt>'; Remove-Item (Join-Path $lokal 'Notes.xml*') -ErrorAction Ignore
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language><HideOnFocusLoss>true</HideOnFocusLoss><HideAfterLaunch>true</HideAfterLaunch><TouchPercent>150</TouchPercent></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Zettel"><Target>Notes</Target></DockItem><DockItem Kind="System" Name="Uhr"><Target>Timer</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
function Breite { $h = [Test.Maus]::FindWindow([NullString]::Value, 'GirAncora'); $r = [Windows.Automation.AutomationElement]::FromHandle($h).Current; if (-not [Test.Maus]::IsWindowVisible($h) -or $r.IsOffscreen -or $r.BoundingRectangle.IsEmpty) { 0 } else { $r.BoundingRectangle.Width } }
$sicht = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $gx = $sicht.Right - 8; $gy = $sicht.Top + [int]($sicht.Height * 0.4)
Starten; Hier | Out-Null; $normal = Breite; Pruefen 'finger-1-griff'; InsLog 'finger-1-griff'
$g = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'Grip')); if ($g -eq [IntPtr]::Zero) { Mangel 'Der Griff am Rand fehlt.' }
if ($finger) {
    $ok = [Test.Finger]::Tap($gx, $gy); Start-Sleep 2; $da = Breite; if ($da -eq 0) { [Test.Finger]::Tap($gx, $gy) | Out-Null; Start-Sleep 2 }
    $gross = Breite; Write-Host "Finger: eingespielt $ok, Dock $normal -> $gross"; Bild 'finger-2-gross'; InsLog 'finger-2-gross'
    if (-not $ok) { Write-Host '::warning::Berührungen lassen sich hier nicht einspielen.' } elseif ($gross -lt $normal * 1.2) { Mangel "Mit dem Finger wird das Dock nicht größer ($normal, $gross)." } else { Write-Host 'OK: Griff und Fingergröße' }
}
Beenden; Lokal ''; Starten; Hier | Out-Null; Druecken 'Zettel'; $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'HelperNotes'))
if ($h -eq [IntPtr]::Zero) { Mangel 'Der Zettel geht nicht auf (Zeichnen).' } else {
    Klick (Knopf ([Windows.Automation.AutomationElement]::FromHandle($h)) (Text 'de' 'NoteDraw')); Start-Sleep 1; $r = [Windows.Automation.AutomationElement]::FromHandle($h).Current.BoundingRectangle
    $x = [int]($r.X + $r.Width * 0.3); $y = [int]($r.Y + $r.Height * 0.65); [Test.Maus]::SetCursorPos($x, $y) | Out-Null; [Test.Maus]::mouse_event(2, 0, 0, 0, 0)
    for ($i = 1; $i -le 20; $i++) { [Test.Maus]::SetCursorPos($x + $i * 5, $y + [int](14 * [math]::Sin($i / 2))) | Out-Null; Start-Sleep -Milliseconds 25 }; [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 3
    Bild 'finger-3-zeichnen'; InsLog 'finger-3-zeichnen'; Beenden
    if ((Get-Content (Join-Path $lokal 'Notes.xml') -Raw -ErrorAction Ignore) -notmatch '<Ink>\d') { Mangel 'Die Zeichnung wird nicht gespeichert.' } else { Write-Host 'OK: Zeichnen' }
}
# Mini-Dock: Symbole, Gruppe daraus öffnen, Mitte schaltet das große Dock um, Ziehen an einen anderen Rand
Lokal '<Mini>Right</Mini><MiniAt>0.4</MiniAt>'
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language><HideOnFocusLoss>true</HideOnFocusLoss><HideAfterLaunch>true</HideAfterLaunch></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="Group" Name="Werkzeug" Mini="true"><Children><DockItem Kind="System" Name="Uhr"><Target>Timer</Target></DockItem></Children></DockItem><DockItem Kind="System" Name="Zettel" Mini="true"><Target>Notes</Target></DockItem><DockItem Kind="System" Name="Farben"><Target>Palette</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; $m = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'MiniDock'))
if ($m -eq [IntPtr]::Zero) { Mangel 'Das Mini-Dock fehlt.' } else {
    function MiniLage { [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'MiniDock'))).Current.BoundingRectangle }
    function MiniKlick([double]$dy) { $r = MiniLage; [Test.Maus]::SetCursorPos([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2 + $dy * $r.Height)) | Out-Null; Start-Sleep -Milliseconds 400; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); Start-Sleep -Milliseconds 150; [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 2 }
    if ((Breite) -gt 0) { MiniKlick 0 }; Bild 'mini-1-allein'; InsLog 'mini-1-allein'
    if ((Breite) -gt 0) { Mangel 'Ein Klick auf die Mitte des Mini-Docks schließt das große Dock nicht.' }
    MiniKlick 0; Bild 'mini-2-offen'; InsLog 'mini-2-offen'; if ((Breite) -eq 0) { Mangel 'Die Mitte des Mini-Docks öffnet das große Dock nicht.' }
    MiniKlick 0; MiniKlick (-0.33); $n = Hier; Bild 'mini-3-gruppe'; if ($n -notcontains 'Uhr') { Mangel "Die Gruppe im Mini-Dock geht nicht auf: $($n -join ', ')" } else { Write-Host 'OK: Mini-Dock' }
    $vor = MiniLage; [Test.Maus]::SetCursorPos([int]($vor.X + $vor.Width / 2), [int]($vor.Y + $vor.Height / 2)) | Out-Null; [Test.Maus]::mouse_event(2, 0, 0, 0, 0)
    foreach ($s in 1..12) { [Test.Maus]::SetCursorPos([int]($vor.X - ($vor.X - 40) * $s / 12), [int]($vor.Y + $vor.Height / 2 + 5 * $s)) | Out-Null; Start-Sleep -Milliseconds 40 }; [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 2
    Bild 'mini-4-links'; if ((Get-Content (Join-Path $lokal 'Local.xml') -Raw) -notmatch '<Mini>Left</Mini>' -or (MiniLage).X -gt 60) { Mangel 'Das Mini-Dock lässt sich nicht an den linken Rand ziehen.' } else { Write-Host 'OK: Mini-Dock gezogen' }
}
Beenden; Lokal ''
Get-Process | Where-Object ProcessName -like 'GirAncora*' | Stop-Process -Force -ErrorAction Ignore; Remove-Item (Join-Path $lokal 'Notes.xml*') -ErrorAction Ignore

# Hinausziehen in einen Ordner, Papierkorb in der Mitte, Fächer beim Schweben, Ring "Jetzt passend"
$ziel = Join-Path $env:TEMP 'ziehziel'; $quelle = Join-Path $env:TEMP 'ziehquelle.txt'; Remove-Item $ziel -Recurse -Force -ErrorAction Ignore; New-Item -ItemType Directory -Force $ziel | Out-Null; Set-Content $quelle 'gezogen'
Lokal ''; Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language><HoverFan>true</HoverFan><HideAfterLaunch>false</HideAfterLaunch></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children><DockItem Name=`"Zieh mich`"><Target>$quelle</Target></DockItem><DockItem Name=`"Zeichen`"><Target>C:\Windows\System32\charmap.exe</Target></DockItem><DockItem Kind=`"System`" Name=`"Passend`"><Target>Suited</Target></DockItem><DockItem Kind=`"System`" Name=`"Weg damit`"><Target>Timer</Target></DockItem></Children></Root></GirAncora>" -Encoding utf8
Start-Process explorer.exe $ziel; Start-Sleep 6; $w = [Test.Maus]::FindWindow('CabinetWClass', [NullString]::Value)
Starten; Hier | Out-Null
function Ziehen($name, $zuX, $zuY) { $r = (Eintrag $name).Current.BoundingRectangle; $vonX = $r.X + $r.Width / 2; $vonY = $r.Y + $r.Height / 2; [Test.Maus]::SetCursorPos([int]$vonX, [int]$vonY) | Out-Null; Start-Sleep -Milliseconds 300; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); foreach ($s in 1..25) { [Test.Maus]::SetCursorPos([int]($vonX + ($zuX - $vonX) * $s / 25), [int]($vonY + ($zuY - $vonY) * $s / 25)) | Out-Null; [Test.Maus]::mouse_event(1, 0, 0, 0, 0); Start-Sleep -Milliseconds 40 }; Start-Sleep 1 }
if ($w -eq [IntPtr]::Zero) { Write-Host '::warning::Das Explorer-Fenster ist nicht da.' } else {
    $e = [Test.Maus+RECT]::new(); [Test.Maus]::GetWindowRect($w, [ref]$e) | Out-Null; Write-Host "Explorer: $($e.L),$($e.T),$($e.R),$($e.B)"; $breit = $e.R - $e.L
    $x = if ([math]::Abs($e.R - 60 - $mitteX) -gt 260) { $e.R - 60 } else { $e.L + [int]($breit * 0.45) }; Ziehen 'Zieh mich' $x ($e.B - 90); Bild 'zieh-1-hinaus'; [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 3
    if (-not (Test-Path (Join-Path $ziel 'ziehquelle.txt'))) { InsLog 'zieh-1-hinaus'; Mangel 'Die Datei kommt beim Hinausziehen nicht im Ordner an.' } else { Write-Host 'OK: Datei hinausgezogen' }
    if (-not (Test-Path $quelle)) { Mangel 'Das Original ist beim Hinausziehen verschwunden.' }
}
Hier | Out-Null; if (-not (Eintrag 'Zieh mich')) { Mangel 'Das Symbol ist nach dem Hinausziehen aus dem Dock verschwunden.' }
Ziehen 'Weg damit' $mitteX $mitteY; Bild 'zieh-2-papierkorb'; InsLog 'zieh-2-papierkorb'; [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 2; Tippen '{ENTER}'; $n = Hier
if ($n -contains 'Weg damit') { Bild 'zieh-3-noch-da'; InsLog 'zieh-3-noch-da'; Mangel 'Der Papierkorb in der Mitte entfernt nicht.' } else { Write-Host 'OK: Papierkorb in der Mitte' }
Druecken 'Zeichen'; Start-Sleep 3; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 1; Hier | Out-Null
$r = (Eintrag 'Zeichen').Current.BoundingRectangle; [Test.Maus]::SetCursorPos([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) | Out-Null; [Test.Maus]::mouse_event(1, 1, 0, 0, 0); Start-Sleep 3
$f = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'HoverFan')); Bild 'faecher'; InsLog 'faecher'; if ($f -eq [IntPtr]::Zero) { Mangel 'Der Fächer kommt nicht.' } else { Write-Host 'OK: Fächer' }
[Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 2; if ([Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'HoverFan')) -ne [IntPtr]::Zero) { Mangel 'Der Fächer bleibt stehen.' }
Hier | Out-Null; Druecken 'Passend'; $n = Hier; Bild 'ring-passend'; if ($n -notcontains 'Zeichen') { InsLog 'ring-passend'; Mangel "Der Ring schlägt das eben Gestartete nicht vor: $($n -join ', ')" } else { Write-Host 'OK: Jetzt passend' }
Beenden; Get-Process charmap, notepad -ErrorAction Ignore | Stop-Process -Force; Lokal ''

# Beiseitelegen (Kürzel, Beenden, Absturz) und Bild im Bild
Lokal ''; Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Beiseite"><Target>PutAside</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; Start-Process charmap.exe; Start-Sleep 4; $cw = (Get-Process charmap | Where-Object MainWindowHandle -ne 0 | Select-Object -First 1).MainWindowHandle
if (-not $cw) { Write-Host '::warning::Die Zeichentabelle ist nicht aufgegangen.' } else {
    [Test.Maus]::SetForegroundWindow($cw) | Out-Null; Start-Sleep 1; [Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x10, 0x42)); Start-Sleep 3; Bild 'beiseite-1'
    if ([Test.Maus]::IsWindowVisible($cw)) { Mangel 'Strg+Alt+Umschalt+B legt das Fenster nicht beiseite.' } else { Write-Host 'OK: beiseitegelegt' }
    Hier | Out-Null; Druecken 'Beiseite'; $n = Hier; Bild 'beiseite-2-ring'; InsLog 'beiseite-2-ring'; Write-Host "Beiseite: $($n -join ' | ')"
    Start-Process (Resolve-Path $Exe) '--quit' -Wait; Start-Sleep 2; if (-not [Test.Maus]::IsWindowVisible($cw)) { Mangel 'Beim Beenden kommt das beiseitegelegte Fenster nicht zurück.' } else { Write-Host 'OK: zurück beim Beenden' }
    Starten; [Test.Maus]::SetForegroundWindow($cw) | Out-Null; Start-Sleep 1; [Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x10, 0x42)); Start-Sleep 3
    Get-Process | Where-Object ProcessName -like 'GirAncora*' | Stop-Process -Force; Start-Sleep 2; Starten; Start-Sleep 2; if (-not [Test.Maus]::IsWindowVisible($cw)) { Mangel 'Nach einem Absturz bleibt das beiseitegelegte Fenster verschwunden.' } else { Write-Host 'OK: zurück nach Absturz' }
    $titel = [Test.Maus]::TextIn($cw); [Test.Maus]::SetForegroundWindow($cw) | Out-Null; Start-Sleep 1; [Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x10, 0x50)); Start-Sleep 3
    $pip = [Windows.Automation.AutomationElement]::RootElement.FindAll('Children', [Windows.Automation.Condition]::TrueCondition) | Where-Object { $_.Current.Name -like "$(Text 'de' 'Pip'): *" } | Select-Object -First 1
    Bild 'pip-1'; InsLog 'pip-1'; if (-not $pip) { Mangel 'Bild im Bild geht nicht auf.' } else {
        $r = $pip.Current.BoundingRectangle; Write-Host "OK: Bild im Bild $($r.Width)x$($r.Height)"; [Test.Maus]::SetCursorPos([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) | Out-Null; Start-Sleep -Milliseconds 500; [Test.Maus]::mouse_event(0x800, 0, 0, 120, 0); [Test.Maus]::mouse_event(0x800, 0, 0, 120, 0); Start-Sleep 1; Bild 'pip-2-groesser'
        [Test.Maus]::mouse_event(8, 0, 0, 0, 0); [Test.Maus]::mouse_event(16, 0, 0, 0, 0); Start-Sleep 1; Bild 'pip-3-menue'; InsLog 'pip-3-menue'; $m = Ueberall (Text 'de' 'PipCrop')
        if (-not $m) { Mangel 'Das Menü von Bild im Bild fehlt.' } else { Drauf $m; Start-Sleep 2; $e = [Test.Maus+RECT]::new(); [Test.Maus]::GetWindowRect($cw, [ref]$e) | Out-Null
            [Test.Maus]::SetCursorPos($e.L + 60, $e.T + 120) | Out-Null; Start-Sleep -Milliseconds 300; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); foreach ($s in 1..10) { [Test.Maus]::SetCursorPos($e.L + 60 + 18 * $s, $e.T + 120 + 9 * $s) | Out-Null; Start-Sleep -Milliseconds 40 }; [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 2; Bild 'pip-4-ausschnitt'; InsLog 'pip-4-ausschnitt' }
    }
}
Beenden; Get-Process charmap -ErrorAction Ignore | Stop-Process -Force; Lokal ''

# Ablage auf allen PCs: kopieren, Alter, Löschen nur der Kopie; Suche in Dateiinhalten
$gem = 'C:\gemeinsam'; Remove-Item $gem -Recurse -Force -ErrorAction Ignore; New-Item -ItemType Directory -Force "$gem\20200101-120000 ALTPC", "$gem\$((Get-Date).ToUniversalTime().ToString('yyyyMMdd-HHmmss')) ANDERER", "$gem\Eigenes" | Out-Null
Set-Content "$gem\20200101-120000 ALTPC\uralt.txt" 'x'; Set-Content "$gem\Eigenes\bleibt.txt" 'x'; Get-ChildItem $gem -Filter '*ANDERER' | ForEach-Object { Set-Content (Join-Path $_.FullName 'vom-anderen.txt') 'x' }
Set-Content 'C:\ablegen.txt' 'Original'; Lokal "<SharedShelf>$gem</SharedShelf>"
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Name="Ablegen"><Target>C:\ablegen.txt</Target></DockItem><DockItem Kind="System" Name="Fach"><Target>Shelf</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; Start-Sleep 3; Hier | Out-Null; Druecken 'Fach'; Start-Sleep 2; Zu; Start-Sleep 3; Hier | Out-Null; Druecken 'Fach'; Start-Sleep 1; $n = Hier; Bild 'ablage-1'; InsLog 'ablage-1'
if ($n -notcontains 'vom-anderen.txt' -or $n -contains 'uralt.txt') { Mangel "Die Ablage auf allen PCs zeigt das Falsche: $($n -join ' | ')" } else { Write-Host 'OK: Ablage vom anderen PC' }
if ((Test-Path "$gem\20200101-120000 ALTPC") -or -not (Test-Path "$gem\Eigenes\bleibt.txt")) { Mangel 'Die Ablage räumt falsch auf.' }
Beenden; Remove-Item $gem -Recurse -Force -ErrorAction Ignore
Set-Content (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Inhalt.txt') 'Hier steht Zwetschgenkuchen im Text.'; try { Set-Service WSearch -StartupType Manual; Start-Service WSearch } catch { Write-Host "WSearch: $_" }; $ws = Get-Service WSearch -ErrorAction Ignore; Write-Host "Windows-Suche: $($ws.Status)"
Lokal ''; Starten; DockNachVorn; Start-Sleep 40; Tippen '?zwetschgenkuchen'; Start-Sleep 6; $n = Hier; Bild 'inhalt-1'; InsLog 'inhalt-1'; Write-Host "Inhaltssuche: $($n -join ' | ')"; if ($ws.Status -eq 'Running' -and $n -notcontains 'Inhalt.txt') { Write-Host '::warning::Der Windows-Index kennt die neue Datei (noch) nicht.' }
if ($n.Count -eq 0) { Mangel 'Die Suche mit ? zeigt auch keine Apps mehr.' }; Zu; Beenden

# Bildschirmaufnahme: GIF und MP4 des Monitors
$videos = Join-Path ([Environment]::GetFolderPath('MyVideos')) 'GirAncora'; Remove-Item $videos -Recurse -Force -ErrorAction Ignore
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Aufnahme"><Target>ScreenRecord</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
foreach ($art in 'gif', 'mp4') {
    Lokal "<GadgetNotes><GadgetNote Key=`"ScreenRecord`">$(if ($art -eq 'gif') { '1' } else { '0' })|1|1</GadgetNote></GadgetNotes>"; Starten; Hier | Out-Null; Druecken 'Aufnahme'; Start-Sleep 2; Bild "aufnahme-1-$art"; InsLog "aufnahme-1-$art"
    $k = Ueberall (Text 'de' 'CaptureScreen'); if (-not $k) { Mangel 'Das Fenster für die Aufnahme fehlt.'; Beenden; continue }
    Drauf $k; Start-Sleep 3; $n = Start-Process notepad.exe -PassThru; foreach ($s in 1..30) { [Test.Maus]::SetCursorPos(200 + 15 * $s, 200 + 8 * $s) | Out-Null; Start-Sleep -Milliseconds 100 }; Bild "aufnahme-2-$art"; InsLog "aufnahme-2-$art"
    $k = Ueberall (Text 'de' 'CaptureDone'); if ($k) { Drauf $k }; Start-Sleep 5; $da = @(Get-ChildItem $videos -Filter "*.$art" -ErrorAction Ignore)
    if ($da.Count -ne 1 -or $da[0].Length -lt 5000 -or $da[0].Name -like '~*') { Bild "aufnahme-3-$art"; InsLog "aufnahme-3-$art"; Mangel "Die Aufnahme als $art fehlt: $((Get-ChildItem $videos -ErrorAction Ignore).Name -join ', ')"; Get-Content (Join-Path $lokal 'Fehler.log') -ErrorAction Ignore | Select-Object -Last 12 }
    else { Write-Host "OK: Aufnahme $($da[0].Name) $($da[0].Length)"; if ($da[0].Length -lt 1500000) { $b = [Convert]::ToBase64String([IO.File]::ReadAllBytes($da[0].FullName)); for ($i = 0; $i -lt $b.Length; $i += 4000) { Write-Host "BILD film-$art $($b.Substring($i, [math]::Min(4000, $b.Length - $i)))" } } }
    Get-Process notepad -ErrorAction Ignore | Stop-Process -Force; Beenden
}
Lokal ''

# Eigene Rechtsklick-Menüs und "Was kann GirAncora?"
Lokal ''; Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language><FeaturesOff>Tools</FeaturesOff><DockMenu>SettingsMenu,AddMenu,-DocksMenu,-DataMenu</DockMenu></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Uhr"><Target>Timer</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; Hier | Out-Null; Menue
function Oben($name) { $k = Ueberall $name; if ($k) { $k.Current.BoundingRectangle.Y } else { 99999 } }
if ((Oben (Text 'de' 'SettingsMenu')) -gt (Oben (Text 'de' 'AddMenu')) -or -not (Ueberall (Text 'de' 'MenuMore'))) { Mangel 'Das eigene Menü steht nicht in der gewählten Reihenfolge.' }
if (Ueberall (Text 'de' 'DataMenu')) { Mangel 'Ein abgelegter Eintrag steht noch oben im Menü.' }
Bild 'eigenes-menue-1'; InsLog 'eigenes-menue-1'
$k = Ueberall (Text 'de' 'HistoryMenu'); if (-not $k) { Mangel 'Der Verlauf fehlt im eigenen Menü.' } else {
    $r = $k.Current.BoundingRectangle; [Test.Maus]::SetCursorPos([int]($r.X + 30), [int]($r.Y + $r.Height / 2)) | Out-Null; Start-Sleep -Milliseconds 400; [Test.Maus]::mouse_event(8, 0, 0, 0, 0); [Test.Maus]::mouse_event(16, 0, 0, 0, 0); Start-Sleep 2
    $k = Ueberall (Text 'de' 'MenuUnder'); Bild 'eigenes-menue-2'; InsLog 'eigenes-menue-2'; if (-not $k) { Mangel 'Der Rechtsklick auf einen Menüeintrag bietet nichts an.' } else { Drauf $k; Start-Sleep 1; if ((Get-Content $datei -Raw) -notmatch '-HistoryMenu') { Mangel 'Ablegen unter "Mehr" wird nicht gespeichert.' } else { Write-Host 'OK: eigenes Menü' } }
}
Zu; Menue; $k = Ueberall (Text 'de' 'HelpMenu'); if ($k) { Drauf $k; $k = Ueberall (Text 'de' 'WhatTitle'); if ($k) { Drauf $k; Start-Sleep 2 } }
$f = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'WhatTitle')); if ($f -eq [IntPtr]::Zero) { Bild 'was-1'; InsLog 'was-1'; Mangel 'Die Seite "Was kann GirAncora?" geht nicht auf.' } else {
    $w = [Windows.Automation.AutomationElement]::FromHandle($f); Bild 'was-1'; InsLog 'was-1'; Tippen 'qr'; Start-Sleep 1; Bild 'was-2'; InsLog 'was-2'
    $k = Knopf $w "$(Text 'de' 'WhatAdd'): $(Text 'de' 'QrCode')"; if (-not $k) { Mangel 'Die Suche nach einer Funktion findet nichts.' } else { Klick $k; Start-Sleep 1; $t = Get-Content $datei -Raw; if ($t -notmatch '<Target>QrCode' -or $t -match 'FeaturesOff>[^<]*Tools') { Mangel 'Ins Dock legen klappt nicht oder schaltet das Thema nicht ein.' } else { Write-Host 'OK: Was kann GirAncora' } }
}
Beenden; Lokal ''
# Ringe: Meistbenutzt, Projekte, Lesezeichen (Vivaldi als JSON, Firefox als echte SQLite-Datei)
Add-Type -Namespace Test -Name Lite -MemberDefinition @'
[DllImport("winsqlite3.dll")] static extern int sqlite3_open(byte[] file, out IntPtr db);
[DllImport("winsqlite3.dll")] static extern int sqlite3_exec(IntPtr db, byte[] sql, IntPtr a, IntPtr b, IntPtr c);
[DllImport("winsqlite3.dll")] static extern int sqlite3_close(IntPtr db);
public static int Run(string file, string sql) { IntPtr db; sqlite3_open(System.Text.Encoding.UTF8.GetBytes(file + "\0"), out db); int r = sqlite3_exec(db, System.Text.Encoding.UTF8.GetBytes(sql + "\0"), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); sqlite3_close(db); return r; }
'@
$viv = Join-Path $env:LOCALAPPDATA 'Vivaldi\User Data\Default'; $fuchs = Join-Path $env:APPDATA 'Mozilla\Firefox\Profiles\ab12.Mein Profil'; $projekte = Join-Path $env:TEMP 'projekte'
New-Item -ItemType Directory -Force $viv, $fuchs, "$projekte\Alt", "$projekte\Neu\.git" | Out-Null
Set-Content "$viv\Bookmarks" '{"roots":{"bookmark_bar":{"type":"folder","name":"Leiste","children":[{"type":"url","name":"Wetterdienst","url":"https://www.dwd.de/"},{"type":"folder","name":"Ordner A","children":[{"type":"url","name":"Tief","url":"https://example.org/"},{"type":"url","name":"Skript","url":"javascript:alert(1)"}]}]},"other":{"type":"folder","children":[{"type":"url","name":"Anderswo","url":"https://example.com/"}]}}}' -Encoding utf8
$sql = "CREATE TABLE moz_places(id INTEGER PRIMARY KEY, url TEXT); CREATE TABLE moz_bookmarks(id INTEGER PRIMARY KEY, type INTEGER, fk INTEGER, parent INTEGER, position INTEGER, title TEXT, guid TEXT); INSERT INTO moz_places VALUES(1,'https://www.mozilla.org/'),(2,'https://example.net/'); INSERT INTO moz_bookmarks VALUES(1,2,NULL,0,0,'','root________'),(2,2,NULL,1,0,'menu','menu________'),(3,2,NULL,1,1,'toolbar','toolbar_____'),(4,1,1,3,0,'Füchse','a'),(5,1,2,2,0,'Im Menü','b');"
Remove-Item "$fuchs\places.sqlite" -ErrorAction Ignore; Write-Host "SQLite: $([Test.Lite]::Run("$fuchs\places.sqlite", $sql))"; $summe = (Get-FileHash "$fuchs\places.sqlite").Hash
Set-Content "$projekte\Neu\.git\config" "[remote `"origin`"]`n`turl = git@github.com:itmkoeln/GirAncora.git"; Set-Content "$projekte\Neu\App.sln" ''; (Get-Item "$projekte\Alt").LastWriteTime = (Get-Date).AddDays(-9)
$aus = @(foreach ($b in 'Microsoft\Edge', 'Google\Chrome', 'BraveSoftware\Brave-Browser') { $n = @{ 'Microsoft\Edge' = 'Edge'; 'Google\Chrome' = 'Chrome'; 'BraveSoftware\Brave-Browser' = 'Brave' }[$b]; Get-ChildItem (Join-Path $env:LOCALAPPDATA "$b\User Data") -Directory -ErrorAction Ignore | ForEach-Object { "<string>$n|$($_.Name)</string>" } }) -join ''
Lokal "<ProjectFolders><string>$projekte</string></ProjectFolders><BookmarksOff>$aus</BookmarksOff>"
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Meist"><Target>MostUsed</Target></DockItem><DockItem Kind="System" Name="Projekte"><Target>Projects</Target></DockItem><DockItem Kind="System" Name="Lesezeichen"><Target>Bookmarks</Target></DockItem><DockItem Kind="Shortcut" Name="Zeichen"><Target>C:\Windows\System32\charmap.exe</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; Hier | Out-Null; Druecken 'Lesezeichen'; $n = Hier; Bild 'ring-1-lesezeichen'; InsLog 'ring-1-lesezeichen'; Write-Host "Lesezeichen: $($n -join ' | ')"
$v = $n | Where-Object { $_ -like 'Vivaldi*' } | Select-Object -First 1; $f = $n | Where-Object { $_ -like 'Firefox*' } | Select-Object -First 1
if (-not $v -or -not $f) { Mangel 'Vivaldi oder Firefox fehlt bei den Lesezeichen.' } else {
    Druecken $v; $n = Hier; Write-Host "Vivaldi: $($n -join ' | ')"; if ($n -notcontains 'Wetterdienst' -or $n -notcontains 'Ordner A' -or $n -notcontains 'Weitere Lesezeichen') { Mangel "Die Lesezeichen aus Vivaldi stimmen nicht: $($n -join ' | ')" }
    Druecken 'Ordner A'; $n = Hier; if ($n -notcontains 'Tief' -or $n -contains 'Skript') { Mangel "Der Lesezeichenordner stimmt nicht: $($n -join ' | ')" } else { Write-Host 'OK: Lesezeichen Vivaldi' }
    Beenden; Starten; Hier | Out-Null; Druecken 'Lesezeichen'; Hier | Out-Null; Druecken $f; $n = Hier; if ($n -notcontains 'Füchse' -or $n -notcontains 'Weitere Lesezeichen') { Mangel "Die Lesezeichen aus Firefox stimmen nicht: $($n -join ' | ')" } else { Write-Host 'OK: Lesezeichen Firefox' }
}
if ((Get-FileHash "$fuchs\places.sqlite").Hash -ne $summe -or (Get-ChildItem $fuchs).Count -ne 1) { Mangel 'Beim Lesen wurde im Firefox-Profil etwas verändert.' }
Beenden; Starten; Hier | Out-Null; Druecken 'Projekte'; $n = Hier; $i = [array]::IndexOf($n, 'Neu'); if ($i -lt 0 -or $i -gt [array]::IndexOf($n, 'Alt')) { Mangel "Die Projekte stimmen nicht: $($n -join ' | ')" } else {
    Druecken 'Neu'; $n = Hier; Bild 'ring-2-projekt'; InsLog 'ring-2-projekt'; Write-Host "Projekt: $($n -join ' | ')"; if ($n -notcontains 'App.sln' -or $n -notcontains 'github.com' -or $n -notcontains 'Explorer') { Mangel "Die Wege ins Projekt fehlen: $($n -join ' | ')" } else { Write-Host 'OK: Projekte' } }
Beenden; Starten; Hier | Out-Null; Druecken 'Zeichen'; Start-Sleep 3; Get-Process charmap -ErrorAction Ignore | Stop-Process -Force; Hier | Out-Null; Druecken 'Meist'; $n = Hier; if ($n -notcontains 'Zeichen') { Bild 'ring-3-meist'; InsLog 'ring-3-meist'; Mangel "Meistbenutzt zählt nicht: $($n -join ' | ')" } else { Write-Host 'OK: Meistbenutzt' }
Beenden; Remove-Item (Join-Path $env:LOCALAPPDATA 'Vivaldi'), $fuchs, $projekte -Recurse -Force -ErrorAction Ignore

# Handbuch: aus dem Menü, Suche, F1 in den Einstellungen; alle Sprachen haben alle Kapitel
Lokal ''; Remove-Item (Join-Path $lokal 'Fehler.log') -ErrorAction Ignore
foreach ($sprache in 'de', 'en', 'es', 'fr', 'it', 'pt', 'tr') {
    Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>$sprache</Language></Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$zeug</Children></Root></GirAncora>" -Encoding utf8
    Starten; Menue 59; $h = Fenster (Text $sprache 'ManualTitle'); $w = [Windows.Automation.AutomationElement]::FromHandle($h)
    $kapitel = $w.FindAll('Descendants', (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::ListItem))).Count
    if ($kapitel -ne 25) { Bild "handbuch-$sprache"; InsLog "handbuch-$sprache"; Mangel "Das Handbuch ($sprache) hat $kapitel statt 25 Kapitel." } else { Write-Host "OK: Handbuch $sprache" }
    if ($sprache -eq 'de') {
        Pruefen 'handbuch-1'; InsLog 'handbuch-1'; [System.Windows.Forms.SendKeys]::SendWait('^f'); Start-Sleep 1; [System.Windows.Forms.SendKeys]::SendWait('stift'); Start-Sleep 2; Bild 'handbuch-2-suche'; InsLog 'handbuch-2-suche'
        $gefunden = $w.FindAll('Descendants', (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::ListItem))).Count
        if ($gefunden -lt 1 -or $gefunden -ge 25) { Mangel "Die Suche im Handbuch filtert nicht ($gefunden)." } else { Write-Host "OK: Suche im Handbuch ($gefunden Kapitel)" }
        Zu; Zu
        Menue 5; Fenster (Text 'de' 'SettingsTitle') | Out-Null; [System.Windows.Forms.SendKeys]::SendWait('{F1}'); Start-Sleep 3; Fenster (Text 'de' 'ManualTitle') | Out-Null; Bild 'handbuch-3-f1'; InsLog 'handbuch-3-f1'; Write-Host 'OK: F1 in den Einstellungen'
    }
    Beenden
}

# Laufwerke: eingehängtes Abbild als USB-Ersatz, Netzlaufwerk, Freigabe, Ausgeblendete, Auswerfen mit und ohne Blockade
$abbild = Join-Path $env:TEMP 'girancora-test.vhdx'; Remove-Item $abbild -Force -ErrorAction Ignore
function Platte($befehle) { $f = Join-Path $env:TEMP 'platte.txt'; Set-Content $f $befehle; diskpart /s $f | Out-Null }
$freigabe = Join-Path $env:TEMP 'freigabe'; New-Item -ItemType Directory -Force $freigabe | Out-Null; Set-Content (Join-Path $freigabe 'a.txt') 'a'
New-SmbShare -Name girtest -Path $freigabe -FullAccess "$env:USERDOMAIN\$env:USERNAME" -ErrorAction Ignore | Out-Null
net use N: \\localhost\girtest /persistent:yes | Write-Host
Lokal ''
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language><UsbAppears>true</UsbAppears><NetShares>\\127.0.0.1\girtest</NetShares></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Laufwerke"><Target>Drives</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 5
function Oberflaeche { $script:ui = [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora')) }
function Namen { Oberflaeche; @($ui.FindAll([Windows.Automation.TreeScope]::Descendants, [Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $_.Current.Name }) }
Platte "create vdisk file=`"$abbild`" maximum=64 type=expandable", "select vdisk file=`"$abbild`"", 'attach vdisk', 'create partition primary', 'format fs=ntfs quick label=TESTSTICK', 'assign letter=T'
foreach ($i in 1..20) { Start-Sleep 1; if ((Namen) -contains 'TESTSTICK (T:)') { break } }
Pruefen 'laufwerk-1-eingesteckt'; InsLog 'laufwerk-1-eingesteckt'
if ((Namen) -notcontains 'TESTSTICK (T:)') { Mangel "Das eingesteckte Laufwerk erscheint nicht: $((Namen) -join ' | ')" } else {
    Write-Host "OK: Laufwerk nach $i s, $((Eintrag 'TESTSTICK (T:)').Current.HelpText)"
    if ((Eintrag 'TESTSTICK (T:)').Current.HelpText -notmatch 'frei von') { Mangel 'Der freie Platz fehlt.' }
    # erst blockiert, dann frei
    Set-Content T:\Lies.txt 'hallo'
    $halter = Start-Process powershell -ArgumentList '-NoProfile', '-Command', '$f = [IO.File]::Open(''T:\Lies.txt'', ''Open'', ''ReadWrite'', ''None''); Start-Sleep 120' -PassThru -WindowStyle Hidden; Start-Sleep 4
    $r = (Eintrag 'TESTSTICK (T:)').Current.BoundingRectangle; [Test.Maus]::SetCursorPos([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) | Out-Null; Start-Sleep -Milliseconds 600
    [Test.Maus]::mouse_event(8, 0, 0, 0, 0); [Test.Maus]::mouse_event(16, 0, 0, 0, 0); Start-Sleep 1; Pruefen 'laufwerk-2-menue'; InsLog 'laufwerk-2-menue'
    [System.Windows.Forms.SendKeys]::SendWait('{HOME}{DOWN}{DOWN}{ENTER}'); Start-Sleep 5; Pruefen 'laufwerk-3-blockiert'; InsLog 'laufwerk-3-blockiert'
    $h = [Test.Maus]::FindWindow([NullString]::Value, ((Text 'de' 'DriveBusy') -f 'TESTSTICK (T:)'))
    if ($h -eq [IntPtr]::Zero) { Mangel 'Die Meldung zum blockierten Laufwerk fehlt.' } else { Write-Host 'OK: Blockade gemeldet' }
    if (-not (Test-Path T:\Lies.txt)) { Mangel 'Das Laufwerk wurde trotz offener Datei ausgeworfen.' }
    $halter | Stop-Process -Force; Start-Sleep 2
    if ($h -ne [IntPtr]::Zero) { Tippen '{ENTER}'; Start-Sleep 4 }
    foreach ($i in 1..15) { if (-not (Test-Path T:\)) { break }; Start-Sleep 1 }; Start-Sleep 2
    Pruefen 'laufwerk-4-ausgeworfen'; InsLog 'laufwerk-4-ausgeworfen'
    if (Test-Path T:\) { Mangel 'Das Laufwerk wurde nicht ausgeworfen.' }
    elseif ((Namen) -contains 'TESTSTICK (T:)') { Mangel 'Das ausgeworfene Laufwerk steht noch im Dock.' } else { Write-Host 'OK: ausgeworfen' }
}
Platte "select vdisk file=`"$abbild`"", 'detach vdisk'
Oberflaeche; Druecken 'Laufwerke'; Start-Sleep 2; Pruefen 'laufwerk-5-ring'; InsLog 'laufwerk-5-ring'; $ring = Namen; Write-Host "Ring: $($ring -join ' | ')"
if ($ring -notcontains 'girtest – localhost (N:)' -or $ring -notcontains 'girtest – 127.0.0.1') { Mangel 'Im Ring fehlen Netzlaufwerk oder Freigabe.' } else { Write-Host 'OK: Netzlaufwerke' }
if ($ring -match '\(C:\)') { Mangel 'Die interne Festplatte ist nicht ausgeblendet.' }
$mehr = $ring | Where-Object { $_ -match '^Ausgeblendete zeigen' } | Select-Object -First 1
if (-not $mehr) { Mangel 'Ausgeblendete Laufwerke lassen sich nicht zeigen.' } else { Druecken $mehr; Start-Sleep 2; if (-not ((Namen) -match '\(C:\)')) { Mangel 'C: fehlt bei den ausgeblendeten.' } else { Write-Host 'OK: Ausgeblendete' }; Pruefen 'laufwerk-6-alle'; InsLog 'laufwerk-6-alle' }
Zu; Start-Sleep 1 # nur zurück, ein zweites Esc blendet das Dock aus
Menue 4; $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'SettingsTitle'))
if ($h -eq [IntPtr]::Zero) { Mangel 'Die Einstellungen gehen nicht auf (Laufwerke).' } else {
    $fenster = [Windows.Automation.AutomationElement]::FromHandle($h)
    Klick (Knopf $fenster 'Laufwerke'); Start-Sleep 4; Pruefen 'laufwerk-7-einstellungen'; InsLog 'laufwerk-7-einstellungen'
    Klick (Knopf $fenster (Text 'de' 'PageFeatures')); Pruefen 'laufwerk-8-funktionen'; InsLog 'laufwerk-8-funktionen'
    Klick (Knopf $fenster (Text 'de' 'PageLayout')); Pruefen 'laufwerk-9-zuruecksetzen'; InsLog 'laufwerk-9-zuruecksetzen'
    (Knopf $fenster (Text 'de' 'ResetPage')).GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep 1; Klick (Knopf $fenster 'OK')
}
Beenden
net use N: /delete /y | Out-Null; Remove-SmbShare -Name girtest -Force -ErrorAction Ignore; Remove-Item $abbild -Force -ErrorAction Ignore
# Abgeschaltete Funktionen und Zurücksetzen
Set-Content $datei '<GirAncora><Settings><Revision>4</Revision><Language>de</Language><IconSize>90</IconSize><FeaturesOff>Drives;Weather</FeaturesOff></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Laufwerke"><Target>Drives</Target></DockItem><DockItem Kind="System" Name="Wetter"><Target>Weather</Target></DockItem><DockItem Kind="System" Name="Sperren"><Target>Lock</Target></DockItem></Children></Root></GirAncora>' -Encoding utf8
Starten; $jetzt = Namen; Write-Host "Ohne Laufwerke und Wetter: $($jetzt -join ' | ')"
if ($jetzt -contains 'Laufwerke' -or $jetzt -contains 'Wetter' -or $jetzt -notcontains 'Sperren') { Mangel 'Abgeschaltete Funktionen sind noch zu sehen.' } else { Write-Host 'OK: Funktionen abgeschaltet' }
Menue 5; $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'SettingsTitle'))
if ($h -eq [IntPtr]::Zero) { Mangel 'Die Einstellungen gehen nicht auf (Zurücksetzen).' } else {
    $fenster = [Windows.Automation.AutomationElement]::FromHandle($h)
    Klick (Knopf $fenster (Text 'de' 'PageLayout')); (Knopf $fenster (Text 'de' 'ResetPage')).GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep 1; Klick (Knopf $fenster 'OK'); Start-Sleep 1
    if ((Get-Content $datei -Raw) -notmatch '<IconSize>56</IconSize>') { Mangel 'Zurücksetzen je Seite wirkt nicht.' } else { Write-Host 'OK: Zurücksetzen' }
}
Beenden

# Bilder für die Webseite: eigenes Hintergrundbild, alle Designs
if ($env:GITHUB_REF_NAME -notlike 'v*') {
    $papier = Join-Path (Resolve-Path $Bilder) 'hintergrund.bmp'
    $bmp = [System.Drawing.Bitmap]::new($flaeche.Width, $flaeche.Height); $g = [System.Drawing.Graphics]::FromImage($bmp); $g.SmoothingMode = 'AntiAlias'
    $v = [System.Drawing.Drawing2D.LinearGradientBrush]::new($flaeche, [System.Drawing.Color]::FromArgb(24, 42, 92), [System.Drawing.Color]::FromArgb(236, 122, 82), 55.0); $g.FillRectangle($v, $flaeche)
    foreach ($k in @(120, 90, 330, 255, 190, 90), @(560, 40, 380, 60, 170, 190), @(330, 330, 460, 214, 70, 130), @(700, 420, 300, 250, 220, 150), @(40, 470, 260, 40, 110, 170)) {
        $w = [System.Drawing.Drawing2D.GraphicsPath]::new(); $w.AddEllipse($k[0], $k[1], $k[2], $k[2])
        $q = [System.Drawing.Drawing2D.PathGradientBrush]::new($w); $q.CenterColor = [System.Drawing.Color]::FromArgb(235, $k[3], $k[4], $k[5]); $q.SurroundColors = @([System.Drawing.Color]::FromArgb(60, $k[3], $k[4], $k[5])); $g.FillPath($q, $w)
    }
    $bmp.Save($papier, [System.Drawing.Imaging.ImageFormat]::Bmp); $g.Dispose(); $bmp.Dispose()
    Add-Type -Namespace Test -Name Papier -MemberDefinition '[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool SystemParametersInfo(int a, int b, string c, int d);'
    [Test.Papier]::SystemParametersInfo(20, 0, $papier, 3) | Out-Null
    (New-Object -ComObject Shell.Application).MinimizeAll(); Start-Sleep 2
    # Meldungen des Build-Rechners schließen, sie lassen sich nicht minimieren
    foreach ($i in 1..5) { $f = [Test.Maus]::FindWindow('#32770', [NullString]::Value); if ($f -ne [IntPtr]::Zero -and [Test.Maus]::IsWindowVisible($f)) { [Test.Maus]::SendMessage($f, 0x10, 0, 0) | Out-Null; Start-Sleep 1 } }
    $apps = ('File Explorer', '%windir%\explorer.exe'), ('Terminal', 'shell:AppsFolder\Microsoft.WindowsTerminal_8wekyb3d8bbwe!App'), ('Notepad', '%windir%\System32\notepad.exe'), ('Paint', '%windir%\System32\mspaint.exe'), ('Remote Desktop', '%windir%\System32\mstsc.exe'), ('Task Manager', '%windir%\System32\Taskmgr.exe'), ('Registry', '%windir%\regedit.exe') | ForEach-Object { "<DockItem Kind=`"Shortcut`" Name=`"$($_[0])`"><Target>$($_[1])</Target></DockItem>" }
    $gruppe = "<DockItem Kind=`"Group`" Name=`"Tools`"><Children>$notiz<DockItem Kind=`"Shortcut`" Name=`"i`"><Target>%windir%\System32\msinfo32.exe</Target></DockItem><DockItem Kind=`"System`" Name=`"l`"><Target>Lock</Target></DockItem></Children></DockItem>"
    foreach ($d in @('Standard', 90, 'Dark'), @('Windows11', 55, 'Light'), @('Aero', 40, 'Dark'), @('Flat', 100, 'Light'), @('Glow', 92, 'Dark'), @('Aqua', 78, 'Light'), @('Liquid', 26, 'Light'), @('Luna', 100, 'Light'), @('LunaOlive', 100, 'Light'), @('LunaSilver', 100, 'Light'), @('Win31', 100, 'Light'), @('Win95', 100, 'Light'), @('Win2000', 100, 'Light'), @('MediaCenter', 92, 'Light'), @('Platinum', 100, 'Light'), @('BeOS', 100, 'Light'), @('NextStep', 100, 'Light'), @('Amiga', 100, 'Light'), @('Win1', 100, 'Light'), @('VistaBasic', 100, 'Light'), @('Win8', 100, 'Light'), @('Win10', 100, 'Light'), @('Phone7', 100, 'Light'), @('Phone8', 100, 'Light'), @('System7', 100, 'Light'), @('Rhapsody', 100, 'Light'), @('BrushedMetal', 100, 'Light'), @('OS2', 100, 'Light'), @('Synthwave', 100, 'Light'), @('LiquidPhone', 18, 'Light'), @('Plex', 100, 'Light'), @('Slate', 100, 'Light'), @('Jade', 60, 'Light'), @('Royale', 100, 'Light'), @('RoyaleNoir', 100, 'Light'), @('Zune', 100, 'Light'), @('System', 60, 'Dark')) {
        $name = $d[0]; $design = if ($name -eq 'System') { 'Windows11' } else { $name }
        Lokal $(if ($name -eq 'System') { '<ActiveDock>sys</ActiveDock>' })
        Set-Content $datei "<GirAncora><Settings><Revision>3</Revision><Language>en</Language><Design>$design</Design><Theme>$($d[2])</Theme><BackOpacity>$($d[1])</BackOpacity></Settings><Root Kind=`"Group`" Name=`"Work`"><Children>$apps$gruppe$ablauf</Children></Root><Docks>$(Seite 'sys' 'System' '' '' $system)</Docks></GirAncora>" -Encoding utf8
        [Test.Maus]::SetCursorPos(5, 5) | Out-Null
        $script:prozess = Start-Process (Resolve-Path $Exe) -PassThru; Start-Sleep 7
        Pruefen "web-$name"
        $voll = [System.Drawing.Image]::FromFile((Join-Path (Resolve-Path $Bilder) "web-$name.png")); $teil = [System.Drawing.Bitmap]::new(520, 520); $g = [System.Drawing.Graphics]::FromImage($teil)
        $g.DrawImage($voll, [System.Drawing.Rectangle]::new(0, 0, 520, 520), [System.Drawing.Rectangle]::new($mitteX - 260, $mitteY - 260, 520, 520), 'Pixel'); $strom = [IO.MemoryStream]::new()
        $art = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'; $guete = [System.Drawing.Imaging.EncoderParameters]::new(1); $guete.Param[0] = [System.Drawing.Imaging.EncoderParameter]::new([System.Drawing.Imaging.Encoder]::Quality, [long]92)
        $teil.Save($strom, $art, $guete); $g.Dispose(); $teil.Dispose(); $voll.Dispose(); $text = [Convert]::ToBase64String($strom.ToArray())
        for ($i = 0; $i -lt $text.Length; $i += 900) { Write-Host "BILD web-$name $($text.Substring($i, [Math]::Min(900, $text.Length - $i)))" }
        Beenden
    }
}
Lokal ''; Set-Content $datei '<GirAncora><Settings><Revision>3</Revision></Settings></GirAncora>' -Encoding utf8

if ($maengel) { throw "$($maengel.Count) Mängel: $($maengel -join ' | ')" }

# 2. Jede Sprache: App-Liste, Einstellungen, Info und Lizenzen
foreach ($sprache in 'de', 'en', 'it', 'es', 'pt', 'tr', 'fr', 'nl', 'sv', 'da', 'no', 'pl', 'uk', 'ksh') {
    Set-Content (Join-Path $daten 'GirAncora.xml') "<GirAncora><Settings><Language>$sprache</Language></Settings></GirAncora>" -Encoding utf8
    Starten
    Menue 0; foreach ($i in 1..10) { if ([Test.Maus]::FindWindow([NullString]::Value, (Text $sprache 'AddApp')) -ne [IntPtr]::Zero) { break }; Start-Sleep -Milliseconds 500; if ($i -eq 10) { Write-Host 'Menü ein zweites Mal'; Zu; Menue 0 } }; Pruefen "$sprache-1-app-liste"
    $apps = [Test.Maus]::Listeneintraege((Fenster (Text $sprache 'AddApp')))
    if ($apps -lt 1) { throw 'Die Liste der installierten Apps ist leer.' }
    Zu
    Menue 4; Pruefen "$sprache-2-einstellungen"; Fenster (Text $sprache 'SettingsTitle') | Out-Null; Zu
    Menue 5; Pruefen "$sprache-3-daten"; Fenster (Text $sprache 'DataTitle') | Out-Null; Zu
    Menue 61; Pruefen "$sprache-4-fehlerbericht"; Fenster (Text $sprache 'ReportTitle') | Out-Null; Zu
    Menue 60; Pruefen "$sprache-5-lizenzen"; Fenster (Text $sprache 'AboutTitle') | Out-Null; Zu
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
$p = Start-Process (Resolve-Path $Setup) -ArgumentList '/CURRENTUSER', '/LANG=de' -PassThru; Start-Sleep 8; Bild 'installer-1'; InsLog 'installer-1'; [System.Windows.Forms.SendKeys]::SendWait('{ENTER}'); Start-Sleep 2; Bild 'installer-2'; InsLog 'installer-2'; Get-Process 'GirAncora-Setup*' -ErrorAction Ignore | Stop-Process -Force; Start-Sleep 1
Still (Resolve-Path $Setup) '/CURRENTUSER', '/TASKS=autostart'
foreach ($teil in 'GirAncora.exe', 'LICENSE.txt', 'THIRD-PARTY-NOTICES.txt', 'Licenses\Inno Setup *.txt') {
    if (-not (Test-Path (Join-Path $ordner $teil))) { throw "Nach der Installation fehlt $teil." }
}
if (-not (Get-ItemProperty $run).GirAncora) { throw 'Der Autostart-Eintrag fehlt.' }
$Exe = Join-Path $ordner 'GirAncora.exe'
Starten; Menue 60; Pruefen 'setup-2-installiert'; Zu
Still (Resolve-Path $Setup) '/CURRENTUSER'
if (-not $prozess.WaitForExit(3000)) { throw 'Das laufende Dock wurde beim Update nicht beendet.' }
Starten; Pruefen 'setup-3-nach-update'
# So ruft das Programm den Installer beim Update auf: danach muss es von selbst wieder laufen
$p = Start-Process (Resolve-Path $Setup) -ArgumentList '/SILENT', '/SP-', '/SUPPRESSMSGBOXES', '/NORESTART', '/CURRENTUSER', '/UPDATE=1' -PassThru; if (-not $p.WaitForExit(120000)) { throw 'Der Installer hängt beim Update.' }
Start-Sleep 5; if (-not (Get-Process GirAncora -ErrorAction Ignore | Where-Object Path -eq $Exe)) { Mangel 'Nach dem Update startet das Programm nicht wieder.' } else { Write-Host 'OK: Neustart nach Update' }
Get-Process GirAncora -ErrorAction Ignore | Stop-Process -Force; Start-Sleep 1
if ($aelter -and (Aktualisieren $Exe)) { foreach ($i in 1..40) { Start-Sleep 2; if ((Get-Item $Exe -ErrorAction Ignore).VersionInfo.FileVersion -like '1.18.0*') { break } }
    if ((Get-Item $Exe).VersionInfo.FileVersion -notlike '1.18.0*') { Bild 'update-3-installiert'; InsLog 'update-3-installiert'; Mangel 'Das Update der installierten Version kam nicht an.' } else { Write-Host 'OK: Update installiert' }
    Start-Sleep 5 }
Get-Process 'GirAncora*' -ErrorAction Ignore | Stop-Process -Force; Start-Sleep 1
Still (Join-Path $ordner 'unins000.exe')
Start-Sleep 3
if (Test-Path (Join-Path $ordner 'GirAncora.exe')) { throw 'Die Deinstallation hat GirAncora.exe nicht entfernt.' }
if ((Get-ItemProperty $run).GirAncora) { throw 'Die Deinstallation hat den Autostart-Eintrag nicht entfernt.' }
Write-Host 'Installer geprüft: Installation, Update bei laufendem Dock, Deinstallation.'
if ($maengel) { throw "$($maengel.Count) Mängel: $($maengel -join ' | ')" }
