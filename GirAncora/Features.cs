using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Größere Funktionen, die sich ganz abschalten lassen. Was aus ist, verschwindet aus Dock, Menüs und Einstellungen; die Daten bleiben.</summary>
    internal static class Features
    {
        /// <summary>Erhöhen, wenn etwas dazukommt, nach dem gefragt werden soll.</summary>
        public const string Edition = "1.77";
        public const string Drives = Policy.Drives, Servers = "Servers", Layouts = "Layouts", Weather = Policy.Weather, Calendar = Policy.Calendar, Tasks = Policy.Tasks, Helpers = "Helpers", Recent = "RecentFiles", Rings = "Rings", Sound = "Sound", Desktops = "VirtualDesktops", Tech = "Tech", Tools = "Tools", Day = "Day", Present = "Present", Media = "Media", Play = "Play", Safety = "Safety", Places = "Places", Desk = "Desk", Displays = "Displays", Focus = "Focus", Monitors = "MonitorTools", Mood = "Mood", FileTools = "FileTools";
        public static readonly string[] All = { Drives, Servers, Layouts, Weather, Calendar, Tasks, Helpers, Displays, Focus, Monitors, Mood, FileTools, Rings, Sound, Desktops, Tech, Tools, Day, Present, Media, Safety, Places, Desk, Play, Recent };

        /// <summary>Beim ersten Start aus und in der Tour nach Themen einzeln einschaltbar.</summary>
        public static readonly string[] Optional = { Sound, Desktops, Tools, Day, Rings, Media, Desk, Present, Tech, Safety, Places, Play };

        private static readonly Settings None = new Settings();
        /// <summary>Gesetzt von TrayApp.</summary>
        public static Func<Settings> Settings = () => None;

        public static bool Offered(string feature) { return !Policy.Current.IsOff(feature); }
        public static bool On(string feature) { return Offered(feature) && !IsOff(Settings(), feature); }
        public static bool IsOff(Settings s, string feature) { return (s.FeaturesOff ?? "").Split(';').Contains(feature); }

        public static void Set(Settings s, string feature, bool on)
        {
            List<string> off = (s.FeaturesOff ?? "").Split(';').Where(f => f.Length > 0 && f != feature).ToList();
            if (!on) off.Add(feature);
            s.FeaturesOff = off.Count == 0 ? null : string.Join(";", off);
        }

        public static string Name(string feature)
        {
            switch (feature)
            {
                case Drives: return L.T("Drives");
                case Servers: return L.T("Servers");
                case Layouts: return L.T("LayoutsTitle");
                case Weather: return L.T("HelperWeather");
                case Calendar: return L.T("HelperCalendar");
                case Tasks: return L.T("HelperTasks");
                case Helpers: return L.T("FeatureHelpers");
                case Displays: return L.T("FeatureDisplays");
                case Focus: return L.T("FeatureFocus");
                case Monitors: return L.T("FeatureMonitors");
                case Mood: return L.T("FeatureMood");
                case FileTools: return L.T("FeatureFiles");
                case Rings: return L.T("FeatureRings");
                case Sound: return L.T("FeatureSound");
                case Desk: return L.T("FeatureDesk");
                case Places: return L.T("FeaturePlaces");
                case Safety: return L.T("FeatureSafety");
                case Play: return L.T("FeaturePlay");
                case Media: return L.T("FeatureMedia");
                case Present: return L.T("FeaturePresent");
                case Day: return L.T("FeatureDay");
                case Tools: return L.T("FeatureTools");
                case Tech: return L.T("FeatureTech");
                case Desktops: return L.T("Desktops");
                default: return L.T("RecentShow");
            }
        }

        /// <summary>Zu welcher Funktion ein Eintrag gehört; null = immer da.</summary>
        internal static string Of(DockItem item)
        {
            if (item.Kind == ItemKind.Shortcut) return GirAncora.Servers.IsServer(item) ? Servers : null;
            if (item.Kind != ItemKind.System) return null;
            if (Gadgets.Of(item.Target) is Gadget gadget) return gadget.Feature;
            if (item.Target == ServersForm.Action) return Servers;
            if (item.Target == GirAncora.Drives.Ring || GirAncora.Drives.Is(item.Target)) return Drives;
            if (GirAncora.Layouts.Is(item.Target)) return Layouts;
            if (item.Target == GirAncora.Helpers.Weather) return Weather;
            if (item.Target == GirAncora.Helpers.Calendar) return Calendar;
            if (item.Target == GirAncora.Helpers.Tasks) return Tasks;
            if (item.Target == GirAncora.Shelf.Action || item.Target == DownloadList.Action || Printers.Is(item)) return FileTools;
            if (item.Target == MostUsed.Action || item.Target == Projects.Action || item.Target == Bookmarks.Action) return Rings;
            if (GirAncora.Countdown.Is(item.Target)) return Calendar;
            switch (item.Target)
            {
                case SysLoad.Action: case GirAncora.Batteries.Action: case GirAncora.WorldClock.Action: return Displays;
                case GirAncora.Quiet.Action: case GirAncora.Pomodoro.Action: return Focus;
                case WindowSwap.Action: case ScreenDimmer.Action: case GirAncora.Brightness.Action: return Monitors;
            }
            return GirAncora.Helpers.Has(item.Target) ? Helpers : null;
        }

        public static bool Hides(DockItem item) { return Of(item) is string f && !On(f) || item.Kind == ItemKind.Group && item.Children.Count > 0 && item.Children.All(Hides); }

        public static bool IsIn(DockConfig config, string action) { return config.Roots.Any(r => Has(r, action)); }
        private static bool Has(DockItem i, string action) { return i.Kind == ItemKind.System && i.Target == action || i.Children.Any(c => Has(c, action)); }

        /// <summary>Legt ein Symbol ins Standard-Dock oder nimmt es überall heraus.</summary>
        public static void Put(DockConfig config, string action, bool on)
        {
            if (on == IsIn(config, action)) return;
            if (on) { config.Root.Children.Add(SystemActions.Item(action)); return; }
            void Clear(DockItem i) { i.Children.RemoveAll(c => c.Kind == ItemKind.System && c.Target == action); i.Children.ForEach(Clear); }
            foreach (DockItem root in config.Roots) Clear(root);
        }
    }

    /// <summary>Einmal nach der Einrichtung oder einem Update: Was vom Neuen darf es sein, und was brauchen Sie überhaupt?</summary>
    internal sealed class FeaturesForm : Form
    {
        public FeaturesForm(DockConfig config)
        {
            Settings s = config.Settings;
            Dialogs.Setup(this, L.T("FeaturesTitle"));
            ShowInTaskbar = true;
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Padding = new Padding(18, 12, 18, 6);
            Label Hint(string text) => new Label { Text = text, AutoSize = true, Tag = "hinweis", MaximumSize = new Size(470, 0), Margin = new Padding(3, 0, 3, 4) };
            Label Head(string text) { Label l = Dialogs.Heading(text); l.Margin = new Padding(3, 12, 3, 4); return l; }
            CheckBox ring = null, usb = null, grip = null;
            var icons = new Dictionary<string, CheckBox>();
            bool mayAdd = Policy.Current.OwnDocks && !Policy.Current.IsOff(Policy.CustomItems);
            t.Controls.Add(Head(L.T("FeaturesNew")));
            if (mayAdd && Features.Offered(Features.Rings))
                foreach (string a in new[] { MostUsed.Action, Projects.Action, Bookmarks.Action })
                    if (!Policy.Current.IsOff(Policy.SystemPrefix + a)) t.Controls.Add(icons[a] = new Toggle { Text = L.T("FeaturesIcon", SystemActions.Name(a)), AutoSize = true, Checked = Features.IsIn(config, a), Margin = new Padding(3, 2, 3, 2) });
            if (Touch.HasScreen) t.Controls.Add(grip = new Toggle { Text = L.T("FeaturesTouch"), AutoSize = true, Checked = LocalState.Current.Grip != EdgeMode.Off, Margin = new Padding(3, 2, 3, 2) });
            if (Features.Offered(Features.Drives))
            {
                ring = new Toggle { Text = L.T("DrivesRing"), AutoSize = true, Checked = Features.IsIn(config, GirAncora.Drives.Ring) };
                usb = new Toggle { Text = L.T("DrivesUsb"), AutoSize = true, Checked = s.UsbAppears, Enabled = !Policy.Current.IsLocked("UsbAppears") };
                if (mayAdd) t.Controls.Add(ring);
                t.Controls.Add(usb);
                t.Controls.Add(Hint(L.T("DrivesPinHint")));
            }
            t.Controls.Add(Hint(L.T("FeaturesMore")));
            t.Controls.Add(Head(L.T("FeaturesAll")));
            t.Controls.Add(Hint(L.T("FeaturesHint")));
            var boxes = new Dictionary<string, CheckBox>();
            foreach (string f in Features.All.Where(Features.Offered))
                t.Controls.Add(boxes[f] = new Toggle { Text = Features.Name(f), AutoSize = true, Checked = !Features.IsOff(s, f), Enabled = !Policy.Current.IsLocked("FeaturesOff"), Margin = new Padding(3, 2, 3, 2) });
            if (ring != null)
            {
                void Follow() { ring.Enabled = boxes[Features.Drives].Checked; usb.Enabled = ring.Enabled && !Policy.Current.IsLocked("UsbAppears"); }
                boxes[Features.Drives].CheckedChanged += (o, e) => Follow();
                Follow();
            }
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this, L.T("SetupDone")));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            FormClosing += (o, e) =>
            {
                if (DialogResult != DialogResult.OK) return;
                foreach (KeyValuePair<string, CheckBox> b in boxes) Features.Set(s, b.Key, b.Value.Checked);
                foreach (KeyValuePair<string, CheckBox> i in icons) Features.Put(config, i.Key, boxes[Features.Rings].Checked && i.Value.Checked);
                if (grip != null && grip.Checked != (LocalState.Current.Grip != EdgeMode.Off))
                {
                    LocalState.Current.Grip = grip.Checked ? EdgeMode.Right : EdgeMode.Off;
                    if (!Policy.Current.IsLocked("TouchPercent")) s.TouchPercent = grip.Checked ? 150 : 100;
                }
                if (ring == null) return;
                bool on = boxes[Features.Drives].Checked;
                if (ring.Parent != null) Features.Put(config, GirAncora.Drives.Ring, on && ring.Checked);
                s.UsbAppears = on && usb.Checked;
            };
        }
    }
}
