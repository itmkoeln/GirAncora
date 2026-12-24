# GirAncora

Kreisförmiger Programmstarter für Windows. Der Name verbindet italienisch *giro* (Kreis) und *ancora* (Anker); „gira ancora“ heißt „dreht sich weiter“.

Idee nach Circle Dock. Vollständig neu geschrieben, ohne Code oder Grafiken des Originals.

## Bauen

1. `GirAncora.slnx` in Visual Studio 2026 öffnen (Workload **.NET-Desktopentwicklung**).
2. F5.

Gebaut wird für .NET 10. Ab Visual Studio 2026 18.12 (SDK 11) kommt .NET 11 automatisch dazu; die Version wählst du neben dem Startknopf.

## Weitergeben

Rechtsklick auf das Projekt > **Veröffentlichen**, dann ein Profil wählen:

| Profil | Ergebnis |
|---|---|
| Eigenstaendig-x64 | Eine EXE mit enthaltenem .NET, nichts zu installieren. Richtig für Server. |
| Eigenstaendig-ARM64 | Dasselbe für ARM-Geräte |
| Klein-x64 | Kleine EXE, braucht die .NET Desktop Runtime 10 |

Zielsysteme: Windows 10 ab 1607, Windows 11, Windows Server 2016, 2019, 2022, 2025 mit Desktopdarstellung (nicht Server Core).

### Neue Version veröffentlichen

In Visual Studio ein Tag wie `v1.0.0` anlegen und pushen, oder:

```
git tag v1.0.0
git push origin v1.0.0
```

GitHub baut daraus die EXE-Dateien, testet den Start auf Windows und legt sie in [GirAncora-Releases](https://github.com/itmkoeln/GirAncora-Releases/releases) ab. Dafür muss das Secret `RELEASES_TOKEN` gültig sein.

## Bedienung

| Aktion | Wirkung |
|---|---|
| Strg+Alt+Leertaste | Dock am Mauszeiger öffnen oder schließen |
| Mausrad, Pfeiltasten | Drehen |
| Strg+Mausrad | Transparenz ändern (hoch = durchsichtiger) |
| Klick | Starten, Gruppe oder Ordner öffnen |
| Klick in die Mitte, Esc | Zurück, auf oberster Ebene schließen |
| Tippen, dann Eingabe | Suchen und starten |
| Strg+Umschalt+Eingabe | Als Administrator starten |
| Tab | Symbol per Tastatur wählen |
| Dateien, Ordner, Links hineinziehen | Hinzufügen |
| Symbol ziehen | Umsortieren, auf eine Gruppe ablegen, auf die Mitte = eine Ebene höher |
| Mitte oder freie Fläche ziehen | Dock verschieben |
| Rechtsklick | Menü: hinzufügen, Symbol ändern, anheften, Einstellungen |
| F2, Entf | Bearbeiten, entfernen |

Mittlere Maustaste und Bildschirmrand als Auslöser lassen sich in den Einstellungen einschalten.

## Farben und Erkennbarkeit

Hell/Dunkel, Akzentfarbe und Kontrastdesigns kommen aus Windows und wechseln sofort mit. Vor dem Öffnen misst das Dock die Farben dahinter (nur im Arbeitsspeicher, nichts wird gespeichert).

Die Transparenz stellst du unter **Einstellungen > Aussehen** von 0 bis 100 % ein; die Prüfung verändert sie nicht, sondern bessert die einzelnen Teile nach:

- Text unter 4,5:1 Kontrast bekommt eine eigene Fläche; die Mitte wird bei Bedarf deckender.
- Hebt sich die Fläche mit weniger als 3:1 ab, bekommt sie einen doppelten Rand.
- Symbole, die auf der Dockfläche untergehen, bekommen eine helle oder dunkle Kachel.

## Daten

`%APPDATA%\GirAncora`. Portabel wird es, wenn neben der EXE ein Ordner `Data` liegt. Einträge aus der ersten Version (KreisDock) werden beim ersten Start übernommen.

## Aufbau

| Datei | Inhalt |
|---|---|
| DockForm.cs | Fenster, Eingaben, Zeichnen |
| DockLayout.cs | Kreis, Oval, Spirale |
| IconLoader.cs | Symbole in größter Auflösung |
| Theme.cs | Windows-Farben, Kontrastprüfung |
| Triggers.cs | Hotkey, Maustaste, Bildschirmrand |
| Config.cs | Einstellungen, Laden und Speichern |
| Dialogs.cs, SettingsForm.cs | Dialoge |
