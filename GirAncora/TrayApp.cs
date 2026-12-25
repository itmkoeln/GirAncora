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
        private readonly DockForm _dock;
        private readonly IconLoader _icons;
        private readonly NotifyIcon _tray;
        private const int TaskKey = 1000;
        private readonly HotkeyWindow _hotkey = new HotkeyWindow();
        private readonly SynchronizationContext _ui;
        private readonly RegisteredWaitHandle _showWait, _quitWait;
        private readonly System.Windows.Forms.Timer _daily = new System.Windows.Forms.Timer { Interval = 60 * 60 * 1000 }; // prüft stündlich, ob die tägliche Abfrage fällig ist
        private Action _balloonClick; // was ein Klick auf den aktuellen Hinweis tut
        private readonly System.Threading.Timer _sync;
        private int _checking;
        private readonly DockSwitcher _switcher;
        private readonly System.Threading.Timer _policyTimer;
        private MiddleMouseHook _mouse;
        private GamepadWatcher _gamepad;
        private EdgeWatcher _edge;

        public static Icon AppIcon { get; } = LoadIcon();

        public TrayApp(EventWaitHandle showEvent, EventWaitHandle quitEvent, bool startHidden)
        {
            if (!(SynchronizationContext.Current is WindowsFormsSynchronizationContext))
                SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            _ui = SynchronizationContext.Current;

            _config = ConfigStore.Load(out bool firstRun, out string warning);
            Policy.Current.ApplyTo(_config.Settings, firstRun);
            Policy.Current.ApplyToMachine(LocalState.Current, firstRun);
            L.Apply(_config.Settings.Language);
            _icons = new IconLoader(_ui);
            _dock = new DockForm(_config, _icons, _ui);
            _dock.SettingsRequested += () => OpenSettings(null);
            _dock.SettingsPageRequested += page => _ui.Post(_ => OpenSettings(page), null);
            _dock.ExitRequested += ExitThread;
            _dock.Replaced += ApplyAll;
            Backups.Failed += folder => _ui.Post(_ => _tray.ShowBalloonTip(8000, "GirAncora", L.T("BackupFailed", folder), ToolTipIcon.Warning), null);

            Helpers.Ui = _ui;
            Alarms.Start();
            Agenda.Start(() => _config.Settings);
            _ui.Post(async _ => { await Weather.Refresh(); await Agenda.Refresh(true); await TaskStore.Tick(true); }, null);
            _ui.Post(_ => NoteStore.Start(), null);

            _tray = new NotifyIcon { Icon = AppIcon, Visible = true, ContextMenuStrip = BuildMenu() };
            _tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) _dock.ShowDock(); };

            _hotkey.Pressed += id => { if (id == TaskKey) TaskForm.Open(true); else if (id == 1) _dock.Toggle(); else _dock.ToggleDock(id == 2 ? "" : _config.Pages.ElementAtOrDefault(id - 3)?.Id ?? ""); };
            _dock.DocksChanged += () => { ApplyTriggers(); _switcher.Reset(); };
            _switcher = new DockSwitcher(() => _config, _ui, id => { if (!_dock.IsDisposed) _dock.SwitchWhenIdle(id); });
            ApplyTriggers();
            _showWait = ThreadPool.RegisterWaitForSingleObject(showEvent,
                (s, t) => _ui.Post(_ => _dock.ShowDock(), null), null, Timeout.Infinite, false);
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
            if (warning != null) _tray.ShowBalloonTip(8000, "GirAncora", warning, ToolTipIcon.Warning);
            else if (!firstRun && before < 4 && LocalState.Current.TourSeen == TourForm.Edition) { var keys = new ShortcutMap(_config.Settings.Shortcuts); _tray.ShowBalloonTip(15000, L.T("KeysChangedTitle"), L.T("KeysChanged", keys[DockAction.Search], keys[DockAction.EditItem], keys[DockAction.RemoveItem]), ToolTipIcon.Info); }
            else if (firstRun) _tray.ShowBalloonTip(8000, L.T("AppRunning"), L.T("AppRunningText", HotkeyText()), ToolTipIcon.Info);
            if (!startHidden || _config.Settings.ShowAtStartup) _ui.Post(_ =>
            {
                _dock.ShowDock(quiet: startHidden);
                // Nicht beim Windows-Start stören, sondern erst, wenn der Benutzer das Programm selbst öffnet.
                if (!startHidden && !LocalState.Current.SetupDone) _dock.RunSetup(firstRun);
                if (LocalState.Current.TourSeen != TourForm.Edition)
                {
                    if (!startHidden) _dock.ShowTour();
                    else { _balloonClick = _dock.ShowTour; _tray.ShowBalloonTip(12000, L.T("TourTitle"), L.T("TourOffer"), ToolTipIcon.Info); }
                }
                CheckUpdates();
            }, null);
        }

        /// <summary>Wechsel zwischen Hell und Dunkel, Akzentfarbe oder Kontrastdesign.</summary>
        private void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category == UserPreferenceCategory.General || e.Category == UserPreferenceCategory.Color
                || e.Category == UserPreferenceCategory.VisualStyle || e.Category == UserPreferenceCategory.Accessibility)
                _ui.Post(_ => { if (!_dock.IsDisposed) _dock.ThemeChanged(); }, null);
        }

        private string HotkeyText() { return new ShortcutMap(_config.Settings.Shortcuts)[DockAction.ToggleDock].ToString(); }

        private void OnScreensChanged(object sender, EventArgs e) { _ui.Post(_ => { if (!_dock.IsDisposed) _dock.ScreensChanged(); }, null); }

        private ContextMenuStrip BuildMenu()
        {
            var menu = new ContextMenuStrip();
            ThemedControls.Style(menu);
            ToolStripItem show = menu.Items.Add(L.T("ShowDock"), null, (s, e) => _dock.ShowDock());
            show.Font = new Font(show.Font, FontStyle.Bold);
            menu.Items.Add(L.T("SettingsMenu"), null, (s, e) => OpenSettings());
            menu.Items.Add(L.T("AboutMenu"), null, (s, e) => _dock.RunDialog(() => { using (var form = new AboutForm()) form.ShowDialog(); }));
            menu.Items.Add(L.T("DataMenu"), null, (s, e) => _dock.RunDialog(() => { using (var form = new DataForm(_config, _dock.ReplaceWith)) form.ShowDialog(); }));
            menu.Items.Add(L.T("ReportMenu"), null, (s, e) => _dock.RunDialog(() => { using (var form = new ReportForm(_config.Settings)) form.ShowDialog(); }));
            menu.Items.Add(L.T("OpenDataFolder"), null, (s, e) => Launcher.ShowInExplorer(ConfigStore.DataDir));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(L.T("Exit"), null, (s, e) => ExitThread());
            return menu;
        }

        private void ApplyTriggers()
        {
            Settings s = _config.Settings;
            string tip = "GirAncora (" + HotkeyText() + ")";
            _tray.Text = tip.Length < 64 ? tip : "GirAncora";
            RegisterHotkeys();


            _mouse?.Dispose();
            _mouse = s.MiddleMouse == MiddleMouseMode.Off ? null
                : s.MiddleMouse == MiddleMouseMode.Gesture ? new MiddleMouseHook(false, _ui, _dock.StartGesture, _dock.EndGesture)
                : new MiddleMouseHook(s.MiddleMouse == MiddleMouseMode.WithCtrl, _ui, _dock.Toggle);
            _gamepad?.Dispose();
            _gamepad = s.Gamepad ? new GamepadWatcher(_ui, _dock.OnGamepad) : null;
            _edge?.Dispose();
            _edge = s.Edge == EdgeMode.Off ? null : new EdgeWatcher(s.Edge, _dock.Toggle);
        }

        private void RegisterHotkeys()
        {
            _hotkey.Unregister();
            var keys = new List<Shortcut> { new ShortcutMap(_config.Settings.Shortcuts)[DockAction.ToggleDock], _config.MainShortcut };
            keys.AddRange(_config.Pages.Select(d => d.Shortcut));
            for (int i = 0; i < keys.Count; i++)
                if (!_hotkey.Register(i + 1, keys[i])) // 1 = öffnen, ab 2 = die Docks der Reihe nach
                    _tray.ShowBalloonTip(8000, L.T("HotkeyTakenTitle"), L.T("HotkeyTaken", keys[i].ToString()), ToolTipIcon.Warning);
            // Ist nur die Voreinstellung belegt, stört eine Warnung mehr, als sie nützt.
            Shortcut task = new ShortcutMap(_config.Settings.Shortcuts)[DockAction.NewTask];
            if (TaskStore.Allowed && !_hotkey.Register(TaskKey, task) && !task.Equals(ShortcutMap.Default(DockAction.NewTask)))
                _tray.ShowBalloonTip(8000, L.T("HotkeyTakenTitle"), L.T("HotkeyTaken", task.ToString()), ToolTipIcon.Warning);
        }

        /// <summary>Übernimmt alle Einstellungen, auch nachdem das Dock ersetzt wurde.</summary>
        private void ApplyAll()
        {
            L.Apply(_config.Settings.Language);
            ContextMenuStrip oldMenu = _tray.ContextMenuStrip;
            _tray.ContextMenuStrip = BuildMenu();
            oldMenu?.Dispose();
            ApplyTriggers();
            _dock.SettingsChanged();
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
            if (!_dock.Visible || _dock.DialogOpen || !(Tips.Next(_config.Settings) is string tip)) return; // unsichtbar heißt auch: gerade Vollbild
            _balloonClick = null;
            _tray.ShowBalloonTip(12000, L.T("TipTitle"), tip, ToolTipIcon.Info);
        }

        private async void CheckUpdates()
        {
            Version version = await Updates.CheckIfDue();
            if (_dock.IsDisposed) return;
            _dock.ShowUpdateDot();
            if (version == null) return;
            _balloonClick = Updates.OpenPage;
            _tray.ShowBalloonTip(10000, L.T("UpdateAvailable", version), L.T("UpdateClick"), ToolTipIcon.Info);
        }

        private void OpenSettings(string page = null)
        {
            if (_dock.DialogOpen) return;
            _hotkey.Unregister(); // sonst ließe sich die aktuelle Kombination nicht erneut eingeben
            _dock.RunDialog(() =>
            {
                // Hat das gezeigte Dock ein eigenes Design, bearbeitet die Seite "Aussehen" dieses.
                DockPage own = _dock.OwnLook;
                Settings shown = _config.Settings.Clone();
                if (own != null) { shown.Design = own.Design.Value; shown.BackOpacity = own.EffectiveOpacity; }
                using (var form = new SettingsForm(shown))
                {
                    form.TransparencyChanged += percent => _dock.PreviewTransparency(percent);
                    form.DesignChanged += design => _dock.PreviewDesign(design);
                    _dock.PlaceBeside(form);
                    if (page != null) form.Open(page);
                    bool ok = form.ShowDialog(_dock.Visible ? _dock : null) == DialogResult.OK;
                    if (!ok) { _dock.PreviewDesign(null); _dock.PreviewTransparency(null); RegisterHotkeys(); return; }
                    if (own != null)
                    {
                        own.Design = form.Result.Design; own.Opacity = form.Result.BackOpacity;
                        form.Result.Design = _config.Settings.Design; form.Result.BackOpacity = _config.Settings.BackOpacity;
                    }
                    _config.Settings = form.Result;
                    _dock.PreviewDesign(null);
                    _dock.PreviewTransparency(null);
                    _dock.SaveConfig();
                    ApplyAll();
                }
            });
        }

        protected override void ExitThreadCore()
        {
            SystemEvents.DisplaySettingsChanged -= OnScreensChanged;
            SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
            NoteStore.Save();
            _policyTimer.Dispose();
            _switcher.Dispose();
            _daily.Dispose();
            _sync.Dispose();
            _showWait.Unregister(null);
            _quitWait.Unregister(null);
            _tray.Visible = false;
            _mouse?.Dispose();
            _gamepad?.Dispose();
            _edge?.Dispose();
            _hotkey.Dispose();
            _icons.Dispose();
            _dock.Dispose();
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
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) k.SetValue("GirAncora", "\"" + Environment.ProcessPath + "\" --tray");
                    else k.DeleteValue("GirAncora", false);
                }
            }
        }
    }
}
