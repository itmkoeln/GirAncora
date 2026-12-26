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
        private sealed class Entry { public Reach State; public DateTime Next; public int Failed; public bool Busy; }
        private static readonly Dictionary<string, Entry> Known = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        private static readonly SemaphoreSlim Slots = new SemaphoreSlim(8);
        /// <summary>Kommt aus einem Hintergrund-Thread.</summary>
        public static event Action Changed;

        public static Reach Of(string address)
        {
            if (string.IsNullOrWhiteSpace(address)) return Reach.Unknown;
            lock (Known) return Known.TryGetValue(address, out Entry e) ? e.State : Reach.Unknown;
        }

        public static void Want(IEnumerable<string> addresses)
        {
            if (Native.IdleSeconds() > 600) return;
            foreach (string a in addresses.Where(a => !string.IsNullOrWhiteSpace(a)).Distinct(StringComparer.OrdinalIgnoreCase).ToList())
            {
                Entry e;
                lock (Known)
                {
                    if (!Known.TryGetValue(a, out e)) Known[a] = e = new Entry();
                    if (e.Busy || DateTime.UtcNow < e.Next) continue;
                    e.Busy = true;
                }
                Task.Run(() => Check(a, e));
            }
        }

        private static async Task Check(string address, Entry e)
        {
            bool online = NetworkInterface.GetIsNetworkAvailable(), up = false;
            if (Servers.TryParse(address, out string host, out int port))
            {
                await Slots.WaitAsync().ConfigureAwait(false);
                try
                {
                    using (var client = new TcpClient()) using (var limit = new CancellationTokenSource(3000))
                    {
                        await client.ConnectAsync(host, port, limit.Token).ConfigureAwait(false);
                        up = true;
                    }
                }
                catch (Exception ex) when (ex is SocketException || ex is OperationCanceledException || ex is IOException || ex is ArgumentException || ex is InvalidOperationException) { }
                finally { Slots.Release(); }
            }
            bool changed;
            lock (Known)
            {
                e.Failed = up ? 0 : e.Failed + 1;
                // Ein einzelner Aussetzer ist noch kein Ausfall; ohne Netz weiß es niemand.
                Reach state = up ? Reach.Up : !online ? Reach.Unknown : e.Failed >= 2 ? Reach.Down : e.State;
                changed = state != e.State;
                e.State = state;
                e.Next = DateTime.UtcNow.AddSeconds(!up && online && e.Failed < 2 ? 3 : 30);
                e.Busy = false;
            }
            if (changed) Changed?.Invoke();
        }
    }

    /// <summary>Einträge für Remotedesktop und Weboberflächen.</summary>
    internal static class Servers
    {
        private const string Rdp = @"%windir%\System32\mstsc.exe";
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
        private readonly CheckBox _full = new CheckBox { Text = L.T("ServerFull"), AutoSize = true, Checked = true }, _admin = new CheckBox { Text = L.T("ServerAdmin"), AutoSize = true };
        private readonly CheckBox _check = new CheckBox { Text = L.T("ServerCheck"), AutoSize = true, Checked = true }, _group = new CheckBox { Text = L.T("ServerInGroup"), AutoSize = true, Checked = true };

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
