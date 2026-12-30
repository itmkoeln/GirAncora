# GirAncora for administrators

[Deutsch](ADMIN.md)

Policies can come from three sources. If they conflict, the first one wins:

1. **Group Policy**, computer before user
2. **Policy file on a network share**
3. **`GirAncora.policy.xml` next to the program**

GirAncora reads them at startup and every ten minutes after that.

## Group Policy

1. Copy the contents of the [Richtlinien](Richtlinien) folder to `C:\Windows\PolicyDefinitions` or to the central store of your domain: `GirAncora.admx` and the folders `de-DE` and `en-US`.
2. Configure it in the Group Policy editor under **Administrative Templates > GirAncora**.

Company docks and the initial dock are kept in a policy file. Enter its path under **Policy file**.

## Policy file

Start with [Beispiel.policy.xml](Richtlinien/Beispiel.policy.xml). Without a domain, place the file as `GirAncora.policy.xml` next to `GirAncora.exe`. If it should only point to a network share, this is enough:

```xml
<GirAncoraPolicy Source="\\server\share\GirAncora.policy.xml" />
```

| Entry | Meaning |
|---|---|
| `OwnDocks="false"` | Only company docks are shown |
| `LockedSettings="Hidden"` | Locked settings are not shown; otherwise they are greyed out |
| `Disable="…"` | Features turned off, separated by semicolons: `Import`, `CustomItems`, `Updates`, `Currency`, `Weather`, `Calendar`, `Tasks`, `NoteSharing` (also submitting own designs), `DataFolder` (also the shelf on all PCs), `Drives`, `Profiles`, `System` (all system actions) or single ones such as `System:Shutdown` |
| `<Setting Name="…" Value="…" />` | Locked setting. With `Locked="false"` only an initial value for new users |
| `<StartDock>` | Initial dock for new users, freely changeable afterwards |
| `<Dock Id="…" Groups="…">` | Company dock. Without `Groups` for everyone. Users cannot change it |

`Name` is the name of the setting in a user's `GirAncora.xml`, for example `Design`, `Theme`, `IconSize` or `HideInFullscreen`. For drives there are `HiddenDrives` (never shown, for example `C:;S:;\\nas\internal`), `NetShares`, `UsbAppears`, `DriveWarn` and `HideFixedDrives`; `FeaturesOff` turns off whole areas, for example `Layouts;Servers`. Possible values are `Drives`, `Servers`, `Layouts`, `Weather`, `Calendar`, `Tasks`, `Helpers` (timer, notes, color picker, ruler), `Displays` (system load, batteries, world clock), `Focus` (do not disturb, Pomodoro, breaks), `MonitorTools`, `Mood` (day and night, seasons, sounds, wallpapers), `FileTools`, `Rings` (most used, projects, bookmarks), `Sound` (volume per program), `VirtualDesktops`, `Tech` (GitHub, services, network, ports, WSL, Docker, Git), `Tools` (password, QR code, converter and the other tools), `Day` (day and everyday), `Present` (presenting, guest mode, switches), `Play` (games, dice, lucky wheel), `Media` (games, radio, voice memo, OBS), `Safety` (security check, connections, usage, printing), `Places` (FRITZ!Box, help desk, announcements, Wi-Fi, resolution), `Desk` (notices, meetings) and `RecentFiles`. `Weather` also ends the requests to the German weather service, `Calendar` those for school holidays. In addition there are `Autostart`, `CheckUpdates`, `CurrencyRates`, `BackupFolder`, `DataFolder` and `Setup`.

**Tip:** Build a dock in GirAncora and copy the `<Children>` section from `%APPDATA%\GirAncora\GirAncora.xml` into the policy file.

## AD groups

`Groups` takes names such as `COMPANY\Accounting` or SIDs, separated by semicolons. Nested groups count. A new membership takes effect after the next sign-in.

## On the road

If the network share cannot be reached, the last known state applies. For this, GirAncora keeps the policy file and the SIDs of the groups under `%LOCALAPPDATA%\GirAncora`.

## Installation

```
GirAncora-Setup-x.y.z-x64.exe /VERYSILENT /ALLUSERS /NORESTART
```

## Limits

- Users must only be able to read the policy files, otherwise they can change them.
- The policies keep PCs consistent. To prevent other programs from starting, you also need AppLocker or App Control for Business.

## Checking

**Right-click the center of the dock > Help > Report a problem…** lists the active sources under `Policy:`. Errors in a policy file are written to `%LOCALAPPDATA%\GirAncora\Fehler.log`.
