# Startet das Dock auf dem Build-Rechner, öffnet in jeder Sprache App-Liste, Einstellungen und
# Lizenzen und schlägt fehl, wenn das Programm abstürzt oder ein Fenster nicht aufgeht.
# Achtung: löscht %APPDATA%\GirAncora und %LOCALAPPDATA%\GirAncora, also nicht auf dem eigenen Rechner ausführen.
param([Parameter(Mandatory)][string]$Exe, [Parameter(Mandatory)][string]$Setup, [string]$Bilder = 'starttest')
$ErrorActionPreference = 'Stop'
if (-not $env:GITHUB_ACTIONS) { throw 'Nur für GitHub Actions: Der Test löscht %APPDATA%\GirAncora.' }
try { Set-DisplayResolution -Width 1600 -Height 900 -Force; Start-Sleep 3 } catch { Write-Host "Aufloesung: $_" }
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
function Lokal($inhalt) { New-Item -ItemType Directory -Force $lokal | Out-Null; Set-Content (Join-Path $lokal 'Local.xml') "<LocalState><SetupDone>true</SetupDone><TourSeen>1.12</TourSeen><FeaturesSeen>1.67</FeaturesSeen>$inhalt</LocalState>" -Encoding utf8 }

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
function Breite { $h = [Test.Maus]::FindWindow([NullString]::Value, 'GirAncora'); $r = [Windows.Automation.AutomationElement]::FromHandle($h).Current; if (-not [Test.Maus]::IsWindowVisible($h) -or $r.IsOffscreen -or $r.BoundingRectangle.IsEmpty) { 0 } else { $r.BoundingRectangle.Width } }
function Ziehen($name, $zuX, $zuY) { $r = (Eintrag $name).Current.BoundingRectangle; $vonX = $r.X + $r.Width / 2; $vonY = $r.Y + $r.Height / 2; [Test.Maus]::SetCursorPos([int]$vonX, [int]$vonY) | Out-Null; Start-Sleep -Milliseconds 300; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); foreach ($s in 1..25) { [Test.Maus]::SetCursorPos([int]($vonX + ($zuX - $vonX) * $s / 25), [int]($vonY + ($zuY - $vonY) * $s / 25)) | Out-Null; [Test.Maus]::mouse_event(1, 0, 0, 0, 0); Start-Sleep -Milliseconds 40 }; Start-Sleep 1 }
function Platte($befehle) { $f = Join-Path $env:TEMP 'platte.txt'; Set-Content $f $befehle; diskpart /s $f | Out-Null }
function Oberflaeche { $script:ui = [Windows.Automation.AutomationElement]::FromHandle([Test.Maus]::FindWindow([NullString]::Value, 'GirAncora')) }
function Namen { Oberflaeche; @($ui.FindAll([Windows.Automation.TreeScope]::Descendants, [Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $_.Current.Name }) }
function Still($datei, $argumente) {
    $p = Start-Process $datei -ArgumentList (@('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART') + $argumente) -PassThru -Wait
    if ($p.ExitCode) { throw "$datei meldet Fehler $($p.ExitCode)." }
}
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$ErrorActionPreference = 'Continue'
choco install ffmpeg -y --no-progress | Select-Object -Last 2; $ff = (Get-Command ffmpeg -ErrorAction Ignore).Source; if (-not $ff) { $ff = 'C:\ProgramData\chocolatey\bin\ffmpeg.exe' }; Write-Host "ffmpeg: $ff"
$sicht = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $flaeche = $sicht; Write-Host "Bildschirm: $sicht"
$bx = [int]($sicht.Width / 2); $by = [int](($sicht.Height - 48) / 2)
$mitteX = $bx; $mitteY = $by
# Hintergrund
$papier = Join-Path (Resolve-Path $Bilder) 'hintergrund.bmp'
$bmp = [System.Drawing.Bitmap]::new($sicht.Width, $sicht.Height); $g = [System.Drawing.Graphics]::FromImage($bmp); $g.SmoothingMode = 'AntiAlias'; $f = $sicht.Width / 1024.0
$v = [System.Drawing.Drawing2D.LinearGradientBrush]::new($sicht, [System.Drawing.Color]::FromArgb(18, 34, 84), [System.Drawing.Color]::FromArgb(236, 122, 82), 55.0); $g.FillRectangle($v, $sicht)
foreach ($k in @(120, 90, 330, 255, 190, 90), @(560, 40, 380, 60, 170, 190), @(330, 330, 460, 214, 70, 130), @(700, 420, 300, 250, 220, 150), @(40, 470, 260, 40, 110, 170)) {
    $w = [System.Drawing.Drawing2D.GraphicsPath]::new(); $w.AddEllipse([single]($k[0] * $f), [single]($k[1] * $f), [single]($k[2] * $f), [single]($k[2] * $f))
    $q = [System.Drawing.Drawing2D.PathGradientBrush]::new($w); $q.CenterColor = [System.Drawing.Color]::FromArgb(205, $k[3], $k[4], $k[5]); $q.SurroundColors = @([System.Drawing.Color]::FromArgb(0, $k[3], $k[4], $k[5])); $g.FillPath($q, $w)
}
$bmp.Save($papier, [System.Drawing.Imaging.ImageFormat]::Bmp); $g.Dispose(); $bmp.Dispose()
Add-Type -Namespace Test -Name Papier -MemberDefinition '[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool SystemParametersInfo(int a, int b, string c, int d);'
[Test.Papier]::SystemParametersInfo(20, 0, $papier, 3) | Out-Null
Set-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' HideIcons 1; Stop-Process -Name explorer -Force; Start-Sleep 8
$zs = Join-Path $env:TEMP 'zeiger.ps1'
Set-Content $zs @'
Add-Type -ReferencedAssemblies System.Windows.Forms, System.Drawing -TypeDefinition @"
using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Runtime.InteropServices; using System.Windows.Forms;
public class Zeiger : Form {
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int b, int c, uint f);
 [DllImport("user32.dll")] static extern bool GetCursorPos(out Point p);
 protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x80000 | 0x20 | 0x08000000 | 0x80 | 8; return p; } }
 protected override bool ShowWithoutActivation { get { return true; } }
 public Zeiger() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Size = new Size(30, 38); BackColor = Color.FromArgb(12, 12, 12); TransparencyKey = BackColor; TopMost = true; Text = "Zeigerbild";
  var t = new Timer(); t.Interval = 10; t.Tick += delegate { Point p; GetCursorPos(out p); SetWindowPos(Handle, new IntPtr(-1), p.X, p.Y, 0, 0, 0x0001 | 0x0010 | 0x0200); }; t.Start(); }
 protected override void OnPaint(PaintEventArgs e) { var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; var a = new PointF[] { new PointF(1.5f, 1.5f), new PointF(1.5f, 25), new PointF(7, 19.8f), new PointF(10.8f, 28.6f), new PointF(15, 26.8f), new PointF(11.2f, 18.2f), new PointF(18.6f, 18.2f) }; g.FillPolygon(Brushes.White, a); using (var p = new Pen(Color.Black, 1.8f)) { p.LineJoin = LineJoin.Round; g.DrawPolygon(p, a); } }
 [STAThread] public static void Los() { Application.Run(new Zeiger()); }
}
"@
[Zeiger]::Los()
'@ -Encoding utf8
$zp = Start-Process powershell.exe -WindowStyle Hidden -PassThru -RedirectStandardError (Join-Path $env:TEMP 'zeiger.txt') -ArgumentList '-NoProfile', '-Sta', '-ExecutionPolicy', 'Bypass', '-File', $zs; Start-Sleep 8
Write-Host "Zeigerbild: $([Test.Maus]::FindWindow([NullString]::Value, 'Zeigerbild')) $(Get-Content (Join-Path $env:TEMP 'zeiger.txt') -Raw -ErrorAction Ignore)"
function Leer { (New-Object -ComObject Shell.Application).MinimizeAll(); Start-Sleep 2 }
Leer
foreach ($i in 1..5) { $h = [Test.Maus]::FindWindow('#32770', [NullString]::Value); if ($h -ne [IntPtr]::Zero -and [Test.Maus]::IsWindowVisible($h)) { [Test.Maus]::SendMessage($h, 0x10, 0, 0) | Out-Null; Start-Sleep 1 } }
function Datei($name, $pfad) { $t = [Convert]::ToBase64String([IO.File]::ReadAllBytes($pfad)); Write-Host "Datei ${name}: $($t.Length)"; for ($i = 0; $i -lt $t.Length; $i += 4000) { Write-Host "BILD $name $($t.Substring($i, [Math]::Min(4000, $t.Length - $i)))" } }
function Foto($name, $x, $y, $b, $h, [switch]$Jpeg) {
    $bmp = [System.Drawing.Bitmap]::new([int]$b, [int]$h); $g = [System.Drawing.Graphics]::FromImage($bmp); $g.CopyFromScreen([int]$x, [int]$y, 0, 0, $bmp.Size); $g.Dispose(); $p = Join-Path (Resolve-Path $Bilder) "$name.png"; $bmp.Save($p); $bmp.Dispose()
    if ($Jpeg) { $j = [IO.Path]::ChangeExtension($p, 'jpg'); & $ff -v error -y -i $p -q:v 2 $j; $p = $j }; Datei $name $p }
