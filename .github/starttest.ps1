# Startet das Dock auf dem Build-Rechner, öffnet Menü, Einstellungen und App-Liste
# und schlägt fehl, wenn das Programm dabei abstürzt.
param([Parameter(Mandatory)][string]$Exe, [string]$Bilder = 'starttest')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -Namespace Test -Name Maus -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(int flags, int dx, int dy, int data, System.IntPtr extra);
[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern System.IntPtr FindWindow(string klasse, string titel);
[DllImport("user32.dll")] public static extern bool IsWindowVisible(System.IntPtr fenster);
[DllImport("user32.dll")] public static extern System.IntPtr SendMessage(System.IntPtr fenster, int msg, System.IntPtr w, System.IntPtr l);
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
function Menue($taste) {
    [Test.Maus]::SetCursorPos($mitteX, $mitteY) | Out-Null; Start-Sleep -Milliseconds 400
    [Test.Maus]::mouse_event(8, 0, 0, 0, 0); [Test.Maus]::mouse_event(16, 0, 0, 0, 0); Start-Sleep 1
    if ($taste) { [System.Windows.Forms.SendKeys]::SendWait($taste); Start-Sleep 4 }
}

[Test.Maus]::SetCursorPos($mitteX, $mitteY) | Out-Null
$prozess = Start-Process (Resolve-Path $Exe) -PassThru
Start-Sleep 12
Pruefen '1-dock'
$vorher = [Test.Maus]::SichtbareFenster($prozess.Id)
if ($vorher -lt 1) { throw 'Das Dock ist nicht sichtbar.' }
Menue; Pruefen '2-menue'
if ([Test.Maus]::SichtbareFenster($prozess.Id) -le $vorher) { throw 'Das Kontextmenü ist nicht aufgegangen.' }
[System.Windows.Forms.SendKeys]::SendWait('{ESC}'); Start-Sleep 1
Menue 'e'; Pruefen '3-einstellungen'
Fenster 'GirAncora – Einstellungen' | Out-Null
[System.Windows.Forms.SendKeys]::SendWait('{ESC}'); Start-Sleep 1
Menue 'i'; Pruefen '4-app-liste'
$apps = [Test.Maus]::Listeneintraege((Fenster 'Installierte App hinzufügen'))
Write-Host "Gefundene Apps: $apps"
if ($apps -lt 1) { throw 'Die Liste der installierten Apps ist leer.' }
Stop-Process $prozess
