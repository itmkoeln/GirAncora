using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using GirAncora.Desktop.Models;
using GirAncora.Desktop.Platform;
using GirAncora.Desktop.Services;
using GirAncora.Desktop.UI;
using GirAncora.Desktop.UI.Dialogs;
using GirAncora.Desktop.UI.Helpers;
using GirAncora.Platform;

namespace GirAncora.Desktop
{
    public sealed class App : Application
    {
        public IPlatformServices Platform { get; private set; }
        public DockConfig Config { get; private set; }
        public IReadOnlyList<InstalledApp> InstalledApps { get; private set; } = Array.Empty<InstalledApp>();
        public DockWindow MainDock { get; private set; }
        private TrayIcon _tray;
        private DockSwitcherService _switcher;
        private DispatcherTimer _alarmTimer;

        public override void Initialize()
        {
            Styles.Add(new FluentTheme());
            RequestedThemeVariant = ThemeVariant.Default;
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                Platform = PlatformFactory.Create();
                LocalState.Initialize(Platform.GetLocalStateDirectory());
                PolicyStore.LoadFrom(Platform.GetSystemPolicyFilePath());
                ConfigStore.Initialize(Platform);

                Config = ConfigStore.Load(Platform, out bool firstRun, out _);
                L.Apply(Config.Settings.Language);

                TaskService.Load();
                NoteService.Load();

                MainDock = new DockWindow(this);
                desktop.MainWindow = MainDock;

                SetupTrayIcon(desktop);
                RegisterGlobalHotkeys();

                _switcher = new DockSwitcherService(
                    () => Config,
                    Platform,
                    dockId => Dispatcher.UIThread.Post(() => MainDock.SwitchDock(dockId)));

                _alarmTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
                _alarmTimer.Tick += (_, _) => CheckAlarmsAndReminders();
                _alarmTimer.Start();

                if (Config.Settings.ShowAtStartup || firstRun)
                    MainDock.Show();

                // Background startup tasks
                _ = Task.Run(async () =>
                {
                    InstalledApps = Platform.DiscoverApps();
                    await AnswerEngine.RefreshRatesIfAllowedAsync();
                    await WeatherService.RefreshAsync();
                    await CalendarService.RefreshAsync(Platform, Config.Settings.CalendarDays);
                    await TaskService.SyncCalDavAsync(Platform);
                    await NoteService.SyncNextcloudAsync(Platform);
                    await UpdateService.CheckIfDueAsync();
                    Dispatcher.UIThread.Post(() => MainDock.RefreshVisuals());
                });

                desktop.Exit += (_, _) =>
                {
                    _alarmTimer?.Stop();
                    _switcher?.Dispose();
                    _tray?.Dispose();
                    Platform?.Dispose();
                };
            }

            base.OnFrameworkInitializationCompleted();
        }

        private void SetupTrayIcon(IClassicDesktopStyleApplicationLifetime desktop)
        {
            WindowIcon icon = LoadEmbeddedIcon();
            var menu = new NativeMenu();

            var toggle = new NativeMenuItem("GirAncora");
            toggle.Click += (_, _) => MainDock.ToggleVisibility();
            menu.Add(toggle);

            menu.Add(new NativeMenuItemSeparator());

            var settingsItem = new NativeMenuItem(L.T("SettingsMenu"));
            settingsItem.Click += (_, _) => OpenSettings();
            menu.Add(settingsItem);

            var docksItem = new NativeMenuItem(L.T("DocksMenu"));
            docksItem.Click += (_, _) => OpenDocksManager();
            menu.Add(docksItem);

            var layoutsItem = new NativeMenuItem(L.T("LayoutsTitle"));
            layoutsItem.Click += (_, _) => OpenLayoutsManager();
            menu.Add(layoutsItem);

            var helpersMenu = new NativeMenuItem(L.T("AddMenu"));
            var sub = new NativeMenu();
            AddMenuAction(sub, L.T("HelperNotes"), () => OpenHelper("Helper.Notes"));
            AddMenuAction(sub, L.T("HelperTasks"), () => OpenHelper("Helper.Tasks"));
            AddMenuAction(sub, L.T("HelperCalendar"), () => OpenHelper("Helper.Calendar"));
            AddMenuAction(sub, L.T("HelperWeather"), () => OpenHelper("Helper.Weather"));
            AddMenuAction(sub, L.T("HelperTimer"), () => OpenHelper("Helper.Timer"));
            AddMenuAction(sub, L.T("HelperPicker"), () => OpenHelper("Helper.Picker"));
            AddMenuAction(sub, L.T("HelperRuler"), () => OpenHelper("Helper.Ruler"));
            helpersMenu.Menu = sub;
            menu.Add(helpersMenu);

            menu.Add(new NativeMenuItemSeparator());

            var aboutItem = new NativeMenuItem(L.T("AboutMenu"));
            aboutItem.Click += (_, _) => OpenAbout();
            menu.Add(aboutItem);

            var quitItem = new NativeMenuItem(L.T("Exit"));
            quitItem.Click += (_, _) => desktop.Shutdown();
            menu.Add(quitItem);

            _tray = new TrayIcon
            {
                Icon = icon,
                ToolTipText = "GirAncora",
                Menu = menu,
                IsVisible = true
            };
            _tray.Clicked += (_, _) => MainDock.ToggleVisibility();
        }

