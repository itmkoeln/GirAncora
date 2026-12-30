using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Kleiner DNS-Client: fragt einen bestimmten Server und versteht die gängigen Einträge. Ohne fremde Bibliothek.</summary>
    internal static class DnsAsk
    {
        public static readonly (string Name, int Id)[] Kinds = { ("A", 1), ("AAAA", 28), ("CNAME", 5), ("MX", 15), ("TXT", 16), ("NS", 2), ("SOA", 6), ("SRV", 33), ("CAA", 257), ("PTR", 12) };

        public sealed class Reply { public int Code; public bool Cut; public readonly List<(string Name, string Kind, uint Ttl, string Text)> Rows = new List<(string, string, uint, string)>(); }

        /// <summary>DNS-Server der verbundenen Netzwerke, in der Reihenfolge von Windows.</summary>
        public static List<IPAddress> Servers()
        {
            try
            {
                return NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    .OrderByDescending(n => n.GetIPProperties().GatewayAddresses.Count > 0).SelectMany(n => n.GetIPProperties().DnsAddresses).Where(a => !a.ToString().StartsWith("fec0:", StringComparison.OrdinalIgnoreCase)).Distinct().ToList();
            }
            catch (NetworkInformationException) { return new List<IPAddress>(); }
        }

        /// <summary>Name für die umgekehrte Frage nach einer Adresse.</summary>
        public static string Reverse(IPAddress ip)
        {
            byte[] b = ip.GetAddressBytes();
            return b.Length == 4 ? string.Join(".", b.Reverse()) + ".in-addr.arpa" : string.Join(".", b.Reverse().SelectMany(x => new[] { (x & 15).ToString("x"), (x >> 4).ToString("x") })) + ".ip6.arpa";
        }

        public static byte[] Question(string name, int kind, ushort id)
        {
            var m = new List<byte> { (byte)(id >> 8), (byte)id, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0 };
            foreach (string part in name.TrimEnd('.').Split('.'))
            {
                byte[] b = Encoding.ASCII.GetBytes(part);
                if (b.Length == 0 || b.Length > 63) throw new FormatException();
                m.Add((byte)b.Length); m.AddRange(b);
            }
            m.AddRange(new byte[] { 0, (byte)(kind >> 8), (byte)kind, 0, 1 });
            if (m.Count > 271) throw new FormatException();
            return m.ToArray();
        }

        public static async Task<Reply> Ask(IPAddress server, string name, int kind)
        {
            ushort id = (ushort)RandomNumberGenerator.GetInt32(65536);
            byte[] ask = Question(name, kind, id);
            for (int round = 0; round < 2; round++)
                using (var udp = new UdpClient(server.AddressFamily))
                {
                    udp.Connect(server, 53);
                    await udp.SendAsync(ask, ask.Length);
                    using (var limit = new System.Threading.CancellationTokenSource(2500))
                        try
                        {
                            while (true)
                            {
                                byte[] got = (await udp.ReceiveAsync(limit.Token)).Buffer;
                                if (got.Length < 12 || (got[0] << 8 | got[1]) != id || (got[2] & 0x80) == 0) continue; // nicht die Antwort auf diese Frage
                                Reply r = Read(got);
                                return r.Cut ? await Tcp(server, ask, id) : r;
                            }
                        }
                        catch (OperationCanceledException) { }
                }
            throw new TimeoutException();
        }

        /// <summary>Lange Antworten passen nicht in ein Paket.</summary>
        private static async Task<Reply> Tcp(IPAddress server, byte[] ask, ushort id)
        {
            using (var tcp = new TcpClient(server.AddressFamily)) using (var limit = new System.Threading.CancellationTokenSource(5000))
                try
                {
                    await tcp.ConnectAsync(server, 53, limit.Token);
                    NetworkStream s = tcp.GetStream();
                    await s.WriteAsync(new[] { (byte)(ask.Length >> 8), (byte)ask.Length }.Concat(ask).ToArray(), limit.Token);
                    var head = new byte[2]; await s.ReadExactlyAsync(head, limit.Token);
                    var body = new byte[head[0] << 8 | head[1]]; await s.ReadExactlyAsync(body, limit.Token);
                    if (body.Length < 12 || (body[0] << 8 | body[1]) != id) throw new InvalidDataException();
                    return Read(body);
                }
                catch (OperationCanceledException) { throw new TimeoutException(); }
        }

        public static Reply Read(byte[] m)
        {
            int at = 12, questions = m[4] << 8 | m[5], answers = m[6] << 8 | m[7];
            var r = new Reply { Code = m[3] & 15, Cut = (m[2] & 2) != 0 };
            int U16(int p) { return m[p] << 8 | m[p + 1]; }
            uint U32(int p) { return (uint)m[p] << 24 | (uint)m[p + 1] << 16 | (uint)m[p + 2] << 8 | m[p + 3]; }
            string Safe(int p, int n) { var b = new StringBuilder(); for (int i = 0; i < n; i++) { byte c = m[p + i]; if (c < 32 || c == 127) b.Append('\\').Append(((int)c).ToString("000")); else b.Append(c < 127 ? (char)c : '\0'); } string t = b.ToString(); return t.Contains('\0') ? Encoding.UTF8.GetString(m, p, n) : t; }
            string Name(ref int p)
            {
                var parts = new List<string>(); int q = p, jumps = 0; bool jumped = false;
                while (true)
                {
                    int n = m[q];
                    if (n == 0) { if (!jumped) p = q + 1; break; }
                    if (n >= 192) { if (!jumped) p = q + 2; jumped = true; if (++jumps > 40) throw new InvalidDataException(); q = (n & 63) << 8 | m[q + 1]; continue; } // Verweis; mehr als 40 wären ein Kreis
                    if (n > 63) throw new InvalidDataException();
                    parts.Add(Safe(q + 1, n)); q += n + 1;
                }
                return parts.Count == 0 ? "." : string.Join(".", parts);
            }
            try
            {
                for (int i = 0; i < questions; i++) { Name(ref at); at += 4; }
                for (int i = 0; i < answers && r.Rows.Count < 200; i++)
                {
                    string name = Name(ref at); int kind = U16(at); uint ttl = U32(at + 4); int length = U16(at + 8), p = at + 10, end = p + length; at = end;
                    if (end > m.Length) throw new InvalidDataException();
                    string text;
                    switch (kind)
                    {
                        case 1 when length == 4: case 28 when length == 16: text = new IPAddress(m.AsSpan(p, length)).ToString(); break;
                        case 2: case 5: case 12: text = Name(ref p); break;
                        case 15: { int rank = U16(p); p += 2; text = rank + " " + Name(ref p); break; }
                        case 16: { var b = new StringBuilder(); while (p < end) { int n = m[p]; if (p + 1 + n > end) break; b.Append(Safe(p + 1, n)); p += n + 1; } text = b.ToString(); break; }
                        case 6: { string a = Name(ref p), b = Name(ref p); text = a + "  " + b + "  " + U32(p); break; }
                        case 33: { string a = U16(p) + " " + U16(p + 2) + " " + U16(p + 4); p += 6; text = a + " " + Name(ref p); break; }
                        case 257: { int n = m[p + 1]; text = Safe(p + 2, n) + " " + Safe(p + 2 + n, Math.Max(0, end - p - 2 - n)); break; }
                        default: continue;
                    }
                    r.Rows.Add((name, Kinds.First(k => k.Id == kind).Name, ttl, text));
                }
            }
            catch (Exception ex) when (ex is IndexOutOfRangeException || ex is ArgumentException) { throw new InvalidDataException(null, ex); }
            return r;
        }
    }

    /// <summary>DNS und Ping im Fenster statt in der Eingabeaufforderung.</summary>
    internal sealed class NetProbeForm : MiniForm
    {
        private readonly TextBox _host = new TextBox { Width = 330, AccessibleName = L.T("ProbeHost") };
        private readonly ComboBox _kind, _server = new ComboBox { Width = 230, AccessibleName = L.T("ProbeServer") };
        private readonly ListView _list = new ListView { Width = 620, Height = 190, View = View.Details, FullRowSelect = true, HideSelection = false, ShowItemToolTips = true, AccessibleName = "DNS" };
        private readonly Label _state = Hint(" ", 620);
        private readonly Canvas _chart;
        private readonly Button _ping;
        private readonly List<int> _times = new List<int>(); // -1 = keine Antwort
        private int _sent, _run; private IPAddress _target;

        public NetProbeForm() : base(L.T("NetProbe"))
        {
            _kind = Combo(110, 0, DnsAsk.Kinds.Select(k => k.Name).Prepend(L.T("ProbeUsual")).ToArray()); _kind.AccessibleName = "DNS";
            _server.Items.AddRange(DnsAsk.Servers().Select(a => (object)a.ToString()).ToArray());
            if (_server.Items.Count > 0) _server.SelectedIndex = 0;
            _ping = Btn(L.T("ProbePing"), Ping);
            _list.Columns.Add(L.T("ProbeKind"), 60); _list.Columns.Add(L.T("ProbeValue"), 360); _list.Columns.Add(L.T("ProbeName"), 130); _list.Columns.Add("TTL", 60, HorizontalAlignment.Right);
            _chart = new Canvas(620, 120, L.T("ProbePing"), Draw);
            T.Controls.Add(Hint(L.T("ProbeHint"), 620));
            T.Controls.Add(Row(_host, _ping, Btn(L.T("ProbeDns"), Ask)));
            T.Controls.Add(Row(new Label { Text = "DNS", AutoSize = true, Margin = new Padding(3, 8, 3, 0) }, _kind, new Label { Text = L.T("ProbeServer"), AutoSize = true, Margin = new Padding(12, 8, 3, 0) }, _server));
            T.Controls.Add(_state); T.Controls.Add(_list); T.Controls.Add(_chart);
            T.Controls.Add(Btn(L.T("PutCopy"), () => Copy(Text())));
            Finish();
            _host.Text = ToolBox.Read(TechTools.NetProbe) ?? "";
            _host.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Ask(); } };
            FormClosed += (s, e) => _run++;
        }

        /// <summary>Aus einer eingefügten Adresse zählt nur der Rechnername; Umlaute werden umgeschrieben.</summary>
        internal static string HostOf(string text)
        {
            text = text.Trim();
            if (IPAddress.TryParse(text.Trim('[', ']'), out IPAddress ip)) return ip.ToString();
            if (text.Contains("://") && Uri.TryCreate(text, UriKind.Absolute, out Uri uri)) text = uri.Host;
            text = text.Split('/')[0].TrimEnd('.'); if (text.Contains('@')) text = text.Substring(text.LastIndexOf('@') + 1);
            int colon = text.LastIndexOf(':'); if (colon > 0 && text.Skip(colon + 1).All(char.IsAsciiDigit)) text = text.Substring(0, colon);
            if (text.Length == 0 || text.Length > 253 || text.Any(c => char.IsWhiteSpace(c) || char.IsControl(c))) return null;
            if (text.All(char.IsAscii)) return text;
            try { return new System.Globalization.IdnMapping().GetAscii(text); } catch (ArgumentException) { return null; }
        }

        private string Host()
        {
            string host = HostOf(_host.Text);
            if (host == null) { _state.Text = L.T("ProbeWrong"); _host.Focus(); return null; }
            ToolBox.Write(TechTools.NetProbe, host);
            return host;
        }

        private async void Ask()
        {
            if (Host() is not string host) return;
            if (!IPAddress.TryParse(_server.Text.Trim(), out IPAddress server)) { _state.Text = L.T("ProbeNoServer"); return; }
            int run = ++_run; _ping.Text = L.T("ProbePing");
            _list.Items.Clear(); _state.Text = L.T("ProbeAsking", server);
            (string Name, int Id)[] kinds = _kind.SelectedIndex > 0 ? new[] { DnsAsk.Kinds[_kind.SelectedIndex - 1] } : DnsAsk.Kinds.Where(k => k.Name is "A" or "AAAA" or "MX" or "TXT" or "NS").ToArray();
            if (IPAddress.TryParse(host, out IPAddress ip)) { host = DnsAsk.Reverse(ip); kinds = new[] { ("PTR", 12) }; }
            var watch = System.Diagnostics.Stopwatch.StartNew(); string wrong = null; int code = 0; var seen = new HashSet<string>();
            async Task<DnsAsk.Reply> One(int kind)
            {
                try { return await Task.Run(() => DnsAsk.Ask(server, host, kind)); }
                catch (Exception ex) when (ex is SocketException || ex is IOException || ex is TimeoutException || ex is InvalidDataException || ex is FormatException || ex is ObjectDisposedException)
                { wrong = ex is TimeoutException ? L.T("ProbeSilent", server) : ex is FormatException ? L.T("ProbeWrong") : ex is InvalidDataException ? L.T("ProbeOdd") : ex.Message; return null; }
            }
            DnsAsk.Reply[] all = await Task.WhenAll(kinds.Select(k => One(k.Id)));
            if (IsDisposed || run != _run) return;
            _list.BeginUpdate();
            foreach (DnsAsk.Reply r in all.Where(r => r != null))
            {
                code = Math.Max(code, r.Code);
                foreach (var row in r.Rows.OrderBy(x => x.Kind)) if (seen.Add(row.Kind + row.Name + row.Text)) _list.Items.Add(new ListViewItem(new[] { row.Kind, row.Text, row.Name, row.Ttl.ToString() }) { ToolTipText = row.Text });
            }
            _list.EndUpdate();
            _state.Text = _list.Items.Count > 0 ? L.T("ProbeFound", _list.Items.Count, server, watch.ElapsedMilliseconds) : wrong ?? (code == 3 ? L.T("ProbeUnknown", host) : code == 0 ? L.T("ProbeEmpty") : L.T("ProbeRefused", server, code));
        }

        private async void Ping()
        {
            if (_ping.Text == L.T("ProbeStop")) { _run++; _ping.Text = L.T("ProbePing"); return; }
            if (Host() is not string host) return;
            int run = ++_run; _times.Clear(); _sent = 0; _target = null; _ping.Text = L.T("ProbeStop"); _state.Text = L.T("ProbeLooking", host); _chart.Invalidate();
            try
            {
                if (!IPAddress.TryParse(host, out _target)) { IPAddress[] all = await System.Net.Dns.GetHostAddressesAsync(host); _target = all.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork) ?? all.FirstOrDefault(); }
            }
            catch (Exception ex) when (ex is SocketException || ex is ArgumentException) { }
            if (IsDisposed || run != _run) return;
            if (_target == null) { _state.Text = L.T("ProbeUnknown", host); _ping.Text = L.T("ProbePing"); return; }
            var data = new byte[32];
            while (run == _run && !IsDisposed && _sent < 600) // zehn Minuten sind genug
            {
                int time = -1;
                try { using (var ping = new Ping()) { PingReply r = await ping.SendPingAsync(_target, 2000, data); if (r.Status == IPStatus.Success) time = (int)r.RoundtripTime; } }
                catch (Exception ex) when (ex is PingException || ex is InvalidOperationException) { }
                if (IsDisposed || run != _run) return;
                _sent++; _times.Add(time); _state.Text = Sum(); _chart.Invalidate();
                await Task.Delay(1000);
            }
            if (!IsDisposed && run == _run) _ping.Text = L.T("ProbePing");
        }

        private string Sum()
        {
            List<int> good = _times.Where(t => t >= 0).ToList(); int lost = _times.Count - good.Count;
            return _target + "  ·  " + (good.Count == 0 ? L.T("ProbeNoPing") : L.T("ProbeTimes", good.Min(), Math.Round(good.Average()), good.Max())) + "  ·  " + L.T("ProbeLost", lost, _sent);
        }

        private string Text()
        {
            return HostOf(_host.Text) + "\r\n" + _state.Text + "\r\n" + string.Join("\r\n", _list.Items.Cast<ListViewItem>().Select(i => string.Join("\t", i.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(s => s.Text))));
        }

        private void Draw(Graphics g, Size size)
        {
            float k = size.Width / 620f; Color ink = ForeColor;
            using (var line = new Pen(Color.FromArgb(50, ink))) using (var dim = new SolidBrush(Color.FromArgb(150, ink)))
            {
                g.DrawRectangle(line, 0, 0, size.Width - 1, size.Height - 1);
                const int shown = 60; List<int> last = _times.TakeLast(shown).ToList(); if (last.Count == 0) return;
                int most = Math.Max(20, last.Max()); float step = (size.Width - 8 * k) / shown, room = size.Height - 24 * k;
                for (int i = 0; i < last.Count; i++)
                {
                    float x = 4 * k + i * step;
                    if (last[i] < 0) { using (var red = new Pen(Color.FromArgb(222, 60, 60), 2 * k)) { float cx = x + step / 2, cy = size.Height - 10 * k; g.DrawLine(red, cx - 3 * k, cy - 3 * k, cx + 3 * k, cy + 3 * k); g.DrawLine(red, cx + 3 * k, cy - 3 * k, cx - 3 * k, cy + 3 * k); } continue; }
                    float h = Math.Max(2 * k, room * last[i] / most);
                    using (var bar = new SolidBrush(last[i] < 50 ? Color.FromArgb(46, 170, 90) : last[i] < 150 ? Color.FromArgb(235, 165, 20) : Color.FromArgb(222, 60, 60))) g.FillRectangle(bar, x, size.Height - 4 * k - h, step - 2 * k, h);
                }
                g.DrawString(most + " ms", Font, dim, 4 * k, 2 * k);
            }
        }
    }
}
