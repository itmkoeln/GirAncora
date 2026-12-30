# GirAncora für Administratoren

[English](ADMIN.en.md)

Vorgaben können aus drei Quellen kommen. Bei Widersprüchen gewinnt die erste:

1. **Gruppenrichtlinie**, Computer vor Benutzer
2. **Vorgabedatei auf einem Netzlaufwerk**
3. **`GirAncora.policy.xml` neben dem Programm**

GirAncora liest sie beim Start und danach alle zehn Minuten.

## Gruppenrichtlinie

1. Den Inhalt des Ordners [Richtlinien](Richtlinien) nach `C:\Windows\PolicyDefinitions` oder in den zentralen Speicher der Domäne kopieren: `GirAncora.admx` und die Ordner `de-DE` und `en-US`.
2. Im Gruppenrichtlinien-Editor unter **Administrative Vorlagen > GirAncora** einstellen.

Firmen-Docks und Startbelegung stehen in einer Vorgabedatei. Deren Pfad trägst du unter **Vorgabedatei** ein.

## Vorgabedatei

Beginne mit [Beispiel.policy.xml](Richtlinien/Beispiel.policy.xml). Ohne Domäne legst du die Datei als `GirAncora.policy.xml` neben `GirAncora.exe`. Soll sie nur auf ein Netzlaufwerk verweisen, genügt:

```xml
<GirAncoraPolicy Source="\\server\freigabe\GirAncora.policy.xml" />
```

| Angabe | Bedeutung |
|---|---|
| `OwnDocks="false"` | Nur die Firmen-Docks erscheinen |
| `LockedSettings="Hidden"` | Gesperrte Einstellungen fehlen ganz, sonst sind sie grau |
| `Disable="…"` | Abgeschaltete Funktionen, mit Semikolon getrennt: `Import`, `CustomItems`, `Updates`, `Currency`, `Weather`, `Calendar`, `Tasks`, `NoteSharing` (auch das Einreichen eigener Designs), `DataFolder` (auch die Ablage auf allen PCs), `Drives`, `Profiles`, `System` (alle Systemaktionen) oder einzeln, zum Beispiel `System:Shutdown` |
| `<Setting Name="…" Value="…" />` | Gesperrte Einstellung. Mit `Locked="false"` nur ein Startwert für neue Nutzer |
| `<StartDock>` | Startbelegung für neue Nutzer, danach frei änderbar |
| `<Dock Id="…" Groups="…">` | Firmen-Dock. Ohne `Groups` für alle. Nutzer können es nicht ändern |

`Name` ist der Name der Einstellung aus der `GirAncora.xml` eines Nutzers, zum Beispiel `Design`, `Theme`, `IconSize` oder `HideInFullscreen`. Für Laufwerke gibt es `HiddenDrives` (nie zeigen, zum Beispiel `C:;S:;\\nas\intern`), `NetShares`, `UsbAppears`, `DriveWarn` und `HideFixedDrives`; ganze Bereiche schaltet `FeaturesOff` ab, zum Beispiel `Layouts;Servers`. Möglich sind `Drives`, `Servers`, `Layouts`, `Weather`, `Calendar`, `Tasks`, `Helpers` (Timer, Zettel, Farbpipette, Lineal), `Displays` (Auslastung, Akkus, Weltuhr), `Focus` (Nicht stören, Pomodoro, Pausen), `MonitorTools`, `Mood` (Tag und Nacht, Jahreszeiten, Klänge, Hintergrundbilder), `FileTools`, `Rings` (Meistbenutzt, Projekte, Lesezeichen), `Sound` (Lautstärke je Programm), `VirtualDesktops`, `Tech` (GitHub, Dienste, Netzwerk, Ports, WSL, Docker, Git), `Tools` (Kennwort, QR-Code, Umrechner und die übrigen Werkzeuge), `Day` (Tag und Alltag), `Present` (Vorführen, Gästemodus, Schalter), `Play` (Spiele, Würfel, Glücksrad), `Media` (Spiele, Radio, Sprachmemo, OBS), `Safety` (Sicherheits-Check, Verbindungen, Nutzung, Drucken), `Places` (FRITZ!Box, Selbsthilfe, Meldungen, WLAN, Auflösung), `Desk` (Hinweise, Besprechungen) und `RecentFiles`. Mit `Weather` entfallen auch die Abfragen beim Deutschen Wetterdienst, mit `Calendar` die der Schulferien. Dazu kommen `Autostart`, `CheckUpdates`, `CurrencyRates`, `BackupFolder`, `DataFolder` und `Setup`.

**Tipp:** Stelle ein Dock in GirAncora zusammen und kopiere den Abschnitt `<Children>` aus `%APPDATA%\GirAncora\GirAncora.xml` in die Vorgabedatei.

## AD-Gruppen

`Groups` nimmt Namen wie `FIRMA\Buchhaltung` oder SIDs, mit Semikolon getrennt. Verschachtelte Gruppen zählen mit. Eine neue Mitgliedschaft wirkt nach der nächsten Anmeldung.

## Unterwegs

Ist das Netzlaufwerk nicht erreichbar, gilt der letzte bekannte Stand. GirAncora merkt sich dafür die Vorgabedatei und die SIDs der Gruppen unter `%LOCALAPPDATA%\GirAncora`.

## Installieren

```
GirAncora-Setup-x.y.z-x64.exe /VERYSILENT /ALLUSERS /NORESTART
```

## Grenzen

- Nutzer dürfen die Vorgabedateien nur lesen können, sonst können sie sie ändern.
- Die Vorgaben sorgen für einheitliche PCs. Wer verhindern will, dass andere Programme starten, braucht zusätzlich AppLocker oder App Control for Business.

## Prüfen

**Rechtsklick auf die Dockmitte > Hilfe > Fehler melden…** zeigt unter `Policy:`, welche Quellen gelten. Fehler in einer Vorgabedatei stehen in `%LOCALAPPDATA%\GirAncora\Fehler.log`.