        private static void AddMenuAction(NativeMenu menu, string title, Action action)
        {
            var mi = new NativeMenuItem(title);
            mi.Click += (_, _) => action();
            menu.Add(mi);
        }

        public static WindowIcon LoadEmbeddedIcon()
        {
            using Stream s = typeof(App).Assembly.GetManifestResourceStream("GirAncora.png");
            return s != null ? new WindowIcon(new Bitmap(s)) : null;
        }

        private void RegisterGlobalHotkeys()
        {
            // Default Ctrl+Alt+Space (modifiers: Alt=1, Ctrl=2, Shift=4, Super=8)
            Platform.RegisterHotkey(1, 1 | 2, 0x20, () => Dispatcher.UIThread.Post(() => MainDock.ToggleVisibility()));
            // Ctrl+Shift+F -> Search
            Platform.RegisterHotkey(2, 2 | 4, 'F', () => Dispatcher.UIThread.Post(() => MainDock.OpenSearch()));
            // Ctrl+Alt+Shift+T -> Quick Task
            Platform.RegisterHotkey(3, 1 | 2 | 4, 'T', () => Dispatcher.UIThread.Post(() => MainDock.OpenSearch("+ ")));
            // Ctrl+Alt+Shift+M -> Move window to next monitor
            Platform.RegisterHotkey(4, 1 | 2 | 4, 'M', () => Platform.MoveActiveWindowToNextMonitor());
        }

        public void SaveConfig()
        {
            ConfigStore.Save(Config);
            MainDock?.RefreshVisuals();
        }

        public void ReloadConfig(DockConfig newConfig)
        {
            if (newConfig == null) return;
            Config = newConfig;
            L.Apply(Config.Settings.Language);
            MainDock?.ReloadAll();
        }

        public void OpenSettings() => new SettingsWindow(this).Show();
        public void OpenDocksManager() => new DocksWindow(this).Show();
        public void OpenLayoutsManager() => new LayoutsWindow(this).Show();
        public void OpenDataBackup() => new DataBackupWindow(this).Show();
        public void OpenAbout() => new AboutWindow(this).Show();

        public void OpenHelper(string helperId)
        {
            switch (helperId)
            {
                case "Helper.Notes": new NotesWindow(this).Show(); break;
                case "Helper.Tasks": new TasksWindow(this).Show(); break;
                case "Helper.Calendar": new AgendaWindow(this).Show(); break;
                case "Helper.Weather": new WeatherWindow(this).Show(); break;
                case "Helper.Timer": new TimerWindow(this).Show(); break;
                case "Helper.Picker": new ColorPickerWindow().Show(); break;
                case "Helper.Ruler": new RulerWindow().Show(); break;
            }
        }

        private void CheckAlarmsAndReminders()
        {
            DateTime now = DateTime.Now;
            bool changed = false;
            foreach (AlarmEntry a in LocalState.Current.Alarms.Where(x => x.Enabled && x.TriggerAt <= now).ToList())
            {
                a.Enabled = false;
                changed = true;
                Platform.PlayAlertSound();
                new TimerWindow(this, a.Label).Show();
            }
            if (changed) LocalState.Current.Save();
        }
    }
}
