# GirAncora

[Deutsch](README.md) · **English** · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [Türkçe](README.tr.md)

Circular app launcher for Windows 10, 11 and Windows Server 2016 to 2025.

**Quick access instead of a cluttered Start menu:** your most important programs, folders and links sit in a circle, one key away. No ads, no suggestions, no account.

**[Download the latest version](https://github.com/itmkoeln/GirAncora-Releases/releases/latest)**

The name combines the Italian words *giro* (circle) and *ancora* (anchor); “gira ancora” means “keeps turning”. The idea comes from Circle Dock, the code is entirely new.

## Usage

| Action | Effect |
|---|---|
| Ctrl+Alt+Space | Open or close the dock |
| Mouse wheel, arrow keys | Rotate |
| Ctrl+mouse wheel | Change transparency |
| Click | Start an item, open a group or folder |
| Click a running program | Switch to its window; several windows appear as a ring |
| Click the center, Esc | Go back; closes the dock at the top level |
| Type, then Enter | Search and start any installed app; the right arrow completes |
| Ctrl+Shift+Enter | Start as administrator |
| Tab | Select an icon with the keyboard |
| Drag in files, folders or links | Add |
| Drag an icon | Reorder, drop into a group, drop on the center = one level up |
| Drag the center or an empty area | Move the dock |
| Right-click | Menu with all functions |
| F2, Del | Edit, remove |

All keys can be changed under **Settings > Shortcuts**. The dock starts with Windows, appears at its last position and stays either in front of all windows or in the background, behind the windows and in front of the desktop. Switch with a right-click or under **Controls**.

## Colors and legibility

Light/dark mode, accent color and contrast themes come from Windows. When it opens, the dock checks the colors behind it (in memory only, nothing is stored) and puts a plate behind text and icons that would be hard to see. Transparency can be set from 0 to 100%.

## Languages

German, English, Italian, Spanish, Portuguese and Turkish. GirAncora follows the Windows language; you can change it under **Settings > Appearance**. All other languages fall back to English.

## Data

Items and settings are stored in `%APPDATA%\GirAncora`. If there is a folder named `Data` next to the EXE, everything stays there (portable). Under **Data and backup** you can move the data folder, for example to OneDrive so that several PCs share one dock, export everything to a file and restore one of the last 5 automatic backups.

## Internet

Only with your consent, GirAncora asks GitHub once a day whether there is a new version. It installs nothing by itself and sends no usage data.

## Reporting a problem

Right-click the center of the dock, **Report a problem…**. You see the report first and paste it into the [form](https://github.com/itmkoeln/GirAncora/issues/new?template=fehler.yml) yourself.

## Building

Open `GirAncora.slnx` in Visual Studio 2026 (**.NET desktop development** workload) and press F5. It builds for .NET 10 and, from Visual Studio 18.12, also for .NET 11.

## Publishing a new version

Add the changes to `CHANGELOG.md`, then push a tag. GitHub builds the EXE files, tests them on Windows in every language and places them in [GirAncora-Releases](https://github.com/itmkoeln/GirAncora-Releases/releases). This requires a valid `RELEASES_TOKEN` secret.

```
git tag v1.6.0
git push origin v1.6.0
```

## Translating

The texts are in `GirAncora/Texte/Strings*.resx`. The build fails if a text is missing in any language.

## License

MIT, see [LICENSE.txt](LICENSE.txt). The build generates the notices for included components from the .NET packages actually used; you will find them in the app under **About and licenses** and in every release as `THIRD-PARTY-NOTICES.txt`.

© 2026 Thomas Müller (itm)
