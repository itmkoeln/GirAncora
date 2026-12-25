using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace GirAncora
{
    internal sealed class SettingsForm : Form
    {
        public Settings Result { get; }
        /// <summary>Meldet jede Reglerbewegung in Prozent für die Vorschau am Dock.</summary>
        public event Action<int> TransparencyChanged;
        /// <summary>Meldet das gewählte Design für die Vorschau.</summary>
        public event Action<DockDesign> DesignChanged;
        private readonly List<Action> _apply = new List<Action>();
        private readonly CheckBox _autostart = new CheckBox { Text = L.T("StartWithWindows"), AutoSize = true };

        private sealed class Choice
        {
            public object Value; public string Text;
            public override string ToString() { return Text; }
        }

        private readonly DockConfig _config;

        public SettingsForm(Settings settings, DockConfig config = null)
        {
            _config = config;
            Result = settings;
            Dialogs.Setup(this, L.T("SettingsTitle"));
            SuspendLayout();
            // Seitennavigation wie in den Windows-11-Einstellungen; TabControl kennt keinen Dunkelmodus.
            var nav = new FlowLayoutPanel { Location = new Point(10, 12), Size = new Size(124, 390), FlowDirection = FlowDirection.TopDown };
            Controls.Add(nav);
            AddPage(nav, L.T("PageLook"), FillLook);
            AddPage(nav, L.T("PageLayout"), FillShape);
            AddPage(nav, L.T("PageControl"), FillControl);
            if (_config != null) AddPage(nav, L.T("PageMonitors"), FillMonitors);
            AddPage(nav, L.T("PageAnimation"), FillAnimation);
            AddPage(nav, L.T("PageExtras"), FillExtras);
            if (Weather.Allowed || Agenda.Allowed) AddPage(nav, L.T("PageAgenda"), FillAgenda);
            AddPage(nav, L.T("PageShortcuts"), FillShortcuts);
            Controls.Add(_managed);
            Controls.Add(Dialogs.OkCancel(this));
            _managed.BringToFront();
            ClientSize = new Size(650, 525);
            ThemedControls.Apply(this);
            ShowPage(0);
            ResumeLayout(true);
        }

        private readonly List<Panel> _pages = new List<Panel>();
        private readonly List<Button> _nav = new List<Button>();

        private void AddPage(Control nav, string title, Action<TableLayoutPanel> fill)
        {
            var page = new Panel { Location = new Point(144, 10), Size = new Size(496, 456), AutoScroll = true, Visible = false };
            TableLayoutPanel table = Dialogs.Table(2);
            table.Dock = DockStyle.Top;
            fill(table);
            page.Controls.Add(table);
            Controls.Add(page);
            int index = _pages.Count;
            _pages.Add(page);
            var button = new Button { Text = title, Size = new Size(118, 32), TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 0, 0, 4) };
            button.Click += (s, e) => ShowPage(index);
            _nav.Add(button);
            nav.Controls.Add(button);
        }

        public void Open(string page) { int i = _nav.FindIndex(b => b.Text == page); if (i >= 0) ShowPage(i); }

        private void ShowPage(int index)
        {
            Palette p = ThemedControls.Current;
            for (int i = 0; i < _pages.Count; i++)
            {
                _pages[i].Visible = i == index;
                if (p.HighContrast) continue;
                _nav[i].BackColor = i == index ? p.Accent : p.Back;
                _nav[i].ForeColor = i == index ? p.OnAccent : p.Text;
                _nav[i].FlatAppearance.BorderColor = i == index ? p.Accent : p.Back;
            }
        }

        private void FillShape(TableLayoutPanel t)
        {
            Combo(t, L.T("Shape"), Result.Shape, v => Result.Shape = (DockShape)v,
                new[] { new Choice { Value = DockShape.Circle, Text = L.T("ShapeCircle") }, new Choice { Value = DockShape.Ellipse, Text = L.T("ShapeEllipse") }, new Choice { Value = DockShape.Spiral, Text = L.T("ShapeSpiral") } });
            Number(t, L.T("IconSize"), Result.IconSize, 24, 160, v => Result.IconSize = v);
            Number(t, L.T("InnerRadius"), Result.InnerRadius, 60, 500, v => Result.InnerRadius = v);
            Number(t, L.T("IconSpacing"), Result.IconSpacing, 0, 100, v => Result.IconSpacing = v);
            Number(t, L.T("RingSpacing"), Result.RingSpacing, 0, 100, v => Result.RingSpacing = v);
            Number(t, L.T("OvalWidth"), Result.EllipsePercent, 105, 300, v => Result.EllipsePercent = v);
            Check(t, L.T("CounterRotate"), Result.CounterRotate, v => Result.CounterRotate = v);
        }

        private void FillLook(TableLayoutPanel t)
        {
            var languages = new List<Choice> { new Choice { Value = "", Text = L.T("LanguageSystem") } };
            languages.AddRange(L.Languages.Select(l => new Choice { Value = l.Key, Text = l.Value }));
            Combo(t, L.T("Language"), Result.Language, v => Result.Language = (string)v, languages.ToArray());
            ComboBox design = Combo(t, L.T("Design"), Result.Design, v => Result.Design = (DockDesign)v,
                Enum.GetValues(typeof(DockDesign)).Cast<DockDesign>().Select(d => new Choice { Value = d, Text = Designs.Name(d) }).ToArray());
            Combo(t, L.T("Colors"), Result.Theme, v => Result.Theme = (ThemeMode)v,
                new[] { new Choice { Value = ThemeMode.System, Text = L.T("LanguageSystem") }, new Choice { Value = ThemeMode.Dark, Text = L.T("ThemeDark") },
                new Choice { Value = ThemeMode.Light, Text = L.T("ThemeLight") }, new Choice { Value = ThemeMode.Custom, Text = L.T("ThemeCustom") } });
            ColorRow(t, "   " + L.T("CustomBackground"), Result.BackColorRgb, v => Result.BackColorRgb = v);
            ColorRow(t, "   " + L.T("CustomAccent"), Result.AccentColorRgb, v => Result.AccentColorRgb = v);
            var slider = new TrackBar { Minimum = 0, Maximum = 100, TickStyle = TickStyle.None, SmallChange = 1, LargeChange = 10, Value = 100 - Result.BackOpacity, Width = 190, AutoSize = false, Height = 28, Margin = new Padding(0, 4, 0, 0) };
            var percent = new Label { AutoSize = true, Text = slider.Value + " %", Margin = new Padding(4, 7, 0, 0) };
            slider.ValueChanged += (s, e) => { percent.Text = slider.Value + " %"; TransparencyChanged?.Invoke(slider.Value); };
            var transparency = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            transparency.Controls.Add(slider); transparency.Controls.Add(percent);
            if (Allow("BackOpacity", slider)) Row(t, L.T("Transparency"), transparency);
            _apply.Add(() => Result.BackOpacity = 100 - slider.Value);
            design.SelectedIndexChanged += (s, e) =>
            {
                var chosen = (DockDesign)((Choice)design.SelectedItem).Value;
                DesignChanged?.Invoke(chosen);
                slider.Value = Designs.Transparency(chosen); // dazu passender Vorschlag, bleibt verstellbar
            };

            var image = new TextBox { Text = Result.BackgroundImage, Width = 170 };
            var browse = new Button { Text = "…", Width = 34, Height = image.PreferredSize.Height + 2 };
            browse.Click += (s, e) =>
            {
                using (var dialog = new OpenFileDialog { Filter = L.T("FilterImages") + "|*.png;*.jpg;*.jpeg;*.bmp;*.gif" })
                    if (dialog.ShowDialog(this) == DialogResult.OK) image.Text = dialog.FileName;
            };
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            row.Controls.Add(image); row.Controls.Add(browse);
            if (Allow("BackgroundImage", image, browse)) Row(t, L.T("BackgroundImage"), row);
            _apply.Add(() => Result.BackgroundImage = image.Text.Trim().Trim('"').Length == 0 ? null : image.Text.Trim().Trim('"'));

            Combo(t, L.T("Labels"), Result.Labels, v => Result.Labels = (LabelMode)v,
                new[] { new Choice { Value = LabelMode.Hover, Text = L.T("LabelsHover") }, new Choice { Value = LabelMode.Always, Text = L.T("Always") }, new Choice { Value = LabelMode.Never, Text = L.T("Never") } });
            Combo(t, L.T("SystemIconStyle"), Result.SystemIcons, v => Result.SystemIcons = (SystemIconStyle)v,
                new[] { new Choice { Value = SystemIconStyle.Auto, Text = L.T("LanguageSystem") }, new Choice { Value = SystemIconStyle.Windows11, Text = "Windows 11" }, new Choice { Value = SystemIconStyle.Windows10, Text = "Windows 10" },
                new Choice { Value = SystemIconStyle.Windows8, Text = "Windows 8" }, new Choice { Value = SystemIconStyle.Windows7, Text = "Windows 7" } });
            Check(t, L.T("CheckContrast"), Result.CheckContrast, v => Result.CheckContrast = v);
        }

        private void FillControl(TableLayoutPanel t)
        {
            Combo(t, L.T("Layer"), Result.Layer, v => Result.Layer = (DockLayer)v,
                new[] { new Choice { Value = DockLayer.Front, Text = L.T("LayerFront") }, new Choice { Value = DockLayer.Desktop, Text = L.T("LayerDesktop") } });
            Combo(t, L.T("OpenAt"), Result.OpenAt, v => Result.OpenAt = (OpenPosition)v,
                new[] { new Choice { Value = OpenPosition.Last, Text = L.T("OpenAtLast") }, new Choice { Value = OpenPosition.Mouse, Text = L.T("OpenAtMouse") }, new Choice { Value = OpenPosition.Center, Text = L.T("OpenAtCenter") } });
            Combo(t, L.T("MiddleButton"), Result.MiddleMouse, v => Result.MiddleMouse = (MiddleMouseMode)v,
                new[] { new Choice { Value = MiddleMouseMode.Off, Text = L.T("DoNotUse") }, new Choice { Value = MiddleMouseMode.Plain, Text = L.T("OpensDock") }, new Choice { Value = MiddleMouseMode.WithCtrl, Text = L.T("CtrlOpensDock") }, new Choice { Value = MiddleMouseMode.Gesture, Text = L.T("MiddleGesture") } });
            Combo(t, L.T("ScreenEdge"), Result.Edge, v => Result.Edge = (EdgeMode)v,
                new[] { new Choice { Value = EdgeMode.Off, Text = L.T("DoNotUse") }, new Choice { Value = EdgeMode.Left, Text = L.T("EdgeLeft") }, new Choice { Value = EdgeMode.Right, Text = L.T("EdgeRight") },
                new Choice { Value = EdgeMode.Top, Text = L.T("EdgeTop") }, new Choice { Value = EdgeMode.Bottom, Text = L.T("EdgeBottom") }, new Choice { Value = EdgeMode.Any, Text = L.T("EdgeAny") } });
            Check(t, L.T("SwitchToWindow"), Result.SwitchToWindow, v => Result.SwitchToWindow = v);
            Check(t, L.T("HideInFullscreen"), Result.HideInFullscreen, v => Result.HideInFullscreen = v);
            Check(t, L.T("HideAfterLaunch"), Result.HideAfterLaunch, v => Result.HideAfterLaunch = v);
            Check(t, L.T("HideOnClickOutside"), Result.HideOnFocusLoss, v => Result.HideOnFocusLoss = v);
            Check(t, L.T("KeepOnScreen"), Result.KeepOnScreen, v => Result.KeepOnScreen = v);
            _autostart.Checked = Autostart.Enabled;
            if (Allow("Autostart", _autostart)) Wide(t, _autostart);
            Check(t, L.T("ShowAtStartup"), Result.ShowAtStartup, v => Result.ShowAtStartup = v);
            Check(t, L.T("ShowTips"), Result.ShowTips, v => Result.ShowTips = v);
            if (!Policy.Current.IsOff(Policy.Updates)) Check(t, L.T("UpdateCheck"), LocalState.Current.CheckUpdates == true, v => { LocalState.Current.CheckUpdates = v; LocalState.Current.Save(); });
            if (!Policy.Current.IsOff(Policy.Currency)) Check(t, L.T("RatesCheck"), LocalState.Current.CurrencyRates == true, v => { if (v || LocalState.Current.CurrencyRates != null) { LocalState.Current.CurrencyRates = v; LocalState.Current.Save(); } });
        }

        /// <summary>Welches Dock auf welchem Monitor liegt. Gilt nur für diesen PC und wird erst mit OK übernommen.</summary>
        private void FillMonitors(TableLayoutPanel t)
        {
            LocalState local = LocalState.Current;
            var modes = new[] { new Choice { Value = MonitorMode.One, Text = L.T("MonitorsOne") }, new Choice { Value = MonitorMode.All, Text = L.T("MonitorsAll") }, new Choice { Value = MonitorMode.Chosen, Text = L.T("MonitorsChosen") } };
            ComboBox mode = Combo(t, L.T("MonitorsMode"), local.Monitors, v => local.Monitors = (MonitorMode)v, modes);
            mode.Width = 230;
            var docks = new List<Choice> { new Choice { Value = "*", Text = L.T("MonitorAuto") } };
            docks.AddRange(_config.DockIds().Select(id => new Choice { Value = id, Text = _config.NameOf(id) }));
            var rows = new List<(CheckBox On, ComboBox Dock)>();
            foreach (Screen screen in WindowPlacer.Screens())
            {
                string key = Monitors.KeyOf(screen);
                MonitorDock slot = local.MonitorDocks.Find(m => m.Key == key);
                var on = new CheckBox { Text = Monitors.Describe(screen), AutoSize = true, Checked = slot != null ? slot.On : screen.Primary, Margin = new Padding(3, 5, 6, 3) };
                var dock = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170, AccessibleName = Monitors.Describe(screen) };
                dock.Items.AddRange(docks.ToArray());
                dock.SelectedIndex = Math.Max(0, docks.FindIndex(d => (string)d.Value == (slot?.Dock ?? "*")));
                t.Controls.Add(on, 0, t.RowCount); t.Controls.Add(dock, 1, t.RowCount); t.RowCount++;
                rows.Add((on, dock));
                on.Tag = on.Checked; // die eigene Auswahl, auch solange "auf jedem Monitor" alle ankreuzt
                _apply.Add(() =>
                {
                    MonitorDock m = Monitors.SlotOf(key);
                    m.On = (bool)on.Tag;
                    string id = (string)((Choice)dock.SelectedItem).Value;
                    m.Dock = id == "*" ? null : id;
                });
            }
            Wide(t, new Label { Text = L.T("MonitorsHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(440, 0), Margin = new Padding(3, 4, 3, 8) });
            Check(t, L.T("OpenHere"), Result.OpenHere, v => Result.OpenHere = v);
            Check(t, L.T("RunningHere"), Result.RunningHere, v => Result.RunningHere = v);
            void Update2()
            {
                var now = (MonitorMode)((Choice)mode.SelectedItem).Value;
                foreach ((CheckBox on, ComboBox dock) in rows) 
                {
                    on.Enabled = now != MonitorMode.One;
                    on.AutoCheck = now == MonitorMode.Chosen;
                    on.Checked = now == MonitorMode.All || (bool)on.Tag;
                    dock.Enabled = now != MonitorMode.One && on.Checked;
                }
            }
            mode.SelectedIndexChanged += (s, e) => Update2();
            foreach ((CheckBox on, ComboBox dock) in rows) on.Click += (s, e) => { if (on.AutoCheck) { on.Tag = on.Checked; Update2(); } };
            Update2();
            _apply.Add(local.Save);
        }

        private void FillAnimation(TableLayoutPanel t)
        {
            Check(t, L.T("Animations"), Result.Animations, v => Result.Animations = v);
            Combo(t, L.T("Opening"), Result.Opening, v => Result.Opening = (OpenStyle)v,
                new[] { new Choice { Value = OpenStyle.Grow, Text = L.T("OpeningGrow") }, new Choice { Value = OpenStyle.Fan, Text = L.T("OpeningFan") }, new Choice { Value = OpenStyle.Design, Text = L.T("OpeningDesign") } });
            Combo(t, L.T("AnimationLevel"), Result.AnimationLevel, v => Result.AnimationLevel = (AnimationLevel)v,
                new[] { new Choice { Value = AnimationLevel.Subtle, Text = L.T("LevelSubtle") }, new Choice { Value = AnimationLevel.Normal, Text = L.T("LevelNormal") }, new Choice { Value = AnimationLevel.Lively, Text = L.T("LevelLively") } });
            Check(t, L.T("AnimateTurn"), Result.AnimateTurn, v => Result.AnimateTurn = v);
            Combo(t, L.T("HoverStyle"), Result.HoverShrinks ? 1 : Result.AnimateHover ? 0 : 2, v => { Result.HoverShrinks = (int)v == 1; Result.AnimateHover = (int)v != 2; },
                new[] { new Choice { Value = 0, Text = L.T("HoverGrow") }, new Choice { Value = 1, Text = L.T("HoverShrink") }, new Choice { Value = 2, Text = L.T("HoverNone") } });
            Check(t, L.T("AnimateRoom"), Result.AnimateRoom, v => Result.AnimateRoom = v);
            Check(t, L.T("AnimateGlow"), Result.AnimateGlow, v => Result.AnimateGlow = v);
        }

        /// <summary>Ort und Kalender gelten nur für diesen PC und werden wie alles andere erst mit OK übernommen.</summary>
        private void FillAgenda(TableLayoutPanel t)
        {
            void Head(string text) => Wide(t, new Label { Text = text, AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold), Margin = new Padding(3, t.RowCount == 0 ? 2 : 14, 3, 2) });
            void Hint(string text) => Wide(t, new Label { Text = text, AutoSize = true, Tag = "hinweis", MaximumSize = new Size(440, 0), Margin = new Padding(3, 0, 3, 4) });
            LocalState local = LocalState.Current;
            if (Weather.Allowed)
            {
                Head(L.T("HelperWeather"));
                WeatherPlace place = local.Place; bool auto = local.WeatherAuto;
                var on = new CheckBox { Text = L.T("WeatherOn"), AutoSize = true, Checked = local.WeatherOn == true, Margin = new Padding(3, 3, 3, 1) };
                var choose = new Button { AutoSize = true, MinimumSize = new Size(190, 28), UseMnemonic = false };
                void Label2() => choose.Text = auto ? L.T("PlaceWindows") : place?.Name ?? L.T("PlaceChoose");
                Label2();
                void Pick()
                {
                    using (var form = new PlaceForm())
                    {
                        if (form.ShowDialog(this) != DialogResult.OK) return;
                        auto = form.UseWindows;
                        if (!auto) place = form.Chosen;
                        on.Checked = true;
                        Label2();
                    }
                }
                choose.Click += (s, e) => Pick();
                Wide(t, on);
                Hint(L.T("WeatherConsent"));
                Row(t, L.T("WeatherPlace"), choose);
                Check(t, L.T("HubWeather"), Result.HubWeather, v => Result.HubWeather = v);
                _apply.Add(() =>
                {
                    bool moved = auto != local.WeatherAuto || place?.Name != local.Place?.Name, turned = (local.WeatherOn == true) != on.Checked;
                    if (!moved && !turned) return;
                    local.WeatherOn = on.Checked ? true : local.WeatherOn == null ? (bool?)null : false;
                    local.WeatherAuto = auto; local.Place = place; local.WeatherModified = null;
                    local.Save();
                    Weather.Reset();
                    _ = Weather.Refresh();
                });
            }
            if (Agenda.Allowed)
            {
                Head(L.T("HelperCalendar"));
                Hint(L.T("CalendarHint"));
                List<CalendarSource> sources = local.Calendars.Select(c => c.Copy()).ToList();
                var lists = new List<TaskList>();
                bool changed = false;
                var list = new ListBox { Width = 430, Height = 74, IntegralHeight = false };
                void Fill() { list.Items.Clear(); foreach (CalendarSource c in sources) list.Items.Add(c.Name + (c.Problem == null ? "" : "  –  " + c.Problem)); }
                Fill();
                Wide(t, list);
                var row = new FlowLayoutPanel { AutoSize = true, WrapContents = true, MaximumSize = new Size(440, 0), Margin = Padding.Empty };
                Button Small(string text, Action click) { var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(100, 28), Margin = new Padding(3, 3, 3, 3) }; b.Click += (s, e) => click(); row.Controls.Add(b); return b; }
                Small(L.T("CalendarAddLink"), () => { using (var form = new CalendarLinkForm()) if (form.ShowDialog(this) == DialogResult.OK) { sources.Add(form.Source); changed = true; Fill(); } });
                Small(L.T("CalendarAddDav"), () => { using (var form = new DavForm()) if (form.ShowDialog(this) == DialogResult.OK) { DavForm.Merge(sources, form.Calendars); DavForm.Merge(lists, form.TaskLists); changed = true; Fill(); } });
                Small(L.T("CalendarAddOutlook"), () => { if (sources.Any(c => c.Kind == CalendarKind.Outlook)) return; sources.Add(new CalendarSource { Kind = CalendarKind.Outlook, Name = "Outlook" }); changed = true; Fill(); }).Enabled = OutlookCalendar.Installed;
                Small(L.T("Remove"), () => { if (list.SelectedIndex < 0) return; sources.RemoveAt(list.SelectedIndex); changed = true; Fill(); });
                Wide(t, row);
                Combo(t, L.T("CalendarDays"), Result.CalendarDays, v => Result.CalendarDays = (int)v, new[] { new Choice { Value = 1, Text = L.T("DaysToday") }, new Choice { Value = 2, Text = L.T("DaysTomorrow") }, new Choice { Value = 7, Text = L.T("DaysWeek") } });
                Combo(t, L.T("ReminderMinutes"), Result.ReminderMinutes, v => Result.ReminderMinutes = (int)v, new[] { 0, 1, 5, 10, 15, 30 }.Select(m => new Choice { Value = m, Text = m == 0 ? L.T("Never") : L.T("MinutesBefore", m) }).ToArray());
                Check(t, L.T("HubEvent"), Result.HubEvent, v => Result.HubEvent = v);
                _apply.Add(() => { if (!changed) return; local.Calendars = sources; if (TaskStore.Allowed) DavForm.Merge(local.TaskLists, lists); local.Save(); _ = Agenda.Refresh(true); if (lists.Count > 0) _ = TaskStore.Tick(true); });
            }
            Combo(t, L.T("AgendaRing"), Result.AgendaRing, v => Result.AgendaRing = (bool)v, new[] { new Choice { Value = true, Text = L.T("AgendaAsRing") }, new Choice { Value = false, Text = L.T("AgendaAsWindow") } });
        }

        private void FillExtras(TableLayoutPanel t)
        {
            void Head(string text) => Wide(t, new Label { Text = text, AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold), Margin = new Padding(3, t.RowCount == 0 ? 2 : 14, 3, 2) });
            Head(L.T("ExtrasItems"));
            Check(t, L.T("ShowRunning"), Result.ShowRunning, v => Result.ShowRunning = v);
            Check(t, L.T("BadgeWindows"), Result.BadgeWindows, v => Result.BadgeWindows = v);
            Check(t, L.T("BadgeUnread"), Result.BadgeUnread, v => Result.BadgeUnread = v);
            Check(t, L.T("BadgeAttention"), Result.BadgeAttention, v => Result.BadgeAttention = v);
            Check(t, L.T("ShowPreviews"), Result.ShowPreviews, v => Result.ShowPreviews = v);
            Head(L.T("ExtrasHub"));
            Check(t, L.T("HubClock"), Result.HubClock, v => Result.HubClock = v);
            Check(t, L.T("HubDate"), Result.HubDate, v => Result.HubDate = v);
            Check(t, L.T("HubBattery"), Result.HubBattery, v => Result.HubBattery = v);
            Check(t, L.T("HubNetwork"), Result.HubNetwork, v => Result.HubNetwork = v);
            Check(t, L.T("HubMedia"), Result.HubMedia, v => Result.HubMedia = v);
            Check(t, L.T("HubVolume"), Result.HubVolume, v => Result.HubVolume = v);
            Head(L.T("ExtrasInput"));
            Check(t, L.T("Gamepad"), Result.Gamepad, v => Result.Gamepad = v);
            Wide(t, new Label { Text = L.T("GamepadHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(440, 0), Margin = new Padding(20, 0, 3, 3) });
        }

        private readonly Dictionary<DockAction, ShortcutBox> _shortcuts = new Dictionary<DockAction, ShortcutBox>();

        private void FillShortcuts(TableLayoutPanel t)
        {
            var map = new ShortcutMap(Result.Shortcuts);
            foreach (DockAction action in ShortcutMap.Actions)
            {
                var box = new ShortcutBox(ShortcutMap.Global(action)) { Width = 190, Margin = new Padding(3, 3, 3, 1) };
                box.SetShortcut(map[action]);
                _shortcuts[action] = box;
                var clear = new Button { Text = "✕", Width = 30, Height = box.PreferredSize.Height + 2, Margin = new Padding(0, 2, 0, 0), TabStop = false };
                clear.Click += (s, e) => box.SetShortcut(default(Shortcut));
                var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
                row.Controls.Add(box); row.Controls.Add(clear);
                Row(t, ShortcutMap.Name(action), row);
            }
            var reset = new Button { Text = L.T("ShortcutsReset"), AutoSize = true, MinimumSize = new Size(190, 26), Margin = new Padding(3, 6, 0, 0) };
            reset.Click += (s, e) => { foreach (DockAction action in ShortcutMap.Actions) _shortcuts[action].SetShortcut(ShortcutMap.Default(action)); };
            Row(t, "", reset);
        }

        /// <summary>Prüft die Belegung; null = in Ordnung.</summary>
        private string CheckShortcuts()
        {
            foreach (KeyValuePair<DockAction, ShortcutBox> a in _shortcuts)
            {
                Shortcut value = a.Value.GetShortcut();
                if (value.IsEmpty) continue;
                bool functionKey = value.Key >= Keys.F1 && value.Key <= Keys.F24;
                if (ShortcutMap.Global(a.Key))
                {
                    // Ohne Zusatztaste ließe sich diese Taste sonst nirgends mehr tippen.
                    if (!value.HasModifier && !functionKey) return L.T("HotkeyNeedsModifier");
                    if ((value.Keys & Keys.Modifiers) == Keys.Shift && !value.Win && value.TypesText) return L.T("HotkeyNeedsModifier");
                    continue;
                }
                if (value.TypesText) return L.T("ShortcutTypesText", value, ShortcutMap.Name(a.Key));
                foreach (KeyValuePair<DockAction, ShortcutBox> b in _shortcuts)
                    if (b.Key > a.Key && b.Value.GetShortcut().Equals(value))
                        return L.T("ShortcutTwice", value, ShortcutMap.Name(a.Key), ShortcutMap.Name(b.Key));
            }
            return null;
        }


        /// <summary>Name der Einstellung aus dem Ausdruck im Aufruf, etwa "Result.Shape" oder "LocalState.Current.CheckUpdates == true".</summary>
        private static string NameIn(string expression) { return expression.Split(' ')[0].Split('.').Last(); }

        /// <summary>Von der Organisation gesperrt: grau oder, wenn so vorgegeben, gar nicht vorhanden (dann false).</summary>
        private bool Allow(string expression, params Control[] input)
        {
            if (!Policy.Current.IsLocked(NameIn(expression))) return true;
            _managed.Visible = true;
            foreach (Control c in input) c.Enabled = false;
            return !Policy.Current.HideLocked;
        }

        private readonly Label _managed = new Label { Text = L.T("Managed"), AutoSize = true, Tag = "hinweis", Visible = false, Location = new Point(14, 492) };

        private static void Row(TableLayoutPanel t, string caption, Control input)
        {
            t.Controls.Add(Dialogs.Caption(caption), 0, t.RowCount);
            t.Controls.Add(input, 1, t.RowCount);
            t.RowCount++;
        }

        private static void Wide(TableLayoutPanel t, Control c)
        {
            t.Controls.Add(c, 0, t.RowCount);
            t.SetColumnSpan(c, 2);
            t.RowCount++;
        }

        private void Number(TableLayoutPanel t, string caption, int value, int min, int max, Action<int> set, [CallerArgumentExpression("value")] string name = "")
        {
            var box = new NumericUpDown { Minimum = min, Maximum = max, Value = Math.Max(min, Math.Min(max, value)), Width = 80 };
            if (Allow(name, box)) Row(t, caption, box);
            _apply.Add(() => set((int)box.Value));
        }

        private void Check(TableLayoutPanel t, string caption, bool value, Action<bool> set, [CallerArgumentExpression("value")] string name = "")
        {
            var box = new CheckBox { Text = caption, Checked = value, AutoSize = true };
            if (Allow(name, box)) Wide(t, box);
            _apply.Add(() => set(box.Checked));
        }

        private ComboBox Combo(TableLayoutPanel t, string caption, object value, Action<object> set, Choice[] choices, [CallerArgumentExpression("value")] string name = "")
        {
            var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
            box.Items.AddRange(choices);
            box.SelectedIndex = Math.Max(0, Array.FindIndex(choices, c => c.Value.Equals(value)));
            if (Allow(name, box)) Row(t, caption, box);
            _apply.Add(() => set(((Choice)box.SelectedItem).Value));
            return box;
        }

        private void ColorRow(TableLayoutPanel t, string caption, int rgb, Action<int> set, [CallerArgumentExpression("rgb")] string name = "")
        {
            var button = new Button { Tag = "farbe", Width = 80, Height = 26, BackColor = Color.FromArgb(255, Color.FromArgb(rgb)), FlatStyle = FlatStyle.Flat };
            button.Click += (s, e) =>
            {
                using (var dialog = new ColorDialog { Color = button.BackColor, FullOpen = true })
                    if (dialog.ShowDialog(this) == DialogResult.OK) button.BackColor = dialog.Color;
            };
            if (Allow(name, button)) Row(t, caption, button);
            _apply.Add(() => set(button.BackColor.ToArgb() & 0xFFFFFF));
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            foreach (Action apply in _apply) apply();
            string problem = CheckShortcuts();
            if (problem != null)
            {
                Dialogs.Error(this, problem);
                e.Cancel = true;
                return;
            }
            var map = new ShortcutMap(null);
            foreach (KeyValuePair<DockAction, ShortcutBox> a in _shortcuts) map[a.Key] = a.Value.GetShortcut();
            Result.Shortcuts = map.ToBindings();
            try { if (_autostart.Checked != Autostart.Enabled) Autostart.Enabled = _autostart.Checked; }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.Security.SecurityException || ex is System.IO.IOException)
            {
                Dialogs.Error(this, L.T("AutostartFailed") + "\n" + ex.Message);
            }
        }
    }
}
