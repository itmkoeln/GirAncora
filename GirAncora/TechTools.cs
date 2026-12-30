using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Ringe für Technik und Entwicklung: GitHub, Windows-Dienste, Netzwerk, belegte Ports, WSL, Docker und Git.</summary>
    internal static class TechTools
    {
        public const string GitHub = "GitHub", Services = "Services", Network = "NetInfo", Ports = "Ports", Wsl = "Wsl", Docker = "Docker", Git = "GitStatus", NetProbe = "NetProbe";
        internal static readonly Gadget[] Gadgets =
        {
            new Gadget { Action = Disks.Action, Feature = Features.Tech, Name = () => L.T("DiskHealth"), Rgb = 0x2F7D5B, Group = 4, Open = () => MiniForm.Open<DiskForm>(), Live = Disks.Live,
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -20, -27, 40, 54); g.DrawEllipse(pen, -13, -21, 26, 26); g.FillEllipse(brush, -3, -11, 6, 6); g.DrawLines(pen, new[] { P(-14, 17), P(-6, 17), P(-2, 11), P(3, 22), P(6, 17), P(14, 17) }); } },
            new Gadget { Action = NetProbe, Feature = Features.Tech, Name = () => L.T("NetProbe"), Rgb = 0x3566B8, Group = 4, Open = () => MiniForm.Open<NetProbeForm>(),
                Draw = (g, pen, brush) => { g.FillEllipse(brush, -26, -6, 12, 12); g.DrawArc(pen, -30, -14, 28, 28, -55, 110); g.DrawArc(pen, -34, -22, 44, 44, -50, 100); g.DrawRectangle(pen, 14, -14, 14, 28); g.DrawLine(pen, 18, -7, 24, -7); } },
            new Gadget { Action = GitHub, Feature = Features.Tech, Name = () => L.T("GitHub"), Rgb = 0x3C4450, Group = 4, Ring = GitHubRing.Read, Empty = () => L.T("GitHubEmpty"), Setup = GitHubRing.Setup, Ready = () => ToolBox.Lines(GitHub).Count > 0,
                Draw = (g, pen, brush) => { g.DrawLine(pen, -16, -14, -16, 14); g.DrawEllipse(pen, -22, -26, 12, 12); g.DrawEllipse(pen, -22, 14, 12, 12); g.DrawEllipse(pen, 10, -18, 12, 12); g.DrawBezier(pen, 16, -6, 16, 8, -4, 4, -15, 12); } },
            new Gadget { Action = Services, Feature = Features.Tech, Name = () => L.T("Services"), Rgb = 0x5A6678, Group = 4, Ring = ServiceList.Read, Setup = ServiceList.Setup, Ready = () => ToolBox.Lines(Services).Count > 0,
                Draw = (g, pen, brush) => { for (int k = 0; k < 2; k++) { float x = k == 0 ? -9 : 14, y = k == 0 ? -7 : 14, r = k == 0 ? 13 : 8; g.DrawEllipse(pen, x - r, y - r, r * 2, r * 2); for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; g.DrawLine(pen, x + (float)Math.Cos(a) * r, y + (float)Math.Sin(a) * r, x + (float)Math.Cos(a) * (r + 5), y + (float)Math.Sin(a) * (r + 5)); } } } },
            new Gadget { Action = Network, Feature = Features.Tech, Name = () => L.T("NetInfo"), Rgb = 0x1E7BA0, Group = 4, Ring = NetInfo.Read,
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -9, -27, 18, 15); g.DrawRectangle(pen, -27, 12, 18, 15); g.DrawRectangle(pen, 9, 12, 18, 15); g.DrawLine(pen, 0, -12, 0, 0); g.DrawLines(pen, new[] { P(-18, 12), P(-18, 0), P(18, 0), P(18, 12) }); } },
            new Gadget { Action = Ports, Feature = Features.Tech, Name = () => L.T("Ports"), Rgb = 0x9A5B1E, Group = 4, Ring = PortList.Read, Empty = () => L.T("PortsEmpty"),
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -26, -20, 52, 40); foreach (int x in new[] { -15, -5, 5, 15 }) g.DrawLine(pen, x, 20, x, 8); g.DrawLine(pen, -10, -8, 10, -8); } },
            new Gadget { Action = Wsl, Feature = Features.Tech, Name = () => "WSL", Rgb = 0x3C4450, Group = 4, Ring = WslList.Read, Empty = () => L.T("WslEmpty"),
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -27, -22, 54, 44); g.DrawLines(pen, new[] { P(-17, -8), P(-7, 1), P(-17, 10) }); g.DrawLine(pen, 0, 11, 14, 11); } },
            new Gadget { Action = Docker, Feature = Features.Tech, Name = () => "Docker", Rgb = 0x1C6CC8, Group = 4, Ring = DockerList.Read, Empty = () => L.T("DockerEmpty"),
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -22, -4, 13, 13); g.DrawRectangle(pen, -7, -4, 13, 13); g.DrawRectangle(pen, 8, -4, 13, 13); g.DrawRectangle(pen, -7, -20, 13, 13); g.DrawLines(pen, new[] { P(-28, 12), P(-20, 24), P(16, 24), P(27, 12) }); } },
            new Gadget { Action = Git, Feature = Features.Tech, Name = () => L.T("GitStatus"), Rgb = 0xB8401C, Group = 4, Ring = GitList.Read, Empty = () => L.T("GitEmpty"),
                Draw = (g, pen, brush) => { g.DrawPolygon(pen, new[] { P(0, -28), P(28, 0), P(0, 28), P(-28, 0) }); g.DrawLine(pen, 0, -12, 0, 12); g.FillEllipse(brush, -5, -16, 10, 10); g.FillEllipse(brush, -5, 7, 10, 10); g.DrawLine(pen, 0, -4, 10, 4); } }
        };

        internal static string Marked(bool? good) { return good == true ? "● " : good == false ? "✕ " : "○ "; }
    }

    // ---------------------------------------------------------------------- GitHub

    internal static class GitHubRing
    {
        private const string Token = "GitHubToken";
        private static readonly Regex Shape = new Regex(@"^(?:https://github\.com/)?([A-Za-z0-9][A-Za-z0-9-]{0,38})/([A-Za-z0-9._-]{1,100}?)(?:\.git)?/?$");
        private static List<DockItem> _last;
        private static DateTime _at;

        public static void Setup()
        {
            using (var form = new LinesForm(L.T("GitHub"), L.T("GitHubHint"), ToolBox.Read(TechTools.GitHub), L.T("GitHubToken"), L.T("GitHubTokenHint"), ToolBox.Read(Token) != null))
            {
                if (form.ShowDialog() != DialogResult.OK) return;
                ToolBox.Write(TechTools.GitHub, string.Join("\n", form.Value.Split('\n').Select(l => Shape.Match(l.Trim())).Where(m => m.Success).Select(m => m.Groups[1].Value + "/" + m.Groups[2].Value).Distinct(StringComparer.OrdinalIgnoreCase).Take(20)));
                if (form.Secret.Trim() == "-") ToolBox.Write(Token, null); else if (form.Secret.Trim().Length > 0) ToolBox.Write(Token, Protector.Lock(form.Secret.Trim()));
                _last = null;
            }
        }

        public static List<DockItem> Read()
        {
            if (_last != null && DateTime.UtcNow - _at < TimeSpan.FromMinutes(2)) return _last; // ohne Anmeldung sind nur 60 Abfragen je Stunde erlaubt
            using (var http = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip, AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(12), MaxResponseContentBufferSize = 4 << 20 })
            {
                http.DefaultRequestHeaders.UserAgent.ParseAdd("GirAncora");
                http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
                if (Protector.Open(ToolBox.Read(Token)) is string token) http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                DockItem[] items = Task.WhenAll(ToolBox.Lines(TechTools.GitHub).Where(r => Shape.IsMatch(r)).Select(r => One(http, r))).GetAwaiter().GetResult();
                _at = DateTime.UtcNow;
                return _last = items.ToList();
            }
        }

        private static async Task<DockItem> One(HttpClient http, string repo)
        {
            async Task<JsonElement?> Get(string path)
            {
                try
                {
                    using (HttpResponseMessage r = await http.GetAsync("https://api.github.com/repos/" + repo + path).ConfigureAwait(false))
                    {
                        if (r.StatusCode == HttpStatusCode.Forbidden || r.StatusCode == HttpStatusCode.TooManyRequests) throw new HttpRequestException(L.T("GitHubLimit"));
                        if (r.StatusCode == HttpStatusCode.Unauthorized) throw new HttpRequestException(L.T("GitHubDenied"));
                        if (!r.IsSuccessStatusCode) return null;
                        using (JsonDocument d = JsonDocument.Parse(await r.Content.ReadAsStringAsync().ConfigureAwait(false))) return d.RootElement.Clone();
                    }
                }
                catch (JsonException) { return null; }
            }
            string name = repo.Substring(repo.IndexOf('/') + 1), page = "https://github.com/" + repo;
            try
            {
                JsonElement? about = await Get("").ConfigureAwait(false);
                if (about == null) return Entry(name + "\n" + L.T("GitHubMissing"), TechTools.GitHub, _ => WebSearch.Shell(page));
                Task<JsonElement?> runs = Get("/actions/runs?per_page=1"), release = Get("/releases/latest");
                string build = "";
                if (await runs.ConfigureAwait(false) is JsonElement r && r.TryGetProperty("workflow_runs", out JsonElement list) && list.GetArrayLength() > 0)
                {
                    string state = list[0].GetProperty("status").GetString(), result = list[0].GetProperty("conclusion").GetString();
                    build = state != "completed" ? L.T("GitHubRunning") : TechTools.Marked(result == "success" ? true : result == "cancelled" || result == "skipped" ? null : false) + L.T("GitHubBuild");
                    page = "https://github.com/" + repo + (state != "completed" || result != "success" ? "/actions" : "");
                }
                string version = await release.ConfigureAwait(false) is JsonElement v && v.TryGetProperty("tag_name", out JsonElement tag) ? tag.GetString() : null;
                int open = about.Value.TryGetProperty("open_issues_count", out JsonElement n) ? n.GetInt32() : 0;
                return Entry(name + "\n" + string.Join("  ·  ", new[] { build, version, open > 0 ? L.T("GitHubIssues", open) : null }.Where(x => !string.IsNullOrEmpty(x))), TechTools.GitHub, _ => WebSearch.Shell(page));
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is IOException || ex is InvalidOperationException || ex is KeyNotFoundException)
            {
                string why = ex is TaskCanceledException ? L.T("GitHubOffline") : ex.Message;
                return Entry(name + "\n" + why, TechTools.GitHub, _ => WebSearch.Shell(page));
            }
        }
    }

    // ---------------------------------------------------------------------- Windows-Dienste

    internal static class ServiceList
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] private struct Row { public IntPtr Name, Display; public int Type, State, Controls, ExitCode, Specific, CheckPoint, WaitHint, Process, Flags; }
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr OpenSCManagerW(string machine, string database, int access);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool EnumServicesStatusExW(IntPtr manager, int level, int type, int state, IntPtr buffer, int size, out int needed, out int count, ref int resume, string group);
        [DllImport("advapi32.dll")] private static extern bool CloseServiceHandle(IntPtr handle);

        private static List<(string Name, string Display, int State)> All()
        {
            var list = new List<(string, string, int)>();
            IntPtr manager = OpenSCManagerW(null, null, 4), buffer = IntPtr.Zero;
            if (manager == IntPtr.Zero) return list;
            try
            {
                int resume = 0, size = 256 << 10;
                buffer = Marshal.AllocHGlobal(size);
                bool more = true;
                while (more)
                {
                    more = !EnumServicesStatusExW(manager, 0, 0x30, 3, buffer, size, out int _, out int count, ref resume, null) && Marshal.GetLastWin32Error() == 234;
                    for (int i = 0; i < count; i++) { Row r = Marshal.PtrToStructure<Row>(buffer + i * Marshal.SizeOf<Row>()); list.Add((Marshal.PtrToStringUni(r.Name), Marshal.PtrToStringUni(r.Display), r.State)); }
                    if (count == 0) break;
                }
                return list;
            }
            finally { Marshal.FreeHGlobal(buffer); CloseServiceHandle(manager); }
        }

        public static void Setup() { ChecksForm.Edit(TechTools.Services, L.T("Services"), L.T("ServicesHint"), All().Select(s => (s.Name, s.Display + " (" + s.Name + ")"))); }

        public static List<DockItem> Read()
        {
            List<string> wanted = ToolBox.Lines(TechTools.Services);
            return All().Where(s => wanted.Contains(s.Name, StringComparer.OrdinalIgnoreCase)).OrderBy(s => s.Display, StringComparer.CurrentCultureIgnoreCase).Select(s =>
            {
                bool runs = s.State == 4, busy = s.State == 2 || s.State == 3;
                return Entry(TechTools.Marked(runs ? true : (bool?)null) + s.Display + "\n" + (busy ? L.T("ServiceBusy") : runs ? L.T("ServiceRunning") : L.T("ServiceStopped")), TechTools.Services, _ =>
                {
                    if (busy || s.Name.IndexOfAny(new[] { '"', '\r', '\n' }) >= 0) return null;
                    // Windows fragt nach Administratorrechten; GirAncora selbst läuft ohne.
                    return ToolBox.Start(Path.Combine(Environment.SystemDirectory, "sc.exe"), (runs ? "stop" : "start") + " \"" + s.Name + "\"", true, null, true) ?? (runs ? L.T("ServiceStopping", s.Display) : L.T("ServiceStarting", s.Display));
                }, true);
            }).ToList();
        }
    }

    // ---------------------------------------------------------------------- Netzwerk

    internal static class NetInfo
    {
        public static List<DockItem> Read()
        {
            var list = new List<DockItem>();
            void Add(string name, string value) { if (!string.IsNullOrEmpty(value)) list.Add(Entry(name + "\n" + value, TechTools.Network, _ => ToolBox.Copy(value))); }
            Add(L.T("NetComputer"), Environment.MachineName);
            try
            {
                foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback).OrderByDescending(n => n.GetIPProperties().GatewayAddresses.Count).Take(3))
                {
                    IPInterfaceProperties p = n.GetIPProperties();
                    foreach (UnicastIPAddressInformation a in p.UnicastAddresses.Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork).Take(2)) Add(n.Name, a.Address.ToString());
                    foreach (UnicastIPAddressInformation a in p.UnicastAddresses.Where(a => a.Address.AddressFamily == AddressFamily.InterNetworkV6 && !a.Address.IsIPv6LinkLocal).Take(1)) Add(n.Name + " IPv6", a.Address.ToString());
                    if (p.GatewayAddresses.Count == 0) continue;
                    Add(L.T("NetGateway"), p.GatewayAddresses.Select(g => g.Address).FirstOrDefault(g => g.AddressFamily == AddressFamily.InterNetwork)?.ToString());
                    Add("DNS", string.Join(", ", p.DnsAddresses.Where(d => d.AddressFamily == AddressFamily.InterNetwork).Take(3)));
                    Add("MAC", string.Join("-", n.GetPhysicalAddress().GetAddressBytes().Select(b => b.ToString("X2"))));
                }
            }
            catch (NetworkInformationException) { }
            return list.Take(14).ToList();
        }
    }

    // ---------------------------------------------------------------------- Belegte Ports

    internal static class PortList
    {
        [DllImport("iphlpapi.dll")] private static extern int GetExtendedTcpTable(IntPtr table, ref int size, bool sorted, int family, int kind, int reserved);

        public static List<DockItem> Read()
        {
            var found = new SortedDictionary<int, int>();
            foreach (int family in new[] { 2, 23 })
            {
                int size = 0;
                GetExtendedTcpTable(IntPtr.Zero, ref size, true, family, 3, 0); // nur, was auf Verbindungen wartet
                if (size <= 0) continue;
                IntPtr table = Marshal.AllocHGlobal(size);
                try
                {
                    if (GetExtendedTcpTable(table, ref size, true, family, 3, 0) != 0) continue;
                    int count = Marshal.ReadInt32(table), row = family == 2 ? 24 : 56, port = family == 2 ? 8 : 20, pid = family == 2 ? 20 : 52;
                    for (int i = 0; i < count; i++)
                    {
                        IntPtr at = table + 4 + i * row;
                        int raw = Marshal.ReadInt32(at + port);
                        found[(raw & 0xFF) << 8 | raw >> 8 & 0xFF] = Marshal.ReadInt32(at + pid);
                    }
                }
                finally { Marshal.FreeHGlobal(table); }
            }
            string NameOf(int pid) { try { using (Process p = Process.GetProcessById(pid)) return p.ProcessName; } catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException) { return "?"; } }
            // Die Ports von Windows selbst stehen immer da und interessieren selten.
            return found.Select(f => (Port: f.Key, Name: NameOf(f.Value))).Where(f => !new[] { "System", "svchost", "lsass", "wininit", "services", "spoolsv", "Idle" }.Contains(f.Name)).Take(24)
                .Select(f => Entry(f.Port + "\n" + f.Name, TechTools.Ports, _ => ToolBox.Copy("localhost:" + f.Port))).ToList();
        }
    }

    // ---------------------------------------------------------------------- WSL, Docker, Git

    internal static class WslList
    {
        public static List<DockItem> Read()
        {
            string tool = Path.Combine(Environment.SystemDirectory, "wsl.exe"), text = File.Exists(tool) ? ToolBox.Ask(tool, 10, Encoding.Unicode, "--list", "--verbose") : null;
            return Parse(text).Select(d => Entry(TechTools.Marked(d.Runs ? true : (bool?)null) + d.Name, TechTools.Wsl, _ => ToolBox.Start(tool, "-d \"" + d.Name + "\""))).ToList();
        }

        internal static List<(string Name, bool Runs)> Parse(string text)
        {
            var list = new List<(string, bool)>();
            foreach (string line in (text ?? "").Replace("\0", "").Split('\n').Skip(1))
            {
                Match m = Regex.Match(line, @"^\s*\*?\s*([A-Za-z0-9][\w.\- ]*?)\s{2,}(\S+)\s+\d\s*$");
                if (m.Success) list.Add((m.Groups[1].Value, m.Groups[2].Value == "Running"));
            }
            return list;
        }
    }

    internal static class DockerList
    {
        public static List<DockItem> Read()
        {
            string tool = ToolBox.Find("docker.exe"), text = ToolBox.Ask(tool, 10, null, "ps", "-a", "--format", "{{.ID}}\t{{.Names}}\t{{.State}}\t{{.Image}}");
            var list = new List<DockItem>();
            foreach (string[] p in (text ?? "").Split('\n').Select(l => l.Trim().Split('\t')).Where(p => p.Length == 4 && Regex.IsMatch(p[0], "^[0-9a-f]{6,64}$")).Take(24))
            {
                bool runs = p[2] == "running";
                list.Add(Entry(TechTools.Marked(runs ? true : (bool?)null) + p[1] + "\n" + p[3], TechTools.Docker, _ => ToolBox.Start(tool, (runs ? "stop " : "start ") + p[0], false, null, true) ?? (runs ? L.T("ServiceStopping", p[1]) : L.T("ServiceStarting", p[1])), true));
            }
            return list;
        }
    }

    internal static class GitList
    {
        public static List<DockItem> Read()
        {
            string tool = ToolBox.Find("git.exe");
            if (tool == null) return new List<DockItem>();
            var repos = new List<string>();
            foreach (string root in Projects.Folders.ToArray())
                try { if (Directory.Exists(Path.Combine(root, ".git"))) repos.Add(root); else repos.AddRange(Directory.EnumerateDirectories(root).Where(d => Directory.Exists(Path.Combine(d, ".git")))); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
            // fsmonitor könnte aus der Konfiguration eines fremden Projekts ein Programm starten
            return repos.OrderByDescending(Directory.GetLastWriteTimeUtc).Take(20).AsParallel().AsOrdered().WithDegreeOfParallelism(4)
                .Select(r => (Folder: r, State: Parse(ToolBox.Ask(tool, 8, null, "-c", "core.fsmonitor=false", "-C", r, "status", "--porcelain=v1", "--branch"))))
                .Select(r => Entry(Path.GetFileName(r.Folder.TrimEnd('\\')) + "\n" + r.State, TechTools.Git, _ => ToolBox.Start("explorer.exe", "\"" + r.Folder + "\""))).ToList();
        }

        /// <summary>"master  ·  3 geändert  ·  ↑1".</summary>
        internal static string Parse(string text)
        {
            if (text == null) return "?";
            string[] lines = text.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Length > 2).ToArray();
            if (lines.Length == 0 || !lines[0].StartsWith("## ", StringComparison.Ordinal)) return "?";
            Match m = Regex.Match(lines[0], @"^## (?:No commits yet on )?(.+?)(?:\.\.\.\S+)?(?: \[(?:ahead (\d+))?(?:, )?(?:behind (\d+))?(?:gone)?\])?$");
            string branch = m.Success ? m.Groups[1].Value : lines[0].Substring(3);
            return string.Join("  ·  ", new[] { branch, lines.Length > 1 ? L.T("GitChanged", lines.Length - 1) : L.T("GitClean"), m.Groups[2].Success ? "↑" + m.Groups[2].Value : null, m.Groups[3].Success ? "↓" + m.Groups[3].Value : null }.Where(x => x != null));
        }
    }
}
