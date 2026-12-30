using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace GirAncora
{
    internal sealed partial class SettingsForm : Form
    {
        public Settings Result { get; }
        /// <summary>Meldet jede Reglerbewegung in Prozent für die Vorschau am Dock.</summary>
        public event Action<int> TransparencyChanged;
        /// <summary>Meldet das gewählte Design für die Vorschau.</summary>
        public event Action<DockDesign> DesignChanged;
        private readonly List<Action> _apply = new List<Action>();
        private readonly CheckBox _autostart = new Toggle { Text = L.T("StartWithWindows"), AutoSize = true };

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
            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4, 14, 14, 14) };
            _body = body;
            var nav = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 196, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12, 14, 8, 8) };
            nav.Controls.Add(_find);
            Controls.Add(body);
            Controls.Add(nav);
            PrepareEntryMenu();
            AddOverview(nav);
            AddPage(nav, L.T("PageLook"), FillLook, Features.On(Features.Mood) ? (L.T("PageMood"), FillMood) : default);
            AddPage(nav, L.T("PageLayout"), FillShape, _config != null ? (L.T("PageMonitors"), FillMonitors) : default);
            AddPage(nav, L.T("PageAnimation"), FillAnimation);
            AddPage(nav, L.T("PageControl"), FillControl, (L.T("PageShortcuts"), FillShortcuts));
            AddPage(nav, L.T("PageFeatures"), FillFeatures, (L.T("PageExtras"), FillExtras));
            if (Features.On(Features.Drives)) AddPage(nav, L.T("Drives"), FillDrives);
            if (Weather.Allowed || Agenda.Allowed) AddPage(nav, L.T("PageAgenda"), FillAgenda, (L.T("PageReminders"), FillReminders));
            else AddPage(nav, L.T("PageReminders"), FillReminders);
            if (Features.On(Features.Focus) || Features.On(Features.Monitors)) AddPage(nav, L.T("PageFocus"), FillFocus);
            FlowLayoutPanel foot = Dialogs.OkCancel(this);
            foot.Controls.Add(PreviewButton());
            foot.Controls.Add(_managed);
            Controls.Add(foot);
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            ClientSize = new Size(880, Math.Min(620, area.Height * 96 / DeviceDpi - 110));
            ThemedControls.Apply(this);
            ShowPage(1);
            ResumeLayout(true);
            ActiveControl = _nav[1];
            _find.TextChanged += (s, e) => Find(false);
        }

        // ------------------------------------------------------------------ Suchen

        private readonly TextBox _find = new TextBox { Width = 160, Margin = new Padding(0, 0, 0, 8), PlaceholderText = L.T("SettingsFind") };
        private readonly List<KeyValuePair<Control, Color>> _marked = new List<KeyValuePair<Control, Color>>();
        private int _match;

        private static IEnumerable<Control> Below(Control c) { return c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Below(x))); }

        /// <summary>Markiert passende Zeilen auf allen Seiten und springt zur ersten, mit Enter zur nächsten.</summary>
        private void Find(bool next)
        {
            foreach (KeyValuePair<Control, Color> m in _marked) m.Key.ForeColor = m.Value;
            _marked.Clear();
            string text = _find.Text.Trim();
            if (text.Length < 2) return;
            var hits = new List<KeyValuePair<int, Control>>();
            for (int i = 1; i < _pages.Count; i++) // die Übersicht wiederholt nur
                foreach (Control c in Below(_pages[i]).Where(c => c is Label || c is CheckBox || c is Button || c is ComboBox))
                    if (SearchRank.Of(c.Text, null, text) >= 0 || c is ComboBox box && box.Items.Cast<object>().Any(o => SearchRank.Of(o.ToString(), null, text) >= 0)) hits.Add(new KeyValuePair<int, Control>(i, c));
            if (hits.Count == 0) return;
            _match = next ? (_match + 1) % hits.Count : 0;
            foreach (KeyValuePair<int, Control> h in hits) { _marked.Add(new KeyValuePair<Control, Color>(h.Value, h.Value.ForeColor)); if (!ThemedControls.Current.HighContrast) h.Value.ForeColor = ThemedControls.Current.Accent; }
            ShowPage(hits[_match].Key);
            if (!hits[_match].Value.Visible && _unfold.TryGetValue(_pages[hits[_match].Key], out Action unfold)) unfold();
            _pages[hits[_match].Key].ScrollControlIntoView(hits[_match].Value);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_find.Focused && keyData == Keys.Return) { Find(true); return true; }
            if (_find.Focused && keyData == Keys.Escape && _find.TextLength > 0) { _find.Clear(); return true; }
            if (keyData == (Keys.Control | Keys.F)) { _find.Focus(); _find.SelectAll(); return true; }
            if (keyData == Keys.F1) { int page = _pages.FindIndex(p => p.Visible); ManualForm.Open(page < 1 ? null : _nav[page].Text); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private readonly Panel _body;
        private readonly List<Panel> _pages = new List<Panel>();
        private readonly List<Button> _nav = new List<Button>();

        /// <summary>more: ein zweiter Abschnitt mit eigener Überschrift auf derselben Seite.</summary>
        private void AddPage(Control nav, string title, Action<TableLayoutPanel> fill, (string Title, Action<TableLayoutPanel> Fill) more = default)
        {
            var page = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Visible = false };
            int index = _pages.Count;
            var parts = new List<Control>();
            void Part(Action<TableLayoutPanel> put)
            {
                TableLayoutPanel table = Dialogs.Table(2);
                table.Dock = DockStyle.Top;
                put(table);
                Modern.Rows(table);
                FinishTable(page, table);
                parts.Add(table);
            }
            Part(fill);
            if (more.Fill != null)
            {
                Label head = new Label { Text = more.Title, Dock = DockStyle.Top, AutoSize = true, Font = new Font(Font.FontFamily, Font.SizeInPoints * 1.25f, FontStyle.Bold), Padding = new Padding(4, 18, 0, 8) };
                parts.Add(head);
                _sections[more.Title] = (index, head);
                Part(more.Fill);
            }
            FinishPage(page);
            for (int i = parts.Count - 1; i >= 0; i--) page.Controls.Add(parts[i]); // das zuletzt Hinzugefügte liegt oben
            _body.Controls.Add(page);
            _pages.Add(page);
            AddNav(nav, title, index);
        }

        private void AddNav(Control nav, string title, int index)
        {
            var button = new Button { Text = title, Size = new Size(172, 36), TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 0, 0, 3), Tag = Modern.Nav };
            button.Click += (s, e) => ShowPage(index);
            _nav.Add(button);
            nav.Controls.Add(button);
        }

        /// <summary>Seite oder Abschnitt, auch als "Aussehen > Stimmung".</summary>
        public void Open(string page)
        {
            page = page.Split('>').Last().Trim();
            int i = _nav.FindIndex(b => b.Text == page);
            if (i >= 0) { ShowPage(i); return; }
            if (!_sections.TryGetValue(page, out (int Page, Control At) section)) return;
            ShowPage(section.Page);
            void Scroll() { Panel p = _pages[section.Page]; p.AutoScrollPosition = new Point(0, section.At.Top - p.AutoScrollPosition.Y); }
            if (Visible) Scroll(); else Shown += (s, e) => Scroll();
        }

        private void ShowPage(int index)
        {
            Palette p = ThemedControls.Current;
            if (index == 0) FillOverview();
            for (int i = 0; i < _pages.Count; i++)
            {
                _pages[i].Visible = i == index;
                _nav[i].Tag = i == index ? Modern.NavOn : Modern.Nav;
                _nav[i].Invalidate();
                if (p == null || p.HighContrast || Modern.On) continue;
                _nav[i].BackColor = i == index ? p.Accent : p.Back;
                _nav[i].ForeColor = i == index ? p.OnAccent : p.Text;
                _nav[i].FlatAppearance.BorderColor = i == index ? p.Accent : p.Back;
            }
        }

        private void FillShape(TableLayoutPanel t)
        {
            Combo(t, L.T("Shape"), Result.Shape, v => Result.Shape = (DockShape)v,
                new[] { new Choice { Value = DockShape.Circle, Text = L.T("ShapeCircle") }, new Choice { Value = DockShape.Ellipse, Text = L.T("ShapeEllipse") }, new Choice { Value = DockShape.Spiral, Text = L.T("ShapeSpiral") },
                new Choice { Value = DockShape.Half, Text = L.T("ShapeHalf") }, new Choice { Value = DockShape.CoverFlow, Text = "Cover Flow" }, new Choice { Value = DockShape.Honeycomb, Text = L.T("ShapeHoneycomb") }, new Choice { Value = DockShape.Square, Text = L.T("ShapeSquare") }, new Choice { Value = DockShape.Quarter, Text = L.T("ShapeQuarter") }, new Choice { Value = DockShape.Bar, Text = L.T("ShapeBar") } });
            Number(t, L.T("IconSize"), Result.IconSize, 24, 160, v => Result.IconSize = v);
            Number(t, L.T("IconSpacing"), Result.IconSpacing, 0, 100, v => Result.IconSpacing = v);
            Advanced(t);
            Number(t, L.T("InnerRadius"), Result.InnerRadius, 60, 500, v => Result.InnerRadius = v);
            Number(t, L.T("RingSpacing"), Result.RingSpacing, 0, 100, v => Result.RingSpacing = v);
            Number(t, L.T("OvalWidth"), Result.EllipsePercent, 105, 300, v => Result.EllipsePercent = v);
            Combo(t, L.T("HalfSide"), Result.HalfSide, v => Result.HalfSide = (DockSide)v,
                new[] { new Choice { Value = DockSide.Up, Text = L.T("SideUp") }, new Choice { Value = DockSide.Down, Text = L.T("SideDown") }, new Choice { Value = DockSide.Left, Text = L.T("SideLeft") }, new Choice { Value = DockSide.Right, Text = L.T("SideRight") } });
            Check(t, L.T("CounterRotate"), Result.CounterRotate, v => Result.CounterRotate = v);
        }

        private void FillLook(TableLayoutPanel t)
        {
            var languages = new List<Choice> { new Choice { Value = "", Text = L.T("LanguageSystem") } };
            languages.AddRange(L.Languages.Select(l => new Choice { Value = l.Key, Text = l.Value }));
            Combo(t, L.T("Language"), Result.Language, v => Result.Language = (string)v, languages.ToArray());
            var design = new DesignBox { Width = 190, SelectedIndex = (int)Result.Design };
            if (Allow("Design", design)) { Label label = Row(t, L.T("Design"), design); if (design.Enabled) { _resets.Add(() => design.SelectedIndex = 0); Register("Result.Design", L.T("Design"), design, label, () => design.Design); } }
            _apply.Add(() => Result.Design = design.Design);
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
            Label clear = Allow("BackOpacity", slider) ? Row(t, L.T("Transparency"), transparency) : null;
            CanReset("Result.BackOpacity", slider, v => slider.Value = 100 - (int)v);
            if (clear != null) Register("Result.BackOpacity", L.T("Transparency"), slider, clear, () => 100 - slider.Value);
            _apply.Add(() => Result.BackOpacity = 100 - slider.Value);
            int kept = slider.Value;
            design.Opening += () => kept = slider.Value;
            design.SelectedIndexChanged += (s, e) =>
            {
                DockDesign chosen = design.Design;
                DesignChanged?.Invoke(chosen);
                slider.Value = design.Restoring ? kept : Designs.Transparency(chosen); // dazu passender Vorschlag, bleibt verstellbar
            };

            Check(t, L.T("PlainWindows"), Result.PlainWindows, v => Result.PlainWindows = v);
            Combo(t, L.T("Labels"), Result.Labels, v => Result.Labels = (LabelMode)v,
                new[] { new Choice { Value = LabelMode.Hover, Text = L.T("LabelsHover") }, new Choice { Value = LabelMode.Always, Text = L.T("Always") }, new Choice { Value = LabelMode.Never, Text = L.T("Never") } });
            Combo(t, L.T("IconPack"), Result.IconPack, v => Result.IconPack = (IconPack)v,
                new[] { new Choice { Value = IconPack.None, Text = L.T("PackNone") }, new Choice { Value = IconPack.Lines, Text = L.T("PackLines") }, new Choice { Value = IconPack.Flat, Text = L.T("PackFlat") }, new Choice { Value = IconPack.System, Text = L.T("PackSystem") },
                new Choice { Value = IconPack.Glass, Text = L.T("PackGlass") }, new Choice { Value = IconPack.Pixel, Text = L.T("PackPixel") } });
            Combo(t, L.T("LiveBack"), Result.LiveBack, v => Result.LiveBack = (LiveBack)v,
                new[] { new Choice { Value = LiveBack.None, Text = L.T("LiveNone") }, new Choice { Value = LiveBack.Gradient, Text = L.T("LiveGradient") }, new Choice { Value = LiveBack.Stars, Text = L.T("LiveStars") },
                new Choice { Value = LiveBack.Waves, Text = L.T("LiveWaves") }, new Choice { Value = LiveBack.NeonGrid, Text = L.T("LiveNeon") }, new Choice { Value = LiveBack.Music, Text = L.T("LiveMusic") }, new Choice { Value = LiveBack.Cover, Text = L.T("LiveCover") } });
            Advanced(t);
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
            CanReset("Result.BackgroundImage", image, v => image.Text = "");
            _apply.Add(() => Result.BackgroundImage = image.Text.Trim().Trim('"').Length == 0 ? null : image.Text.Trim().Trim('"'));

            Combo(t, L.T("SystemIconStyle"), Result.SystemIcons, v => Result.SystemIcons = (SystemIconStyle)v,
                new[] { new Choice { Value = SystemIconStyle.Auto, Text = L.T("LanguageSystem") }, new Choice { Value = SystemIconStyle.Windows11, Text = "Windows 11" }, new Choice { Value = SystemIconStyle.Windows10, Text = "Windows 10" },
                new Choice { Value = SystemIconStyle.Windows8, Text = "Windows 8" }, new Choice { Value = SystemIconStyle.Windows7, Text = "Windows 7" }, new Choice { Value = SystemIconStyle.WindowsXp, Text = "Windows XP" },
                new Choice { Value = SystemIconStyle.Windows2000, Text = "Windows 2000" }, new Choice { Value = SystemIconStyle.Windows95, Text = "Windows 95" }, new Choice { Value = SystemIconStyle.Windows3, Text = "Windows 3.1" }, new Choice { Value = SystemIconStyle.Windows1, Text = "Windows 1.0" },
                new Choice { Value = SystemIconStyle.Phone, Text = "Windows Phone" }, new Choice { Value = SystemIconStyle.LiquidGlass, Text = L.T("DesignLiquid") }, new Choice { Value = SystemIconStyle.Aqua, Text = L.T("DesignAqua") }, new Choice { Value = SystemIconStyle.Platinum, Text = L.T("DesignPlatinum") },
                new Choice { Value = SystemIconStyle.System7, Text = L.T("DesignSystem7") }, new Choice { Value = SystemIconStyle.NextStep, Text = L.T("DesignNextStep") }, new Choice { Value = SystemIconStyle.BeOS, Text = L.T("DesignBeOS") }, new Choice { Value = SystemIconStyle.Os2, Text = L.T("DesignOS2") },
                new Choice { Value = SystemIconStyle.Amiga, Text = L.T("DesignAmiga") }, new Choice { Value = SystemIconStyle.Neon, Text = L.T("DesignSynthwave") },
                new Choice { Value = SystemIconStyle.Brass, Text = L.T("DesignBrass") }, new Choice { Value = SystemIconStyle.Sketch, Text = L.T("DesignPaper") }, new Choice { Value = SystemIconStyle.Phosphor, Text = L.T("DesignTube") }, new Choice { Value = SystemIconStyle.Chalk, Text = L.T("DesignChalkboard") } });
            var export = new Button { Text = L.T("IconExport"), AutoSize = true, MinimumSize = new Size(190, 26) };
            export.Click += (s, e) => ExportIcons(design.Design);
            Row(t, "", export);
            Check(t, L.T("CheckContrast"), Result.CheckContrast, v => Result.CheckContrast = v);
        }

        /// <summary>Gezeichnete Symbole im Stil des angezeigten Designs als PNG und ICO, in einen eigenen Unterordner.</summary>
        private void ExportIcons(DockDesign shown)
        {
            using (var dialog = new FolderBrowserDialog { Description = L.T("IconExport"), UseDescriptionForTitle = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    SystemIconStyle style = SystemIcons.StyleFor(Result, shown);
                    string folder = Path.Combine(dialog.SelectedPath, "GirAncora " + style);
                    Cursor = Cursors.WaitCursor;
                    int count = StyleIcons.Export(folder, style, ThemedControls.Current.Accent);
                    Cursor = Cursors.Default;
                    MessageForm.Tell(this, L.T("IconExportDone", count) + "\n" + folder);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Runtime.InteropServices.ExternalException) { Cursor = Cursors.Default; MessageForm.Tell(this, ex.Message); }
            }
        }

        private void FillControl(TableLayoutPanel t)
        {
            Combo(t, L.T("Layer"), Result.Layer, v => Result.Layer = (DockLayer)v,
                new[] { new Choice { Value = DockLayer.Front, Text = L.T("LayerFront") }, new Choice { Value = DockLayer.Desktop, Text = L.T("LayerDesktop") } });
            Combo(t, L.T("OpenAt"), Result.OpenAt, v => Result.OpenAt = (OpenPosition)v,
                new[] { new Choice { Value = OpenPosition.Last, Text = L.T("OpenAtLast") }, new Choice { Value = OpenPosition.Mouse, Text = L.T("OpenAtMouse") }, new Choice { Value = OpenPosition.Center, Text = L.T("OpenAtCenter") } });
            Combo(t, L.T("ScreenEdge"), Result.Edge, v => Result.Edge = (EdgeMode)v,
                new[] { new Choice { Value = EdgeMode.Off, Text = L.T("DoNotUse") }, new Choice { Value = EdgeMode.Left, Text = L.T("EdgeLeft") }, new Choice { Value = EdgeMode.Right, Text = L.T("EdgeRight") },
                new Choice { Value = EdgeMode.Top, Text = L.T("EdgeTop") }, new Choice { Value = EdgeMode.Bottom, Text = L.T("EdgeBottom") }, new Choice { Value = EdgeMode.Any, Text = L.T("EdgeAny") } });
            Check(t, L.T("SwitchToWindow"), Result.SwitchToWindow, v => Result.SwitchToWindow = v);
            Check(t, L.T("HideInFullscreen"), Result.HideInFullscreen, v => Result.HideInFullscreen = v);
            Check(t, L.T("HideAfterLaunch"), Result.HideAfterLaunch, v => Result.HideAfterLaunch = v);
            Check(t, L.T("HideOnClickOutside"), Result.HideOnFocusLoss, v => Result.HideOnFocusLoss = v);
            _autostart.Checked = Autostart.Enabled;
            if (Allow("Autostart", _autostart)) Wide(t, _autostart);
            Check(t, L.T("ShowAtStartup"), Result.ShowAtStartup, v => Result.ShowAtStartup = v);
            if (!Policy.Current.IsOff(Policy.Updates)) Check(t, L.T("UpdateCheck"), LocalState.Current.CheckUpdates == true, v => { LocalState.Current.CheckUpdates = v; LocalState.Current.Save(); });
            FillTouch(t);
            FillSearch(t);
            Advanced(t);
            FillWebShortcuts(t);
            var menus = new Button { Text = L.T("MenuEdit"), AutoSize = true, MinimumSize = new Size(190, 28) };
            menus.Click += (o, e) => { using (var form = new MenuForm(Result.ItemMenu, Result.DockMenu, false)) if (form.ShowDialog(this) == DialogResult.OK) { Result.ItemMenu = form.ItemMenu; Result.DockMenu = form.DockMenu; } };
            if (Allow("ItemMenu", menus) && Allow("DockMenu", menus)) Row(t, L.T("MenuTitle"), menus);
            Check(t, L.T("HoverFan"), Result.HoverFan, v => Result.HoverFan = v);
            Check(t, L.T("GroupHover"), Result.GroupHover, v => Result.GroupHover = v);
            Check(t, L.T("OpenLinks"), Result.OpenLinks, v => Result.OpenLinks = v);
            Check(t, L.T("LeftHanded"), Result.LeftHanded, v => Result.LeftHanded = v);
            Number(t, L.T("LabelPercent"), Result.LabelPercent, 80, 200, v => Result.LabelPercent = v);
            Check(t, L.T("DockLocked"), Result.DockLocked, v => Result.DockLocked = v);
            Check(t, L.T("FlickLaunch"), Result.FlickLaunch, v => Result.FlickLaunch = v);
            Number(t, L.T("DwellClick"), Result.DwellClick, 0, 50, v => Result.DwellClick = v);
            Combo(t, L.T("MiddleButton"), Result.MiddleMouse, v => Result.MiddleMouse = (MiddleMouseMode)v,
                new[] { new Choice { Value = MiddleMouseMode.Off, Text = L.T("DoNotUse") }, new Choice { Value = MiddleMouseMode.Plain, Text = L.T("OpensDock") }, new Choice { Value = MiddleMouseMode.WithCtrl, Text = L.T("CtrlOpensDock") }, new Choice { Value = MiddleMouseMode.Gesture, Text = L.T("MiddleGesture") } });
            Check(t, L.T("KeepOnScreen"), Result.KeepOnScreen, v => Result.KeepOnScreen = v);
            Check(t, L.T("ShowTips"), Result.ShowTips, v => Result.ShowTips = v);
            if (!Policy.Current.IsOff(Policy.Currency)) Check(t, L.T("RatesCheck"), LocalState.Current.CurrencyRates == true, v => { if (v || LocalState.Current.CurrencyRates != null) { LocalState.Current.CurrencyRates = v; LocalState.Current.Save(); } });
        }

        /// <summary>Alle Seiten und Abschnitte, die sich öffnen lassen; für die Suche im Dock.</summary>
        internal static IEnumerable<string> PageNames()
        {
            yield return L.T("PageOverview"); yield return L.T("PageLook");
            if (Features.On(Features.Mood)) yield return L.T("PageMood");
            yield return L.T("PageLayout"); yield return L.T("PageMonitors"); yield return L.T("PageAnimation"); yield return L.T("PageControl"); yield return L.T("PageShortcuts"); yield return L.T("PageFeatures"); yield return L.T("PageExtras");
            if (Features.On(Features.Drives)) yield return L.T("Drives");
            if (Weather.Allowed || Agenda.Allowed) yield return L.T("PageAgenda");
            yield return L.T("PageReminders");
            if (Features.On(Features.Focus) || Features.On(Features.Monitors)) yield return L.T("PageFocus");
        }

        private void FillSearch(TableLayoutPanel t)
        {
            LocalState local = LocalState.Current;
            Head(t, L.T("SearchHead"));
            Check(t, L.T("SearchCommands"), Result.SearchCommands, v => Result.SearchCommands = v);
            Hint(t, L.T("SearchCommandsHint", L.T("WordsTimer").Split(',')[0], L.T("WordsTask").Split(',')[0], L.T("WordsQuiet").Split(',')[0], L.T("WordsNote").Split(',')[0]));
            Check(t, L.T("SearchWeb"), Result.SearchWeb, v => Result.SearchWeb = v);
            Check(t, L.T("SearchEmoji"), Result.SearchEmoji, v => Result.SearchEmoji = v);
            Check(t, L.T("SearchContacts"), Result.SearchContacts, v => Result.SearchContacts = v);
            var path = new TextBox { Text = local.ContactsPath, Width = 170, AccessibleName = L.T("ContactsPath") };
            var browse = new Button { Text = "…", Width = 34, Height = path.PreferredSize.Height + 2 };
            browse.Click += (s, e) => { using (var dialog = new OpenFileDialog { Filter = "vCard|*.vcf" }) if (dialog.ShowDialog(this) == DialogResult.OK) path.Text = dialog.FileName; };
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            row.Controls.Add(path); row.Controls.Add(browse);
            Row(t, "   " + L.T("ContactsPath"), row);
            _apply.Add(() => { string to = path.Text.Trim().Trim('"'); if (to.Length == 0) to = null; if (to == local.ContactsPath) return; local.ContactsPath = to; local.Save(); });
        }

        private void FillWebShortcuts(TableLayoutPanel t)
        {
            var lines = new TextBox { Multiline = true, WordWrap = false, ScrollBars = ScrollBars.Both, Width = 300, Height = 84, Text = Result.WebShortcuts ?? WebSearch.Defaults, AccessibleName = L.T("WebShortcuts") };
            if (Allow("Result.WebShortcuts", lines)) Row(t, L.T("WebShortcuts"), lines);
            _resets.Add(() => lines.Text = WebSearch.Defaults);
            _apply.Add(() => Result.WebShortcuts = lines.Text.Trim() == WebSearch.Defaults || lines.Text.Trim().Length == 0 ? null : lines.Text.Trim());
        }

        /// <summary>
        /// Welches Dock auf welchem Monitor liegt, je Kombination angeschlossener Monitore in einem oder mehreren Profilen.
        /// Bearbeitet werden Kopien; erst OK übernimmt sie. Gilt nur für diesen PC.
        /// </summary>
        private void FillMonitors(TableLayoutPanel t)
        {
            LocalState local = LocalState.Current;
            List<Screen> screens = WindowPlacer.Screens();
            List<string> keys = screens.Select(Monitors.KeyOf).ToList();
            List<MonitorProfile> profiles = Monitors.ProfilesFor(local, keys).Select(p => p.Copy()).ToList();
            foreach (MonitorProfile p in profiles) p.Docks = keys.Select(k => p.Docks.Find(d => d.Key == k)).ToList();
            if (profiles.Count == 0)
                profiles.Add(new MonitorProfile
                {
                    Name = L.T("MonitorProfileName", 1), Mode = local.Monitors, Active = true,
                    Docks = screens.Select((s, i) => local.MonitorDocks.Find(m => m.Key == keys[i])?.Copy() ?? new MonitorDock { Key = keys[i], On = s.Primary }).ToList()
                });
            int at = Math.Max(0, profiles.FindIndex(p => p.Active));
            bool touched = false, filling = false;

            // Docks der Reihe nach mit Nummer; gibt es weniger als Monitore, lassen sich neue gleich mit anlegen.
            List<string> ids = _config.DockIds();
            int fresh = Policy.Current.OwnDocks && !Policy.Current.IsOff(Policy.CustomItems) ? Math.Max(0, screens.Count - ids.Count) : 0;
            var docks = new List<Choice> { new Choice { Value = "*", Text = L.T("MonitorAuto") } };
            docks.AddRange(ids.Select((id, i) => new Choice { Value = id, Text = i + 1 + "  " + _config.NameOf(id) }));
            for (int i = 0; i < fresh; i++) docks.Add(new Choice { Value = "+" + (ids.Count + i + 1), Text = ids.Count + i + 1 + "  " + L.T("MonitorNewDock") });

            var profile = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
            var line = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            Button Tool(string text, string tip, Action click) { var b = new Button { Text = text, Size = new Size(28, 26), Margin = new Padding(2, 2, 0, 0), AccessibleName = tip }; _tips.SetToolTip(b, tip); b.Click += (s, e) => click(); line.Controls.Add(b); return b; }
            line.Controls.Add(profile);
            Row(t, L.T("MonitorProfile"), line);
            var mode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
            mode.Items.AddRange(new object[] { L.T("MonitorsOne"), L.T("MonitorsAll"), L.T("MonitorsChosen") });
            Row(t, L.T("MonitorsMode"), mode);
            var mix = new ComboBox { Width = 150, MaxDropDownItems = 12 };
            mix.Items.AddRange(MonitorPattern.Suggest(screens.Count, ids.Count + fresh).ToArray<object>());
            Row(t, L.T("MonitorMix"), mix);
            Wide(t, new Label { Text = L.T("MonitorMixHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(440, 0), Margin = new Padding(3, 0, 3, 6) });

            var rows = new List<(CheckBox On, ComboBox Dock)>();
            foreach (Screen screen in screens)
            {
                var on = new Toggle { Text = Monitors.Describe(screen), AutoSize = true, Margin = new Padding(3, 5, 6, 3) };
                var dock = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170, AccessibleName = Monitors.Describe(screen) };
                dock.Items.AddRange(docks.ToArray());
                t.Controls.Add(on, 0, t.RowCount); t.Controls.Add(dock, 1, t.RowCount); t.RowCount++;
                rows.Add((on, dock));
            }

            MonitorProfile Now() => profiles[at];
            string Mix() => MonitorPattern.Text(Now().Docks.Select(d => Now().Mode == MonitorMode.Chosen && !d.On ? 0 : d.Dock == null ? -1 : Math.Max(1, docks.FindIndex(c => (string)c.Value == d.Dock))));
            void Show2(bool withMix = true)
            {
                filling = true;
                MonitorProfile p = Now();
                mode.SelectedIndex = (int)p.Mode;
                for (int i = 0; i < rows.Count; i++)
                {
                    (CheckBox on, ComboBox dock) = rows[i];
                    on.Enabled = p.Mode != MonitorMode.One;
                    on.AutoCheck = p.Mode == MonitorMode.Chosen;
                    on.Checked = p.Mode == MonitorMode.All || p.Docks[i].On;
                    dock.Enabled = p.Mode != MonitorMode.One && on.Checked;
                    dock.SelectedIndex = Math.Max(0, docks.FindIndex(c => (string)c.Value == (p.Docks[i].Dock ?? "*")));
                }
                if (withMix) mix.Text = p.Mode == MonitorMode.One ? "" : Mix();
                filling = false;
            }
            void Names()
            {
                filling = true;
                profile.Items.Clear();
                profile.Items.AddRange(profiles.Select(p => p.Name).ToArray<object>());
                profile.SelectedIndex = at;
                filling = false;
            }
            void Edit(Action change, bool withMix = true) { if (filling) return; touched = true; change(); Show2(withMix); }

            Tool("+", L.T("MonitorProfileNew"), () =>
            {
                string name = NameForm.Ask(this, L.T("MonitorProfileNew"), L.T("MonitorProfileName", profiles.Count + 1));
                if (name == null) return;
                MonitorProfile copy = Now().Copy(); copy.Name = name;
                profiles.Add(copy); at = profiles.Count - 1; touched = true; Names(); Show2();
            });
            Tool("✎", L.T("MonitorProfileRename"), () => { string name = NameForm.Ask(this, L.T("MonitorProfileRename"), Now().Name); if (name == null) return; Now().Name = name; touched = true; Names(); });
            Tool("✕", L.T("MonitorProfileDelete"), () => { if (profiles.Count < 2) return; profiles.RemoveAt(at); at = Math.Max(0, at - 1); touched = true; Names(); Show2(); });
            profile.SelectedIndexChanged += (s, e) => { if (filling) return; at = profile.SelectedIndex; touched = true; Show2(); };
            mode.SelectedIndexChanged += (s, e) => Edit(() => Now().Mode = (MonitorMode)mode.SelectedIndex);
            for (int i = 0; i < rows.Count; i++)
            {
                int n = i;
                rows[n].On.Click += (s, e) => { if (rows[n].On.AutoCheck) Edit(() => Now().Docks[n].On = rows[n].On.Checked); };
                rows[n].Dock.SelectedIndexChanged += (s, e) => Edit(() => { string id = (string)((Choice)rows[n].Dock.SelectedItem).Value; Now().Docks[n].Dock = id == "*" ? null : id; });
            }
            mix.TextChanged += (s, e) =>
            {
                if (filling) return;
                int[] wanted = MonitorPattern.Parse(mix.Text, rows.Count, docks.Count - 1);
                if (wanted == null) return; // noch nicht fertig getippt
                Edit(() =>
                {
                    MonitorProfile p = Now();
                    p.Mode = wanted.Contains(0) ? MonitorMode.Chosen : MonitorMode.All;
                    for (int i = 0; i < wanted.Length; i++) { p.Docks[i].On = wanted[i] != 0; if (wanted[i] != 0) p.Docks[i].Dock = wanted[i] < 0 ? null : (string)docks[wanted[i]].Value; }
                }, false); // Schreibmarke im Feld nicht versetzen
            };
            mix.Leave += (s, e) => Show2();
            Names(); Show2();

            Wide(t, new Label { Text = L.T("MonitorsHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(440, 0), Margin = new Padding(3, 4, 3, 8) });
            Check(t, L.T("OpenHere"), Result.OpenHere, v => Result.OpenHere = v);
            Check(t, L.T("RunningHere"), Result.RunningHere, v => Result.RunningHere = v);

            _apply.Add(() =>
            {
                if (!touched) return;
                // Neu gewünschte Docks anlegen, leer wie über das Menü
                foreach (string mark in Now().Docks.Where((d, i) => Now().Mode == MonitorMode.All || Now().Mode == MonitorMode.Chosen && d.On).Select(d => d.Dock).Where(d => d != null && d.StartsWith("+", StringComparison.Ordinal)).Distinct().OrderBy(d => d).ToList())
                {
                    var page = new DockPage { Root = new DockItem { Kind = ItemKind.Group, Name = L.T("DockNewName", mark.Substring(1)) } };
                    _config.Docks.Add(page);
                    foreach (MonitorDock d in profiles.SelectMany(p => p.Docks).Where(d => d.Dock == mark)) d.Dock = page.Id;
                }
                foreach (MonitorDock d in profiles.SelectMany(p => p.Docks).Where(d => d.Dock != null && d.Dock.StartsWith("+", StringComparison.Ordinal))) d.Dock = null; // abgeschaltet und nie angelegt
                local.MonitorProfiles.RemoveAll(p => p.Fits(keys));
                List<MonitorProfile> saved = profiles.Select(p => p.Copy()).ToList();
                local.MonitorProfiles.AddRange(saved);
                local.MonitorsSeen = keys.ToList();
                Monitors.Use(local, saved[at]);
                local.Save();
            });
        }

        private readonly ToolTip _tips = new ToolTip();

        private ComboBox _hover;

        private void FillAnimation(TableLayoutPanel t)
        {
            Check(t, L.T("Animations"), Result.Animations, v => Result.Animations = v);
            Combo(t, L.T("Opening"), Result.Opening, v => Result.Opening = (OpenStyle)v,
                new[] { new Choice { Value = OpenStyle.Grow, Text = L.T("OpeningGrow") }, new Choice { Value = OpenStyle.Fan, Text = L.T("OpeningFan") }, new Choice { Value = OpenStyle.Spiral, Text = L.T("OpeningSpiral") }, new Choice { Value = OpenStyle.Cards, Text = L.T("OpeningCards") }, new Choice { Value = OpenStyle.Iris, Text = L.T("OpeningIris") }, new Choice { Value = OpenStyle.Design, Text = L.T("OpeningDesign") } });
            Combo(t, L.T("Closing"), Result.Closing, v => Result.Closing = (CloseStyle)v,
                new[] { new Choice { Value = CloseStyle.Quick, Text = L.T("ClosingQuick") }, new Choice { Value = CloseStyle.Reverse, Text = L.T("ClosingReverse") }, new Choice { Value = CloseStyle.Vortex, Text = L.T("ClosingVortex") }, new Choice { Value = CloseStyle.Fall, Text = L.T("ClosingFall") } });
            Combo(t, L.T("ClickStyle"), Result.ClickStyle, v => Result.ClickStyle = (ClickStyle)v,
                new[] { new Choice { Value = ClickStyle.Wave, Text = L.T("ClickWave") }, new Choice { Value = ClickStyle.Sparks, Text = L.T("ClickSparks") }, new Choice { Value = ClickStyle.Snap, Text = L.T("ClickSnap") }, new Choice { Value = ClickStyle.None, Text = L.T("MotionNone") } });
            Combo(t, L.T("DockTurn"), Result.DockTurn, v => Result.DockTurn = (DockTurn)v,
                new[] { new Choice { Value = DockTurn.Grow, Text = L.T("OpeningGrow") }, new Choice { Value = DockTurn.Slide, Text = L.T("TurnSlide") }, new Choice { Value = DockTurn.Flip, Text = L.T("TurnFlip") }, new Choice { Value = DockTurn.Cube, Text = L.T("TurnCube") } });
            Combo(t, L.T("AnimationLevel"), Result.AnimationLevel, v => Result.AnimationLevel = (AnimationLevel)v,
                new[] { new Choice { Value = AnimationLevel.Subtle, Text = L.T("LevelSubtle") }, new Choice { Value = AnimationLevel.Normal, Text = L.T("LevelNormal") }, new Choice { Value = AnimationLevel.Lively, Text = L.T("LevelLively") } });
            Advanced(t);
            Check(t, L.T("AnimateTurn"), Result.AnimateTurn, v => Result.AnimateTurn = v);
            _hover = Combo(t, L.T("HoverStyle"), Result.HoverShrinks ? 1 : Result.AnimateHover ? 0 : 2, v => { Result.HoverShrinks = (int)v == 1; Result.AnimateHover = (int)v != 2; },
                new[] { new Choice { Value = 0, Text = L.T("HoverGrow") }, new Choice { Value = 1, Text = L.T("HoverShrink") }, new Choice { Value = 2, Text = L.T("HoverNone") } });
            _resets.Add(() => { if (_hover.Enabled) _hover.SelectedIndex = 0; });
            Check(t, L.T("AnimateRoom"), Result.AnimateRoom, v => Result.AnimateRoom = v);
            Check(t, L.T("AnimateGlow"), Result.AnimateGlow, v => Result.AnimateGlow = v);
            Combo(t, L.T("HoverMotion"), Result.HoverMotion, v => Result.HoverMotion = (HoverMotion)v,
                new[] { new Choice { Value = HoverMotion.None, Text = L.T("MotionNone") }, new Choice { Value = HoverMotion.Wiggle, Text = L.T("MotionWiggle") }, new Choice { Value = HoverMotion.Bounce, Text = L.T("MotionBounce") }, new Choice { Value = HoverMotion.Turn, Text = L.T("MotionTurn") } });
            Check(t, L.T("Swing"), Result.Swing, v => Result.Swing = v);
            Check(t, L.T("Orbit"), Result.Orbit, v => Result.Orbit = v);
            Check(t, L.T("HandCursor"), Result.HandCursor, v => Result.HandCursor = v);
            Check(t, L.T("DesignFade"), Result.DesignFade, v => Result.DesignFade = v);
            Check(t, L.T("Splash"), Result.Splash, v => Result.Splash = v);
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
                var on = new Toggle { Text = L.T("WeatherOn"), AutoSize = true, Checked = local.WeatherOn == true, Margin = new Padding(3, 3, 3, 1) };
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
            if (TaskStore.Allowed) Check(t, L.T("HubTask"), Result.HubTask, v => Result.HubTask = v);
            Combo(t, L.T("HubClick"), Result.HubClick, v => Result.HubClick = (HubAction)v, new[] { new Choice { Value = HubAction.Auto, Text = L.T("HubClickAuto") }, new Choice { Value = HubAction.Search, Text = L.T("ActionSearch") }, new Choice { Value = HubAction.NextDock, Text = L.T("ActionNextDock") }, new Choice { Value = HubAction.Settings, Text = L.T("HubClickSettings") }, new Choice { Value = HubAction.Overview, Text = L.T("DayOverview") }, new Choice { Value = HubAction.Nothing, Text = L.T("DoNotUse") } });
            Combo(t, L.T("HubWheel"), Result.HubWheel, v => Result.HubWheel = (HubWheel)v, new[] { new Choice { Value = HubWheel.Rotate, Text = L.T("HubWheelRotate") }, new Choice { Value = HubWheel.Volume, Text = L.T("HubWheelVolume") }, new Choice { Value = HubWheel.Docks, Text = L.T("ActionNextDock") } });
            HubPicture(t);
            Check(t, L.T("HubVolume"), Result.HubVolume, v => Result.HubVolume = v);
            if (Features.On(Features.Displays))
            {
                Check(t, L.T("HubDevices"), Result.HubDevices, v => Result.HubDevices = v);
                Head(L.T("Batteries"));
                Check(t, L.T("DeviceWarn"), Result.DeviceWarn, v => Result.DeviceWarn = v);
                Number(t, L.T("DeviceWarnAt"), Result.DeviceWarnAt, 5, 50, v => Result.DeviceWarnAt = v);
            }
            if (Features.On(Features.FileTools)) { Head(L.T("Shelf")); Number(t, L.T("ShelfDays"), Result.ShelfDays, 0, 365, v => Result.ShelfDays = v); if (SharedShelf.Allowed) SharedShelfRow(t); }
            Advanced(t);
            Head(L.T("ExtrasInput"));
            Check(t, L.T("Gamepad"), Result.Gamepad, v => Result.Gamepad = v);
            Wide(t, new Label { Text = L.T("GamepadHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(440, 0), Margin = new Padding(20, 0, 3, 3) });
        }

        private void SharedShelfRow(TableLayoutPanel t)
        {
            var on = new Toggle { Text = L.T("ShelfShared"), AutoSize = true, Checked = !string.IsNullOrEmpty(LocalState.Current.SharedShelf) };
            var where = new Label { AutoSize = true, Tag = "hinweis", MaximumSize = new Size(440, 0), Margin = new Padding(20, 0, 3, 3) };
            void Say() { where.Text = string.IsNullOrEmpty(LocalState.Current.SharedShelf) ? L.T("ShelfSharedHint") : LocalState.Current.SharedShelf; }
            on.Click += (s, e) =>
            {
                string folder = null;
                if (on.Checked)
                {
                    folder = SharedShelf.Suggested;
                    if (folder == null) using (var dialog = new FolderBrowserDialog { Description = L.T("ShelfSharedChoose"), UseDescriptionForTitle = true }) if (dialog.ShowDialog(this) == DialogResult.OK) folder = dialog.SelectedPath;
                    on.Checked = folder != null;
                }
                SharedShelf.Use(folder);
                Say();
            };
            Say();
            Wide(t, on); Wide(t, where);
        }

        private readonly Dictionary<DockAction, ShortcutBox> _shortcuts = new Dictionary<DockAction, ShortcutBox>();

        private void HubPicture(TableLayoutPanel t)
        {
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            var name = new Label { AutoSize = true, Margin = new Padding(3, 8, 8, 3) };
            void Show() { name.Text = string.IsNullOrEmpty(Result.HubImage) ? L.T("TintNone") : System.IO.Path.GetFileName(Result.HubImage) is string f && f.Length > 26 ? f.Substring(0, 25) + "…" : System.IO.Path.GetFileName(Result.HubImage); }
            var pick = new Button { Text = "…", Width = 40, Height = 28 }; var none = new Button { Text = "✕", Width = 34, Height = 28 };
            pick.Click += (s, e) => { using (var d = new OpenFileDialog { Filter = "PNG, JPG, BMP, GIF, ICO|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico" }) if (d.ShowDialog(this) == DialogResult.OK) { Result.HubImage = d.FileName; Show(); } };
            none.Click += (s, e) => { Result.HubImage = null; Show(); };
            row.Controls.Add(name); row.Controls.Add(pick); row.Controls.Add(none); Show();
            Row(t, L.T("HubImage"), row);
        }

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

        private readonly Label _managed = new Label { Text = L.T("Managed"), AutoSize = true, Tag = "hinweis", Visible = false, Margin = new Padding(3, 10, 20, 3) };

        private Label Row(TableLayoutPanel t, string caption, Control input)
        {
            Label label = Dialogs.Caption(caption);
            t.Controls.Add(label, 0, t.RowCount);
            t.Controls.Add(input, 1, t.RowCount);
            t.RowCount++;
            Explain(label, input);
            return label;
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
            Label label = Allow(name, box) ? Row(t, caption, box) : null;
            CanReset(name, box, v => box.Value = (int)v);
            if (label != null) Register(name, caption, box, label, () => (int)box.Value);
            _apply.Add(() => set((int)box.Value));
        }

        private void Check(TableLayoutPanel t, string caption, bool value, Action<bool> set, [CallerArgumentExpression("value")] string name = "")
        {
            var box = new Toggle { Text = caption, Checked = value, AutoSize = true };
            bool shown = Allow(name, box);
            if (shown) { Wide(t, box); Explain(box, box); }
            CanReset(name, box, v => box.Checked = (bool)v);
            if (shown) Register(name, caption, box, null, () => box.Checked);
            _apply.Add(() => set(box.Checked));
        }

        private ComboBox Combo(TableLayoutPanel t, string caption, object value, Action<object> set, Choice[] choices, [CallerArgumentExpression("value")] string name = "")
        {
            var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
            box.Items.AddRange(choices);
            box.SelectedIndex = Math.Max(0, Array.FindIndex(choices, c => c.Value.Equals(value)));
            Label label = Allow(name, box) ? Row(t, caption, box) : null;
            CanReset(name, box, v => box.SelectedIndex = Math.Max(0, Array.FindIndex(choices, c => c.Value.Equals(v))));
            if (label != null) Register(name, caption, box, label, () => ((Choice)box.SelectedItem).Value);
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
            Label label = Allow(name, button) ? Row(t, caption, button) : null;
            CanReset(name, button, v => button.BackColor = Color.FromArgb(255, Color.FromArgb((int)v)));
            if (label != null) Register(name, caption, button, label, () => button.BackColor.ToArgb() & 0xFFFFFF);
            _apply.Add(() => set(button.BackColor.ToArgb() & 0xFFFFFF));
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            string problem = CheckShortcuts();
            if (problem != null)
            {
                Dialogs.Error(this, problem);
                e.Cancel = true;
                return;
            }
            RememberChanges();
            foreach (Action apply in _apply) apply(); // erst nach der Prüfung: Wer danach abbricht, hat nichts geändert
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
