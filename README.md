# GirAncora

**Deutsch** · [English](README.en.md) · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [Türkçe](README.tr.md)

Kreisförmiger Programmstarter für Windows 10, 11 und Windows Server 2016 bis 2025.

**[Neueste Version herunterladen](https://github.com/itmkoeln/GirAncora-Releases/releases/latest)**

Der Name verbindet italienisch *giro* (Kreis) und *ancora* (Anker); „gira ancora“ heißt „dreht sich weiter“. Die Idee stammt von Circle Dock, der Code ist vollständig neu.

## Bedienung

| Aktion | Wirkung |
|---|---|
| Strg+Alt+Leertaste | Dock öffnen oder schließen |
| Mausrad, Pfeiltasten | Drehen |
| Strg+Mausrad | Transparenz ändern |
| Klick | Starten, Gruppe oder Ordner öffnen |
| Klick in die Mitte, Esc | Zurück, auf oberster Ebene schließen |
| Tippen, dann Eingabe | Suchen und starten |
| Strg+Umschalt+Eingabe | Als Administrator starten |
| Tab | Symbol per Tastatur wählen |
| Dateien, Ordner oder Links hineinziehen | Hinzufügen |
| Symbol ziehen | Umsortieren, in eine Gruppe legen, auf die Mitte = eine Ebene höher |
| Mitte oder freie Fläche ziehen | Dock verschieben |
| Rechtsklick | Menü mit allen Funktionen |
| F2, Entf | Bearbeiten, entfernen |

Alle Tasten lassen sich unter **Einstellungen > Tastenkürzel** ändern. Das Dock startet mit Windows, erscheint an seiner letzten Position und bleibt wahlweise im Vordergrund oder im Hintergrund, also hinter den Fenstern und vor dem Desktop. Umschalten per Rechtsklick oder unter **Bedienung**.

## Farben und Erkennbarkeit

Hell/Dunkel, Akzentfarbe und Kontrastdesigns kommen aus Windows. Beim Öffnen prüft das Dock die Farben dahinter (nur im Arbeitsspeicher, nichts wird gespeichert) und gibt schlecht lesbaren Texten und Symbolen eine eigene Fläche. Die Transparenz ist von 0 bis 100 % einstellbar.

## Sprachen

Deutsch, Englisch, Italienisch, Spanisch, Portugiesisch und Türkisch. GirAncora folgt der Sprache von Windows; umstellen lässt sie sich unter **Einstellungen > Aussehen**. Für alle anderen Sprachen erscheint Englisch.

## Daten

Einträge und Einstellungen liegen in `%APPDATA%\GirAncora`. Liegt neben der EXE ein Ordner `Data`, bleibt alles dort (portabel).

## Bauen

`GirAncora.slnx` in Visual Studio 2026 öffnen (Workload **.NET-Desktopentwicklung**) und F5 drücken. Gebaut wird für .NET 10, ab Visual Studio 18.12 zusätzlich für .NET 11.

## Neue Version veröffentlichen

Änderungen in `CHANGELOG.md` eintragen, dann ein Tag pushen. GitHub baut die EXE-Dateien, testet sie auf Windows in allen Sprachen und legt sie in [GirAncora-Releases](https://github.com/itmkoeln/GirAncora-Releases/releases) ab. Dafür muss das Secret `RELEASES_TOKEN` gültig sein.

```
git tag v1.2.0
git push origin v1.2.0
```

## Übersetzen

Die Texte stehen in `GirAncora/Texte/Strings*.resx`. Der Bau schlägt fehl, wenn in einer Sprache ein Text fehlt.

## Lizenz

MIT, siehe [LICENSE.txt](LICENSE.txt). Die Hinweise zu enthaltenen Komponenten erzeugt der Bau aus den tatsächlich verwendeten .NET-Paketen; du findest sie im Programm unter **Info und Lizenzen** und bei jedem Release als `THIRD-PARTY-NOTICES.txt`.

© 2026 Thomas Müller (itm)
