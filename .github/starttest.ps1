param([string]$Exe,[string]$Setup,[string]$Bilder='starttest')
$ErrorActionPreference='Stop'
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
function Lokal($inhalt) { New-Item -ItemType Directory -Force $lokal | Out-Null; Set-Content (Join-Path $lokal 'Local.xml') "<LocalState><SetupDone>true</SetupDone><TourSeen>1.12</TourSeen><FeaturesSeen>1.60</FeaturesSeen>$inhalt</LocalState>" -Encoding utf8 }

$agendadock = '<GirAncora><Settings><Revision>4</Revision><Language>de</Language><HubClock>true</HubClock></Settings><Root Kind="Group" Name="Dock"><Children>' + ((1..12 | % { "<DockItem Name=`"App $_`"><Target>C:\Windows\System32\$(@('notepad','charmap','calc','mspaint','cmd','msinfo32','write','control','regedt32','taskmgr','eventvwr','odbcad32')[$_-1]).exe</Target></DockItem>" }) -join '') + '</Children></Root></GirAncora>'
New-Item -ItemType Directory -Force $daten,$lokal | Out-Null
$v = [ordered]@{ jetzt=@(); r2r=@('-p:PublishReadyToRun=true'); offen=@('-p:EnableCompressionInSingleFile=false'); r2roffen=@('-p:PublishReadyToRun=true','-p:EnableCompressionInSingleFile=false'); r2roffengc=@('-p:PublishReadyToRun=true','-p:EnableCompressionInSingleFile=false','-p:ConcurrentGarbageCollection=false','-p:TieredPGO=false') }
foreach ($n in $v.Keys) { $a = $v[$n]; dotnet publish GirAncora/GirAncora.csproj -c Release -f net10.0-windows -r win-x64 -p:PublishProfile=Eigenstaendig-x64 @a -o "C:\v\$n" 2>&1 | Select-Object -Last 1; Write-Host "GROESSE $n $([int]((Get-Item C:\v\$n\GirAncora.exe).Length/1MB)) MB" }
foreach ($runde in 1..3) { foreach ($n in $v.Keys) {
  Lokal ''; Set-Content $datei $agendadock -Encoding utf8; $env:GIRANCORA_STARTLOG="C:\v\$n.txt"; $uhr=[Diagnostics.Stopwatch]::StartNew(); $p = Start-Process "C:\v\$n\GirAncora.exe" -PassThru
  while ([Test.Maus]::SichtbareFenster($p.Id) -lt 1 -and $uhr.ElapsedMilliseconds -lt 30000) { Start-Sleep -Milliseconds 10 }; $s=$uhr.ElapsedMilliseconds; [Test.Maus]::SetCursorPos(5,5)|Out-Null; Start-Sleep 5; $p.Refresh(); $m0=$p.PrivateMemorySize64/1MB; Start-Sleep 12; $p.Refresh(); $m1=$p.PrivateMemorySize64/1MB; $w=$p.WorkingSet64/1MB; $c=$p.TotalProcessorTime; Start-Sleep 20; $p.Refresh(); $cpu=($p.TotalProcessorTime-$c).TotalMilliseconds/200
  foreach ($i in 1..10) { [Test.Maus]::Kuerzel([byte[]](0x11, 0x12, 0x20)); Start-Sleep -Milliseconds 700 }; Start-Sleep 12; $p.Refresh()
  Write-Host ("MESS {0,-12} Start {1,5} ms | {2,4:N0} MB, Ruhe {3,4:N0} MB, danach {4,4:N0} MB, WS {5,4:N0} | CPU gesamt {6:N0} ms, Leerlauf {7:N2} % | {8}" -f $n,$s,$m0,$m1,($p.PrivateMemorySize64/1MB),$w,$p.TotalProcessorTime.TotalMilliseconds,$cpu,(Get-Content "C:\v\$n.txt" -Raw)); Stop-Process $p; $p.WaitForExit(); Start-Sleep 1 } }