function FotoFenster($name, $h, $rand = 26) { $r = [Test.Maus+RECT]::new(); [Test.Maus]::GetWindowRect($h, [ref]$r) | Out-Null; $x = [Math]::Max(0, $r.L - $rand); $y = [Math]::Max(0, $r.T - $rand); Foto $name $x $y ([Math]::Min($sicht.Width, $r.R + $rand) - $x) ([Math]::Min($sicht.Height, $r.B + $rand) - $y) -Jpeg }
$FB = [Math]::Min(1280, $sicht.Width); $FH = [Math]::Min(720, $sicht.Height - 48); $FX = [int](($sicht.Width - $FB) / 2); $FY = [Math]::Max(0, [int]($by - $FH / 2))
$global:auf = $null
function FilmAn($name) {
    $global:auf = Join-Path (Resolve-Path $Bilder) "$name.mkv"; Remove-Item $global:auf -ErrorAction Ignore
    $si = [System.Diagnostics.ProcessStartInfo]::new($ff, "-v error -y -f gdigrab -framerate 30 -draw_mouse 1 -offset_x $FX -offset_y $FY -video_size ${FB}x${FH} -i desktop -c:v libx264 -preset ultrafast -crf 8 -pix_fmt yuv444p `"$($global:auf)`""); $si.RedirectStandardInput = $true; $si.UseShellExecute = $false; $si.CreateNoWindow = $true
    $global:rec = [System.Diagnostics.Process]::Start($si); Start-Sleep 2 }
function FilmAus($name) { $global:rec.StandardInput.Write('q'); if (-not $global:rec.WaitForExit(20000)) { $global:rec.Kill() }; $z = [IO.Path]::ChangeExtension($global:auf, 'mp4'); & $ff -v error -y -i $global:auf -c:v libx264 -preset slow -crf 19 -pix_fmt yuv420p $z; Datei $name $z }
function Gleiten($x, $y, $ms = 700) { $p = [System.Windows.Forms.Cursor]::Position; $n = [Math]::Max(2, [int]($ms / 16)); $u = [Diagnostics.Stopwatch]::StartNew(); while ($true) { $t = [Math]::Min(1, $u.ElapsedMilliseconds / $ms); $e = $t * $t * (3 - 2 * $t); [Test.Maus]::SetCursorPos([int]($p.X + ($x - $p.X) * $e), [int]($p.Y + ($y - $p.Y) * $e)) | Out-Null; [Test.Maus]::mouse_event(1, 0, 0, 0, 0); if ($t -ge 1) { break }; Start-Sleep -Milliseconds 8 } }
function Zu2($name, $ms = 700) { $r = (Eintrag $name).Current.BoundingRectangle; Gleiten ($r.X + $r.Width / 2) ($r.Y + $r.Height / 2) $ms }
function Tipp { [Test.Maus]::mouse_event(2, 0, 0, 0, 0); Start-Sleep -Milliseconds 90; [Test.Maus]::mouse_event(4, 0, 0, 0, 0) }
function Dock { [Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x20)) }
function Schluss { Get-Process | Where-Object ProcessName -like 'GirAncora*' | Stop-Process -Force -ErrorAction Ignore; Get-Process notepad, mspaint -ErrorAction Ignore | Stop-Process -Force -ErrorAction Ignore; Start-Sleep 1 }
function Fall($was, [scriptblock]$block) { try { Write-Host "== $was"; & $block } catch { Write-Host "FEHLER ${was}: $_ $($_.InvocationInfo.ScriptLineNumber)"; try { Bild 'fehler'; InsLog 'fehler' } catch {} }; Schluss }
$ord = 'C:\Demo'; New-Item -ItemType Directory -Force $ord, "$ord\Export" | Out-Null; $w = @{ de = @('Browser', 'Explorer', 'Editor', 'Paint', 'Terminal', 'Aufgaben', 'Notizen', 'Timer', 'QR-Code', 'Helfer', 'Angebot.txt', 'Einkauf.txt', 'Reise.txt', 'Arbeit', 'Privat', 'Zuhause', 'Lineal', 'Farben'); en = @('Browser', 'Explorer', 'Editor', 'Paint', 'Terminal', 'Tasks', 'Notes', 'Timer', 'QR code', 'Helpers', 'Offer.txt', 'Shopping.txt', 'Trip.txt', 'Work', 'Private', 'Home', 'Ruler', 'Colours') }
function Konfig($s, $extra = '', $mini = '', $datei2 = '') { $n = $w[$s]; "<GirAncora><Settings><Revision>4</Revision><Language>$s</Language><Design>Windows11</Design><Theme>Dark</Theme><BackOpacity>45</BackOpacity><HideAfterLaunch>true</HideAfterLaunch>$extra</Settings><Root Kind=`"Group`" Name=`"Dock`"><Children>$datei2<DockItem Name=`"$($n[0])`"><Target>C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe</Target></DockItem><DockItem Name=`"$($n[1])`" $mini><Target>%windir%\explorer.exe</Target></DockItem><DockItem Name=`"$($n[2])`" $mini><Target>%windir%\System32\notepad.exe</Target></DockItem><DockItem Name=`"$($n[3])`"><Target>%windir%\System32\mspaint.exe</Target></DockItem><DockItem Name=`"$($n[4])`"><Target>shell:AppsFolder\Microsoft.WindowsTerminal_8wekyb3d8bbwe!App</Target></DockItem><DockItem Kind=`"System`" Name=`"$($n[5])`" $mini><Target>Tasks</Target></DockItem><DockItem Kind=`"System`" Name=`"$($n[6])`"><Target>Notes</Target></DockItem><DockItem Kind=`"System`" Name=`"$($n[7])`"><Target>Timer</Target></DockItem><DockItem Kind=`"System`" Name=`"$($n[8])`"><Target>QrCode</Target></DockItem><DockItem Kind=`"Group`" Name=`"$($n[9])`"><Children><DockItem Kind=`"System`" Name=`"$($n[16])`"><Target>Ruler</Target></DockItem><DockItem Kind=`"System`" Name=`"$($n[17])`"><Target>Palette</Target></DockItem></Children></DockItem></Children></Root></GirAncora>" }
New-Item -ItemType Directory -Force $daten, $lokal | Out-Null
foreach ($s in 'de', 'en') {
    $n = $w[$s]; foreach ($i in 10..12) { Set-Content "$ord\$($n[$i])" "GirAncora`r`n" }
    Fall "oeffnen-$s" { Lokal ''; Set-Content $datei (Konfig $s) -Encoding utf8; Starten; Leer; Hier | Out-Null; Dock; Start-Sleep 1; [Test.Maus]::SetCursorPos($bx - 380, $by + 190) | Out-Null
        FilmAn "x"; Dock; Start-Sleep -Milliseconds 1100; Hier | Out-Null; Zu2 $n[9] 600; Start-Sleep -Milliseconds 350; Zu2 $n[0] 450; Start-Sleep -Milliseconds 300; Zu2 $n[1] 350; Start-Sleep -Milliseconds 250; Zu2 $n[2] 350; Start-Sleep -Milliseconds 450; Tipp; Start-Sleep -Milliseconds 2600; FilmAus "film-oeffnen-$s" }
    if ($false) { Fall "dock-$s" { Lokal ''; Set-Content $datei (Konfig $s '<HubClock>true</HubClock>') -Encoding utf8; Starten; Leer; Hier | Out-Null; Zu2 $n[6] 200; Start-Sleep 1; Foto "foto-dock-$s" $FX $FY $FB $FH -Jpeg } }
    Fall "faecher-$s" { Lokal ''; Set-Content $datei (Konfig $s '<HoverFan>true</HoverFan>') -Encoding utf8; foreach ($i in 10..12) { Start-Process notepad.exe "$ord\$($n[$i])"; Start-Sleep 2 }; Leer; Starten; Leer; Hier | Out-Null; [Test.Maus]::SetCursorPos($bx - 380, $by + 190) | Out-Null; Start-Sleep 1
        FilmAn "x"; Zu2 $n[1] 700; Start-Sleep -Milliseconds 250; Zu2 $n[2] 400; Start-Sleep -Milliseconds 1700
        $h = [Test.Maus]::FindWindow([NullString]::Value, (Text $s 'HoverFan')); $r = [Test.Maus+RECT]::new(); [Test.Maus]::GetWindowRect($h, [ref]$r) | Out-Null; Foto "foto-faecher-$s" $FX $FY $FB $FH -Jpeg
        Gleiten ($r.L + 70) ($r.T + 52) 450; Start-Sleep -Milliseconds 350; Gleiten ($r.L + 80) ($r.T + 82) 300; Start-Sleep -Milliseconds 500; Tipp; Start-Sleep -Milliseconds 2200; FilmAus "film-faecher-$s" }
    Fall "ziehen-$s" { Lokal ''; Remove-Item "$ord\Export\*" -ErrorAction Ignore; Set-Content $datei (Konfig $s '' '' "<DockItem Name=`"$($n[10])`"><Target>$ord\$($n[10])</Target></DockItem>").Replace('HideAfterLaunch>true', 'HideAfterLaunch>false').Replace('<DockItem Name="Paint"><Target>%windir%\System32\mspaint.exe</Target></DockItem>', '') -Encoding utf8; Leer; Start-Process explorer.exe "$ord\Export"; Start-Sleep 5; $h = [Test.Maus]::FindWindow('CabinetWClass', [NullString]::Value); [Test.Maus]::MoveWindow($h, $FX + 10, $FY + 90, 470, 430, $true) | Out-Null
        Starten; Hier | Out-Null; [Test.Maus]::SetCursorPos($bx + 120, $by + 260) | Out-Null; Start-Sleep 1
        FilmAn "x"; Zu2 $n[10] 800; Start-Sleep -Milliseconds 400; [Test.Maus]::mouse_event(2, 0, 0, 0, 0); Start-Sleep -Milliseconds 200; Gleiten ($FX + 330) ($FY + 370) 1300; Start-Sleep -Milliseconds 500; [Test.Maus]::mouse_event(4, 0, 0, 0, 0); Start-Sleep -Milliseconds 2000; FilmAus "film-ziehen-$s"
        [Test.Maus]::SendMessage($h, 0x10, 0, 0) | Out-Null }
    Fall "mini-$s" { Lokal '<Mini>Right</Mini><MiniAt>0.5</MiniAt>'; Set-Content $datei (Konfig $s '<HideOnFocusLoss>true</HideOnFocusLoss>' 'Mini="true"') -Encoding utf8; Starten; Leer; if ((Breite) -gt 0) { Dock; Start-Sleep 1 }
        $h = [Test.Maus]::FindWindow([NullString]::Value, (Text $s 'MiniDock')); $r = [Test.Maus+RECT]::new(); [Test.Maus]::GetWindowRect($h, [ref]$r) | Out-Null; Write-Host "Mini $($r.L),$($r.T),$($r.R),$($r.B)"; $mx = [int](($r.L + $r.R) / 2); $my = [int](($r.T + $r.B) / 2); $alt = $FX; $script:FX = $sicht.Width - $FB; [Test.Maus]::SetCursorPos($bx + 100, $by + 200) | Out-Null
        FilmAn "x"; Gleiten $mx ($my - ($r.B - $r.T) * 0.3) 700; Start-Sleep -Milliseconds 600; Gleiten $mx $my 300; Start-Sleep -Milliseconds 400; Tipp; Start-Sleep -Milliseconds 1200; Hier | Out-Null; Zu2 $n[3] 700; Start-Sleep -Milliseconds 700; Gleiten ($bx - 420) ($by + 220) 500; Start-Sleep -Milliseconds 1200; FilmAus "film-mini-$s"; $script:FX = $alt }
    if ($false) { Fall "einstellungen-$s" { Lokal ''; Set-Content $datei (Konfig $s) -Encoding utf8; Starten; Leer; $vor = [Test.Maus]::GetForegroundWindow(); Start-Process (Resolve-Path $Exe) '--settings'; Start-Sleep 5; $h = [Test.Maus]::GetForegroundWindow(); FotoFenster "foto-einstellungen-$s" $h
        $k = Knopf ([Windows.Automation.AutomationElement]::FromHandle($h)) (Text $s 'PageLook'); if ($k) { Klick $k; Start-Sleep 1; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 1; FotoFenster "foto-aussehen-$s" $h } } }
    if ($false) { Fall "profile-$s" { $pdaten = Join-Path $lokal 'Profiles'; New-Item -ItemType Directory -Force "$pdaten\privat1\Local", "$pdaten\privat1\Data" | Out-Null; Lokal ''; Copy-Item (Join-Path $lokal 'Local.xml') "$pdaten\privat1\Local\Local.xml"
        Set-Content (Join-Path $lokal 'Profiles.xml') "<Profiles Active=`"`"><Profile Id=`"`" Name=`"$($n[13])`" /><Profile Id=`"privat1`" Name=`"$($n[14])`"><When Kind=`"Network`" Value=`"$($n[15])`" /></Profile></Profiles>" -Encoding utf8
        Set-Content $datei (Konfig $s) -Encoding utf8; Starten; Leer; Hier | Out-Null; Menue; $m = Ueberall (Text $s 'Profiles'); if ($m) { Drauf $m; $m = Ueberall (Text $s 'ProfilesEdit'); if ($m) { Drauf $m } }; Start-Sleep 1; $h = [Test.Maus]::GetForegroundWindow()
        $k = Knopf ([Windows.Automation.AutomationElement]::FromHandle($h)) $n[14]; if ($k) { Klick $k }; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 1; FotoFenster "foto-profile-$s" $h; Remove-Item (Join-Path $lokal 'Profiles.xml*'), $pdaten -Recurse -Force -ErrorAction Ignore } }
}
if ($false) { foreach ($d in @('Windows11', 45), @('Synthwave', 100), @('Cologne', 100), @('LiquidPhone', 25), @('LunaOlive', 100), @('Steampunk', 100), @('Aero', 40), @('Radar', 100), @('Win95', 100), @('Sakura', 100)) {
    Fall "wechsel-$($d[0])" { Lokal ''; Set-Content $datei (Konfig 'en').Replace('<Design>Windows11</Design>', "<Design>$($d[0])</Design>").Replace('<BackOpacity>45<', "<BackOpacity>$($d[1])<") -Encoding utf8; Starten; Leer; [Test.Maus]::SetCursorPos(5, 5) | Out-Null; Start-Sleep 1; Foto "wechsel-$($d[0])" $FX $FY $FB $FH -Jpeg }
}
}
Write-Host 'FERTIG'
