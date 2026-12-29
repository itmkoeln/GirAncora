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
$quelltext = (Get-ChildItem "$ordner/*.cs" | Get-Content -Raw -Encoding utf8) -join "`n"
$benutzt = [regex]::Matches($quelltext, 'L\.T\("(\w+)"') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique
foreach ($k in $benutzt) { if (-not $basis.ContainsKey($k)) { $fehler += "Im Programm benutzt, aber nicht übersetzt: '$k'" } }
foreach ($k in $basis.Keys) { if ($k -notin $benutzt) { $fehler += "Wird nicht benutzt: '$k'" } }
# Handbuch: gleich viele Kapitel je Sprache, bekannte Platzhalter, und "Einstellungen > Seite" muss es wirklich geben
$seiten = 'PageLook', 'PageLayout', 'PageControl', 'PageMonitors', 'PageAnimation', 'PageFeatures', 'PageExtras', 'Drives', 'PageAgenda', 'PageReminders', 'PageFocus', 'PageMood', 'PageShortcuts'
$kapitel = @{}
foreach ($sprache in 'de', 'en', 'es', 'fr', 'it', 'pt', 'tr') {
    $texte = Lesen "$ordner/Texte/Strings$(if ($sprache -ne 'en') { ".$sprache" }).resx"
    $readme = Get-Content "$ordner/../README$(if ($sprache -ne 'de') { ".$sprache" }).md" -Raw -Encoding utf8
    $buch = Get-Content "$ordner/../Handbuch/$sprache.md" -Raw -Encoding utf8
    $kapitel[$sprache] = [regex]::Matches($readme, '(?m)^## ').Count
    if ([regex]::Matches($buch, '(?m)^## ').Count -ne 2) { $fehler += "Handbuch/$sprache.md: zwei Kapitel erwartet" }
    foreach ($m in [regex]::Matches($buch, '\{\{(\w+)\}\}')) { if (-not $texte[$m.Groups[1].Value]) { $fehler += "Handbuch/$sprache.md: unbekannter Platzhalter $($m.Value)" } }
    $kopf = $texte['SettingsMenu'].TrimEnd([char]0x2026) + ' > '
    foreach ($m in [regex]::Matches($readme, '\*\*([^*\n]+)\*\*')) {
        $ziel = $m.Groups[1].Value
        if ($ziel.StartsWith($kopf) -and ($ziel.Substring($kopf.Length) -split ' > ' | Where-Object { $_ -notin ($seiten | ForEach-Object { $texte[$_] }) })) { $fehler += "README ($sprache): die Seite '$ziel' gibt es nicht" }
    }
}
if (@($kapitel.Values | Sort-Object -Unique).Count -ne 1) { $fehler += "Die READMEs haben verschieden viele Kapitel: $(($kapitel.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join ', ')" }
if ($fehler) { $fehler | ForEach-Object { Write-Host "::error::$_" }; exit 1 }
Write-Host "Übersetzungen vollständig: $($basis.Count) Texte"
