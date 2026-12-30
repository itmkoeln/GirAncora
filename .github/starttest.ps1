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
New-Item -ItemType Directory -Force $daten, $lokal | Out-Null
function TerminalImDock { ([regex]::Matches((Get-Content (Join-Path $daten 'GirAncora.xml') -Raw), 'WindowsTerminal_8wekyb3d8bbwe!App')).Count }
function Oberstes { [bool]([Test.Maus]::GetWindowLong($dock, -20) -band 8) }
function Zeichentabellen { @(Get-Process charmap -ErrorAction Ignore | Where-Object MainWindowHandle -ne 0) }
function Vorn { $n = 0; [Test.Maus]::GetWindowThreadProcessId([Test.Maus]::GetForegroundWindow(), [ref]$n) | Out-Null; $n }
function Stand($zip) { $z = [IO.Compression.ZipFile]::OpenRead($zip); try { [IO.StreamReader]::new($z.GetEntry('GirAncora.xml').Open()).ReadToEnd() } finally { $z.Dispose() } }
function AktivesDock { [regex]::Match((Get-Content (Join-Path $lokal 'Local.xml') -Raw), '<ActiveDock>(.*?)</ActiveDock>').Groups[1].Value }
function DockIst($id, $was) { $ist = AktivesDock; if ($ist -ne $id) { Mangel "${was}: Dock '$ist' statt '$id'." } else { Write-Host "OK: $was" } }
function Seite($id, $name, $attribute, $regeln, $inhalt) { "<DockPage Id=`"$id`" $attribute><Rules>$regeln</Rules><Root Kind=`"Group`" Name=`"$name`"><Children>$inhalt</Children></Root></DockPage>" }
function DockNamen { $h = [Test.Maus]::FindWindow([NullString]::Value, 'GirAncora'); if ($h -eq [IntPtr]::Zero) { return @() }; try { @([Windows.Automation.AutomationElement]::FromHandle($h).FindAll('Children', [Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $_.Current.Name }) } catch { @() } } # beim Wechsel geht das Fenster gerade zu
function WarteDock($name) { foreach ($i in 1..40) { Start-Sleep 1; if ((DockNamen) -contains $name) { return $true } }; $false }
function Ueberall($name) { try { [Windows.Automation.AutomationElement]::RootElement.FindFirst('Descendants', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty, $name)) } catch { } }
function Drauf($k) { $r = $k.Current.BoundingRectangle; [Test.Maus]::SetCursorPos([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) | Out-Null; Start-Sleep -Milliseconds 300; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 2 }
function WartenAuf($titel) { foreach ($i in 1..30) { Start-Sleep 1; $f = [Test.Maus]::FindWindow([NullString]::Value, $titel); if ($f -ne [IntPtr]::Zero) { [Test.Maus]::ShowWindow($f, 5) | Out-Null; Write-Host "Fenster $titel nach $i s, sichtbar $([Test.Maus]::IsWindowVisible($f))"; return $f } }; Write-Host "Fenster $titel fehlt" }
function Eintrag($name) { $ui.FindFirst('Children', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty, $name)) }
function Rahmen($titel) { $f = [Test.Maus]::FindWindow([NullString]::Value, $titel); $r = [Test.Maus+RECT]::new(); [Test.Maus]::GetWindowRect($f, [ref]$r) | Out-Null; $r }
function MenueMitte2($tasten) { Menue; [System.Windows.Forms.SendKeys]::SendWait($tasten); Start-Sleep 3 }
function Seiten($wann) {
    $i = Rahmen 'System Information'; $g = Rahmen 'Registry Editor'; Write-Host "Layout ${wann}: Info $($i.L)-$($i.R), Registry $($g.L)-$($g.R)"
    [Math]::Abs($i.L - $flaeche.Left) -le 12 -and [Math]::Abs($i.R - $flaeche.Left - $halb) -le 12 -and [Math]::Abs($g.L - $flaeche.Left - $halb) -le 12 -and [Math]::Abs($g.R - $flaeche.Right) -le 12
}
function Druecken($name) { (Eintrag $name).GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep 2 }
function Namen { @($ui.FindAll('Children', [Windows.Automation.Condition]::TrueCondition)) | ForEach-Object { $_.Current.Name } }
function Oberflaeche { [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora')) }
function Knopf($fenster, $name) { $fenster.FindFirst('Descendants', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty, $name)) }
function Klick($k) { $r = $k.Current.BoundingRectangle; [Test.Maus]::SetCursorPos([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) | Out-Null; Start-Sleep -Milliseconds 300; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 2 }
function Dav($art, $pfad, $inhalt, $typ) { Invoke-WebRequest "$u/$pfad" -CustomMethod $art -Headers $kopf -Body $inhalt -ContentType $typ -SkipHttpErrorCheck -TimeoutSec 10 }
function MenueMitte($tasten) { [Test.Maus]::SetCursorPos($mitteX, $mitteY) | Out-Null; Start-Sleep -Milliseconds 400; [Test.Maus]::mouse_event(8, 0, 0, 0, 0); [Test.Maus]::mouse_event(16, 0, 0, 0, 0); Start-Sleep 1; [System.Windows.Forms.SendKeys]::SendWait($tasten); Start-Sleep 3 }
function Aktualisieren($exe) {
    Lokal "<CheckUpdates>true</CheckUpdates><LastCheck>$((Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ'))</LastCheck><LatestVersion>1.18.0</LatestVersion>"
    Set-Content $datei $agendadock -Encoding utf8
    $script:prozess = Start-Process $exe -PassThru; Start-Sleep 8; MenueMitte '{HOME}{ENTER}'
    $h = [Test.Maus]::FindWindow([NullString]::Value, (Text 'de' 'UpdateTitle')); if ($h -eq [IntPtr]::Zero) { Bild 'update-fehlt'; InsLog 'update-fehlt'; Mangel 'Das Update-Fenster geht nicht auf.'; return $false }
    Bild 'update-1-fenster'; InsLog 'update-1-fenster'; Klick (Knopf ([Windows.Automation.AutomationElement]::FromHandle($h)) (Text 'de' 'UpdateNow'))
    if (-not $prozess.WaitForExit(120000)) { Bild 'update-haengt'; InsLog 'update-haengt'; Mangel 'Das Update beendet die alte Version nicht.'; return $false }
    return $true
}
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
function Farbe($x, $y) { $b = [System.Drawing.Bitmap]::new(1, 1); $g = [System.Drawing.Graphics]::FromImage($b); $g.CopyFromScreen($x, $y, 0, 0, $b.Size); $c = $b.GetPixel(0, 0); $g.Dispose(); $b.Dispose(); $c }
function Flaeche($farbe) { Start-Process powershell.exe -WindowStyle Hidden -PassThru -ArgumentList '-NoProfile', '-Command', "Add-Type -AssemblyName System.Windows.Forms; `$f = New-Object Windows.Forms.Form; `$f.StartPosition = 'Manual'; `$f.SetBounds(60, 20, 900, 680); `$f.BackColor = '$farbe'; `$f.Text = 'Flaeche'; `$f.Add_Shown({ `$f.Activate() }); `$f.ShowDialog()" }
function Hier { $u = [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora')); $script:ui = $u; @($u.FindAll('Children', [Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $_.Current.Name }) }
function Form($einstellung) { Lokal ''; Set-Content $datei "<GirAncora><Settings><Revision>4</Revision><Language>de</Language>$einstellung</Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$zeug</Children></Root></GirAncora>" -Encoding utf8; Starten; Start-Sleep 3; Hier | Out-Null }
function Dockklick($x, $y) { [Test.Maus]::SetCursorPos($mitteX + $x, $mitteY + $y) | Out-Null; Start-Sleep 1; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 3 }
function Breite { $h = [Test.Maus]::FindWindow([NullString]::Value, 'GirAncora'); $r = [Windows.Automation.AutomationElement]::FromHandle($h).Current; if (-not [Test.Maus]::IsWindowVisible($h) -or $r.IsOffscreen -or $r.BoundingRectangle.IsEmpty) { 0 } else { $r.BoundingRectangle.Width } }
function Ziehen($name, $zuX, $zuY) { $r = (Eintrag $name).Current.BoundingRectangle; $vonX = $r.X + $r.Width / 2; $vonY = $r.Y + $r.Height / 2; [Test.Maus]::SetCursorPos([int]$vonX, [int]$vonY) | Out-Null; Start-Sleep -Milliseconds 300; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); foreach ($s in 1..25) { [Test.Maus]::SetCursorPos([int]($vonX + ($zuX - $vonX) * $s / 25), [int]($vonY + ($zuY - $vonY) * $s / 25)) | Out-Null; [Test.Maus]::mouse_event(1, 0, 0, 0, 0); Start-Sleep -Milliseconds 40 }; Start-Sleep 1 }
function Oben($name) { $k = Ueberall $name; if ($k) { $k.Current.BoundingRectangle.Y } else { 99999 } }
function Platte($befehle) { $f = Join-Path $env:TEMP 'platte.txt'; Set-Content $f $befehle; diskpart /s $f | Out-Null }
function Oberflaeche { $script:ui = [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora')) }
function Namen { Oberflaeche; @($ui.FindAll([Windows.Automation.TreeScope]::Descendants, [Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $_.Current.Name }) }
function Still($datei, $argumente) {
    $p = Start-Process $datei -ArgumentList (@('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART') + $argumente) -PassThru -Wait
    if ($p.ExitCode) { throw "$datei meldet Fehler $($p.ExitCode)." }
}
Add-Type -Name Gdi -Namespace Test -MemberDefinition '[DllImport("user32.dll")] public static extern int GetGuiResources(IntPtr p, int kind);' -ErrorAction Ignore
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$ablauf = '<DockItem Kind="Sequence" Name="Ablauftest"><Children><DockItem Kind="Shortcut" Name="a"><Target>%windir%\System32\charmap.exe</Target></DockItem><DockItem Kind="Shortcut" Name="b" Delay="2"><Target>%windir%\System32\msinfo32.exe</Target></DockItem></Children></DockItem>'
$notiz = '<DockItem Kind="Shortcut" Name="Zeichentabelle"><Target>%windir%\System32\charmap.exe</Target></DockItem>'
$merker = Join-Path $env:TEMP 'girancora-merker.txt'; Remove-Item $merker -ErrorAction Ignore
$agendadock = '<GirAncora><Settings><Revision>4</Revision><Language>de</Language><HubClock>true</HubClock><HubDate>true</HubDate><CalendarDays>7</CalendarDays></Settings><Root Kind="Group" Name="Dock"><Children><DockItem Kind="System" Name="Wetter"><Target>Weather</Target></DockItem><DockItem Kind="System" Name="Kalender"><Target>Calendar</Target></DockItem><DockItem Kind="System" Name="Lineal"><Target>Ruler</Target></DockItem></Children></Root></GirAncora>'
try {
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

} catch { Mangel "Abbruch in Papier: PDF $_ $($_.InvocationInfo.ScriptLineNumber): $($_.InvocationInfo.Line.Trim())" }
try {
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

} catch { Mangel "Abbruch in Tour nach dem Update $_ $($_.InvocationInfo.ScriptLineNumber): $($_.InvocationInfo.Line.Trim())" }
if ($maengel.Count) { throw "Mängel: $($maengel -join ' | ')" }