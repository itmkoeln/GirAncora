using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    public enum RuleKind { Time, Program, Network, Monitors, RemoteDesktop, Battery, FileExists, Desktop }

    /// <summary>Eine Bedingung, unter der ein Dock von selbst erscheint.</summary>
    public class DockRule
    {
        [XmlAttribute] public RuleKind Kind { get; set; }
        /// <summary>Umkehren: gilt, wenn die Bedingung nicht zutrifft.</summary>
        [XmlAttribute, DefaultValue(false)] public bool Not { get; set; }
        /// <summary>Programme oder Netzwerke mit ";" getrennt, Zahl der Monitore, Dateipfad oder Zeitraum "08:00-17:00".</summary>
        [XmlAttribute] public string Value { get; set; } = "";
        /// <summary>Nur bei Time: Bit 0 = Sonntag bis Bit 6 = Samstag, wie DayOfWeek.</summary>
        [XmlAttribute, DefaultValue(0x7F)] public int Days { get; set; } = 0x7F;

        /// <summary>Anschluss an die vorige Bedingung.</summary>
        [XmlAttribute, DefaultValue(RuleJoin.Auto)] public RuleJoin Join { get; set; }

        /// <summary>Und bindet stärker als oder. Ohne Bedingung trifft nichts zu.</summary>
        internal static bool Hold(IReadOnlyList<DockRule> rules, bool all, Surroundings now)
        {
            bool block = rules.Count > 0;
            for (int i = 0; i < rules.Count; i++)
            {
                bool or = i > 0 && (rules[i].Join == RuleJoin.Or || rules[i].Join == RuleJoin.Auto && !all);
                if (or) { if (block) return true; block = true; }
                block = block && rules[i].Matches(now);
            }
            return block;
        }

        public DockRule Clone() { return (DockRule)MemberwiseClone(); }

        public bool Matches(Surroundings now) { return Holds(now) != Not; }

        private bool Holds(Surroundings now)
        {
            switch (Kind)
            {
                case RuleKind.Time: return InPeriod(now.Time);
                case RuleKind.Program: return Parts().Any(p => SameProgram(p, now.Program));
                case RuleKind.Network: return Parts().Any(p => now.Networks.Contains(p, StringComparer.OrdinalIgnoreCase));
                case RuleKind.Monitors: return int.TryParse(Value, out int count) && now.Monitors == count;
                case RuleKind.RemoteDesktop: return now.RemoteDesktop;
                case RuleKind.Battery: return now.Battery;
                case RuleKind.Desktop: return Parts().Any(p => p.Equals(now.Desktop, StringComparison.CurrentCultureIgnoreCase) || int.TryParse(p, out int n) && n == now.DesktopNumber);
                case RuleKind.FileExists: return now.FileExists(Environment.ExpandEnvironmentVariables(Value ?? "").Trim().Trim('"'));
                default: return false;
            }
        }

        private IEnumerable<string> Parts() { return (Value ?? "").Split(';').Select(p => p.Trim()).Where(p => p.Length > 0); }

        private static bool SameProgram(string wanted, string running)
        {
            return running.Length > 0 && Path.GetFileNameWithoutExtension(wanted).Equals(Path.GetFileNameWithoutExtension(running), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Zeiträume über Mitternacht gehören zum Tag, an dem sie beginnen.</summary>
        private bool InPeriod(DateTime time)
        {
            if (!TryPeriod(Value, out TimeSpan from, out TimeSpan to)) return false;
            bool Day(DayOfWeek d) => (Days & (1 << (int)d)) != 0;
            TimeSpan t = time.TimeOfDay;
            if (from < to) return Day(time.DayOfWeek) && t >= from && t < to;
            return Day(time.DayOfWeek) && t >= from || Day(time.AddDays(-1).DayOfWeek) && t < to;
        }

        public static bool TryPeriod(string text, out TimeSpan from, out TimeSpan to)
        {
            from = to = TimeSpan.Zero;
            string[] p = (text ?? "").Split('-');
            return p.Length == 2 && TimeSpan.TryParseExact(p[0].Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out from)
                && TimeSpan.TryParseExact(p[1].Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out to);
        }
    }

    /// <summary>Ein zusätzliches Dock neben dem Standard-Dock.</summary>
    [XmlInclude(typeof(PolicyDock))]
    public class DockPage
    {
        [XmlAttribute] public string Id { get; set; } = Guid.NewGuid().ToString("N").Substring(0, 8);
        /// <summary>Systemweite Taste wie bei ShortcutBinding; 0 = keine.</summary>
        [XmlAttribute, DefaultValue(0)] public int Keys { get; set; }
        [XmlAttribute, DefaultValue(false)] public bool Win { get; set; }
        /// <summary>true: alle Bedingungen müssen zutreffen, false: eine genügt.</summary>
        [XmlAttribute, DefaultValue(false)] public bool All { get; set; }
        public List<DockRule> Rules { get; set; } = new List<DockRule>();
        public bool ShouldSerializeRules() { return Rules != null && Rules.Count > 0; }
        public DockItem Root { get; set; } = new DockItem { Kind = ItemKind.Group };
        /// <summary>Eigenes Design; null = wie in den Einstellungen.</summary>
        [XmlIgnore] public DockDesign? Design { get => OwnDesign > 0 ? (DockDesign)(OwnDesigns.First + OwnDesign) : DesignBase; set { OwnDesign = value is DockDesign d && OwnDesigns.Is(d) ? (int)d - OwnDesigns.First : 0; DesignBase = value == null ? (DockDesign?)null : OwnDesigns.BaseOf(value.Value); } }
        [XmlElement("Design")] public DockDesign? DesignBase { get; set; }
        public bool ShouldSerializeDesignBase() { return DesignBase != null; }
        [DefaultValue(0)] public int OwnDesign { get; set; }
        /// <summary>Nur in weitergegebenen Docks: das eigene Design dazu.</summary>
        public OwnDesign Shared { get; set; }
        public bool ShouldSerializeShared() { return Shared != null; }
        /// <summary>Deckkraft in Prozent, nur bei eigenem Design.</summary>
        public int? Opacity { get; set; }
        public bool ShouldSerializeOpacity() { return Design != null && Opacity != null; }
        [XmlIgnore] public int EffectiveOpacity => Math.Max(0, Math.Min(100, Opacity ?? 100 - Designs.Transparency(Design ?? DockDesign.Standard)));

        [XmlIgnore] public string Name => Root.Name;
        [XmlIgnore] internal Shortcut Shortcut { get => new Shortcut((System.Windows.Forms.Keys)Keys, Win); set { Keys = (int)value.Keys; Win = value.Win; } }

        public bool Matches(Surroundings now)
        {
            return DockRule.Hold(Rules, All, now);
        }
    }

    /// <summary>Alles, wonach Bedingungen fragen können, zu einem Zeitpunkt.</summary>
    public class Surroundings
    {
        public DateTime Time = DateTime.Now;
        public string Program = "";
        public IReadOnlyCollection<string> Networks = new string[0];
        public int Monitors = 1;
        public bool RemoteDesktop, Battery;
        public string Desktop = "";
        public int DesktopNumber;
        /// <summary>Liest nur, wonach gefragt wird. program: zuletzt benutztes Programm, falls gerade GirAncora selbst vorn ist.</summary>
        internal static Surroundings Read(List<RuleKind> kinds, ref string program)
        {
            var now = new Surroundings { Monitors = Screen.AllScreens.Length, RemoteDesktop = SystemInformation.TerminalServerSession };
            if (kinds.Contains(RuleKind.Battery)) now.Battery = SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline;
            if (kinds.Contains(RuleKind.Desktop) && VirtualDesktops.Now is VirtualDesktops.Desktop here) { now.Desktop = here.Name; now.DesktopNumber = here.Index + 1; }
            if (kinds.Contains(RuleKind.Network)) now.Networks = GirAncora.Networks.Connected();
            if (kinds.Contains(RuleKind.Program)) now.Program = program = AppWindows.ForegroundProgram() ?? program;
            return now;
        }
        public Func<string, bool> FileExists = path => path.Length > 0 && (File.Exists(path) || Directory.Exists(path));
    }

    /// <summary>
    /// Wählt das Dock nach den Bedingungen. Umgeschaltet wird nur, wenn sich das Ergebnis ändert;
    /// eine Wahl von Hand bleibt deshalb bis zum nächsten Ereignis bestehen.
    /// </summary>
    internal sealed class DockSwitcher : IDisposable
    {
        private readonly Func<DockConfig> _config;
        private readonly Action<string> _choose;
        private readonly SynchronizationContext _ui;
        private readonly System.Threading.Timer _timer;
        private int _busy;
        private bool _told;
        private string _last, _program = "";

        public DockSwitcher(Func<DockConfig> config, SynchronizationContext ui, Action<string> choose)
        {
            _config = config; _ui = ui; _choose = choose;
            _timer = new System.Threading.Timer(Check, null, 1500, 1500);
        }

        /// <summary>Nach geänderten Bedingungen neu entscheiden.</summary>
        public void Reset() { _last = null; }
        public void Dispose() { _timer.Dispose(); }
        /// <summary>Nicht erst beim nächsten Takt.</summary>
        public void Now() { ThreadPool.QueueUserWorkItem(Check); }

        private void Check(object state)
        {
            if (Interlocked.Exchange(ref _busy, 1) == 1) return;
            try
            {
                DockConfig config = _config();
                DockPage[] pages = config.Pages.ToArray();
                List<DockItem> items = ItemRules.With(config);
                bool docks = config.Settings.AutoSwitch && pages.Any(p => p.Rules.Count > 0);
                if (items.Count == 0) ItemRules.Decide(items, null);
                if (!docks) _last = null;
                AutoRule[] auto = AutoRules.Active();
                if (auto.Length == 0) AutoRules.Decide(auto, null);
                if (!docks && items.Count == 0 && auto.Length == 0) return;
                List<RuleKind> kinds = pages.SelectMany(p => p.Rules).Concat(items.SelectMany(i => i.Rules.ToArray())).Concat(auto.SelectMany(a => a.Rules.ToArray())).Select(r => r.Kind).Distinct().ToList();
                Surroundings now = Surroundings.Read(kinds, ref _program);
                if (items.Count > 0) ItemRules.Decide(items, now);
                if (auto.Length > 0) AutoRules.Decide(auto, now);
                if (!docks) return;
                string id = pages.FirstOrDefault(p => p.Matches(now))?.Id ?? config.DefaultId;
                if (id == _last) return;
                bool first = _last == null;
                _last = id;
                if (first && id == config.DefaultId) return; // beim Start ohne passende Bedingung bleibt das zuletzt gewählte Dock
                _ui.Post(_ => _choose(id), null);
            }
            catch (InvalidOperationException) { } // Liste wurde gerade bearbeitet: beim nächsten Mal
            catch (Exception ex) { if (!_told) { _told = true; ErrorLog.Write(ex); } } // im Takt eines Zeitgebers: was durchginge, beendete das Programm
            finally { _busy = 0; }
        }
    }

    /// <summary>Namen der verbundenen Netzwerke, wie Windows sie anzeigt (bei WLAN meist die SSID).</summary>
    internal static class Networks
    {
        private static string[] _names = new string[0];
        private static DateTime _read;
        private static bool _reported;
        private static volatile bool _stale = true;

        static Networks()
        {
            NetworkChange.NetworkAddressChanged += (s, e) => _stale = true;
            NetworkChange.NetworkAvailabilityChanged += (s, e) => _stale = true;
        }

        public static string[] Connected()
        {
            // Nach einem Wechsel braucht Windows etwas, bis der Name feststeht: deshalb zusätzlich regelmäßig.
            if (!_stale && DateTime.UtcNow - _read < TimeSpan.FromSeconds(15)) return _names;
            _stale = false;
            _read = DateTime.UtcNow;
            return _names = Read();
        }

        private static string[] Read()
        {
            var names = new List<string>();
            try
            {
                var manager = (INetworkListManager)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B"), true));
                IEnumNetworks list = manager.GetNetworks(1); // verbundene
                while (list.Next(1, out INetwork network, out int got) == 0 && got == 1) names.Add(network.GetName());
            }
            catch (Exception ex) when (ex is COMException || ex is InvalidCastException || ex is TypeLoadException || ex is UnauthorizedAccessException) { if (!_reported) { _reported = true; ErrorLog.Write(ex); } }
            string domain = IPGlobalProperties.GetIPGlobalProperties().DomainName;
            if (!string.IsNullOrEmpty(domain)) names.Add(domain);
            return names.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }

        [ComImport, Guid("DCB00000-570F-4A9B-8D69-199FDBA5723B"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
        private interface INetworkListManager { [return: MarshalAs(UnmanagedType.Interface)] IEnumNetworks GetNetworks(int flags); }

        [ComImport, Guid("DCB00003-570F-4A9B-8D69-199FDBA5723B"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
        private interface IEnumNetworks
        {
            [return: MarshalAs(UnmanagedType.IUnknown)] object NewEnum();
            [PreserveSig] int Next(int count, [MarshalAs(UnmanagedType.Interface)] out INetwork network, out int fetched);
        }

        [ComImport, Guid("DCB00002-570F-4A9B-8D69-199FDBA5723B"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
        private interface INetwork { [return: MarshalAs(UnmanagedType.BStr)] string GetName(); }
    }
}
