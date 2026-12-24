#!/usr/bin/env bash
# Erzeugt die drei WinGet-Dateien für eine Version. Aufruf: winget.sh <Version> <Ordner mit Installern> <Zielordner>
set -euo pipefail
v="$1"; von="$2"; ziel="$3"; mkdir -p "$ziel"
id=itmkoeln.GirAncora; schema=1.10.0
adresse="https://github.com/itmkoeln/GirAncora-Releases/releases/download/v$v"
summe() { sha256sum "$von/GirAncora-Setup-$v-$1.exe" | cut -c1-64 | tr a-f A-F; }
cat > "$ziel/$id.yaml" <<Y
# yaml-language-server: \$schema=https://aka.ms/winget-manifest.version.$schema.schema.json
PackageIdentifier: $id
PackageVersion: $v
DefaultLocale: en-US
ManifestType: version
ManifestVersion: $schema
Y
cat > "$ziel/$id.installer.yaml" <<Y
# yaml-language-server: \$schema=https://aka.ms/winget-manifest.installer.$schema.schema.json
PackageIdentifier: $id
PackageVersion: $v
MinimumOSVersion: 10.0.14393.0
InstallerType: inno
Scope: user
InstallerSwitches:
  Custom: /CURRENTUSER
UpgradeBehavior: install
ProductCode: '{8B2C6E0D-6B0F-4B0B-9C57-6E1B7C2F5A41}_is1'
Installers:
- Architecture: x64
  InstallerUrl: $adresse/GirAncora-Setup-$v-x64.exe
  InstallerSha256: $(summe x64)
- Architecture: arm64
  InstallerUrl: $adresse/GirAncora-Setup-$v-ARM64.exe
  InstallerSha256: $(summe ARM64)
ManifestType: installer
ManifestVersion: $schema
Y
sprache() { # Kürzel, Art, Kurztext, Beschreibung
cat > "$ziel/$id.locale.$1.yaml" <<Y
# yaml-language-server: \$schema=https://aka.ms/winget-manifest.$2.$schema.schema.json
PackageIdentifier: $id
PackageVersion: $v
PackageLocale: $1
Publisher: Thomas Müller (itm)
PublisherUrl: https://github.com/itmkoeln
PublisherSupportUrl: https://github.com/itmkoeln/GirAncora/issues
PackageName: GirAncora
PackageUrl: https://github.com/itmkoeln/GirAncora
License: MIT
LicenseUrl: https://github.com/itmkoeln/GirAncora/blob/master/LICENSE.txt
Copyright: © 2026 Thomas Müller (itm)
ShortDescription: $3
Description: $4
$5ReleaseNotesUrl: https://github.com/itmkoeln/GirAncora-Releases/releases/tag/v$v
ManifestType: $2
ManifestVersion: $schema
Y
}
sprache en-US defaultLocale "Circular app launcher for Windows" "Your most important programs, folders and links in a circle, one shortcut away. Search for every installed app, several docks, sequences and ready-made designs. No ads, no account." "Moniker: girancora
Tags:
- dock
- launcher
- productivity
"
sprache de-DE locale "Kreisförmiger Programmstarter für Windows" "Deine wichtigsten Programme, Ordner und Links in einem Kreis, eine Taste entfernt. Suche über alle installierten Apps, mehrere Docks, Abläufe und fertige Designs. Keine Werbung, kein Konto." ""
