using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GirAncora
{
    internal enum Reach { Unknown, Up, Down }

    /// <summary>
    /// Prüft per TCP, ob Server antworten. Gefragt wird nur, was ein sichtbares Dock gerade braucht, und nur solange jemand am PC ist.
    /// Es werden keine Daten geschickt und keine Kennwörter gespeichert; die Anmeldung übernehmen Windows und der Browser.
    /// </summary>
    internal static class ServerWatch
    {
        private sealed class Entry { public Reach State; public DateTime Next; public bool Busy; public readonly ServerHistory History = new ServerHistory(); }
        private static readonly Dictionary<string, Entry> Known = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        private static readonly SemaphoreSlim Slots = new SemaphoreSlim(8);
        private static DateTime _saved = DateTime.UtcNow;
        private static bool _dirty;
        /// <summary>Kommt aus einem Hintergrund-Thread.</summary>
        public static event Action Changed;

        private static string FilePath => Path.Combine(LocalState.Folder, "Server.txt");

        public static Reach Of(string address)
        {
            if (string.IsNullOrWhiteSpace(address) || !Features.On(Features.Servers) || Paused(address)) return Reach.Unknown;
            lock (Known) return Known.TryGetValue(address, out Entry e) ? e.State : Reach.Unknown;
        }

        /// <summary>Kopie des Verlaufs, damit die Anzeige nicht mit einer laufenden Prüfung zusammenstößt.</summary>
        public static ServerHistory HistoryOf(string address)
        {
            lock (Known) return address != null && Known.TryGetValue(address, out Entry e) ? e.History.Copy() : new ServerHistory();
        }

        /// <summary>always: auch, wenn gerade niemand am PC ist.</summary>
        public static void Want(IEnumerable<string> addresses, bool always = false)
        {
            if (!Features.On(Features.Servers) || !always && Native.IdleSeconds() > 600) return;
            foreach (string a in addresses.Where(a => !string.IsNullOrWhiteSpace(a)).Distinct(StringComparer.OrdinalIgnoreCase).ToList())
            {
                Entry e;
                lock (Known)
                {
                    if (!Known.TryGetValue(a, out e)) Known[a] = e = new Entry();
                    if (e.Busy || DateTime.UtcNow < e.Next || Paused(a)) continue;
                    e.Busy = true;
                }
                Task.Run(() => Check(a, e));
            }
        }

        // Wartungsfenster: keine Prüfung, kein Eintrag im Verlauf
        private static readonly Dictionary<string, DateTime> Rest = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        public static bool Paused(string address) { lock (Rest) return address != null && Rest.TryGetValue(address, out DateTime until) && DateTime.UtcNow < until; }
        public static void Pause(string address, DateTime? until) { lock (Rest) if (until is DateTime t) Rest[address] = t; else Rest.Remove(address); Changed?.Invoke(); }

        private static async Task Check(string address, Entry e)
        {
            bool online = NetworkInterface.GetIsNetworkAvailable();
            int ms = await Probe(address).ConfigureAwait(false);
            // Ein einzelner Aussetzer ist noch kein Ausfall; ohne Netz weiß es niemand.
            if (ms < 0 && online)
            {
                await Task.Delay(3000).ConfigureAwait(false);
                ms = await Probe(address).ConfigureAwait(false);
                online = NetworkInterface.GetIsNetworkAvailable();
            }
            bool changed;
            lock (Known)
            {
                Reach state = ms >= 0 ? Reach.Up : online ? Reach.Down : Reach.Unknown;
                changed = state != e.State;
                e.State = state;
                e.History.Add(DateTime.UtcNow, state, ms);
                e.Next = DateTime.UtcNow.AddSeconds(28);
                e.Busy = false;
                _dirty = true;
            }
            if (changed) Changed?.Invoke();
        }

        /// <summary>Dauer des Verbindungsaufbaus in Millisekunden, -1 ohne Antwort.</summary>
        private static async Task<int> Probe(string address)
        {
            if (!Servers.TryParse(address, out string host, out int port)) return -1;
            await Slots.WaitAsync().ConfigureAwait(false);
            try
            {
                using (var client = new TcpClient()) using (var limit = new CancellationTokenSource(3000))
                {
                    var time = System.Diagnostics.Stopwatch.StartNew();
                    await client.ConnectAsync(host, port, limit.Token).ConfigureAwait(false);
                    return (int)time.ElapsedMilliseconds;
                }
            }
            catch (Exception ex) when (ex is SocketException || ex is OperationCanceledException || ex is IOException || ex is ArgumentException || ex is InvalidOperationException) { return -1; }
            finally { Slots.Release(); }
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                lock (Known)
                {
                    Entry e = null;
                    foreach (string line in File.ReadLines(FilePath))
                    {
                        string[] p = line.Split('\t');
                        if (p[0] == "S" && p.Length == 5) { Known[p[1]] = e = new Entry(); e.History.ReadOutage(p); }
                        else if (p[0] == "B" && p.Length == 5) e?.History.ReadSlot(p);
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { ErrorLog.Write(ex); }
        }

        public static void SaveIfDue() { if ((DateTime.UtcNow - _saved).TotalMinutes >= 5) Save(); }

        public static void Save()
        {
            var lines = new List<string>();
            lock (Known)
            {
                if (!_dirty) return;
                _dirty = false; _saved = DateTime.UtcNow;
                foreach (KeyValuePair<string, Entry> k in Known) lines.AddRange(k.Value.History.Lines(k.Key));
            }
            try
            {
                Directory.CreateDirectory(LocalState.Folder);
                File.WriteAllLines(FilePath + ".tmp", lines);
                File.Move(FilePath + ".tmp", FilePath, true);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { ErrorLog.Write(ex); }
        }
    }

    /// <summary>24 Stunden in Fünf-Minuten-Stücken und der letzte Ausfall. Zeiten in UTC. Nicht geprüfte Stücke fehlen einfach.</summary>
    internal sealed class ServerHistory
    {
        public const int Count = 288;
        internal struct Slot { public int Up, Down; public long Sum; }
        private Dictionary<long, Slot> _slots = new Dictionary<long, Slot>();

        /// <summary>Letzte Messung; -1 ohne.</summary>
        public int Ms { get; private set; } = -1;
        public DateTime? From { get; private set; }
        public DateTime? To { get; private set; }
        /// <summary>Zuletzt sicher ausgefallen. Liegt es weit vor To, wurde dazwischen nicht geprüft.</summary>
        private DateTime _seen;

        public static long Now => At(DateTime.UtcNow);
        private static long At(DateTime utc) { return utc.Ticks / TimeSpan.TicksPerMinute / 5; }
        public static DateTime Start(long slot) { return new DateTime(slot * 5 * TimeSpan.TicksPerMinute, DateTimeKind.Utc); }

        public ServerHistory Copy() { var c = (ServerHistory)MemberwiseClone(); c._slots = new Dictionary<long, Slot>(_slots); return c; }

        public Slot? this[long slot] => _slots.TryGetValue(slot, out Slot s) ? s : (Slot?)null;

        public void Add(DateTime utc, Reach state, int ms)
        {
            Ms = state == Reach.Up ? ms : -1;
            if (state == Reach.Unknown) return;
            long key = At(utc);
            _slots.TryGetValue(key, out Slot s);
            if (state == Reach.Up) { s.Up++; s.Sum += ms; } else s.Down++;
            _slots[key] = s;
            foreach (long old in _slots.Keys.Where(k => k <= key - Count).ToList()) _slots.Remove(old);
            if (state == Reach.Down) { if (From == null || To != null) { From = utc; To = null; } _seen = utc; }
            else if (From != null && To == null) To = utc;
        }

        /// <summary>Dauer des letzten Ausfalls. AtLeast: Das Ende lag irgendwo in einer Lücke ohne Prüfung.</summary>
        public (TimeSpan Length, bool AtLeast) Outage(DateTime utc)
        {
            if (From == null) return (TimeSpan.Zero, false);
            bool gap = (To ?? utc) - _seen > TimeSpan.FromMinutes(5);
            return ((gap ? _seen : To ?? utc) - From.Value, gap);
        }

        public IEnumerable<string> Lines(string address)
        {
            long now = Now;
            List<KeyValuePair<long, Slot>> slots = _slots.Where(s => s.Key > now - Count).OrderBy(s => s.Key).ToList();
            if (slots.Count == 0 && (From == null || (DateTime.UtcNow - From.Value).TotalDays > 30)) yield break;
            yield return string.Join("\t", "S", address, From?.Ticks ?? 0, To?.Ticks ?? 0, _seen.Ticks);
            foreach (KeyValuePair<long, Slot> s in slots) yield return string.Join("\t", "B", s.Key, s.Value.Up, s.Value.Down, s.Value.Sum);
        }

        internal void ReadOutage(string[] p)
        {
            DateTime? Time(string t) => long.TryParse(t, out long v) && v > 0 && v <= DateTime.MaxValue.Ticks ? new DateTime(v, DateTimeKind.Utc) : (DateTime?)null;
            From = Time(p[2]); To = Time(p[3]); _seen = Time(p[4]) ?? From ?? DateTime.MinValue;
        }

        internal void ReadSlot(string[] p)
        {
            if (long.TryParse(p[1], out long key) && key > Now - Count && key <= Now && int.TryParse(p[2], out int up) && int.TryParse(p[3], out int down) && long.TryParse(p[4], out long sum))
                _slots[key] = new Slot { Up = up, Down = down, Sum = sum };
        }
    }

    /// <summary>Einträge für Remotedesktop und Weboberflächen.</summary>
    internal static class Servers
    {
        /// <summary>Was die Funktion "Server" zeigt oder ausblendet. Liest keine Dateien.</summary>
        public static bool IsServer(DockItem item) { return item.Kind == ItemKind.Shortcut && (item.Check != null || item.ExpandedTarget.EndsWith(".rdp", StringComparison.OrdinalIgnoreCase) || SessionHost(item) != null); }

        public static List<DockItem> All(DockConfig config)
        {
            var found = new List<DockItem>();
            void Walk(DockItem i) { if (IsServer(i)) found.Add(i); foreach (DockItem c in i.Children) Walk(c); }
            foreach (DockItem root in config.Roots.Concat(Policy.Current.Docks.Select(d => d.Root))) Walk(root);
            // Derselbe Server in zwei Docks ist trotzdem nur einer
            return found.GroupBy(i => (i.Target + " " + i.Arguments).ToUpperInvariant()).Select(g => g.First()).ToList();
        }

        /// <summary>Verbinden: eine offene Sitzung nach vorn holen, sonst starten.</summary>
        public static void Connect(DockItem item, Action<string> onError)
        {
            IntPtr session = OpenSession(item);
            if (session != IntPtr.Zero) { AppWindows.Activate(session); return; }
            item.Foreign = false;
            Launcher.Start(item, item.RunAsAdmin, onError);
        }

        internal const string Rdp = @"%windir%\System32\mstsc.exe";
        public const int RdpPort = 3389;

        /// <summary>"server", "server:3390", "10.0.0.5" oder "[fe80::1]:3389".</summary>
        public static bool TryParse(string text, out string host, out int port, int normal = RdpPort)
        {
            host = (text ?? "").Trim(); port = normal;
            int colon = host.LastIndexOf(':');
            bool v6 = host.StartsWith("[", StringComparison.Ordinal);
            if (colon > 0 && (v6 ? host[colon - 1] == ']' : host.IndexOf(':') == colon))
            {
                if (!int.TryParse(host.Substring(colon + 1), out port) || port < 1 || port > 65535) return false;
                host = host.Substring(0, colon);
            }
            string bare = host.Trim('[', ']');
            if (Uri.CheckHostName(bare) == UriHostNameType.Unknown) return false;
            host = bare;
            return true;
        }

        private static string Join(string host, int port) { return (host.Contains(':') ? "[" + host + "]" : host) + ":" + port; }

        public static DockItem Desktop(string name, string address, bool full, bool admin)
        {
            if (!TryParse(address, out string host, out int port)) return null;
            string to = port == RdpPort && !host.Contains(':') ? host : Join(host, port);
            return new DockItem { Name = string.IsNullOrWhiteSpace(name) ? host : name.Trim(), Target = Rdp, Arguments = "/v:" + to + (full ? " /f" : "") + (admin ? " /admin" : ""), Check = Join(host, port) };
        }

        public static DockItem Web(string name, string address)
        {
            string text = (address ?? "").Trim();
            if (!text.Contains("://")) text = "https://" + text;
            if (!Uri.TryCreate(text, UriKind.Absolute, out Uri u) || u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeHttps || u.Host.Length == 0) return null;
            return new DockItem { Name = string.IsNullOrWhiteSpace(name) ? u.Host : name.Trim(), Target = text, Check = CheckOf(u) };
        }

        private static string CheckOf(Uri u) { return Join(u.Host.Trim('[', ']'), u.Port); }

        /// <summary>Verknüpfung auf eine .rdp-Datei; geprüft wird die Adresse darin.</summary>
        public static DockItem FromRdp(string file)
        {
            var item = new DockItem { Name = Path.GetFileNameWithoutExtension(file), Target = file };
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in File.ReadLines(file).Take(500))
            {
                string[] p = line.Split(new[] { ':' }, 3); // full address:s:server:3389
                if (p.Length == 3) values[p[0].Trim()] = p[2].Trim();
            }
            string Get(string key) => values.TryGetValue(key, out string v) ? v : "";
            // Über ein Gateway ist der Server von hier aus gar nicht direkt zu erreichen.
            bool gateway = Get("gatewayhostname").Length > 0 && (Get("gatewayusagemethod") == "1" || Get("gatewayusagemethod") == "2");
            int normal = int.TryParse(Get("server port"), out int n) && n > 0 && n < 65536 ? n : RdpPort;
            if (!gateway && TryParse(Get("full address"), out string host, out int port, normal)) item.Check = Join(host, port);
            return item;
        }

        /// <summary>Adresse, die zu diesem Eintrag passt; null, wenn es kein Server ist.</summary>
        public static string CheckFor(DockItem item)
        {
            if (item.Kind != ItemKind.Shortcut) return null;
            string target = item.ExpandedTarget;
            if (item.IsUrl) return Uri.TryCreate(target, UriKind.Absolute, out Uri u) && u.Host.Length > 0 ? CheckOf(u) : null;
            if (target.EndsWith(".rdp", StringComparison.OrdinalIgnoreCase))
                try { return FromRdp(target).Check; } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return null; }
            string to = SessionHost(item);
            return to != null && TryParse(to, out string host, out int port) ? Join(host, port) : null;
        }

        /// <summary>Ohne die Datei zu lesen, also auch für das Menü schnell genug.</summary>
        public static bool CanCheck(DockItem item) { return item.Kind == ItemKind.Shortcut && (item.Check != null || item.IsUrl || item.ExpandedTarget.EndsWith(".rdp", StringComparison.OrdinalIgnoreCase) || SessionHost(item) != null); }

        private static string SessionHost(DockItem item)
        {
            return Path.GetFileName(item.ExpandedTarget).Equals("mstsc.exe", StringComparison.OrdinalIgnoreCase) && (item.Arguments ?? "").StartsWith("/v:", StringComparison.OrdinalIgnoreCase)
                ? item.Arguments.Substring(3).Split(' ')[0] : null;
        }

        /// <summary>Schon offene Sitzung zu genau diesem Server; ihr Fenstertitel beginnt mit Dateiname oder Adresse.</summary>
        public static IntPtr OpenSession(DockItem item)
        {
            if (item.Kind != ItemKind.Shortcut || item.IsUrl) return IntPtr.Zero;
            string target = item.ExpandedTarget, title;
            if (target.EndsWith(".rdp", StringComparison.OrdinalIgnoreCase)) title = Path.GetFileNameWithoutExtension(target);
            else if (SessionHost(item) is string to) title = to;
            else return IntPtr.Zero;
            return AppWindows.FindTitled("mstsc.exe", title);
        }
    }

    /// <summary>Server von Hand eintragen oder .rdp-Dateien übernehmen.</summary>
    internal sealed class ServerForm : Form
    {
        private readonly RadioButton _rdp = new RadioButton { Text = L.T("ServerRdp"), AutoSize = true, Checked = true }, _web = new RadioButton { Text = L.T("ServerWeb"), AutoSize = true, Margin = new Padding(16, 3, 3, 3) };
        private readonly TextBox _address = new TextBox { Width = 320 }, _name = new TextBox { Width = 320 };
        private readonly CheckBox _full = new Toggle { Text = L.T("ServerFull"), AutoSize = true, Checked = true }, _admin = new Toggle { Text = L.T("ServerAdmin"), AutoSize = true };
        private readonly CheckBox _check = new Toggle { Text = L.T("ServerCheck"), AutoSize = true, Checked = true }, _group = new Toggle { Text = L.T("ServerInGroup"), AutoSize = true, Checked = true };

        public List<DockItem> Items { get; } = new List<DockItem>();
        public bool InGroup => _group.Checked;

        public ServerForm()
        {
            Dialogs.Setup(this, L.T("ServerTitle"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(2);
            var kind = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 2, 0, 4) };
            kind.Controls.Add(_rdp); kind.Controls.Add(_web);
            int row = 0;
            void Add(string caption, Control c) { if (caption != null) t.Controls.Add(Dialogs.Caption(caption), 0, row); t.Controls.Add(c, 1, row++); }
            Add(L.T("ServerKind"), kind);
            Add(L.T("ServerAddress"), _address);
            var example = new Label { AutoSize = true, Tag = "hinweis", Margin = new Padding(3, 0, 3, 4) };
            Add(null, example);
            Add(L.T("Name"), _name);
            Add(null, _full); Add(null, _admin); Add(null, _check); Add(null, _group);
            Add(null, new Label { Text = L.T("ServerHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(340, 0), Margin = new Padding(3, 8, 3, 4) });
            var import = new Button { Text = L.T("ServerImport"), AutoSize = true, MinimumSize = new Size(0, 28), Margin = new Padding(3, 4, 3, 6) };
            import.Click += (s, e) => Import();
            Add(null, import);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this, L.T("Add")));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            void Kind()
            {
                _full.Visible = _admin.Visible = _rdp.Checked;
                example.Text = _rdp.Checked ? "server01  ·  10.0.0.5:3389" : "https://nas:5001";
            }
            _rdp.CheckedChanged += (s, e) => Kind();
            Kind();
            Shown += (s, e) => _address.Select();
        }

        private void Import()
        {
            using (var dialog = new OpenFileDialog { Filter = L.T("ServerRdp") + "|*.rdp", Multiselect = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                var failed = new List<string>();
                foreach (string file in dialog.FileNames)
                    try { DockItem i = Servers.FromRdp(file); if (!_check.Checked) i.Check = null; Items.Add(i); }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { failed.Add(Path.GetFileName(file)); }
                if (failed.Count > 0) Dialogs.Error(this, L.T("AddFailed", string.Join(", ", failed)));
            }
            if (Items.Count > 0) DialogResult = DialogResult.OK;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK || Items.Count > 0) return;
            DockItem item = _rdp.Checked ? Servers.Desktop(_name.Text, _address.Text, _full.Checked, _admin.Checked) : Servers.Web(_name.Text, _address.Text);
            if (item == null) { Dialogs.Error(this, L.T("ServerBad")); e.Cancel = true; return; }
            if (!_check.Checked) item.Check = null;
            Items.Add(item);
        }
    }
}
