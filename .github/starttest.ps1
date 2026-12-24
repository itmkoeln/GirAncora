# Startet das Dock auf dem Build-Rechner, öffnet Menü, Einstellungen und App-Liste
# und schlägt fehl, wenn das Programm dabei abstürzt.
param([Parameter(Mandatory)][string]$Exe, [string]$Bilder = 'starttest')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -Namespace Test -Name Maus -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(int flags, int dx, int dy, int data, System.IntPtr extra);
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
    Write-Host "OK: $schritt"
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
Menue; Pruefen '2-menue'
[System.Windows.Forms.SendKeys]::SendWait('{ESC}'); Start-Sleep 1
Menue 'e'; Pruefen '3-einstellungen'
[System.Windows.Forms.SendKeys]::SendWait('{ESC}'); Start-Sleep 1
Menue 'i'; Pruefen '4-app-liste'
Stop-Process $prozess
