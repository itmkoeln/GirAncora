using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using GirAncora.Desktop.Models;
using GirAncora.Desktop.Services;

namespace GirAncora.Desktop.UI.Dialogs
{
    /// <summary>Einstellungsfenster mit visueller 24-Design-Galerie, Bedienung, Extras, Wetter/CalDAV/Nextcloud und Monitoren.</summary>
    public sealed class SettingsWindow : Window
    {
        public SettingsWindow(App app)
        {
            Title = L.T("SettingsTitle");
            Width = 720;
            Height = 560;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Icon = App.LoadEmbeddedIcon();

            Settings s = app.Config.Settings;
            var tabs = new TabControl { Margin = new Thickness(12) };

            // ---- Tab 1: Appearance & Visual 24-Design Gallery ----
            var gallery = new WrapPanel { Orientation = Orientation.Horizontal };
            bool sysDark = app.Platform.IsDarkTheme();
            uint sysAccent = app.Platform.GetAccentColorRgb();

            void RebuildGallery()
            {
                gallery.Children.Clear();
                foreach (DockDesign d in DesignEngine.AllDesigns)
                {
                    DockPalette pal = DesignEngine.Resolve(s, d, sysDark, sysAccent);
                    bool selected = s.Design == d;
                    var swatch = new Border
                    {
                        Width = 122,
                        Height = 52,
                        Margin = new Thickness(4),
                        CornerRadius = new CornerRadius(10),
                        Background = new SolidColorBrush(Color.FromRgb(pal.Surface.Red, pal.Surface.Green, pal.Surface.Blue)),
                        BorderBrush = selected
                            ? new SolidColorBrush(Color.FromRgb(pal.Accent.Red, pal.Accent.Green, pal.Accent.Blue))
                            : new SolidColorBrush(Color.FromArgb(140, pal.Border.Red, pal.Border.Green, pal.Border.Blue)),
                        BorderThickness = new Thickness(selected ? 2.5 : 1),
                        Padding = new Thickness(6),
                        Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                        Child = new StackPanel
                        {
                            VerticalAlignment = VerticalAlignment.Center,
                            Children =
                            {
                                new TextBlock
                                {
                                    Text = DesignEngine.Name(d),
                                    FontSize = 11.5,
                                    FontWeight = selected ? FontWeight.Bold : FontWeight.Normal,
                                    Foreground = new SolidColorBrush(Color.FromRgb(pal.Text.Red, pal.Text.Green, pal.Text.Blue)),
                                    TextTrimming = TextTrimming.CharacterEllipsis,
                                    HorizontalAlignment = HorizontalAlignment.Center
                                }
                            }
                        }
                    };
                    swatch.PointerPressed += (_, _) =>
                    {
                        s.Design = d;
                        s.BackOpacity = 100 - DesignEngine.RecommendedTransparency(d);
                        app.SaveConfig();
                        RebuildGallery();
                    };
                    gallery.Children.Add(swatch);
                }
            }
            RebuildGallery();

            var shapeBox = new ComboBox
            {
                ItemsSource = Enum.GetNames(typeof(DockShape)),
                SelectedIndex = (int)s.Shape,
                Width = 180
            };
            shapeBox.SelectionChanged += (_, _) => { if (shapeBox.SelectedIndex >= 0) { s.Shape = (DockShape)shapeBox.SelectedIndex; app.SaveConfig(); } };

            var themeBox = new ComboBox
            {
                ItemsSource = Enum.GetNames(typeof(ThemeMode)),
                SelectedIndex = (int)s.Theme,
                Width = 180
            };
            themeBox.SelectionChanged += (_, _) => { if (themeBox.SelectedIndex >= 0) { s.Theme = (ThemeMode)themeBox.SelectedIndex; app.SaveConfig(); RebuildGallery(); } };

            var labelBox = new ComboBox
            {
                ItemsSource = Enum.GetNames(typeof(LabelMode)),
                SelectedIndex = (int)s.Labels,
                Width = 180
            };
            labelBox.SelectionChanged += (_, _) => { if (labelBox.SelectedIndex >= 0) { s.Labels = (LabelMode)labelBox.SelectedIndex; app.SaveConfig(); } };

            var langChoices = new[] { "" }.Concat(L.Languages.Select(x => x.Key)).ToList();
            var langNames = new[] { "System" }.Concat(L.Languages.Select(x => x.Value)).ToList();
            var langBox = new ComboBox
            {
                ItemsSource = langNames,
                SelectedIndex = Math.Max(0, langChoices.IndexOf(s.Language ?? "")),
                Width = 180
            };
            langBox.SelectionChanged += (_, _) =>
            {
                if (langBox.SelectedIndex >= 0)
                {
                    s.Language = langChoices[langBox.SelectedIndex];
                    L.Apply(s.Language);
                    app.SaveConfig();
                }
            };

            var opacitySlider = new Slider { Minimum = 0, Maximum = 100, Value = s.BackOpacity, Width = 220 };
            opacitySlider.PropertyChanged += (_, e) => { if (e.Property == Slider.ValueProperty) { s.BackOpacity = (int)opacitySlider.Value; app.SaveConfig(); } };

            var iconSlider = new Slider { Minimum = 24, Maximum = 128, Value = s.IconSize, Width = 220 };
            iconSlider.PropertyChanged += (_, e) => { if (e.Property == Slider.ValueProperty) { s.IconSize = (int)iconSlider.Value; app.SaveConfig(); } };

            var radiusSlider = new Slider { Minimum = 60, Maximum = 320, Value = s.InnerRadius, Width = 220 };
            radiusSlider.PropertyChanged += (_, e) => { if (e.Property == Slider.ValueProperty) { s.InnerRadius = (int)radiusSlider.Value; app.SaveConfig(); } };

            var appearPanel = new StackPanel { Spacing = 10, Margin = new Thickness(12) };
            appearPanel.Children.Add(new TextBlock { Text = "Design (24):", FontWeight = FontWeight.Bold });
            appearPanel.Children.Add(gallery);
            appearPanel.Children.Add(Row("Form / Shape", shapeBox));
            appearPanel.Children.Add(Row("Theme", themeBox));
            appearPanel.Children.Add(Row("Labels", labelBox));
            appearPanel.Children.Add(Row("Language", langBox));
            appearPanel.Children.Add(Row("Opacity (%)", opacitySlider));
            appearPanel.Children.Add(Row("Icon Size", iconSlider));
            appearPanel.Children.Add(Row("Inner Radius", radiusSlider));
            tabs.Items.Add(new TabItem { Header = "Appearance", Content = new ScrollViewer { Content = appearPanel } });

            // ---- Tab 2: Behavior & Autostart ----
            var behavePanel = new StackPanel { Spacing = 8, Margin = new Thickness(12) };
            behavePanel.Children.Add(Toggle("Autostart", app.Platform.IsAutostartEnabled(), v => app.Platform.SetAutostart(v)));
            behavePanel.Children.Add(Toggle("Show at startup", s.ShowAtStartup, v => { s.ShowAtStartup = v; app.SaveConfig(); }));
            behavePanel.Children.Add(Toggle("Always open", s.AlwaysOpen, v => { s.AlwaysOpen = v; app.SaveConfig(); }));
            behavePanel.Children.Add(Toggle("Switch to running window", s.SwitchToWindow, v => { s.SwitchToWindow = v; app.SaveConfig(); }));
            behavePanel.Children.Add(Toggle("Hide after launch", s.HideAfterLaunch, v => { s.HideAfterLaunch = v; app.SaveConfig(); }));
            behavePanel.Children.Add(Toggle("Hide on focus loss", s.HideOnFocusLoss, v => { s.HideOnFocusLoss = v; app.SaveConfig(); }));
            behavePanel.Children.Add(Toggle("Animations", s.Animations, v => { s.Animations = v; app.SaveConfig(); }));
            behavePanel.Children.Add(Toggle("Hover zoom", s.AnimateHover, v => { s.AnimateHover = v; app.SaveConfig(); }));
            behavePanel.Children.Add(Toggle("Neighbors make room", s.AnimateRoom, v => { s.AnimateRoom = v; app.SaveConfig(); }));
            behavePanel.Children.Add(Toggle("Counter-rotate outer rings", s.CounterRotate, v => { s.CounterRotate = v; app.SaveConfig(); }));
            behavePanel.Children.Add(Toggle("Wheel switches dock on hub", s.WheelSwitches, v => { s.WheelSwitches = v; app.SaveConfig(); }));
            behavePanel.Children.Add(Toggle("Auto-switch docks by rules", s.AutoSwitch, v => { s.AutoSwitch = v; app.SaveConfig(); }));
            tabs.Items.Add(new TabItem { Header = "Behavior", Content = new ScrollViewer { Content = behavePanel } });

            // ---- Tab 3: Extras & Hub ----
            var extrasPanel = new StackPanel { Spacing = 8, Margin = new Thickness(12) };
            extrasPanel.Children.Add(Toggle("Show running indicator", s.ShowRunning, v => { s.ShowRunning = v; app.SaveConfig(); }));
            extrasPanel.Children.Add(Toggle("Unread badge", s.BadgeUnread, v => { s.BadgeUnread = v; app.SaveConfig(); }));
            extrasPanel.Children.Add(Toggle("Window count badge", s.BadgeWindows, v => { s.BadgeWindows = v; app.SaveConfig(); }));
            extrasPanel.Children.Add(Toggle("Hub: Clock", s.HubClock, v => { s.HubClock = v; app.SaveConfig(); }));
            extrasPanel.Children.Add(Toggle("Hub: Date", s.HubDate, v => { s.HubDate = v; app.SaveConfig(); }));
            extrasPanel.Children.Add(Toggle("Hub: Battery", s.HubBattery, v => { s.HubBattery = v; app.SaveConfig(); }));
            extrasPanel.Children.Add(Toggle("Hub: Volume", s.HubVolume, v => { s.HubVolume = v; app.SaveConfig(); }));
            extrasPanel.Children.Add(Toggle("Hub: Weather", s.HubWeather, v => { s.HubWeather = v; app.SaveConfig(); }));
            extrasPanel.Children.Add(Toggle("Hub: Next Calendar Event", s.HubEvent, v => { s.HubEvent = v; app.SaveConfig(); }));
            extrasPanel.Children.Add(Toggle("Hub: Now Playing Media", s.HubMedia, v => { s.HubMedia = v; app.SaveConfig(); }));
            extrasPanel.Children.Add(Toggle("Daily GitHub Update Check", LocalState.Current.CheckUpdates == true, v => { LocalState.Current.CheckUpdates = v; LocalState.Current.Save(); }));
            extrasPanel.Children.Add(Toggle("Daily ECB Currency Rates", LocalState.Current.CurrencyRates == true, v => { LocalState.Current.CurrencyRates = v; LocalState.Current.Save(); _ = AnswerEngine.RefreshRatesIfAllowedAsync(); }));
            tabs.Items.Add(new TabItem { Header = "Extras", Content = new ScrollViewer { Content = extrasPanel } });

            // ---- Tab 4: CalDAV & Nextcloud Sync ----
            var syncPanel = BuildSyncTab(app);
            tabs.Items.Add(new TabItem { Header = "CalDAV & Cloud", Content = new ScrollViewer { Content = syncPanel } });

            // ---- Tab 5: Monitors ----
            var monPanel = new StackPanel { Spacing = 8, Margin = new Thickness(12) };
            var monitors = app.Platform.GetMonitors();
            monPanel.Children.Add(new TextBlock { Text = $"Platform: {app.Platform.PlatformName} — {monitors.Count} Monitor(s)", FontWeight = FontWeight.Bold });
            foreach (var m in monitors)
                monPanel.Children.Add(new TextBlock { Text = $"• {m.Name}: {m.Width}×{m.Height} @ ({m.X}, {m.Y}) {(m.IsPrimary ? "[Primary]" : "")}" });
            tabs.Items.Add(new TabItem { Header = "Monitors", Content = monPanel });

            var closeBtn = new Button { Content = "OK", HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(12) };
            closeBtn.Click += (_, _) => Close();

            var root = new DockPanel();
            DockPanel.SetDock(closeBtn, Dock.Bottom);
            root.Children.Add(closeBtn);
            root.Children.Add(tabs);
            Content = root;
        }

