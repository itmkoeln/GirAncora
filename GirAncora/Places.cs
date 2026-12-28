using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Platz eines Fensters in Prozent der Arbeitsfläche, damit er auch bei anderer Auflösung passt.</summary>
    public class WindowPlace
    {
        /// <summary>Monitor von links nach rechts ab 1; 0 = der mit dem Mauszeiger.</summary>
        [XmlAttribute] public int Monitor { get; set; }
        [XmlAttribute] public double Left { get; set; }
        [XmlAttribute] public double Top { get; set; }
        [XmlAttribute] public double Width { get; set; } = 100;
        [XmlAttribute] public double Height { get; set; } = 100;
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool Maximized { get; set; }

        public WindowPlace Copy() { return (WindowPlace)MemberwiseClone(); }

        public bool SameArea(WindowPlace o)
        {
            if (Maximized || o.Maximized) return Maximized == o.Maximized;
            return Math.Abs(Left - o.Left) < 0.6 && Math.Abs(Top - o.Top) < 0.6 && Math.Abs(Width - o.Width) < 0.6 && Math.Abs(Height - o.Height) < 0.6;
        }

        public Rectangle Area(Rectangle work)
        {
            double Limit(double v, double min) => double.IsNaN(v) ? min : Math.Max(min, Math.Min(100, v));
            double l = Limit(Left, 0), t = Limit(Top, 0), w = Limit(Width, 10), h = Limit(Height, 10);
            int x = work.Left + (int)Math.Round(work.Width * l / 100), y = work.Top + (int)Math.Round(work.Height * t / 100);
            return Rectangle.FromLTRB(x, y, work.Left + (int)Math.Round(work.Width * Math.Min(100, l + w) / 100), work.Top + (int)Math.Round(work.Height * Math.Min(100, t + h) / 100));
        }

        /// <summary>Fertige Plätze: Schlüssel des Textes und Maße.</summary>
        internal static readonly KeyValuePair<string, WindowPlace>[] Presets =
        {
            Preset("PlaceMax", 0, 0, 100, 100, true), Preset("PlaceLeft", 0, 0, 50, 100), Preset("PlaceRight", 50, 0, 50, 100), Preset("PlaceTop", 0, 0, 100, 50), Preset("PlaceBottom", 0, 50, 100, 50),
            Preset("PlaceTopLeft", 0, 0, 50, 50), Preset("PlaceTopRight", 50, 0, 50, 50), Preset("PlaceBottomLeft", 0, 50, 50, 50), Preset("PlaceBottomRight", 50, 50, 50, 50),
            Preset("PlaceThird1", 0, 0, 33.3, 100), Preset("PlaceThird2", 33.3, 0, 33.4, 100), Preset("PlaceThird3", 66.7, 0, 33.3, 100), Preset("PlaceCenter", 15, 10, 70, 80)
        };

        private static KeyValuePair<string, WindowPlace> Preset(string name, double l, double t, double w, double h, bool max = false)
        {
            return new KeyValuePair<string, WindowPlace>(name, new WindowPlace { Left = l, Top = t, Width = w, Height = h, Maximized = max });
        }

        internal static string NameOf(string preset)
        {
            switch (preset)
            {
                case "PlaceMax": return L.T("PlaceMax");
                case "PlaceLeft": return L.T("PlaceLeft");
                case "PlaceRight": return L.T("PlaceRight");
                case "PlaceTop": return L.T("PlaceTop");
                case "PlaceBottom": return L.T("PlaceBottom");
                case "PlaceTopLeft": return L.T("PlaceTopLeft");
                case "PlaceTopRight": return L.T("PlaceTopRight");
                case "PlaceBottomLeft": return L.T("PlaceBottomLeft");
                case "PlaceBottomRight": return L.T("PlaceBottomRight");
                case "PlaceThird1": return L.T("PlaceThird1");
                case "PlaceThird2": return L.T("PlaceThird2");
                case "PlaceThird3": return L.T("PlaceThird3");
                default: return L.T("PlaceCenter");
            }
        }

        internal string Describe()
        {
            string area = Presets.Where(p => p.Value.SameArea(this)).Select(p => NameOf(p.Key)).FirstOrDefault()
                ?? string.Format(CultureInfo.CurrentCulture, "{0:0} × {1:0} %", Width, Height);
            return Monitor == 0 ? area : area + ", " + L.T("PlaceMonitor", Monitor);
        }
    }

    /// <summary>Setzt Fenster an ihren Platz und liest ihn aus.</summary>
    internal static class WindowPlacer
    {
        public static List<Screen> Screens() { return Screen.AllScreens.OrderBy(s => s.Bounds.Left).ThenBy(s => s.Bounds.Top).ToList(); }

        /// <summary>null, wenn das Fenster gerade minimiert ist.</summary>
        public static WindowPlace Read(IntPtr window)
        {
            if (Native.IsIconic(window)) return null;
            Rectangle r = VisibleBounds(window);
            Screen screen = Screen.FromRectangle(r);
            Rectangle work = screen.WorkingArea;
            var place = new WindowPlace { Monitor = Screens().FindIndex(s => s.DeviceName == screen.DeviceName) + 1, Maximized = Native.IsZoomed(window) };
            if (place.Maximized) return place;
            double Percent(int v, int of) => Math.Round(100.0 * v / of, 1);
            r.Intersect(work);
            place.Left = Percent(r.Left - work.Left, work.Width); place.Top = Percent(r.Top - work.Top, work.Height);
            place.Width = Percent(r.Width, work.Width); place.Height = Percent(r.Height, work.Height);
            return place;
        }

        /// <summary>Sichtbarer Rand ohne den unsichtbaren Greifrand von Windows 10 und 11.</summary>
        private static Rectangle VisibleBounds(IntPtr window)
        {
            if (Native.DwmGetWindowAttribute(window, 9, out Native.RECT v, 16) == 0 && v.Right > v.Left) return Rectangle.FromLTRB(v.Left, v.Top, v.Right, v.Bottom);
            Native.GetWindowRect(window, out Native.RECT r);
            return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        }

        /// <summary>false, wenn Windows es nicht zulässt, etwa bei Programmen mit höheren Rechten.</summary>
        public static bool Apply(IntPtr window, WindowPlace place)
        {
            List<Screen> screens = Screens();
            // Fehlt der Monitor (Notebook unterwegs), nimmt das Fenster den Hauptmonitor.
            Screen screen = place.Monitor == 0 ? Screen.FromPoint(Cursor.Position) : place.Monitor <= screens.Count ? screens[place.Monitor - 1] : Screen.PrimaryScreen;
            Rectangle to = place.Maximized ? Rectangle.Inflate(screen.WorkingArea, -screen.WorkingArea.Width / 8, -screen.WorkingArea.Height / 8) : place.Area(screen.WorkingArea);
            if (Native.IsIconic(window) || Native.IsZoomed(window)) { Native.ShowWindow(window, 9); Thread.Sleep(120); }
            bool sizable = (Native.GetWindowLong(window, -16) & 0x40000) != 0; // WS_THICKFRAME
            const int flags = 0x4 | 0x10; // Reihenfolge und Fokus lassen
            bool done = false;
            for (int pass = 0; pass < 2; pass++) // zweimal: Beim Wechsel auf einen Monitor mit anderer Skalierung ändert Windows die Größe
            {
                Native.GetWindowRect(window, out Native.RECT outer);
                Rectangle seen = VisibleBounds(window);
                if (!sizable)
                {
                    done = Native.SetWindowPos(window, IntPtr.Zero, to.Left + (to.Width - seen.Width) / 2 - (seen.Left - outer.Left), to.Top + (to.Height - seen.Height) / 2 - (seen.Top - outer.Top), 0, 0, flags | 0x1);
                    continue;
                }
                int l = to.Left - (seen.Left - outer.Left), t = to.Top - (seen.Top - outer.Top);
                done = Native.SetWindowPos(window, IntPtr.Zero, l, t, to.Right + (outer.Right - seen.Right) - l, to.Bottom + (outer.Bottom - seen.Bottom) - t, flags);
                Thread.Sleep(60);
            }
            if (place.Maximized && sizable) Native.ShowWindow(window, 3);
            return done;
        }

        /// <summary>Wartet bis zu 20 s auf das Fenster, das nach dem Start neu dazukommt, und setzt es an seinen Platz. Eigener STA-Thread.</summary>
        public static void PlaceNew(DockItem item, HashSet<IntPtr> before, int monitor = 0)
        {
            if (item.Place == null) { BringNew(item, before, monitor); return; }
            WindowPlace place = item.Place.Copy();
            if (place.Monitor == 0) { Screen here = Screen.FromPoint(Cursor.Position); place.Monitor = Screens().FindIndex(s => s.DeviceName == here.DeviceName) + 1; } // gemeint ist der Moment des Klicks
            var thread = new Thread(() =>
            {
                try
                {
                    bool known = AppWindows.Resolve(item) != null;
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    while (clock.ElapsedMilliseconds < 20000)
                    {
                        Thread.Sleep(150);
                        // Bei Dokumenten und Aufrufen mit Argumenten ist das Programm nicht bekannt; dann zählt das nächste neue Fenster.
                        IEnumerable<IntPtr> found = known ? AppWindows.Find(item).Select(w => w.Handle) : AppWindows.All().Select(w => w.Handle);
                        // Startbilder haben meist eine feste Größe: erst einmal auf ein Fenster mit veränderbarer Größe warten.
                        IntPtr window = found.FirstOrDefault(w => !before.Contains(w) && (clock.ElapsedMilliseconds > 6000 || (Native.GetWindowLong(w, -16) & 0x40000) != 0));
                        if (window == IntPtr.Zero) continue;
                        Apply(window, place);
                        // Manche Programme stellen danach noch ihre eigene letzte Größe her.
                        Thread.Sleep(700);
                        WindowPlace now = Read(window);
                        if (now != null && !now.SameArea(place)) Apply(window, place);
                        return;
                    }
                }
                catch (Exception ex) { ErrorLog.Write(ex); }
            }) { IsBackground = true, Name = "Fensterplatz" };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }

        /// <summary>Ohne festen Platz: Das neue Fenster behält seine Größe im Verhältnis und kommt nur auf den Monitor des Docks.</summary>
        private static void BringNew(DockItem item, HashSet<IntPtr> before, int monitor)
        {
            InBackground(() =>
            {
                if (AppWindows.Resolve(item) == null) return; // Dokument oder Webadresse: Welches Fenster gemeint ist, lässt sich nicht sagen
                var clock = System.Diagnostics.Stopwatch.StartNew();
                while (clock.ElapsedMilliseconds < 15000)
                {
                    Thread.Sleep(120);
                    IntPtr window = AppWindows.Find(item).Select(w => w.Handle).FirstOrDefault(w => !before.Contains(w) && (clock.ElapsedMilliseconds > 6000 || (Native.GetWindowLong(w, -16) & 0x40000) != 0));
                    if (window == IntPtr.Zero) continue;
                    for (int i = 0; i < 2; i++) // manche Programme springen kurz danach an ihren gemerkten Platz
                    {
                        if (Monitors.NumberOf(Screen.FromHandle(window)) != monitor) Move(window, monitor);
                        Thread.Sleep(700);
                    }
                    return;
                }
            });
        }

        /// <summary>Verschiebt ein Fenster auf den Monitor mit dieser Nummer, Lage und Größe im Verhältnis; maximiert bleibt maximiert.</summary>
        public static void MoveTo(IntPtr window, int monitor) { InBackground(() => { Move(window, monitor); AppWindows.Activate(window); }); }

        private static void Move(IntPtr window, int monitor)
        {
            if (Native.IsIconic(window)) { Native.ShowWindow(window, 9); Thread.Sleep(200); }
            WindowPlace place = Read(window);
            if (place == null) return;
            place.Monitor = monitor;
            Apply(window, place);
        }

        /// <summary>Alle Fenster zweier Monitore tauschen; minimierte bleiben, wo sie sind.</summary>
        public static void Swap(int a, int b)
        {
            InBackground(() =>
            {
                var moves = AppWindows.All().Select(w => w.Handle).Where(w => !Native.IsIconic(w)).Select(w => (Window: w, At: Monitors.NumberOf(Screen.FromHandle(w)))).Where(m => m.At == a || m.At == b).ToList();
                moves.Reverse(); // von hinten nach vorn, dann bleibt die Reihenfolge
                foreach ((IntPtr window, int at) in moves) Move(window, at == a ? b : a);
            });
        }

        /// <summary>Das aktive Fenster einen Monitor weiter nach rechts, vom letzten wieder zum ersten.</summary>
        public static void ToNextMonitor()
        {
            if (Screen.AllScreens.Length < 2) return;
            IntPtr window = AppWindows.All().Select(w => w.Handle).FirstOrDefault(w => !Native.IsIconic(w)); // von oben nach unten
            if (window == IntPtr.Zero) return;
            int now = Monitors.NumberOf(Screen.FromHandle(window));
            MoveTo(window, now % Screen.AllScreens.Length + 1);
        }

        private static void InBackground(Action work)
        {
            var thread = new Thread(() => { try { work(); } catch (Exception ex) { ErrorLog.Write(ex); } }) { IsBackground = true, Name = "Fensterplatz" };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }

        /// <summary>Alle offenen Programmfenster als Schritte eines Ablaufs mit ihrem Platz.</summary>
        public static List<DockItem> Capture()
        {
            var steps = new List<DockItem>();
            foreach (AppWindow w in AppWindows.All())
            {
                DockItem step = AppWindows.ItemOf(w.Handle);
                WindowPlace place = step == null ? null : Read(w.Handle);
                if (place == null || steps.Any(s => string.Equals(s.Target, step.Target, StringComparison.OrdinalIgnoreCase))) continue;
                step.Place = place;
                steps.Add(step);
            }
            return steps;
        }
    }

    /// <summary>Auswahl eines Platzes: Vorlage oder eigene Maße, dazu der Monitor.</summary>
    internal sealed class PlaceBox : FlowLayoutPanel
    {
        private readonly ComboBox _area = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 }, _monitor = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
        private readonly NumericUpDown[] _numbers;
        private readonly FlowLayoutPanel _own = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        private bool _loading;
        public event Action Changed;

        public PlaceBox()
        {
            AutoSize = true; FlowDirection = FlowDirection.TopDown; WrapContents = false; Margin = Padding.Empty;
            _area.Items.Add(L.T("PlaceNone"));
            foreach (KeyValuePair<string, WindowPlace> p in WindowPlace.Presets) _area.Items.Add(WindowPlace.NameOf(p.Key));
            _area.Items.Add(L.T("PlaceOwn"));
            _monitor.Items.Add(L.T("PlaceMonitorMouse"));
            for (int i = 1; i <= Math.Max(4, Screen.AllScreens.Length); i++) _monitor.Items.Add(L.T("PlaceMonitor", i));
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            row.Controls.Add(_area); row.Controls.Add(_monitor);
            Controls.Add(row);
            _numbers = new[] { Number(0), Number(0), Number(10), Number(10) };
            string[] captions = { L.T("PlaceX"), L.T("PlaceY"), L.T("PlaceW"), L.T("PlaceH") };
            for (int i = 0; i < 4; i++)
            {
                _own.Controls.Add(new Label { Text = captions[i], AutoSize = true, Margin = new Padding(3, 6, 0, 3) });
                _own.Controls.Add(_numbers[i]);
            }
            _own.Controls.Add(new Label { Text = "%", AutoSize = true, Margin = new Padding(0, 6, 3, 3) });
            Controls.Add(_own);
            _area.SelectedIndexChanged += (s, e) =>
            {
                if (_area.SelectedIndex > 0 && _area.SelectedIndex <= WindowPlace.Presets.Length) Fill(WindowPlace.Presets[_area.SelectedIndex - 1].Value);
                Update2();
            };
            _monitor.SelectedIndexChanged += (s, e) => Update2();
            Place = null;
        }

        private NumericUpDown Number(int min)
        {
            var n = new NumericUpDown { Minimum = min, Maximum = 100, Width = 52, DecimalPlaces = 0 };
            n.ValueChanged += (s, e) => Update2();
            return n;
        }

        private void Fill(WindowPlace p)
        {
            bool before = _loading;
            _loading = true;
            double[] v = { p.Left, p.Top, p.Width, p.Height };
            for (int i = 0; i < 4; i++) _numbers[i].Value = Math.Max(_numbers[i].Minimum, Math.Min(100, (decimal)Math.Round(v[i])));
            _loading = before;
        }

        private void Update2()
        {
            _monitor.Enabled = _area.SelectedIndex > 0;
            _own.Visible = _area.SelectedIndex == _area.Items.Count - 1;
            if (!_loading) Changed?.Invoke();
        }

        /// <summary>null = Windows und das Programm entscheiden.</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public WindowPlace Place
        {
            get
            {
                int i = _area.SelectedIndex;
                if (i <= 0) return null;
                WindowPlace p = i <= WindowPlace.Presets.Length ? WindowPlace.Presets[i - 1].Value.Copy()
                    : new WindowPlace { Left = (double)_numbers[0].Value, Top = (double)_numbers[1].Value, Width = (double)_numbers[2].Value, Height = (double)_numbers[3].Value };
                p.Monitor = Math.Max(0, _monitor.SelectedIndex);
                return p;
            }
            set
            {
                _loading = true;
                int preset = value == null ? -1 : Array.FindIndex(WindowPlace.Presets, p => p.Value.SameArea(value));
                _area.SelectedIndex = value == null ? 0 : preset >= 0 ? preset + 1 : _area.Items.Count - 1;
                Fill(value ?? new WindowPlace());
                _monitor.SelectedIndex = value == null ? 0 : Math.Max(0, Math.Min(_monitor.Items.Count - 1, value.Monitor));
                Update2();
                _loading = false;
            }
        }
    }
}
