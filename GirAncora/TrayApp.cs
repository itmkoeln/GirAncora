using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GirAncora
{
    /// <summary>Hält Tray-Symbol, Auslöser und Dockfenster zusammen.</summary>
    internal sealed class TrayApp : ApplicationContext
    {
        private readonly DockConfig _config;
        private readonly DockGroup _docks;
        /// <summary>Das Dock, das immer da ist; Dialoge des Infobereichs gehören zu ihm.</summary>
        private DockForm _dock => _docks.Main;
        private readonly System.Windows.Forms.Timer _screens = new System.Windows.Forms.Timer { Interval = 1200 };
        private readonly IconLoader _icons;
        private readonly NotifyIcon _tray;
        private const int TaskKey = 1000, MoveKey = 1001, AsideKey = 1002, PipKey = 1003, SnapKey = 1004, LayoutKey = 1100;
        private string _monitorsBefore;
        private readonly HotkeyWindow _hotkey = new HotkeyWindow();
        private readonly SynchronizationContext _ui;
        private readonly RegisteredWaitHandle _showWait, _quitWait;
        private readonly System.Windows.Forms.Timer _focus = new System.Windows.Forms.Timer { Interval = 2000 };
        private readonly System.Windows.Forms.Timer _minute = new System.Windows.Forms.Timer { Interval = 30000 };
        private readonly System.Windows.Forms.Timer _daily = new System.Windows.Forms.Timer { Interval = 60 * 60 * 1000 }; // prüft stündlich, ob die tägliche Abfrage fällig ist
        private Action _balloonClick; // was ein Klick auf den aktuellen Hinweis tut
        private readonly System.Threading.Timer _sync;
        private int _checking;
        private readonly DockSwitcher _switcher;
        private readonly System.Threading.Timer _policyTimer;
        private MiddleMouseHook _mouse;
        private GamepadWatcher _gamepad;
        private EdgeWatcher _edge;
        private GripForm _grip;
        private MiniDock _mini;
        private readonly ProfileWatch _profiles;

        public static Icon AppIcon { get; } = LoadIcon();

        public TrayApp(EventWaitHandle showEvent, EventWaitHandle quitEvent, bool startHidden, string order = null)
        {
            if (!(SynchronizationContext.Current is WindowsFormsSynchronizationContext))
                SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            _ui = SynchronizationContext.Current;

            _config = ConfigStore.Load(out bool firstRun, out string warning);
            StartClock.Mark("Datei");
            Policy.Current.ApplyTo(_config.Settings, firstRun);
            Policy.Current.ApplyToMachine(LocalState.Current, firstRun);
            L.Apply(_config.Settings.Language);
            Profiles.Speak(_config.Settings.Language);
            Features.Settings = () => _config.Settings;
            Suited.Wanted = () => Features.IsIn(_config, Suited.Action);
            MostUsed.Wanted = () => Features.IsIn(_config, MostUsed.Action);
            DesignGallery.Changed = () => { foreach (DockPage p in _config.Pages) if (p.Design is DockDesign d && OwnDesigns.Is(d) && OwnDesigns.Of(d) == null) p.Design = p.DesignBase; if (OwnDesigns.Is(_config.Settings.Design) && OwnDesigns.Of(_config.Settings.Design) == null) _config.Settings.OwnDesign = 0; _dock.SaveConfig(); _docks.Each(d => d.PreviewDesign(null)); };
            ServersForm.Config = () => _config;
            ServersForm.Save = () => _dock.SaveConfig();
            ServerWatch.Load();
            _icons = new IconLoader(_ui);
            _docks = new DockGroup(_config, () =>
            {
                var dock = new DockForm(_config, _icons, _ui);
                dock.SettingsRequested += () => OpenSettings(null, dock);
                dock.SettingsPageRequested += page => _ui.Post(_ => OpenSettings(page, dock), null);
                dock.ExitRequested += ExitThread;
                dock.Replaced += ApplyAll;
                dock.LayoutsChanging += editing => { if (editing) _hotkey.Unregister(); else RegisterHotkeys(); };
                dock.DocksChanged += () => { ApplyTriggers(); _switcher.Reset(); };
                return dock;
            });
            _docks.Arrange();
            StartClock.Mark("Fenster");
            Helpers.Place = f => { DockForm near = _docks.AtMouse; if (near.Visible) near.PlaceBeside(f); };
            Helpers.Say = (text, seconds) => { DockForm near = _docks.AtMouse; if (near.Visible && text.Length <= 48) near.ShowHint(text, seconds); else Quiet.Notice("GirAncora", text, null, true); };
            Helpers.Copied += text => _docks.AtMouse.ShowHint(L.T("ColorCopied", text), 2.5);
            Backups.Failed += folder => _ui.Post(_ => Quiet.Notice(L.T("BackupFailed", folder), "GirAncora"), null);

            Updater.Exit = () => _ui.Post(_ => ExitThread(), null); // erst das Fenster schließen lassen
            Updater.CleanUp();
            Helpers.Ui = _ui;
            Profiles.TakeTimers();
            Aside.BackAll(); // nach einem Absturz liegt noch etwas beiseite
            Alarms.Start();
            Agenda.Start(() => _config.Settings);
            _ui.Post(async _ => { if (startHidden) await System.Threading.Tasks.Task.Delay(20000); await Weather.Refresh(); await Agenda.Refresh(true); await TaskStore.Tick(true); }, null);
            _ui.Post(_ => NoteStore.Start(), null);

            StartClock.Mark("Dienste");
            _tray = new NotifyIcon { Icon = AppIcon, Visible = true, ContextMenuStrip = BuildMenu() };
            Quiet.Tell = (title, text, click) => { _balloonClick = click; _tray.ShowBalloonTip(12000, title.Length > 63 ? title.Substring(0, 62) + "…" : title, text.Length > 255 ? text.Substring(0, 254) + "…" : text, ToolTipIcon.Info); };
            NoticeLog.Start();
            Helpers.SaveConfig = () => _dock.SaveConfig();
            SafeTools.Dock = () => _docks.AtMouse;
            PresentTools.GuestRequested = () => GuestMode.Toggle(_docks.AtMouse, () => _config.Roots.Any(r => r.Children.Any(c => c.ForGuests)));
            States.Changed += () => _docks.Each(d => d.SettingsChanged());
            GuestMode.Changed += () => { _docks.Each(d => d.SettingsChanged()); _mini?.Renew(); };
            Presenting.Changed += () => _docks.Each(d => d.SettingsChanged());
            SystemEvents.SessionSwitch += Unlocked;
            SystemEvents.SessionEnded += Ending;
            ManualForm.OpenSettings = page => OpenSettings(page);
            ManualForm.Shortcuts = () => new ShortcutMap(_config.Settings.Shortcuts);
            History.Picture = () => _docks.AtMouse.Picture();
            if (History.Entries.Count == 0) History.Saved(ConfigStore.Serialize(_config));
            _tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) _docks.ShowAll(); };

            _hotkey.Pressed += id => { if (GuestMode.On && (id == TaskKey || id == AsideKey || id == PipKey || id == SnapKey || id >= LayoutKey)) return; if (id == TaskKey) TaskForm.Open(true); else if (id == SnapKey) Snapshot.Quick(); else if (id == MoveKey) WindowPlacer.ToNextMonitor(); else if (id == AsideKey) Helpers.Say(Aside.Put(Native.GetForegroundWindow()), 3); else if (id == PipKey) { if (Pip.Open(Native.GetForegroundWindow()) is string why) Helpers.Say(why, 4); } else if (id >= LayoutKey) { if (id - LayoutKey < Layouts.Active.Count) _docks.AtMouse.ApplyLayout(Layouts.Active[id - LayoutKey]); } else if (id == 1) _docks.Toggle(); else _docks.ToggleDock(id == 2 ? "" : _config.Pages.ElementAtOrDefault(id - 3)?.Id ?? ""); };
            _switcher = new DockSwitcher(() => _config, _ui, id =>
            {
                // Bei Docks auf mehreren Monitoren folgen nur die, die auf "automatisch" stehen.
                if (LocalState.Current.Monitors != MonitorMode.One) { LocalState.Current.ActiveDock = id; LocalState.Current.Save(); }
                _docks.Each(d => d.SwitchWhenIdle(id));
            });
            StartClock.Mark("Symbol");
            ApplyTriggers();
            Door.ShowAll = () => _docks.ShowAll();
            Door.Listen(_ui);
            _showWait = ThreadPool.RegisterWaitForSingleObject(showEvent,
                (s, t) => _ui.Post(_ => _docks.ShowAll(), null), null, Timeout.Infinite, false);
            _quitWait = ThreadPool.RegisterWaitForSingleObject(quitEvent, (s, t) => _ui.Post(_ => ExitThread(), null), null, Timeout.Infinite, true);

            SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
            Autostart.ImportKreisDock();
            Autostart.RepairPath();
            SystemEvents.DisplaySettingsChanged += OnScreensChanged;
            int before = _config.Upgrade();
            if (firstRun || before < 4) _dock.SaveConfig();
            _sync = new System.Threading.Timer(CheckDataFolder, null, 4000, 4000);
            _tray.BalloonTipClicked += (s, e) => { Action click = _balloonClick; _balloonClick = null; click?.Invoke(); };
            _daily.Tick += (s, e) => { CheckUpdates(); ShowTip(); };
            _policyTimer = new System.Threading.Timer(CheckPolicy, null, TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(10));
            _daily.Start();
            _minute.Tick += (s, e) => { if (LocalState.Current.WatchServers) ServerWatch.Want(Servers.All(_config).Select(i => i.Check), true); ServerWatch.SaveIfDue(); };
            _minute.Tick += (s, e) => { if (Layouts.Active.Any(l => l.Time != null)) _docks.RunSchedule(); };
            _minute.Tick += (s, e) =>
            {
                Breaks.Check();
                if (!_config.Settings.DeviceWarn || !Features.On(Features.Displays)) return;
                Batteries.Want();
                foreach (DeviceBattery b in Batteries.TakeWarnings(_config.Settings.DeviceWarnAt)) Quiet.Notice(L.T("BatteryLow", b.Name), L.T("BatteryLowText", b.Percent));
            };
            Mood.Changed += () => { _docks.Each(d => d.SettingsChanged()); _mini?.Renew(); };
            _minute.Tick += (s, e) => { Mood.Check(); NewYear.Watch(); };
            NewYear.Start(() => _docks.Each(d => d.YearTick()), () => _docks.AtMouse.Celebrate());
            _ui.Post(_ => Mood.Check(true), null);
            AutoRules.Offer = rule => _ui.Post(_ => { if (!_dock.IsDisposed) _docks.AtMouse.OfferRule(rule); }, null);
            ItemRules.Refresh = () => _switcher.Now();
            DriveWatch.Arrived += id => _ui.Post(_ => { if (!_dock.IsDisposed && Features.On(Features.Drives)) _dock.RunOnArrival(id); }, null);
            bool Placed(string target) { return _config.Roots.Any(r => r.Children.Any(c => c.Target == target || c.Children.Any(x => x.Target == target))); }
            void WatchArrivals() { if (Features.On(Features.Drives) && _config.Settings.DriveRules.Any(r => r.Run != null || r.BackupDays > 0)) DriveWatch.Want(); }
            WatchArrivals();
            _minute.Tick += (s, e) => { WatchArrivals(); SharedShelf.Refresh(); DailyChecks.Run(); Disks.Watch(); NewsTools.Tick(Placed); SafeStart.Well(); DayTools.Tick(); Announce.Check(); Meetings.Check(l => _docks.AtMouse.ApplyLayout(l, true, true)); ScreenTime.Tick(); ClosedApps.Tick(Features.On(Features.Rings) && Placed(RingTools.Closed)); };
            _focus.Tick += (s, e) => { if (Profiles.Current.Secret != null && Profiles.Current.LockMinutes > 0 && Native.IdleSeconds() >= Profiles.Current.LockMinutes * 60) { Profiles.Lock(); return; } SwitchList.Tick(); States.Tick(); NoteStore.Follow(); Pomodoro.Tick(); Times.Tick(); Quiet.Check(); ScreenDimmer.Check(); NightLight.Check(); EyeBreak.Check(); };
            NightLight.Load();
            _focus.Start();
            _minute.Start();
            _screens.Tick += (s, e) => { if (_dock.DialogOpen) return; _screens.Stop(); if (_dock.IsDisposed) return; _docks.Arrange(); string now = MonitorSet(); if (now == _monitorsBefore) return; _monitorsBefore = now; _docks.AutoLayout(); };
            _monitorsBefore = MonitorSet();
            if (warning != null) _tray.ShowBalloonTip(8000, "GirAncora", warning, ToolTipIcon.Warning);
            else if (!firstRun && before < 4 && LocalState.Current.TourSeen == TourForm.Edition) { var keys = new ShortcutMap(_config.Settings.Shortcuts); _tray.ShowBalloonTip(15000, L.T("KeysChangedTitle"), L.T("KeysChanged", keys[DockAction.Search], keys[DockAction.EditItem], keys[DockAction.RemoveItem]), ToolTipIcon.Info); }
            else if (firstRun) _tray.ShowBalloonTip(8000, L.T("AppRunning"), L.T("AppRunningText", HotkeyText()), ToolTipIcon.Info);
            if (Profiles.Offered) _profiles = new ProfileWatch(_ui, ChangeProfile);
            else if (Profiles.Current.Id.Length > 0) _ui.Post(_ => Profiles.Switch("", true), null); // inzwischen von der Firma abgeschaltet
            if (Profiles.CameFrom is Profile before2) _ui.Post(_ => Quiet.Notice(L.T("ProfileNow", Profiles.Current.Title), L.T("ProfileBack", before2.Title), () => Profiles.Switch(before2.Id, true), true), null);
            StartClock.Mark("Rest");
            void Begin(Action rest)
            {
                Sounds.PlayStart(_config.Settings);
                if (_config.Settings.Splash) SplashForm.Run(_config.Settings.Design, 100 - _config.Settings.BackOpacity, rest); else rest();
            }
            if (startHidden && !_config.Settings.ShowAtStartup) _ui.Post(_ => Begin(StartClock.Done), null);
            else _ui.Post(_ => Begin(() =>
            {
                if (_dock.IsDisposed) return;
                _docks.ShowAll(startHidden);
                StartClock.Done();
                // Nicht beim Windows-Start stören, sondern erst, wenn der Benutzer das Programm selbst öffnet.
                if (!startHidden && !LocalState.Current.SetupDone) _dock.RunSetup(firstRun);
                if (LocalState.Current.TourSeen != TourForm.Edition)
                {
                    if (!startHidden) { _dock.ShowTour(); if (LocalState.Current.FeaturesSeen != Features.Edition) _dock.AskFeatures(); }
                    else Quiet.Notice(L.T("TourTitle"), L.T("TourOffer"), _dock.ShowTour);
                }
                else if (LocalState.Current.FeaturesSeen != Features.Edition)
                {
                    if (!startHidden) _dock.AskFeatures();
                    else Quiet.Notice(L.T("FeaturesTitle"), L.T("FeaturesOffer"), _dock.AskFeatures);
                }
                CheckUpdates();
                if (order != null) Door.Run(order);
            }), null);
        }

        /// <summary>Wechsel zwischen Hell und Dunkel, Akzentfarbe oder Kontrastdesign.</summary>
        private void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category == UserPreferenceCategory.General || e.Category == UserPreferenceCategory.Color
                || e.Category == UserPreferenceCategory.VisualStyle || e.Category == UserPreferenceCategory.Accessibility)
                _ui.Post(_ => { _docks.Each(d => d.ThemeChanged()); Mood.Check(); _mini?.Renew(); }, null);
        }

        private static string MonitorSet() { return string.Join("|", Layouts.MonitorsNow().OrderBy(k => k, StringComparer.Ordinal)); }

        /// <summary>Bedingungen sprechen für ein anderes Profil. Nicht mitten in einem Dialog, Vollbild oder Gästemodus.</summary>
        private bool ChangeProfile(Profile to)
        {
            if (_dock.IsDisposed || _dock.DialogOpen || GuestMode.On || Application.OpenForms.OfType<RecorderForm>().Any()) return false;
            IntPtr front = Native.GetForegroundWindow();
            if (front != IntPtr.Zero && AppWindows.IsFullscreen(front, Screen.FromHandle(front).Bounds)) return false;
            return Profiles.Switch(to.Id, _docks.Visible);
        }

        private string HotkeyText() { return new ShortcutMap(_config.Settings.Shortcuts)[DockAction.ToggleDock].ToString(); }

        /// <summary>Gleich und noch einmal kurz darauf: Beim An- und Abstecken meldet Windows die Monitore in mehreren Schritten.</summary>
        private void OnScreensChanged(object sender, EventArgs e) { _ui.Post(_ => { if (_dock.IsDisposed) return; _docks.Arrange(); _screens.Stop(); _screens.Start(); }, null); }

        private ContextMenuStrip BuildMenu()
        {
            var menu = new ContextMenuStrip();
            ThemedControls.Style(menu);
            ToolStripItem show = menu.Items.Add(L.T("ShowDock"), null, (s, e) => _docks.ShowAll());
            show.Font = new Font(show.Font, FontStyle.Bold);
            menu.Items.Add(L.T("SettingsMenu"), null, (s, e) => OpenSettings());
            if (Profiles.Offered && Profiles.Many)
            {
                var profiles = new ToolStripMenuItem(L.T("Profiles"));
                menu.Items.Add(profiles);
                profiles.DropDownItems.Add("");
                profiles.DropDownOpening += (s, e) =>
                {
                    while (profiles.DropDownItems.Count > 0) profiles.DropDownItems[0].Dispose();
                    foreach (Profile p in Profiles.List.Items) profiles.DropDownItems.Add(new ToolStripMenuItem(p.Title.Replace("&", "&&"), null, (o, a) => { if (!_dock.DialogOpen) Profiles.Switch(p.Id, true); }) { Checked = p == Profiles.Current });
                };
            }
            menu.Items.Add(L.T("ManualMenu"), null, (s, e) => ManualForm.Open());
            menu.Items.Add(L.T("AboutMenu"), null, (s, e) => _dock.RunDialog(() => { using (var form = new AboutForm()) form.ShowDialog(); }));
            menu.Items.Add(L.T("DataMenu"), null, (s, e) => _dock.RunDialog(() => { using (var form = new DataForm(_config, _dock.ReplaceWith)) form.ShowDialog(); }));
            menu.Items.Add(L.T("ReportMenu"), null, (s, e) => _dock.RunDialog(() => { using (var form = new ReportForm(_config.Settings)) form.ShowDialog(); }));
            menu.Items.Add(L.T("SelfTest") + "…", null, (s, e) => MiniForm.Open<SelfTestForm>());
            menu.Items.Add(L.T("OpenDataFolder"), null, (s, e) => Launcher.ShowInExplorer(ConfigStore.DataDir));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(L.T("Exit"), null, (s, e) => ExitThread());
            ToolStripItem leave = menu.Items.Add(L.T("GuestLeave"), null, (s, e) => PresentTools.GuestRequested());
            menu.Opening += (s, e) => { foreach (ToolStripItem i in menu.Items) i.Visible = i == leave ? GuestMode.On : !GuestMode.On || i == show; };
            return menu;
        }

        private void Unlocked(object sender, SessionSwitchEventArgs e) { if (e.Reason == SessionSwitchReason.SessionUnlock) _ui.Post(_ => PanicButton.Back(), null); else if (e.Reason == SessionSwitchReason.SessionLock) _ui.Post(_ => { Locks.Forget(); Profiles.Lock(); }, null); }

        /// <summary>Abmelden oder Herunterfahren: noch schnell verschließen. Reicht die Zeit nicht, holt es der nächste Start nach.</summary>
        private void Ending(object sender, SessionEndedEventArgs e) { if (Profiles.Current.Secret != null) _ui.Post(_ => ExitThread(), null); }

        private void ApplyTriggers()
        {
            Settings s = _config.Settings;
            string tip = (Profiles.Many ? "GirAncora: " + Profiles.Current.Title : "GirAncora") + " (" + HotkeyText() + ")";
            _tray.Text = tip.Length < 64 ? tip : "GirAncora";
            RegisterHotkeys();


            _mouse?.Dispose();
            _mouse = s.MiddleMouse == MiddleMouseMode.Off ? null
                : s.MiddleMouse == MiddleMouseMode.Gesture ? new MiddleMouseHook(false, _ui, _docks.StartGesture, _docks.EndGesture)
                : new MiddleMouseHook(s.MiddleMouse == MiddleMouseMode.WithCtrl, _ui, _docks.Toggle);
            _gamepad?.Dispose();
            _gamepad = s.Gamepad ? new GamepadWatcher(_ui, button => _docks.AtMouse.OnGamepad(button)) : null;
            _edge?.Dispose();
            _edge = s.Edge == EdgeMode.Off ? null : new EdgeWatcher(s.Edge, _docks.Toggle);
            _grip?.Close();
            _grip = GripForm.Create(at => _docks.OpenAt(at));
            RenewMini();
        }

        private void RenewMini()
        {
            _mini?.Close();
            _mini = MiniDock.Create(_config, _docks, _icons, () => OpenSettings(L.T("PageControl")), () => _dock.SaveConfig());
        }

        /// <summary>Tasten, die ein anderes Programm belegt; für den Selbsttest.</summary>
        internal static readonly List<string> KeysTaken = new List<string>();

        private void RegisterHotkeys()
        {
            _hotkey.Unregister();
            KeysTaken.Clear();
            Door.Register(_config.Settings.OpenLinks);
            var keys = new List<Shortcut> { new ShortcutMap(_config.Settings.Shortcuts)[DockAction.ToggleDock], _config.MainShortcut };
            keys.AddRange(_config.Pages.Select(d => d.Shortcut));
            for (int i = 0; i < keys.Count; i++)
                if (!Register(i + 1, keys[i])) // 1 = öffnen, ab 2 = die Docks der Reihe nach
                    _tray.ShowBalloonTip(8000, L.T("HotkeyTakenTitle"), L.T("HotkeyTaken", keys[i].ToString()), ToolTipIcon.Warning);
            if (TaskStore.Allowed) RegisterExtra(TaskKey, DockAction.NewTask);
            if (Features.On(Features.Helpers)) { RegisterExtra(AsideKey, DockAction.PutAside); RegisterExtra(PipKey, DockAction.PictureInPicture); RegisterExtra(SnapKey, DockAction.Snapshot); }
            if (Screen.AllScreens.Length > 1) RegisterExtra(MoveKey, DockAction.NextMonitor);
            for (int i = 0; i < Layouts.Active.Count; i++)
                if (!Register(LayoutKey + i, Layouts.Active[i].Shortcut))
                    _tray.ShowBalloonTip(8000, L.T("HotkeyTakenTitle"), L.T("HotkeyTaken", Layouts.Active[i].Shortcut.ToString()), ToolTipIcon.Warning);
        }

        private bool Register(int id, Shortcut keys) { bool ok = _hotkey.Register(id, keys); if (!ok) KeysTaken.Add(keys.ToString()); return ok; }

        /// <summary>Ist nur die Voreinstellung belegt, stört eine Warnung mehr, als sie nützt.</summary>
        private void RegisterExtra(int id, DockAction action)
        {
            Shortcut keys = new ShortcutMap(_config.Settings.Shortcuts)[action];
            if (!Register(id, keys) && !keys.Equals(ShortcutMap.Default(action)))
                _tray.ShowBalloonTip(8000, L.T("HotkeyTakenTitle"), L.T("HotkeyTaken", keys.ToString()), ToolTipIcon.Warning);
        }

        /// <summary>Übernimmt alle Einstellungen, auch nachdem das Dock ersetzt wurde.</summary>
        private void ApplyAll()
        {
            L.Apply(_config.Settings.Language);
            Profiles.Speak(_config.Settings.Language);
            ContextMenuStrip oldMenu = _tray.ContextMenuStrip;
            _tray.ContextMenuStrip = BuildMenu();
            oldMenu?.Dispose();
            ApplyTriggers();
            NoteStore.Apply();
            Mood.Check(true);
            _docks.Each(d => d.SettingsChanged());
            _mini?.Renew();
            _ui.Post(_ => { if (!_dock.IsDisposed) _docks.Arrange(); }, null); // erst nach dem Dialog, der gerade noch offen sein kann
        }

        /// <summary>Alle vier Sekunden außerhalb des UI-Threads: Hat ein anderer PC das Dock geändert?</summary>
        private void CheckDataFolder(object state)
        {
            if (Interlocked.Exchange(ref _checking, 1) == 1) return; // langsames Netzlaufwerk
            bool changed = false;
            try { changed = ConfigStore.ChangedElsewhere(); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
            _ui.Post(_ => { _checking = 0; if (!_dock.IsDisposed) _dock.Synchronize(changed); }, null);
        }

        /// <summary>Vorgaben alle zehn Minuten neu lesen, im Hintergrund wegen langsamer Netzlaufwerke.</summary>
        private void CheckPolicy(object state)
        {
            try { if (Policy.Reload(out Policy fresh)) _ui.Post(_ => { if (_dock.IsDisposed || _dock.DialogOpen) return; Policy.Use(fresh); _dock.PolicyChanged(); }, null); }
            catch (Exception ex) { ErrorLog.Write(ex); }
        }

        private void ShowTip()
        {
            if (!_docks.Visible || _dock.DialogOpen || !(Tips.Next(_config.Settings) is string tip)) return; // unsichtbar heißt auch: gerade Vollbild
            if (!Quiet.Active) Quiet.Notice(L.T("TipTitle"), tip); // ein Tipp lohnt kein Nachholen
        }

        private async void CheckUpdates()
        {
            Version version = await Updates.CheckIfDue();
            if (_dock.IsDisposed) return;
            _docks.Each(d => d.ShowUpdateDot());
            if (version == null) return;
            Quiet.Notice(L.T("UpdateAvailable", version), L.T("UpdateClick"), ShowUpdate);
        }

        private void ShowUpdate()
        {
            if (Updates.Available is Version v) _dock.RunDialog(() => { using (var form = new UpdateForm(v)) form.ShowDialog(); });
        }

        private void OpenSettings(string page = null, DockForm from = null)
        {
            if (_dock.DialogOpen || GuestMode.On) return;
            DockForm dock = from != null && !from.IsDisposed ? from : _docks.AtMouse;
            _hotkey.Unregister(); // sonst ließe sich die aktuelle Kombination nicht erneut eingeben
            dock.RunDialog(() =>
            {
                // Hat das gezeigte Dock ein eigenes Design, bearbeitet die Seite "Aussehen" dieses.
                DockPage own = dock.OwnLook;
                Settings shown = _config.Settings.Clone();
                if (own != null) { shown.Design = own.Design.Value; shown.BackOpacity = own.EffectiveOpacity; }
                using (var form = new SettingsForm(shown, _config))
                {
                    form.TransparencyChanged += percent => Preview(own, d => d.PreviewTransparency(percent));
                    form.DesignChanged += design => Preview(own, d => d.PreviewDesign(design));
                    form.Previewed += settings =>
                    {
                        if (settings == null) Preview(own, d => { d.PreviewDesign(null); d.PreviewTransparency(null); });
                        else
                        {
                            DockDesign design = settings.Design; int percent = 100 - settings.BackOpacity;
                            Preview(own, d => { d.PreviewDesign(design); d.PreviewTransparency(percent); });
                            if (own != null) { settings.Design = _config.Settings.Design; settings.BackOpacity = _config.Settings.BackOpacity; } // gilt nur für dieses Dock
                            settings.OwnDesignList = _config.Settings.OwnDesignList;
                        }
                        _docks.Each(d => d.PreviewSettings(settings));
                    };
                    dock.PlaceBeside(form);
                    if (page != null) form.Open(page);
                    bool ok = form.ShowDialog(dock.Visible ? dock : null) == DialogResult.OK;
                    _docks.Each(d => d.PreviewSettings(null));
                    if (!ok) { Preview(own, d => { d.PreviewDesign(null); d.PreviewTransparency(null); }); RegisterHotkeys(); return; }
                    if (own != null)
                    {
                        own.Design = form.Result.Design; own.Opacity = form.Result.BackOpacity;
                        form.Result.Design = _config.Settings.Design; form.Result.BackOpacity = _config.Settings.BackOpacity;
                    }
                    form.Result.OwnDesignList = _config.Settings.OwnDesignList; // werden in der Galerie sofort gespeichert
                    _config.Settings = form.Result;
                    Preview(own, d => { d.PreviewDesign(null); d.PreviewTransparency(null); });
                    dock.SaveConfig();
                    ApplyAll();
                }
            });
        }

        /// <summary>Vorschau auf allen Docks, die dasselbe Aussehen teilen.</summary>
        private void Preview(DockPage own, Action<DockForm> show) { _docks.Each(d => { if (d.OwnLook == own) show(d); }); }

        protected override void ExitThreadCore()
        {
            SystemEvents.DisplaySettingsChanged -= OnScreensChanged;
            SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
            GlassWindows.RestoreAll();
            Recorder.StopNow();
            Aside.BackAll();
            Pip.CloseAll();
            StudyClock.Stop(); // laufende Lernzeit nicht verlieren
            NoteStore.Save();
            History.Flush();
            ServerWatch.Save();
            _policyTimer.Dispose();
            _switcher.Dispose();
            _profiles?.Dispose();
            _daily.Dispose();
            _minute.Dispose();
            _focus.Dispose();
            _sync.Dispose();
            _showWait.Unregister(null);
            _quitWait.Unregister(null);
            _tray.Visible = false;
            _mouse?.Dispose();
            _gamepad?.Dispose();
            _edge?.Dispose();
            _grip?.Close();
            _mini?.Close();
            _hotkey.Dispose();
            _icons.Dispose();
            _screens.Dispose();
            _docks.Dispose();
            _tray.Dispose();
            base.ExitThreadCore();
        }

        private static Icon LoadIcon()
        {
            using (Stream s = typeof(TrayApp).Assembly.GetManifestResourceStream("GirAncora.ico"))
                return new Icon(s, SystemInformation.SmallIconSize);
        }
    }

    /// <summary>Autostart für den angemeldeten Benutzer.</summary>
    internal static class Autostart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        /// <summary>Ersetzt einen Autostart-Eintrag unter dem früheren Namen.</summary>
        public static void ImportKreisDock()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k?.GetValue("KreisDock") == null) return;
                    Enabled = true;
                    k.DeleteValue("KreisDock", false);
                }
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.Security.SecurityException) { }
        }

        /// <summary>Die portable EXE trägt die Version im Namen: Nach einem Wechsel zeigt der Eintrag sonst ins Leere.</summary>
        public static void RepairPath()
        {
            try
            {
                string command;
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) command = k?.GetValue("GirAncora") as string;
                if (command == null) return;
                string path = command.Split('"').Skip(1).FirstOrDefault() ?? "";
                if (!File.Exists(path)) Enabled = true;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.Security.SecurityException || ex is IOException) { }
        }

        /// <summary>Der Installer hat nach dem Autostart gefragt; seine Antwort gilt als Vorgabe in der Einrichtung.</summary>
        public static bool AskedByInstaller
        {
            get { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\GirAncora")) return k?.GetValue("AutostartAsked") != null; }
        }

        public static bool Enabled
        {
            get { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) return k?.GetValue("GirAncora") != null; }
            set
            {
                if (value) { Set(Environment.ProcessPath); return; }
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) k.DeleteValue("GirAncora", false);
            }
        }

        public static void Set(string exe) { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) k.SetValue("GirAncora", "\"" + exe + "\" --tray"); }
    }
}
