# Prüft die Übersetzungen: gleiche Schlüssel und Platzhalter in allen Sprachen, keine leeren
# oder im Programm unbekannten Texte.
$ErrorActionPreference = 'Stop'
$ordner = Join-Path $PSScriptRoot '../GirAncora'
$fehler = @()
function Lesen($datei) {
    $t = @{}
    ([xml](Get-Content $datei -Raw -Encoding utf8)).root.data | ForEach-Object { $t[$_.name] = [string]$_.value }
    $t
}
function Platzhalter($text) { ([regex]::Matches($text, '\{\d+\}').Value | Sort-Object -Unique) -join '' }

$basis = Lesen "$ordner/Texte/Strings.resx"
foreach ($datei in Get-ChildItem "$ordner/Texte/Strings.*.resx") {
    $sprache = Lesen $datei.FullName
    foreach ($k in $basis.Keys) {
        if (-not $sprache[$k]) { $fehler += "$($datei.Name): '$k' fehlt" }
        elseif ((Platzhalter $basis[$k]) -ne (Platzhalter $sprache[$k])) { $fehler += "$($datei.Name): andere Platzhalter bei '$k'" }
    }
    foreach ($k in $sprache.Keys) { if (-not $basis.ContainsKey($k)) { $fehler += "$($datei.Name): '$k' gibt es in Strings.resx nicht" } }
}
$csDateien = @()
foreach ($projekt in @('../GirAncora', '../GirAncora.Core', '../GirAncora.Desktop')) {
    $pfad = Join-Path $PSScriptRoot $projekt
    if (Test-Path $pfad) { $csDateien += Get-ChildItem $pfad -Filter '*.cs' -Recurse }
}
$quelltext = ($csDateien | Get-Content -Raw -Encoding utf8) -join "`n"
$benutzt = [regex]::Matches($quelltext, 'L\.T\("(\w+)"') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique
foreach ($k in $benutzt) { if (-not $basis.ContainsKey($k)) { $fehler += "Im Programm benutzt, aber nicht übersetzt: '$k'" } }
foreach ($k in $basis.Keys) { if ($k -notin $benutzt) { $fehler += "Wird nicht benutzt: '$k'" } }
if ($fehler) { $fehler | ForEach-Object { Write-Host "::error::$_" }; exit 1 }
Write-Host "Übersetzungen vollständig: $($basis.Count) Texte"
