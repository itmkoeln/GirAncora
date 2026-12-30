# GirAncora

[Deutsch](README.md) · **English** · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [Türkçe](README.tr.md) · [Français](README.fr.md)

Circular app launcher for Windows 10, 11 and Windows Server 2016 to 2025.

**Quick access instead of a cluttered Start menu:** your most important programs, folders and links sit in a circle, one key away. No ads, no suggestions, no account.

**[Download the latest version](https://github.com/itmkoeln/GirAncora-Releases/releases/latest)**

The name combines the Italian words *giro* (circle) and *ancora* (anchor); “gira ancora” means “keeps turning”. The idea comes from Circle Dock, the code is entirely new.

## Usage

| Action | Effect |
|---|---|
| Ctrl+Alt+Space | Open or close the dock |
| Mouse wheel over the center, Ctrl+Page Down/Up | Switch docks if there are several |
| Mouse wheel, arrow keys | Rotate |
| Ctrl+mouse wheel | Change transparency |
| Click | Start an item, open a group or folder |
| Click a running program | Switch to its window; several windows appear as a ring |
| Middle click | Group: start everything in it. Program: new window |
| Click the center of a group, Esc | Go back; Esc closes the dock at the top level |
| Ctrl+Shift+F or click the center, then type | Search and start any installed app; the right arrow completes |
| Press and hold a program | Recent files as a ring |
| Drag a file onto a program | Open it there; on a folder, the dock asks whether to copy or move |
| Ctrl+Shift+Enter | Start as administrator |
| Tab | Select an icon with the keyboard |
| Drag in files, folders or links | Add |
| Drag an icon | Reorder, drop into a group, drop on the center = one level up |
| Drag the center or an empty area | Move the dock |
| Right-click | Menu with all functions |
| Ctrl+Shift+E, Ctrl+Shift+Del | Edit, remove |

All keys can be changed under **Settings > Controls > Shortcuts**. The dock starts with Windows, appears at its last position and stays either in front of all windows or in the background, behind the windows and in front of the desktop. Switch with a right-click or under **Controls**.

**Mini dock:** Under **Settings** > **Controls** you can turn on a small circle at the edge of the screen. It shows up to five icons and always stays visible. A click on its center opens the large dock next to it. Drag it to move it, also to another edge or monitor. Right-click to choose the icons.

**Dragging out and removing:** Drag a file, folder or program out of the circle to drop it elsewhere, for example into an e-mail or a folder. Programs are dropped as shortcuts, everything else as a copy; the original stays where it is. Inside the circle you rearrange. While dragging, the middle turns into a bin: whatever you release there is removed from the dock after a question.

**Fan:** With **Show windows, files and tasks when hovering over a program** in the settings, a list opens next to a program once the pointer rests on it: open windows, recently used files and tasks such as “New private window”.

## Search, calculate, convert

Search finds apps and pages of Windows Settings. It calculates (`12*7`, `200+10%`) and converts (`5 km in mi`, `20 usd in eur`).

Under **Settings > Controls** you can turn on more; it is off by default:

- **Commands:** “timer 10 pasta”, “alarm 14:30”, “task milk tomorrow”, “do not disturb 1h” or “note …”. The pages of the settings turn up this way too.
- **Web search:** “g Cologne” searches Google, “d” DuckDuckGo, “k” the OpenStreetMap map. Add your own shortcuts under **Advanced**. The text goes to your browser only when you open it.
- **Emojis:** “:laugh” shows matching characters, a click copies.
- **Contacts:** from a vCard file on your PC. A click opens mail or phone.

**Searching in files:** If the input starts with `?`, for example `?lease`, files containing the word follow after apps and commands. GirAncora asks the index that Windows keeps for its own search anyway; it reads no file itself and sends nothing to the internet. Only what Windows indexes is found (**Windows Settings > Privacy & security > Search**).

## Docks, sequences and system actions

Right-click the center: under **Docks** you can create more, for example for work and private use. Each can have its own shortcut or appear by itself: by time and weekday, active program, network, number of monitors, Remote Desktop, battery or an existing file, also combined. Under **Add** you will also find **Sequence** (several programs in order, with pauses) and **System actions** such as lock, volume or screenshot.

An icon does not always have to be there: **right-click > Show only when…** ties it to time, network, program, monitors and more. Right-click the center to find hidden icons. A sequence can start by itself when you plug in a particular USB drive (right-click the drive).

**Recording:** **Add** > **Record sequence** remembers which programs you start one after another and where their windows are. At the end you decide whether the pauses in between belong to the sequence. Keys, files and websites are not recorded.

**Combining conditions:** For docks, icons and rules choose “**combine yourself (and/or)**” and set for each condition whether it joins with “and” or “or”. “And” comes first: network Office and Monday to Friday, or three monitors.

**Rules:** Under **Docks** > **Rules** a rule turns on “Do not disturb” while it applies, or suggests a sequence or a window layout. Nothing starts until you click the notice.

**Profiles:** Under **Docks > Manage profiles** you create more profiles, for work and home or for several people. Each has its own docks, settings, calendars, tasks, notes, layouts and sequences. A new one starts empty or copies everything. With conditions GirAncora switches by itself, for example in the office Wi-Fi or after work; a click on the notice takes you back. When switching, GirAncora restarts briefly; running timers move along.

**Password:** Every additional profile can have a password. Its data is encrypted as soon as you switch, quit GirAncora, lock Windows or do nothing for 15 minutes; after that GirAncora asks for the password or Windows Hello. While the profile is open, its files are unencrypted on the PC. A forgotten password cannot be reset, the data is then lost. The first profile has no password.

**Lock time and backup of a protected profile:** Under **Manage profiles** you set after how many idle minutes the profile is locked. **Back up** saves it encrypted to a file, **Automatically to a folder** does so whenever it is locked. On another PC you open it with **Open backup**; this always creates an additional profile, nothing is overwritten. A backup only opens with the password that applied when it was made. Sign-ins for calendars and servers are tied to the Windows account and must be entered again on the other PC.

**Mini dock:** You can drop files directly on an icon in the mini dock. Over the middle, the large dock opens after a moment. Unread messages are shown here too, as a number on the icon.

## Multiple monitors

Under **Settings > Layout > Monitors** you choose between one freely movable dock, one on every monitor, or docks on selected monitors only. For each monitor you pick the dock: the same everywhere or different ones. Create more docks by right-clicking the center, under **Docks**.

- If you unplug a monitor, its dock moves to the main monitor and returns when you plug it back in.
- **Combination:** type or pick it from left to right, for example `1/2` for two, `1/2/1` for three or `1/2/3/4` for four monitors. `0` means no dock, `a` automatic by conditions. GirAncora creates missing docks.
- **Profiles:** the arrangement applies to exactly the connected monitors. Set it up once at the office and once at home, and GirAncora switches by itself. Switch between several profiles for the same monitors in the dock's menu.
- Optionally, programs open on the dock's monitor, and dots only show windows on that monitor.
- **Moving windows:** right-click the icon, or press `Ctrl+Alt+Shift+M` anywhere for the next monitor.

Three mini tools are meant for several monitors: **Swap windows between monitors**, **Dim other monitors** (by hand, in full screen or during Pomodoro) and **Monitor brightness**. The brightness of external monitors uses DDC/CI, which on some has to be turned on in the monitor's menu first.

## Drives

Three ways, each switched on separately under **Settings > Drives**; none is on by default:

- **“Drives” icon:** opens a ring with all drives.
- **USB when plugged in:** the drive appears by itself in the dock you choose and disappears when you unplug it.
- **Pinning:** right-click a single drive to keep it in the dock.

An arc around the icon shows the used space and turns red when little is free. Right-click to eject USB drives safely; if a program prevents this, GirAncora names it as far as Windows reveals it. You also reconnect disconnected network drives there. You enter shares without a letter such as `\\nas\data` yourself. Internal disks, empty card readers and DVD drives, floppies and disconnected network drives are hidden at first; you can change this for each drive. GirAncora only looks while a dock shows drives.

## Rings that fill themselves

You add these icons via **Add > Mini tools**.

- **Most used** shows what you start most often with GirAncora. It only counts while the icon is in the dock, and only on this PC. Older starts gradually count less; right-click to delete single entries or everything.
- **Projects** shows the subfolders of your project folders, most recently edited first. Open a project in Explorer, in the terminal, in VS Code and related editors, as a solution or on the page of its repository.
- **Bookmarks** shows the bookmarks from Edge, Chrome, Vivaldi, Brave and Firefox. They open in the default browser. GirAncora only reads them; right-click to choose which browsers and profiles appear. Bookmarks just created in Firefox sometimes appear a little later.

**Right for now** suggests what you probably need now. The ring learns from your own starts: time and weekday, the program before, network and monitors, the next appointment. The arrangement of your dock stays as it is. It only learns while the icon is in the dock, and only on this PC; network, program and appointment are stored there only as checksums. Right-click to delete everything.

## Window layouts

Arrange your windows, then right-click the center: **Window layouts > Save current arrangement**. Open a layout from the same menu, as an icon in the dock, with its own hotkey or from the search. GirAncora starts missing programs and leaves other windows alone.

With **Apply automatically**, a layout is used as soon as exactly these monitors are connected or a monitor profile becomes active; only open windows are arranged then unless you turn on starting programs. Layouts apply to this PC, and window titles are not stored.

**Content:** under **Manage layouts**, you can give each window a folder, web pages, a file or a terminal profile. GirAncora captures Explorer folders by itself when saving. Move windows in the preview with the mouse. Besides monitors, a dock or a schedule can also trigger a layout.


## Servers and remote access

Right-click the center: under **Add > Servers** you enter Remote Desktop connections and web interfaces or import .rdp files; dragging them in works too. A check mark or cross on the icon shows whether the server answers. For this, GirAncora briefly opens a connection to the port every 30 seconds while the dock is visible and someone is using the PC. You can turn this off per item in its context menu. A session that is already open comes to the front. GirAncora stores no passwords.

The **server view** (right-click the center > Add > Mini tools) shows all servers in one window: response time, last outage and how long it lasted, and the last 24 hours, sorted by site or customer and with a note. Times without a check stay visible as gaps; with **Check continuously** there are none while the PC is running. A group can be connected all at once, and the history saved as CSV. Notes are stored unencrypted in the settings, so do not put passwords there.

## Sharing docks and updating

**Sharing:** right-click the center, **Docks > Share this dock**. The `.girdock` file contains entries and icons, but no hotkeys, conditions or user names in the entries' paths; included shortcut files stay unchanged. To add one: **Add dock from file**, or drag the file onto the dock. GirAncora first shows what each entry starts.

**One-click update:** when a new version is available, the dock's menu shows it at the top. After your click, GirAncora downloads it from GitHub, compares the SHA-256 checksum with the release's and restarts.


## Window positions

Every program can open in a fixed position: half, quarter, third or a custom size on the monitor you choose. Set it under **Right-click > Properties**, or arrange the window and choose **Remember current window position**. A **sequence** then restores your whole workspace with one click.

**Putting aside:** `Ctrl+Alt+Shift+B` takes the active window off the screen and the taskbar. In the ring **Put aside** (under **Mini tools**) a click brings it back, as does a click on the program in the dock. When you quit GirAncora, all windows return by themselves.

**Picture-in-picture:** `Ctrl+Alt+Shift+P` shows the active window as a small live picture that stays in front; several at once work too. A click brings the real window. Dragging moves it, the bottom right corner or the mouse wheel changes the size, `Ctrl` and the wheel the opacity. Right-click to choose a section; the middle mouse button closes it. A minimized window provides no new picture, but it may be covered.

## Mini tools

Under **Add > Mini tools** you will find a timer and alarm, sticky notes, a color picker (click copies `#RRGGBB`, with Shift `rgb()`) and a screen ruler (Space turns it). Timers stay on this PC. While music or a video is playing, the center shows the title and buttons.

For work you will also find:

- **System load**: CPU, memory, network and GPU as four arcs; a click shows the five biggest consumers.
- **Battery levels** of Bluetooth devices, Xbox controllers and the PC, as far as Windows knows them.
- **World clock** with day and night.
- **Do not disturb**: GirAncora's notices wait and arrive together afterwards; if you like by schedule, during events or together with Windows.
- **Pomodoro** and a break reminder.

Set times and rules under **Settings > Focus and breaks**.

For files there are the **Shelf** (drag files and folders onto it and later drag them elsewhere; they stay where they are), **Downloads** (newest first) and **Printer** (drag files onto it to print). Right-click a drive or folder > **What takes up the space?** shows the largest folders and files without deleting anything.

**Sound, text and windows:** **Volume per program** has a slider for every program and switches the output device. **Read text from the screen** recognizes writing in a rectangle and copies it; Windows does this on your PC. **Make windows see-through** adjusts any open window and restores it when GirAncora quits. **Virtual desktops** shows your desktops as a ring; set up a dock per desktop with the condition **Virtual desktop**.

**Tech:** Rings for things that otherwise need a window. **GitHub** shows the build, latest version and open issues of your projects; for private ones you store your own read-only token. **Windows services** starts and stops the services you pick. **Network info** copies address, router or DNS with a click, **Ports in use** shows which program is listening. There are also **WSL**, **Docker** and the **Git status** of your project folders.

**Tools:** **Password generator** (copies and clears the clipboard after 30 seconds), **QR code** for links and guest Wi-Fi, **Stopwatch** with laps, **Tea and kitchen** with ready-made times, **Turn off after a time**, **Quick terminal** next to the dock, **Screen magnifier** (`+` and `-` change the level, `Esc` quits), **Color palette** with contrast and CSS, **Converter** for units, dates and dialing codes, **Count words and characters**, **Subnet calculator** and a **Cheat sheet** with your shortcuts per program. All of it works offline.

**Day and everyday:** The **day overview** shows weather, appointments and tasks, by itself at the first sign-in if you like. **Day ring** and **week in review** show what was and what is coming. **Habits** counts days in a row, **end of work** and **drink water** remind you. **Deadlines and receipts** keeps contracts and warranties with their receipt, **parcels** opens the tracking page. There are also **flashcards**, a **household budget**, **study time**, a **shopping list**, an **advent calendar** and **battery care**. This data stays on your PC; only the shopping list travels with your tasks.

**Presenting and controls:** **Presentation mode** hides appointments, tasks, notes and notices. It goes with **Show keys** (only key combinations, never typed text), **Draw on the screen**, **Spotlight**, **Highlight the pointer** and **Big countdown**. The **Switches** ring flips dark mode, keep awake and more, **Special characters** copies with a click, and the **Panic button** clears everything away and locks the PC.

**Guest mode and locked groups:** Right-click an icon, **Show in guest mode**; in guest mode only these are visible. A group with **Lock group** opens only after Windows Hello or your Windows password. Both keep curious clicks away but encrypt nothing.

**Easier control:** Under **Settings > Controls**, **Advanced**, you start icons by dragging with the right button from the center or by simply resting on them, and lock the dock against accidental moves.

**More rings:** **Running programs**, **Browsers and profiles**, **Recently closed**, **Recent Office files**, **File templates**, **Mail draft** and **Send shortcuts**. All of them only read on your PC.

**More per icon:** Right-click, **More properties**: a second target for Ctrl+click and middle click, a small sign on the icon, browser and profile for links, a different user for programs, a color for groups. **Open as a list** shows groups and folders as a menu. **Divider** divides the dock into sections.

**Ready-made docks and shapes:** Under **Add**, **New dock from template** creates a dock for office, administration, development, school or talks. Besides circle and oval there are **Honeycomb**, **Square**, **Quarter circle** and **Bar**. The center can show your own picture or the next task, and you decide what click and mouse wheel do there.

**More displays:** **Internet speed** measures your connection, **Screen time** counts what you work with once you turn it on, **Sun and moon** shows moon phase and day length. **Pollen (Germany)** and **Rain radar (Germany)** come from the German weather service, **Exchange rates** from the European Central Bank, **Weather elsewhere** from MET Norway. Each display goes online only when you open it.

**Media:** **Games** lists installed games from Steam, Epic and GOG. **Internet radio** plays stations whose address you enter, **Sleep timer** stops the music after a while, **Voice memo** records with a click. **OBS Studio** switches scenes and starts recording and stream. As a moving background there are **Music visualizer** and **Album cover**.

**More with notes:** The check mark in the header turns the note into a **Checklist**; a click on a box ticks it off. In the **⋯** menu you insert a picture (also with `Ctrl+V`) or tie the note to a program. The dock search finds notes too.

**Security and overview:** **Camera and microphone** shows who is listening or watching right now and mutes the microphone. **Security check** sums up what Windows reports about virus protection, firewall, updates and encryption. **Own connections** lists every web server GirAncora itself has contacted. **Usage** shows your most frequent starts, **Copy dock as picture** and **Print dock** pass the dock on.

**Own icons and motion:** Right-click, **Design icon** turns a sign, emoji, colors and shape into an icon. On the animations page you let the dock swing when moved or the icons circle when idle. Own sounds go into a folder as WAV. If GirAncora crashes twice, it offers to reset only the look; by hand this works with the start parameter `--safe`.

**Home, work, on the road:** **FRITZ!Box** shows connection, address and speed of your line. **Help desk** copies a PC profile, reconnects network drives, updates policies and says when your domain password expires. **Announcements** reads a text file from your IT and reports news. **Known Wi-Fi networks** switches the Wi-Fi, **Routes with traffic** opens your route with traffic, **Resolution and refresh rate** changes the mode and goes back after 15 seconds without confirmation.

The **Switches** ring has **Travel mode (saves power)**, **Save below 20% battery**, **Living room view (large)** and **Report offline** for this. For servers, right-click to take a maintenance break and choose the **Connection display**.

**Notices, meetings, windows:** **Notice history** collects what GirAncora has reported; if you like, notices appear in the style of the dock. **Meeting** shows the next appointment, creates a note for it, arranges your windows five minutes before and hides private things during online meetings. **Arrange windows** moves windows to halves and thirds, arranges all of them and brings back the previous arrangement.

**Drag files onto the icon:** **Copy path**, **Checksum** (SHA-256 with comparison), **Send by mail** and **Merge and split PDF**. PDF files stay on your PC.

**Commands and links:** `GirAncora.exe --show`, `--hide`, `--timer 5 Text`, `--search Text`, `--settings`, `--open Name`, `--layout Name` control the running dock. With **Accept girancora:// links** under Settings > Controls (Advanced) this also works as a link, such as `girancora://timer?minutes=5&text=Tee`, `girancora://open?name=Editor`; before a link starts anything, you are asked.

**Tasks** have steps, a note and a priority (over CalDAV too), lists have a color.

**Extensions**: Other programs put small JSON files into the `Extensions` folder of your data folder and the ring shows them: `{"entries":[{"name":"Solar","value":"12,4 kWh","sign":"☀","open":"https://…"}]}`. No foreign code runs; programs and files only open after you confirm.

**Self-test** (Help) checks data folder, backups, targets and shortcuts and, if you like, writes a log for 24 hours. **Take over programs** (Add) copies shortcuts from the taskbar, Start menu, desktop or a folder.

**Shelf on all PCs:** If you turn on **Shelf on all PCs** in the settings under **Features**, files you put on the shelf are copied to a folder that Nextcloud, OneDrive or a network drive syncs. Choose the same folder on every PC; with your own data folder GirAncora uses its subfolder `Ablage`. Copies disappear after the number of days set, seven by default. Each drop may be up to 500 MB in total. Deleting affects the copy on all PCs, never the original.

**Screen recording** (element **Media**): records a dragged area, a monitor or a window, as video (MP4) or as a GIF of up to 60 seconds. **Record the PC’s sound** adds whatever is coming out of the speakers; the microphone is never recorded. If you move a recorded window, the recording follows it. Click **Done** or the icon again to finish. From Windows 10 version 2004 the bar and frame are not visible in the video. Everything is processed on this PC with the tools of Windows; on Windows Server and the N editions this needs **Media Foundation** or the Media Feature Pack, GIF works without.

**What can GirAncora do?** is in the menu under **Help** and in the search: all functions by topic, each with a picture, **Try it** and **Add to dock**.

**Your own right-click menus**: Under **Settings** > **Controls**, or with a right-click on an entry in the menu, you decide what is at the top and what moves to **More**.

**Screen capture** (Ctrl+Alt+Shift+S) captures an area, a window, a monitor or, with **Long window with scrolling**, long content too, with a delay if you like. The picture is on the clipboard right away. The small preview leads to editing: **Arrow**, **Frame**, **Highlighter**, **Text**, **Number**, **Pixelate**, **Black out** and **Crop**. **Pin** keeps the picture in front as a small window. Everything stays on your PC.

**QR code from the screen**: drag an area and the content is shown. Links only open after your click.

**Time tracking**: a click on the icon shows your projects in the ring, a click on a project starts the clock, another one stops it. The running time is shown in the center, without the client’s name. After a break GirAncora asks whether it counts. Under **Overview** you add times later, see day, week and month and turn them into a timesheet as a PDF, with logo, amounts and signature fields if you like. Nothing is ever recorded by itself. Everything stays on this PC; for several PCs you choose a shared folder.

**Scan** fetches pages from the scanner, several from the feeder too, straightens them, cuts off dark edges and saves a PDF with searchable text to your folder. **Fill in PDF** places text, check marks, crosses and your signature on a PDF and saves it as a new file; it is not a digital signature. **Print jobs** shows the queues of all printers and cancels stuck jobs. **Print dock** turns your docks into a poster with icons and keyboard shortcuts. Everything stays on your PC.

**Disk health** shows with a traffic light how your disks are doing: temperature, hours of use, wear, bad spots and history, plus self-tests. Disks only answer administrators, so Windows asks you when checking. If you like, a Windows task checks every day and GirAncora warns when a disk gets worse. The values are read by the included smartctl (smartmontools, GPLv2). **DNS and ping** queries DNS records from a server of your choice and shows how fast a computer answers.

**News** counts new items from your RSS feeds on the icon; a click shows the list. **Water level** shows the gauge of your choice on German waterways, such as Cologne on the Rhine, right on the icon. **Official warnings (Germany)** reports dangers at your place in Germany, the same alerts as in the NINA app; your PC works out itself which ones affect you, your place never leaves it. Web pages can open as their own window: right-click the link, “More properties”.

**Presentation clock** shows the remaining time small while you present and turns yellow and red; when sharing the screen only you see it. **Big clock** fills a monitor with the time, date and next appointment. **Test speakers and camera** plays a tone left and right and shows the camera picture. **Easy on the eyes** brings a night light with its own strength and, if you like, reminds you of an eye break every 20 minutes. **Clean keyboard and mouse** turns the screen black and locks the input for 30 seconds to two minutes.

For a break: **Snake in a circle**, **Minefield**, **Find pairs** with the icons from your dock and **Solitaire**. **Dice** rolls up to six dice with 4 to 100 sides, **Lucky wheel** decides between your suggestions, each with the same chance. Best results stay on your PC. Companies can turn the area off by policy.

## Weather and calendar

Add both under **Add > Mini tools** and set them up under **Settings > Weather, calendar**. The weather comes from [MET Norway](https://api.met.no) for places worldwide. GirAncora reads events from iCal links (Google, Outlook.com, Nextcloud and others) and from classic Outlook while it is running. If you like, it reminds you beforehand and offers to join Teams, Zoom, Meet and Webex. Titles only appear under the mouse.

Under **Settings > Weather, calendar > Reminders** you can add: official **severe weather warnings** from the German weather service (Germany only, level adjustable), **public holidays** of all 16 German states, **school holidays** and **birthdays**, also from a .vcf file. A **countdown** from the mini tools counts the days to a date. GirAncora can also tell you when Windows wants to restart for updates or the backup drive has not been connected for a long time (right-click the drive).

**Month calendar** shows the whole month with week numbers, public holidays, events and vacation; the arrow collapses it to one week. **Vacation** counts the days left including carry-over and half days, suggests bridge days, prints a year overview and writes your out-of-office text in fourteen languages for copying. **Meeting time** shows across several time zones when it suits everyone. Right-click a sequence and choose **Suggest at a time** to have it suggested at a fixed time; it only starts when you click.

## Sticky notes

The button at the top right of a note sets where it is kept:

- **Only on this PC**
- **On all PCs:** in the data folder. The note appears on every PC that uses the same data folder.
- **In Nextcloud:** in the Notes app, category “GirAncora”. Notes in this category appear on the PC and on your phone; other notes are left alone. Use an app password; it is stored encrypted on the PC.

You can keep writing without a network. If a note was changed elsewhere at the same time, your version stays as a separate note.


## Tasks

Add the **Tasks** icon under **Add > Mini tools**. It shows how many tasks are due today and opens the open ones as a ring: one click ticks a task off.

- **Adding:** in the dock search with `+ Dentist tomorrow 14:00`, in the task window or anywhere with `Ctrl+Alt+Shift+T`.
- **Due dates:** with or without a time, repeating if you like. GirAncora reminds you at that time, or at 9:00 if there is none.
- **Lists:** each one is kept only on this PC, in the data folder for all your PCs, or on a CalDAV server such as Nextcloud or Synology.

**Connecting CalDAV:** calendars under **Settings > Weather, calendar**, task lists in the task window under **Lists**. Use an app password; it is stored encrypted on the PC. Events are only read. With iCloud, calendars work; Apple does not offer Reminders this way.


## Touch and pen

- **Handle at the edge:** Under **Settings > Controls** you can show a slim handle at the edge of the screen. Tapping it or pulling it in opens the dock right there; slide it along the edge to move it. It applies only to this PC and disappears for full-screen programs.
- **Bigger for fingers:** If you like, the dock grows as soon as you use it with a finger and returns to normal with the mouse. Menus then get taller rows.
- **Drawing:** The pencil at the top of a sticky note opens a drawing area. A tablet pen draws with pressure, and its eraser removes strokes. Drawings stay on this PC, even if the text is synced.
- **Pen button:** Windows can open a program with the button at the end of the pen (**Windows Settings > Bluetooth & devices > Pen & Windows Ink**). Choose GirAncora there and it opens the dock.
- **Swiping from the edge and three-finger gestures** are reserved by Windows. On a touchpad you can assign the dock’s keyboard shortcut to a three-finger gesture in Windows Settings.

## Extras

Dots show which programs are running. Under **Settings > Features > Extras** you can turn on time, date, battery, network, volume, window previews and gamepad, and under **Controls** the gesture with the middle mouse button held down. Numbers on the icon show open windows and unread messages if the program puts them in the window title. Touch, pen and screen readers work without any setup.

**Turning features off:** under **Settings > Features** you switch off whole areas such as weather or window layouts. They disappear from the dock, menus and settings; nothing is deleted.

**Shapes:** Under **Settings > Layout** you choose circle, oval, spiral, half circle or Cover Flow. The straight side of the half circle fits the edge of the screen. In Cover Flow you browse with the mouse wheel, the arrow keys or by dragging, and one click starts right away; hold Shift to move an icon.

**Icon packs and moving background:** Under **Settings > Appearance** all programs can get matching icons: lines, colorful and flat, glass or pixel. Icons you have chosen yourself stay as they are. The background can move as a gradient, stars, waves or a neon grid. It stands still on battery power, with full-screen programs, when the dock is covered and after a minute without input.

**Icons in the style of the system:** The recycle bin, sticky notes and all other drawn icons follow the design, from Windows 1.0 and Mac OS to BeOS and neon. To get the same for your programs, choose **Matching the design** for the icons. Browsers, mail, spreadsheets, folders and files then show a sign for their kind, everything else its initial. Under **Advanced** you can pick a fixed style and save the icons as PNG and ICO. They are drawn from scratch and contain no images from the manufacturers.

**Manual:** Right-click the center, **Help > Manual…**, or press `F1` with the dock open. It works offline and can be searched. In the settings, `F1` opens the matching chapter.

## Colors and legibility

Choose one of 135 designs under **Settings > Appearance**, including Windows 11 glass, Windows 7 Aero, Windows XP Luna and Royale, Longhorn, classics from Windows 3.1 to Amiga and one like macOS. Light/dark mode, accent color and contrast themes come from Windows. When it opens, the dock checks the colors behind it (in memory only, nothing is stored) and puts a plate behind text and icons that would be hard to see. Transparency can be set from 0 to 100%.

There are also looks from Linux and Unix (GNOME, KDE, COSMIC, CDE, IRIX), more classics and materials such as wood, leather, paper, brass, vinyl record or tube monitor. **Windows and menus follow along:** title bar, buttons, check boxes and fields then look as they did in the days of the design. To keep them as usual, turn on **Keep windows and menus modern**. Everything is drawn from scratch and contains no images or logos from the manufacturers.

More designs show places (Cologne, Hamburg, Berlin, Munich, Frankfurt, London, Paris, New York, Tokyo and Sydney at night, the North Sea, the Alps, northern lights), objects (rotary dial, camera lens, speedometer, dartboard, pizza), art (mosaic, comic, art deco, blueprint) and celebrations from Pride to New Year’s Eve.

**Time travel** in the gallery takes you from 1981 to today with a slider; the dock shows each design right away. Under **Settings > Animations** you can add a start picture, a soft fade when the design changes and icons that wiggle, bounce or turn under the pointer. A melody at startup is found under **Settings > Appearance > Mood**. All of this is off by default.

The page **Overview** sits at the top of the **Settings**: your favorites, the settings you changed last and everything that differs from the default. Right-click a setting to make it a favorite or reset just that one. With **Preview on the dock** you compare before and after, before you click OK.

In the gallery, **New design** lets you create your own: take an existing one as a template and change colors, border, gloss and the shape of the icons (circle, rounded, square). The dock shows every change right away. You can share your designs as a `.girdesign` file; it only contains a name, numbers and colors. With **Submit** you suggest your design for [girancora.itm.ovh](https://girancora.itm.ovh/en/designs); it appears there after approval, and others can download it.

Under **Settings > Appearance > Mood** the dock changes its design at night (after sunset, at fixed times or together with Windows), and if you like the wallpaper of each monitor too. You can also turn on quiet sounds and decorations for seasons and occasions such as carnival, Easter, Halloween or Christmas. All of it is off by default.

On the **Animations** page you choose how the dock opens (**Spiral**, **Fan of cards**, **Camera iris** or **Matching the design**), how it closes, what happens on a click and how one dock changes to the next. If animations are turned off in Windows, everything stays still.

On New Year’s Eve the center counts down during the last hour, and at midnight there is a short firework, never over a full-screen movie or game. To turn it off: **Mood** > **Seasons and occasions**.

## Languages

German, English, Italian, Spanish, Portuguese, Turkish, French, Dutch, Polish, Ukrainian, Danish, Swedish, Norwegian and Kölsch. The last seven are new and not yet checked by native speakers; the manual appears in English there, for Kölsch in German. GirAncora follows the Windows language; you can change it under **Settings > Appearance**. All other languages fall back to English.

## Data

Items and settings are stored in `%APPDATA%\GirAncora`. If there is a folder named `Data` next to the EXE, everything stays there (portable). Under **Data and backup** you can move the data folder, for example to OneDrive so that several PCs share one dock, export everything to a file and restore one of the last 5 automatic backups.

**History** in the center's context menu shows the last 20 changes with a picture and a description. One click restores an earlier state including its icons. Several changes in quick succession count as one. The history stays on this PC.

## Internet

Only with your consent, GirAncora asks GitHub once a day whether there is a new version. It installs nothing by itself and sends no usage data. Also only with your consent, it loads the exchange rates of the European Central Bank once a day. For the weather, and only if you turn it on, your location rounded to about 1 km is sent to MET Norway. Calendars are only requested from the addresses you enter.

CalDAV servers and Nextcloud only receive tasks, events and notes if you set them up. GirAncora briefly contacts the servers in the dock and network shares to show whether they can be reached; you can turn this off per item and under **Settings > Features**.

If you turn them on, severe weather warnings send your location rounded to about 1 km to the German weather service, and school holidays send the state to openholidaysapi.org.

The **GitHub** ring only queries the projects you enter, and only when you open it.

When opened, **Internet speed** contacts GitHub, **Pollen (Germany)** and **Rain radar (Germany)** the German weather service, **Exchange rates** the European Central Bank and **Weather elsewhere** MET Norway.

**Internet radio** loads the chosen station directly from its server; the **FRITZ!Box**, **OBS Studio** and **Announcements** are only contacted at the address entered there. Parcels, routes and web searches only open a page in the browser. **Own connections** shows every address GirAncora has contacted since it started.

**Submitting** your own design sends, after your click, to girancora.itm.ovh: the design’s name, colors and shapes, a small picture of it and, if you enter it, your name. Otherwise GirAncora never contacts this website.

## For organizations

Administrators can provide docks, settings and restrictions through Group Policy or a file: [guide for administrators](https://github.com/itmkoeln/GirAncora/blob/master/ADMIN.en.md).

## Reporting a problem

Right-click the center of the dock, **Help > Report a problem…**. You see the report first and paste it into the [form](https://github.com/itmkoeln/GirAncora/issues/new?template=fehler.yml) yourself.

## Building

Open `GirAncora.slnx` in Visual Studio 2026 (**.NET desktop development** workload) and press F5. It builds for .NET 10 and, from Visual Studio 18.12, also for .NET 11.

## Publishing a new version

Add the changes to `CHANGELOG.md`, then push a tag. GitHub builds the EXE files, tests them on Windows in every language and places them in [GirAncora-Releases](https://github.com/itmkoeln/GirAncora-Releases/releases). This requires a valid `RELEASES_TOKEN` secret.

```
git tag v1.24.0
git push origin v1.24.0
```

## Translating

The texts are in `GirAncora/Texte/Strings*.resx`. The build fails if a text is missing in any language.

## License

MIT, see [LICENSE.txt](LICENSE.txt). The build generates the notices for included components from the .NET packages actually used; you will find them in the app under **About and licenses** and in every release as `THIRD-PARTY-NOTICES.txt`.

© 2026 Thomas Müller (itm)
