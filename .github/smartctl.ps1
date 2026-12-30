# Holt smartctl (smartmontools, GPLv2) und den passenden Quelltext. Beides kommt mit fester Prüfsumme, der Quelltext liegt jedem Release bei.
param([string]$Version = '7.5', [string]$Ausgabe)
$ErrorActionPreference = 'Stop'
$dateien = @(
  @{ Name = "smartmontools-$Version.win32-setup.exe"; Summe = '896337fcc253220614cf8cdbd5cf2321c5aa326a37a04160a672a281e6104c70' },
  @{ Name = "smartmontools-$Version.tar.gz"; Summe = '690b83ca331378da9ea0d9d61008c4b22dde391387b9bbad7f29387f2595f76e' })
$ablage = New-Item -ItemType Directory -Force "$env:RUNNER_TEMP/smartmontools"
foreach ($d in $dateien) {
  $ziel = "$ablage/$($d.Name)"; $gut = $false
  foreach ($quelle in "https://github.com/smartmontools/smartmontools/releases/download/RELEASE_$($Version.Replace('.', '_'))/$($d.Name)", "https://downloads.sourceforge.net/project/smartmontools/smartmontools/$Version/$($d.Name)") {
    try { Invoke-WebRequest $quelle -OutFile $ziel -MaximumRetryCount 3 -RetryIntervalSec 10 -UserAgent 'curl/8' } catch { Write-Host "$quelle`: $_"; continue }
    if ((Get-FileHash $ziel).Hash -eq $d.Summe) { Write-Host "OK: $quelle"; $gut = $true; break }
    Write-Host "Prüfsumme stimmt nicht: $quelle"
  }
  if (-not $gut) { throw "$($d.Name) ließ sich nicht mit der richtigen Prüfsumme laden." }
}
& 7z x "$ablage/$($dateien[0].Name)" "-o$ablage/setup" -y | Out-Null
if ($LASTEXITCODE) { throw 'smartctl ließ sich nicht auspacken.' }
& tar -xzf "$ablage/$($dateien[1].Name)" -C $ablage
# Der Installer enthält beide Fassungen: genommen wird die mit 64 Bit
$exe = Get-ChildItem $ablage/setup -Recurse -Filter 'smartctl*.exe' | Where-Object Name -eq 'smartctl.exe' | Where-Object { $b = [IO.File]::ReadAllBytes($_.FullName); [BitConverter]::ToUInt16($b, [BitConverter]::ToInt32($b, 60) + 4) -eq 0x8664 } | Select-Object -First 1
if (-not $exe) { Get-ChildItem $ablage/setup -Recurse -File | ForEach-Object FullName; throw 'smartctl.exe (64 Bit) nicht gefunden.' }
New-Item -ItemType Directory -Force smartctl | Out-Null
Copy-Item $exe.FullName smartctl/smartctl.exe
Copy-Item "$ablage/smartmontools-$Version/COPYING" smartctl/COPYING
$zeile = & smartctl/smartctl.exe --version | Select-Object -First 1
Write-Host $zeile; if ($zeile -notmatch "smartctl $([regex]::Escape($Version))") { throw 'Falsche Version von smartctl.' }
if ($Ausgabe) { New-Item -ItemType Directory -Force $Ausgabe | Out-Null; Copy-Item "$ablage/$($dateien[1].Name)" $Ausgabe }