        private static StackPanel BuildSyncTab(App app)
        {
            var panel = new StackPanel { Spacing = 10, Margin = new Thickness(12) };
            LocalState local = LocalState.Current;

            // CalDAV Calendar list
            panel.Children.Add(new TextBlock { Text = "CalDAV Calendars (Nextcloud, iCloud, Synology)", FontWeight = FontWeight.Bold });
            var calList = new ListBox { Height = 90 };
            void RefreshCals() => calList.ItemsSource = local.Calendars.Select(c => $"{c.Name} — {c.Url}").ToList();
            RefreshCals();

            var calName = new TextBox { Watermark = "Name", Width = 110 };
            var calUrl = new TextBox { Watermark = "https://server/dav/...", Width = 200 };
            var calUser = new TextBox { Watermark = "User", Width = 100 };
            var calPwd = new TextBox { Watermark = "App password", PasswordChar = '•', Width = 110 };
            var addCalBtn = new Button { Content = "Add" };
            addCalBtn.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(calUrl.Text)) return;
                var src = new CalendarSource
                {
                    Name = string.IsNullOrWhiteSpace(calName.Text) ? "Calendar" : calName.Text.Trim(),
                    Url = calUrl.Text.Trim(),
                    User = calUser.Text?.Trim() ?? ""
                };
                src.Secret = app.Platform.ProtectSecret(calPwd.Text ?? "", "cal:" + src.Id);
                local.Calendars.Add(src);
                local.Save();
                calName.Text = calUrl.Text = calUser.Text = calPwd.Text = "";
                RefreshCals();
                _ = CalendarService.RefreshAsync(app.Platform, app.Config.Settings.CalendarDays);
            };
            var delCalBtn = new Button { Content = "Remove" };
            delCalBtn.Click += (_, _) =>
            {
                if (calList.SelectedIndex >= 0 && calList.SelectedIndex < local.Calendars.Count)
                {
                    local.Calendars.RemoveAt(calList.SelectedIndex);
                    local.Save();
                    RefreshCals();
                }
            };

