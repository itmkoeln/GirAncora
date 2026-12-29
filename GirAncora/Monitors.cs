using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Ein Dock wie bisher, eines auf jedem Monitor oder nur auf den angekreuzten.</summary>
    public enum MonitorMode { One, All, Chosen }

    /// <summary>Was auf einem Monitor liegt. Gilt nur für diesen PC.</summary>
    public class MonitorDock
    {
        /// <summary>Kennung des Bildschirms samt Anschluss; bleibt beim Ab- und Anstecken gleich.</summary>
        [XmlAttribute] public string Key { get; set; }
        [XmlAttribute] public bool On { get; set; }
        /// <summary>Kennung des Docks, "" = Standard-Dock; null = wechselt nach den Bedingungen.</summary>
        [XmlAttribute] public string Dock { get; set; }
        /// <summary>Mitte in Prozent des Bildschirms.</summary>
        [XmlAttribute] public double X { get; set; } = 50;
        [XmlAttribute] public double Y { get; set; } = 50;
        /// <summary>Monitor ist abgesteckt; das Dock liegt so lange auf dem Hauptmonitor.</summary>
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool Guest { get; set; }

        internal MonitorDock Copy() { return (MonitorDock)MemberwiseClone(); }

        internal Point Center(Rectangle screen)
        {
            double In(double v) => double.IsNaN(v) ? 50 : Math.Max(0, Math.Min(99.9, v));
            return new Point(screen.Left + (int)Math.Round(screen.Width * In(X) / 100), screen.Top + (int)Math.Round(screen.Height * In(Y) / 100));
        }

        internal void Remember(Point center, Rectangle screen)
        {
            X = Math.Round(100.0 * (center.X - screen.Left) / screen.Width, 2);
            Y = Math.Round(100.0 * (center.Y - screen.Top) / screen.Height, 2);
        }
    }

    /// <summary>Gespeicherte Verteilung für eine bestimmte Kombination angeschlossener Monitore, etwa "Büro" oder "Zuhause".</summary>
    public class MonitorProfile
    {
        [XmlAttribute] public string Name { get; set; } = "";
        /// <summary>Zuletzt gewähltes Profil für diese Monitore.</summary>
        [XmlAttribute] public bool Active { get; set; }
        [XmlAttribute] public MonitorMode Mode { get; set; }
        [XmlElement("Dock")] public List<MonitorDock> Docks { get; set; } = new List<MonitorDock>();

        internal bool Fits(ICollection<string> keys) { return Docks.Count == keys.Count && Docks.All(d => keys.Contains(d.Key)); }
        internal MonitorProfile Copy() { return new MonitorProfile { Name = Name, Active = Active, Mode = Mode, Docks = Docks.Select(d => d.Copy()).ToList() }; }
    }

    /// <summary>Kurzschreibweise wie "1/2/1": von links nach rechts die Nummer des Docks, 0 = keines, a = automatisch.</summary>
    internal static class MonitorPattern
    {
        /// <summary>null, solange die Eingabe nicht zu den Monitoren passt. -1 steht für automatisch.</summary>
        public static int[] Parse(string text, int monitors, int docks)
        {
            string[] parts = (text ?? "").Split(new[] { '/', ',', ';', '-', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != monitors) return null;
            var result = new int[monitors];
            for (int i = 0; i < monitors; i++)
            {
                if (parts[i].Equals("a", StringComparison.OrdinalIgnoreCase)) result[i] = -1;
                else if (!int.TryParse(parts[i], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out result[i]) || result[i] > docks) return null;
            }
            return result.All(v => v == 0) ? null : result;
        }

        public static string Text(IEnumerable<int> values) { return string.Join("/", values.Select(v => v < 0 ? "a" : v.ToString(System.Globalization.CultureInfo.InvariantCulture))); }

        /// <summary>Alle Mischungen, bei denen jedes Dock in der Reihenfolge seines ersten Auftretens nummeriert ist: 1/1/1, 1/1/2, 1/2/1 …</summary>
        public static List<string> Suggest(int monitors, int docks, int most = 60)
        {
            var found = new List<int[]>();
            void Next(int[] sofar, int at, int highest)
            {
                if (found.Count > 5000) return;
                if (at == monitors) { found.Add((int[])sofar.Clone()); return; }
                for (int v = 1; v <= Math.Min(docks, highest + 1); v++) { sofar[at] = v; Next(sofar, at + 1, Math.Max(highest, v)); }
            }
            Next(new int[monitors], 0, 0);
            List<string> list = found.OrderBy(f => f.Max()).Take(most).Select(f => Text(f)).ToList();
            string different = Text(Enumerable.Range(1, monitors)); // bei vielen Monitoren trotzdem anbieten, die übrigen lassen sich eintippen
            if (docks >= monitors && !list.Contains(different)) list.Insert(1, different);
            return list;
        }
    }

    internal static class Monitors
    {
        // ------------------------------------------------------------------ Profile

        public static List<MonitorProfile> ProfilesFor(LocalState local, ICollection<string> keys) { return local.MonitorProfiles.Where(p => p.Fits(keys)).ToList(); }

        /// <summary>Hält das aktive Profil auf dem Stand, den der Benutzer durch Ziehen und Umschalten hergestellt hat.</summary>
        public static void Store(LocalState local)
        {
            MonitorProfile p = ProfilesFor(local, local.MonitorsSeen).Find(x => x.Active);
            if (p == null) return;
            p.Mode = local.Monitors;
            p.Docks = local.MonitorsSeen.Select(k => local.MonitorDocks.Find(m => m.Key == k)?.Copy() ?? new MonitorDock { Key = k }).ToList();
        }

        /// <summary>Übernimmt ein Profil. Die Einträge selbst bleiben bestehen, die Dockfenster halten sie fest.</summary>
        public static void Use(LocalState local, MonitorProfile profile)
        {
            List<string> keys = profile.Docks.Select(d => d.Key).ToList();
            foreach (MonitorProfile p in ProfilesFor(local, keys)) p.Active = p == profile;
            local.Monitors = profile.Mode;
            foreach (MonitorDock d in profile.Docks)
            {
                MonitorDock slot = SlotOf(d.Key);
                slot.On = d.On; slot.Dock = d.Dock; slot.X = d.X; slot.Y = d.Y;
            }
            foreach (MonitorDock m in local.MonitorDocks) m.Guest = false;
        }

        public static string KeyOf(Screen screen)
        {
            string id = Native.MonitorId(screen.DeviceName);
            return string.IsNullOrEmpty(id) ? screen.DeviceName : id;
        }

        public static Screen Find(string key) { return Screen.AllScreens.FirstOrDefault(s => KeyOf(s) == key); }

        /// <summary>Nummer von links nach rechts ab 1, wie bei den Fensterplätzen.</summary>
        public static int NumberOf(Screen screen) { return WindowPlacer.Screens().FindIndex(s => s.DeviceName == screen.DeviceName) + 1; }

        public static string Describe(Screen screen)
        {
            return L.T("PlaceMonitor", NumberOf(screen)) + "  (" + screen.Bounds.Width + " × " + screen.Bounds.Height + (screen.Primary ? ", " + L.T("MonitorMain") : "") + ")";
        }

        /// <summary>Eintrag des Monitors; ein neuer Bildschirm ist bei "ausgewählte" zunächst aus.</summary>
        public static MonitorDock SlotOf(string key)
        {
            List<MonitorDock> all = LocalState.Current.MonitorDocks;
            MonitorDock slot = all.Find(m => m.Key == key);
            if (slot == null)
            {
                all.Add(slot = new MonitorDock { Key = key });
                // Das bisher eine Dock behält auf seinem Monitor den Platz.
                var last = new Point(LocalState.Current.LastX ?? int.MinValue, LocalState.Current.LastY ?? int.MinValue);
                if (Find(key) is Screen screen && screen.Bounds.Contains(last)) slot.Remember(last, screen.Bounds);
            }
            return slot;
        }

        /// <summary>
        /// Merkt sich, welche Docks nach dem Abstecken auf den Hauptmonitor wandern. Kommen fremde Bildschirme dazu,
        /// steht der PC an einem anderen Platz: Dann bleiben die Docks des alten Platzes weg.
        /// </summary>
        public static void Track(LocalState local, List<string> now)
        {
            List<string> before = local.MonitorsSeen;
            if (before.Count == now.Count && before.All(now.Contains)) return;
            if (before.Count > 0)
            {
                bool elsewhere = now.Any(k => !before.Contains(k) && !local.MonitorDocks.Any(m => m.Key == k && m.Guest));
                foreach (MonitorDock m in local.MonitorDocks)
                    m.Guest = !elsewhere && !now.Contains(m.Key) && (m.Guest || before.Contains(m.Key));
            }
            local.MonitorsSeen = now.ToList();
            // Für diese Monitore eingerichtet? Dann gilt genau das, sonst die Regel für abgesteckte Monitore.
            List<MonitorProfile> known = ProfilesFor(local, now);
            if (known.Count > 0) Use(local, known.Find(p => p.Active) ?? known[0]);
            local.Save();
        }
    }

    /// <summary>Alle sichtbaren Docks. Im Normalfall ist es genau eines; Main bleibt bestehen, die übrigen kommen und gehen mit den Monitoren.</summary>
    internal sealed class DockGroup : IDisposable
    {
        private readonly DockConfig _config;
        private readonly Func<DockForm> _create;
        private readonly List<DockForm> _docks = new List<DockForm>();
        private DockForm _gesture;

        public DockGroup(DockConfig config, Func<DockForm> create)
        {
            _config = config; _create = create;
            Main = Add();
            _settle.Tick += (s, e) => ApplyDockLayout();
        }

        public DockForm Main { get; }
        public IReadOnlyList<DockForm> All => _docks;
        private static LocalState Local => LocalState.Current;

        private DockForm Add()
        {
            DockForm f = _create();
            f.Group = this;
            if (_docks.Count > 0) f.Text = "GirAncora " + (_docks.Count + 1);
            _docks.Add(f);
            return f;
        }

        /// <summary>Das Dock auf dem Monitor mit dem Mauszeiger, sonst irgendein sichtbares.</summary>
        public DockForm AtMouse
        {
            get
            {
                if (_docks.Count == 1) return Main;
                string here = Screen.FromPoint(Cursor.Position).DeviceName;
                List<DockForm> near = _docks.Where(d => d.Home.DeviceName == here).ToList();
                return near.FirstOrDefault(d => d.IsOverDock(Cursor.Position)) ?? near.FirstOrDefault(d => d.Visible && !d.IsGuest) ?? near.FirstOrDefault() ?? _docks.FirstOrDefault(d => d.Visible) ?? Main;
            }
        }

        // ------------------------------------------------------------------ Verteilen

        /// <summary>Docks auf die angeschlossenen Monitore verteilen; wo sich nichts ändert, bleibt das Fenster, wie es ist.</summary>
        public void Arrange()
        {
            if (Main.DialogOpen) return; // der Dialog kann zu einem Dock gehören, das gleich verschwindet; die Uhr in TrayApp fragt wieder
            bool shown = _docks.Any(d => d.Visible);
            List<Screen> screens = Screen.AllScreens.OrderByDescending(s => s.Primary).ThenBy(s => s.Bounds.Left).ToList();
            Monitors.Track(Local, screens.Select(Monitors.KeyOf).ToList());
            if (Local.Monitors == MonitorMode.One)
            {
                foreach (DockForm d in _docks.Skip(1).ToList()) Remove(d);
                Main.Assign(null);
                return;
            }
            List<MonitorDock> wanted = screens.Select(s => Monitors.SlotOf(Monitors.KeyOf(s))).Where(m => Local.Monitors == MonitorMode.All || m.On).ToList();
            // Ist keiner der ausgewählten Monitore da, etwa unterwegs, bleibt das Dock auf dem Hauptmonitor erreichbar.
            if (wanted.Count == 0) wanted.Add(Monitors.SlotOf(Monitors.KeyOf(screens[0])));
            // Abgesteckte nur, wenn ihr Inhalt sonst nirgends mehr zu sehen wäre.
            foreach (MonitorDock guest in Local.MonitorDocks.Where(m => m.Guest && (Local.Monitors == MonitorMode.All || m.On)).ToList())
                if (wanted.All(w => IdOf(w) != IdOf(guest))) wanted.Add(guest);

            var free = _docks.Where(d => d.Slot == null || !wanted.Contains(d.Slot)).ToList();
            foreach (MonitorDock slot in wanted.Where(w => _docks.All(d => d.Slot != w)).ToList())
            {
                DockForm d = free.Contains(Main) ? Main : free.FirstOrDefault();
                free.Remove(d);
                bool fresh = d == null;
                if (fresh) d = Add();
                d.Assign(slot);
                if (fresh && shown && _config.Settings.AlwaysOpen) d.ShowDock(quiet: true);
            }
            if (free.Remove(Main)) { MonitorDock own = _docks.First(d => d != Main && !free.Contains(d)).Slot; free.Add(_docks.First(d => d.Slot == own && d != Main)); Main.Assign(own); } // Main gibt es immer
            foreach (DockForm d in free) Remove(d);
            foreach (DockForm d in _docks) { d.SyncSlot(); d.ScreensChanged(); }
        }

        private string IdOf(MonitorDock m)
        {
            string id = m.Dock ?? Local.ActiveDock ?? "";
            return _config.DockIds().Contains(id) ? id : _config.DefaultId;
        }

        public void UseProfile(MonitorProfile profile) { Monitors.Use(Local, profile); Local.Save(); Arrange(); AutoLayout(); }

        /// <summary>Nach einem Wechsel der Monitore oder des Profils die offenen Fenster ordnen, wenn ein Layout dafür vorgesehen ist.</summary>
        public void AutoLayout()
        {
            List<string> now = Layouts.MonitorsNow();
            WindowLayout layout = Layouts.ForMonitors(Layouts.Active, now, Monitors.ProfilesFor(Local, now).Find(p => p.Active)?.Name ?? "");
            if (layout != null) Main.ApplyLayout(layout, layout.AutoStart, true);
        }

        private readonly System.Windows.Forms.Timer _settle = new System.Windows.Forms.Timer { Interval = 1500 };
        private string _reached;

        /// <summary>Erst wenn das Dock stehen bleibt: Beim Blättern mit dem Mausrad soll nicht jedes seine Fenster ordnen.</summary>
        public void DockReached(string id) { _reached = id; _settle.Stop(); if (Layouts.Active.Any(l => l.Dock == id)) _settle.Start(); }

        private void ApplyDockLayout()
        {
            _settle.Stop();
            WindowLayout layout = Layouts.Active.Find(l => l.Dock == _reached);
            if (layout != null) Main.ApplyLayout(layout, layout.AutoStart, true);
        }

        /// <summary>Zeitpläne; während einer Präsentation oder eines Films wartet das Layout, solange es noch fällig ist.</summary>
        public void RunSchedule()
        {
            WindowLayout layout = Layouts.Due(Layouts.Active, DateTime.Now);
            if (layout == null || Main.DialogOpen) return;
            IntPtr front = Native.GetForegroundWindow();
            if (front != IntPtr.Zero && AppWindows.IsFullscreen(front, Screen.FromHandle(front).Bounds)) return;
            layout.LastRun = DateTime.Now;
            Local.Save();
            Main.ApplyLayout(layout, layout.AutoStart, true);
        }

        private void Remove(DockForm d) { _docks.Remove(d); d.Group = null; d.HideDock(); d.Dispose(); }

        /// <summary>Platz für das Dock eines abgesteckten Monitors: möglichst nicht auf einem anderen.</summary>
        public Point GuestCenter(DockForm guest)
        {
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            List<Point> taken = _docks.Where(d => d != guest && d.Slot != null && d.Home.Primary).Select(d => d.IsGuest ? d.Center : d.Slot.Center(Screen.PrimaryScreen.Bounds)).ToList();
            var places = new[] { new Point(50, 50), new Point(22, 50), new Point(78, 50), new Point(22, 25), new Point(78, 25), new Point(22, 78), new Point(78, 78) }
                .Select(p => new Point(area.Left + area.Width * p.X / 100, area.Top + area.Height * p.Y / 100));
            return places.OrderByDescending(p => taken.Count == 0 ? 0 : taken.Min(t => (long)(t.X - p.X) * (t.X - p.X) + (long)(t.Y - p.Y) * (t.Y - p.Y))).First();
        }

        /// <summary>Das Dock wurde auf einen anderen Monitor gezogen: Ist dort noch keines, zieht es um, sonst kehrt es zurück.</summary>
        public void Moved(DockForm d, Point center)
        {
            Screen to = Screen.FromPoint(center);
            MonitorDock target = Monitors.SlotOf(Monitors.KeyOf(to));
            if (Local.Monitors == MonitorMode.All || _docks.Any(o => o != d && o.Slot == target)) { d.GoHome(); d.ShowHint(L.T("MonitorTaken", Monitors.NumberOf(to)), 3); return; }
            target.On = true; target.Dock = d.Slot.Dock; target.Guest = false;
            target.Remember(center, to.Bounds);
            d.Slot.On = d.Slot.Guest = false;
            d.Assign(target);
            Local.Save();
        }

        // ------------------------------------------------------------------ Gemeinsames

        public bool Visible => _docks.Any(d => d.Visible);

        /// <summary>Auslöser: Dauerhaft offene Docks gehen gemeinsam auf und zu, sonst zählt das unter der Maus.</summary>
        public void Toggle()
        {
            Settings s = _config.Settings;
            if (_docks.Count == 1 || !s.AlwaysOpen || s.Layer == DockLayer.Desktop && Visible) { AtMouse.Toggle(); return; }
            if (Main.DialogOpen) return;
            if (_docks.Any(d => d.Visible)) foreach (DockForm d in _docks) { if (d.Visible) d.HideDock(); }
            else ShowAll();
        }

        /// <summary>Griff am Rand: Das Dock kommt dort heraus. Liegt es offen, geht es zu oder nach vorn.</summary>
        public void OpenAt(Point at, Rectangle beside = default)
        {
            DockForm target = _docks.FirstOrDefault(d => d.Home.Bounds.Contains(at)) ?? Main;
            if (target.Slot != null || target.Visible) { if (_config.Settings.AlwaysOpen && _config.Settings.Layer == DockLayer.Front && target.Visible) target.BringToFront(); else target.Toggle(); return; }
            target.ShowDockAt(at, beside);
        }

        public void ShowAll(bool quiet = false)
        {
            DockForm target = AtMouse;
            if (_config.Settings.AlwaysOpen) foreach (DockForm d in _docks.Where(d => d != target && !d.Visible)) d.ShowDock(quiet: true);
            target.ShowDock(quiet: quiet);
        }

        /// <summary>Eigene Taste eines Docks: Ist es irgendwo zu sehen, dort, sonst auf dem Monitor mit der Maus.</summary>
        public void ToggleDock(string id) { (_docks.FirstOrDefault(d => d.Visible && d.DockId == id) ?? AtMouse).ToggleDock(id); }

        public void StartGesture() { _gesture = AtMouse; _gesture.StartGesture(); }
        public void EndGesture() { DockForm d = _gesture; _gesture = null; if (d != null && !d.IsDisposed) d.EndGesture(); }

        /// <summary>In einem Dock wurde etwas geändert; zeigt ein anderes denselben Inhalt, zieht es nach.</summary>
        public void ContentChanged(DockForm by) { foreach (DockForm d in _docks.Where(d => d != by).ToList()) d.ContentChanged(); }

        public void Each(Action<DockForm> action) { foreach (DockForm d in _docks.ToList()) if (!d.IsDisposed) action(d); }

        public void Dispose() { _settle.Dispose(); foreach (DockForm d in _docks) { d.Group = null; d.Dispose(); } }
    }
}
