using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Anordnung mehrerer Fenster auf diesem PC. Liegt nicht im geteilten Datenordner, weil sie zu genau diesen Monitoren gehört.</summary>
    public class WindowLayout
    {
        [XmlAttribute] public string Id { get; set; } = Guid.NewGuid().ToString("N").Substring(0, 8);
        [XmlAttribute] public string Name { get; set; } = "";
        [XmlAttribute, System.ComponentModel.DefaultValue(0)] public int Keys { get; set; }
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool Win { get; set; }
        /// <summary>Von selbst anwenden, sobald genau diese Monitore angeschlossen sind.</summary>
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool Auto { get; set; }
        /// <summary>Nur zusammen mit diesem Monitorprofil; leer = jedes.</summary>
        [XmlAttribute, System.ComponentModel.DefaultValue("")] public string Profile { get; set; } = "";
        [XmlElement("Monitor")] public List<string> Monitors { get; set; } = new List<string>();
        [XmlElement("Window")] public List<LayoutWindow> Windows { get; set; } = new List<LayoutWindow>();

        [XmlIgnore] internal Shortcut Shortcut { get => new Shortcut((Keys)Keys, Win); set { Keys = (int)value.Keys; Win = value.Win; } }
        internal WindowLayout Copy()
        {
            var c = (WindowLayout)MemberwiseClone();
            c.Monitors = Monitors.ToList(); c.Windows = Windows.Select(w => w.Copy()).ToList();
            return c;
        }
    }

    public class LayoutWindow
    {
        [XmlAttribute] public string Name { get; set; } = "";
        [XmlAttribute] public string Target { get; set; } = "";
        /// <summary>Kennung des Monitors; die Nummer in Place gilt nur, wenn er fehlt.</summary>
        [XmlAttribute] public string Monitor { get; set; } = "";
        public WindowPlace Place { get; set; } = new WindowPlace();

        internal LayoutWindow Copy() { var c = (LayoutWindow)MemberwiseClone(); c.Place = Place.Copy(); return c; }
    }

    internal static class Layouts
    {
        public const string Prefix = "Layout:";
        private static int _running;

        public static List<WindowLayout> All => LocalState.Current.Layouts;
        public static WindowLayout Of(string target) { return target != null && target.StartsWith(Prefix, StringComparison.Ordinal) ? All.Find(l => Prefix + l.Id == target) : null; }
        public static bool Is(string target) { return target != null && target.StartsWith(Prefix, StringComparison.Ordinal); }
        public static DockItem Item(WindowLayout l) { return new DockItem { Kind = ItemKind.System, Name = l.Name, Target = Prefix + l.Id }; }
        public static List<string> MonitorsNow() { return WindowPlacer.Screens().Select(Monitors.KeyOf).ToList(); }

        /// <summary>Alle offenen Fenster, auch mehrere eines Programms. Minimierte haben keinen Platz und fehlen; Titel werden nicht gespeichert.</summary>
        public static void Capture(WindowLayout layout)
        {
            layout.Monitors = MonitorsNow();
            layout.Windows = Open().Select(o => new { o.Item, Place = WindowPlacer.Read(o.Window) }).Where(o => o.Place != null)
                .Select(o => new LayoutWindow { Name = NameOf(o.Item), Target = o.Item.Target, Place = o.Place, Monitor = layout.Monitors.ElementAtOrDefault(o.Place.Monitor - 1) ?? "" })
                .OrderBy(w => w.Place.Monitor).ThenBy(w => w.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        /// <summary>Kennt die App-Liste ein Programm nicht, heißt der Eintrag nach dem Fenstertitel; der gehört nicht in die Datei.</summary>
        private static string NameOf(DockItem item)
        {
            const string apps = @"shell:AppsFolder\";
            if (!item.Target.StartsWith(apps, StringComparison.OrdinalIgnoreCase)) return item.Name;
            string id = item.Target.Substring(apps.Length);
            return AppCatalog.NameOf(id) ?? id.Split('_', '!')[0];
        }

        private struct Found { public DockItem Item; public IntPtr Window; }

        private static List<Found> Open()
        {
            return AppWindows.All().Select(w => new Found { Item = AppWindows.ItemOf(w.Handle), Window = w.Handle }).Where(f => f.Item != null && !string.IsNullOrEmpty(f.Item.Target)).ToList();
        }

        /// <summary>start: fehlende Programme öffnen. Läuft im Hintergrund, done kommt aus diesem Thread.</summary>
        public static void Apply(WindowLayout layout, bool start, Action<string> done)
        {
            if (Interlocked.Exchange(ref _running, 1) == 1) return; // das vorige ordnet noch
            WindowLayout work = layout.Copy();
            List<string> now = MonitorsNow();
            // Dieselben Monitore können an anderer Stelle stehen: erst nach Kennung, sonst bleibt die Nummer.
            foreach (LayoutWindow w in work.Windows) if (now.IndexOf(w.Monitor) is int at && at >= 0) w.Place.Monitor = at + 1;
            Native.AllowSetForegroundWindow(-1);
            var thread = new Thread(() =>
            {
                int moved = 0, started = 0;
                var failed = new List<string>();
                try
                {
                    List<Found> open = Open();
                    foreach (IGrouping<string, LayoutWindow> app in work.Windows.GroupBy(w => w.Target, StringComparer.OrdinalIgnoreCase).ToList())
                    {
                        List<IntPtr> windows = open.Where(o => o.Item.Target.Equals(app.Key, StringComparison.OrdinalIgnoreCase)).Select(o => o.Window).ToList();
                        if (windows.Count == 0)
                        {
                            LayoutWindow first = app.First(); // ein Start je Programm: Viele stellen ihre übrigen Fenster selbst wieder her
                            if (!start) continue;
                            bool ok = true;
                            Launcher.Run(new DockItem { Name = first.Name, Target = first.Target, Place = first.Place }, false, e => { ok = false; });
                            if (ok) started++; else failed.Add(first.Name);
                            Thread.Sleep(250);
                            continue;
                        }
                        foreach (KeyValuePair<IntPtr, LayoutWindow> pair in Match(windows, app.ToList()))
                            if (WindowPlacer.Apply(pair.Key, pair.Value.Place)) moved++; else if (!failed.Contains(pair.Value.Name)) failed.Add(pair.Value.Name);
                    }
                }
                catch (Exception ex) { ErrorLog.Write(ex); }
                finally { Interlocked.Exchange(ref _running, 0); }
                string text = work.Name + "\n" + L.T("LayoutDone", moved, started);
                if (failed.Count > 0) text += "\n" + L.T("LayoutFailed", string.Join(", ", failed));
                done?.Invoke(text);
            }) { IsBackground = true, Name = "Fensterlayout" };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }

        /// <summary>Mehrere Fenster eines Programms: Jedes nimmt den nächstgelegenen Platz, damit sich möglichst wenig bewegt.</summary>
        internal static List<KeyValuePair<IntPtr, LayoutWindow>> Match(List<IntPtr> windows, List<LayoutWindow> places)
        {
            double Far(WindowPlace a, WindowPlace b)
            {
                if (a == null) return 1e6; // minimiert: bekommt, was übrig bleibt
                WindowPlace x = a.Maximized ? new WindowPlace() : a, y = b.Maximized ? new WindowPlace() : b;
                return (a.Monitor == b.Monitor ? 0 : 1000) + Math.Abs(x.Left - y.Left) + Math.Abs(x.Top - y.Top) + Math.Abs(x.Width - y.Width) + Math.Abs(x.Height - y.Height);
            }
            Dictionary<IntPtr, WindowPlace> at = windows.ToDictionary(w => w, WindowPlacer.Read);
            var result = new List<KeyValuePair<IntPtr, LayoutWindow>>();
            foreach (var p in windows.SelectMany(w => places.Select(l => new { w, l, far = Far(at[w], l.Place) })).OrderBy(p => p.far).ToList())
                if (result.All(r => r.Key != p.w && r.Value != p.l)) result.Add(new KeyValuePair<IntPtr, LayoutWindow>(p.w, p.l));
            return result;
        }

        /// <summary>Welches Layout gehört von selbst zu diesen Monitoren? Eines mit passendem Profil geht vor.</summary>
        internal static WindowLayout ForMonitors(IEnumerable<WindowLayout> layouts, ICollection<string> now, string profile)
        {
            return layouts.Where(l => l.Auto && l.Monitors.Count == now.Count && l.Monitors.All(now.Contains) && (string.IsNullOrEmpty(l.Profile) || l.Profile == profile))
                .OrderByDescending(l => !string.IsNullOrEmpty(l.Profile)).FirstOrDefault();
        }
    }

    /// <summary>Kleines Bild der Monitore mit den Fenstern darin.</summary>
    internal sealed class LayoutPreview : Control
    {
        private WindowLayout _layout;
        private int _selected = -1;

        public LayoutPreview() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); TabStop = false; }

        public void Show(WindowLayout layout, int selected) { _layout = layout; _selected = selected; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            List<Screen> screens = WindowPlacer.Screens();
            Rectangle all = screens.Select(s => s.Bounds).Aggregate(Rectangle.Union);
            float f = Math.Min((Width - 8f) / all.Width, (Height - 8f) / all.Height), ox = (Width - all.Width * f) / 2, oy = (Height - all.Height * f) / 2;
            RectangleF Map(Rectangle r) => new RectangleF(ox + (r.X - all.X) * f, oy + (r.Y - all.Y) * f, r.Width * f, r.Height * f);
            List<string> keys = screens.Select(Monitors.KeyOf).ToList();
            using (var frame = new Pen(Color.FromArgb(150, ForeColor), 1.5f)) using (var pane = new SolidBrush(Color.FromArgb(18, ForeColor)))
                foreach (Screen s in screens) { RectangleF r = Map(s.Bounds); g.FillRectangle(pane, r); g.DrawRectangle(frame, r.X, r.Y, r.Width, r.Height); }
            if (_layout == null) return;
            Color accent = BackColor.GetBrightness() < 0.5f ? Color.FromArgb(0x60, 0xC0, 0xFF) : Color.FromArgb(0x00, 0x67, 0xC0);
            for (int pass = 0; pass < 2; pass++) // das gewählte zuletzt, damit es oben liegt
                for (int i = 0; i < _layout.Windows.Count; i++)
                {
                    if (i == _selected != (pass == 1)) continue;
                    LayoutWindow w = _layout.Windows[i];
                    int at = keys.IndexOf(w.Monitor);
                    if (at < 0) at = w.Place.Monitor >= 1 && w.Place.Monitor <= screens.Count ? w.Place.Monitor - 1 : Math.Max(0, screens.FindIndex(s => s.Primary));
                    RectangleF r = RectangleF.Inflate(Map(w.Place.Maximized ? screens[at].WorkingArea : w.Place.Area(screens[at].WorkingArea)), -1.5f, -1.5f);
                    if (r.Width < 2 || r.Height < 2) continue;
                    using (var fill = new SolidBrush(Color.FromArgb(pass == 1 ? 190 : 45, accent))) g.FillRectangle(fill, r);
                    using (var line = new Pen(accent, pass == 1 ? 2 : 1)) g.DrawRectangle(line, r.X, r.Y, r.Width, r.Height);
                }
        }
    }

    /// <summary>Layouts anlegen, umbenennen, mit Taste und Monitoren verbinden.</summary>
    internal sealed class LayoutsForm : Form
    {
        private readonly DockConfig _config;
        private readonly List<WindowLayout> _layouts = Layouts.All.Select(l => l.Copy()).ToList();
        private readonly ListBox _list = new ListBox { Width = 180, Height = 300, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
        private readonly TextBox _name = new TextBox { Width = 360 };
        private readonly ShortcutBox _key = new ShortcutBox(true) { Width = 200 };
        private readonly ComboBox _auto = new ComboBox { Width = 360, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly LayoutPreview _preview = new LayoutPreview { Width = 360, Height = 120, Margin = new Padding(3, 8, 3, 6) };
        private readonly ListBox _windows = new ListBox { Width = 360, Height = 120, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
        private readonly FlowLayoutPanel _right = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = Padding.Empty };
        private readonly Button _remove, _up, _down, _drop, _refresh, _place;
        private List<string> _profiles = new List<string>();
        private bool _loading;

        /// <summary>Als Symbole ins Dock zu legen.</summary>
        public List<DockItem> ForDock { get; } = new List<DockItem>();
        private WindowLayout Current => _list.SelectedIndex < 0 ? null : _layouts[_list.SelectedIndex];

        public LayoutsForm(DockConfig config, bool addNew, bool canPlace)
        {
            _config = config;
            Dialogs.Setup(this, L.T("LayoutsTitle"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(2);
            var left = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0, 0, 14, 0) };
            left.Controls.Add(_list);
            FlowLayoutPanel row = Row();
            row.Controls.Add(Small(L.T("LayoutNew"), 84, AddLayout));
            row.Controls.Add(_up = Small("↑", 26, () => MoveBy(-1)));
            row.Controls.Add(_down = Small("↓", 26, () => MoveBy(1)));
            row.Controls.Add(_remove = Small("✕", 26, RemoveLayout));
            left.Controls.Add(row);
            t.Controls.Add(left, 0, 0);

            _right.Controls.Add(Head(L.T("Name")));
            _right.Controls.Add(_name);
            _right.Controls.Add(Head(L.T("LayoutKey")));
            row = Row();
            row.Controls.Add(_key);
            row.Controls.Add(Small("✕", 30, () => _key.SetShortcut(default(Shortcut))));
            _right.Controls.Add(row);
            _right.Controls.Add(Head(L.T("LayoutAuto")));
            _right.Controls.Add(_auto);
            _right.Controls.Add(Hint(L.T("LayoutAutoHint")));
            _right.Controls.Add(_preview);
            _right.Controls.Add(_windows);
            row = Row();
            row.Controls.Add(_drop = Small(L.T("LayoutDrop"), 90, DropWindow));
            row.Controls.Add(_refresh = Small(L.T("LayoutRefresh"), 120, () => { Layouts.Capture(Current); ShowLayout(); }));
            row.Controls.Add(_place = Small(L.T("LayoutToDock"), 100, () => { DockItem item = Layouts.Item(Current); ForDock.RemoveAll(i => i.Target == item.Target); ForDock.Add(item); _place.Enabled = false; }));
            _place.Visible = canPlace;
            _right.Controls.Add(row);
            t.Controls.Add(_right, 1, 0);
            Label note = Hint(L.T("LayoutsHint"));
            note.MaximumSize = new Size(560, 0);
            t.Controls.Add(note, 0, 1); t.SetColumnSpan(note, 2);

            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);

            _name.TextChanged += (s, e) => { if (_loading || Current == null) return; Current.Name = _name.Text; _loading = true; _list.Items[_list.SelectedIndex] = Title(Current); _loading = false; };
            _key.TextChanged += (s, e) => { if (!_loading && Current != null) Current.Shortcut = _key.GetShortcut(); };
            _auto.SelectedIndexChanged += (s, e) => { if (_loading || Current == null) return; Current.Auto = _auto.SelectedIndex > 0; Current.Profile = _auto.SelectedIndex > 1 ? _profiles[_auto.SelectedIndex - 2] : ""; };
            _windows.SelectedIndexChanged += (s, e) => { _preview.Show(Current, _windows.SelectedIndex); _drop.Enabled = _windows.SelectedIndex >= 0; };
            _list.SelectedIndexChanged += (s, e) => { if (!_loading) ShowLayout(); };
            Fill(0);
            if (addNew) Shown += (s, e) => AddLayout();
        }

        private static FlowLayoutPanel Row() { return new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty }; }
        private static Label Head(string text) { return new Label { Text = text, AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold), Margin = new Padding(3, 8, 3, 2) }; }
        private static Label Hint(string text) { return new Label { Text = text, AutoSize = true, Tag = "hinweis", MaximumSize = new Size(360, 0), Margin = new Padding(3, 4, 3, 2) }; }
        private static string Title(WindowLayout l) { return string.IsNullOrWhiteSpace(l.Name) ? "–" : l.Name; }

        private static Button Small(string text, int width, Action click)
        {
            var button = new Button { Text = text, AutoSize = width > 40, MinimumSize = new Size(width, 27), Size = new Size(width, 27), Margin = new Padding(3, 3, 1, 3) };
            button.Click += (s, e) => click();
            return button;
        }

        private void Fill(int select)
        {
            _loading = true;
            _list.Items.Clear();
            _list.Items.AddRange(_layouts.Select(l => (object)Title(l)).ToArray());
            _list.SelectedIndex = Math.Min(select, _layouts.Count - 1);
            _loading = false;
            ShowLayout();
        }

        private void ShowLayout()
        {
            WindowLayout l = Current;
            _loading = true;
            _right.Enabled = l != null;
            _name.Text = l?.Name ?? "";
            _key.SetShortcut(l?.Shortcut ?? default(Shortcut));
            _profiles = l == null ? new List<string>() : Monitors.ProfilesFor(LocalState.Current, l.Monitors).Select(p => p.Name).Where(n => n.Length > 0).Distinct().ToList();
            if (l != null && !string.IsNullOrEmpty(l.Profile) && !_profiles.Contains(l.Profile)) _profiles.Add(l.Profile);
            _auto.Items.Clear();
            _auto.Items.Add(L.T("LayoutAutoOff"));
            _auto.Items.Add(L.T("LayoutAutoMonitors", l?.Monitors.Count ?? 1));
            foreach (string p in _profiles) _auto.Items.Add(L.T("LayoutAutoProfile", p));
            _auto.SelectedIndex = l == null || !l.Auto ? 0 : string.IsNullOrEmpty(l.Profile) ? 1 : _profiles.IndexOf(l.Profile) + 2;
            _windows.Items.Clear();
            if (l != null) _windows.Items.AddRange(l.Windows.Select(w => (object)(w.Name + "  –  " + w.Place.Describe())).ToArray());
            _loading = false;
            _preview.Show(l, -1);
            int i = _list.SelectedIndex;
            _remove.Enabled = i >= 0; _up.Enabled = i > 0; _down.Enabled = i >= 0 && i < _layouts.Count - 1;
            _drop.Enabled = false;
            _place.Enabled = l != null && ForDock.All(d => d.Target != Layouts.Prefix + l.Id);
        }

        private void AddLayout()
        {
            var layout = new WindowLayout { Name = L.T("LayoutNewName", _layouts.Count + 1) };
            Layouts.Capture(layout);
            if (layout.Windows.Count == 0) { Dialogs.Error(this, L.T("LayoutEmpty")); return; }
            _layouts.Add(layout);
            Fill(_layouts.Count - 1);
            _name.Focus();
            _name.SelectAll();
        }

        private void RemoveLayout()
        {
            if (Current == null) return;
            ForDock.RemoveAll(i => i.Target == Layouts.Prefix + Current.Id);
            int at = _list.SelectedIndex;
            _layouts.RemoveAt(at);
            Fill(at);
        }

        private void MoveBy(int step)
        {
            int from = _list.SelectedIndex, to = from + step;
            if (from < 0 || to < 0 || to >= _layouts.Count) return;
            WindowLayout l = _layouts[from];
            _layouts.RemoveAt(from);
            _layouts.Insert(to, l);
            Fill(to);
        }

        private void DropWindow()
        {
            int at = _windows.SelectedIndex;
            if (Current == null || at < 0) return;
            Current.Windows.RemoveAt(at);
            ShowLayout();
            if (_windows.Items.Count > 0) _windows.SelectedIndex = Math.Min(at, _windows.Items.Count - 1);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            string problem = Check();
            if (problem != null) { Dialogs.Error(this, problem); e.Cancel = true; return; }
            foreach (WindowLayout l in _layouts) if (string.IsNullOrWhiteSpace(l.Name)) l.Name = L.T("LayoutsTitle"); else l.Name = l.Name.Trim();
            foreach (DockItem i in ForDock) i.Name = _layouts.Find(l => Layouts.Prefix + l.Id == i.Target)?.Name ?? i.Name;
            LocalState.Current.Layouts = _layouts;
            LocalState.Current.Save();
        }

        private string Check()
        {
            var taken = new List<KeyValuePair<Shortcut, string>>();
            var map = new ShortcutMap(_config.Settings.Shortcuts);
            foreach (DockAction a in ShortcutMap.Actions.Where(ShortcutMap.Global)) taken.Add(new KeyValuePair<Shortcut, string>(map[a], ShortcutMap.Name(a)));
            taken.Add(new KeyValuePair<Shortcut, string>(_config.MainShortcut, _config.MainName));
            foreach (DockPage p in _config.Pages) taken.Add(new KeyValuePair<Shortcut, string>(p.Shortcut, p.Name));
            foreach (WindowLayout l in _layouts)
            {
                Shortcut key = l.Shortcut;
                if (key.IsEmpty) continue;
                bool functionKey = key.Key >= Keys.F1 && key.Key <= Keys.F24;
                if (!key.HasModifier && !functionKey || (key.Keys & Keys.Modifiers) == Keys.Shift && !key.Win && key.TypesText) return L.T("HotkeyNeedsModifier");
                foreach (KeyValuePair<Shortcut, string> other in taken) if (other.Key.Equals(key)) return L.T("ShortcutTwice", key, other.Value, Title(l));
                taken.Add(new KeyValuePair<Shortcut, string>(key, Title(l)));
            }
            return null;
        }
    }
}