            var calRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            calRow.Children.Add(calName); calRow.Children.Add(calUrl); calRow.Children.Add(calUser); calRow.Children.Add(calPwd); calRow.Children.Add(addCalBtn); calRow.Children.Add(delCalBtn);
            panel.Children.Add(calList);
            panel.Children.Add(calRow);

            // Nextcloud Notes
            panel.Children.Add(new TextBlock { Text = "Nextcloud Notes (Category: GirAncora)", FontWeight = FontWeight.Bold, Margin = new Thickness(0, 12, 0, 0) });
            var ncUrl = new TextBox { Text = local.NoteServer ?? "", Watermark = "https://cloud.example.com", Width = 240 };
            var ncUser = new TextBox { Text = local.NoteUser ?? "", Watermark = "Username", Width = 140 };
            var ncPwd = new TextBox { Watermark = "App password (leave empty to keep)", PasswordChar = '•', Width = 220 };
            var saveNcBtn = new Button { Content = "Save & Sync Notes" };
            saveNcBtn.Click += async (_, _) =>
            {
                local.NoteServer = ncUrl.Text?.Trim();
                local.NoteUser = ncUser.Text?.Trim();
                if (!string.IsNullOrEmpty(ncPwd.Text))
                    local.NoteSecret = app.Platform.ProtectSecret(ncPwd.Text, "notes:cloud");
                local.Save();
                await NoteService.SyncNextcloudAsync(app.Platform);
            };

            panel.Children.Add(Row("Server URL", ncUrl));
            panel.Children.Add(Row("Username", ncUser));
            panel.Children.Add(Row("App Password", ncPwd));
            panel.Children.Add(saveNcBtn);
            return panel;
        }

        private static StackPanel Row(string label, Control ctrl)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new TextBlock { Text = label, Width = 140, VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(ctrl);
            return sp;
        }

        private static CheckBox Toggle(string label, bool value, Action<bool> onChange)
        {
            var cb = new CheckBox { Content = label, IsChecked = value };
            cb.IsCheckedChanged += (_, _) => onChange(cb.IsChecked == true);
            return cb;
        }
    }
}
