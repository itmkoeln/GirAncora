using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GirAncora.Desktop.Models;
using GirAncora.Platform;

namespace GirAncora.Desktop.Services
{
    public sealed class SearchResult
    {
        public string Title { get; set; } = "";
        public string Subtitle { get; set; } = "";
        public string IconPath { get; set; } = "";
        public DockItem Item { get; set; }
        public InstalledApp App { get; set; }
        public WindowLayout Layout { get; set; }
        public string Answer { get; set; }
        public bool IsQuickTask { get; set; }
        public int Score { get; set; }
    }

    /// <summary>Suche über installierte Apps, Dock-Einträge, Layouts, Rechner/Umrechner und Aufgaben-Schnelleingabe.</summary>
    public static class SearchEngine
    {
        public static IReadOnlyList<SearchResult> Query(string text, DockConfig config, IReadOnlyList<InstalledApp> installedApps)
        {
            var results = new List<SearchResult>();
            if (string.IsNullOrWhiteSpace(text)) return results;
            string q = text.Trim();

            // 1. Quick task entry: "+ ..."
            if (q.StartsWith('+') && q.Length > 1)
            {
                results.Add(new SearchResult
                {
                    Title = q[1..].Trim(),
                    Subtitle = L.T("HelperTasks"),
                    IsQuickTask = true,
                    Score = 1000
                });
                return results;
            }

            // 2. Calculator / Unit / Currency answer
            string answer = AnswerEngine.Evaluate(q);
            if (!string.IsNullOrEmpty(answer))
            {
                results.Add(new SearchResult
                {
                    Title = answer,
                    Subtitle = q,
                    Answer = answer,
                    Score = 950
                });
            }

            // 3. Saved window layouts
            foreach (WindowLayout layout in LocalState.Current.Layouts)
            {
                int score = MatchScore(layout.Name, q);
                if (score > 0)
                    results.Add(new SearchResult { Title = layout.Name, Subtitle = L.T("LayoutsTitle"), Layout = layout, Score = score + 20 });
            }

            // 4. Installed apps
            var uses = LocalState.Current.SearchUses.ToDictionary(u => u.Key, u => u.Count, StringComparer.OrdinalIgnoreCase);
            foreach (InstalledApp app in installedApps)
            {
                int score = Math.Max(MatchScore(app.Name, q), MatchScore(app.Keywords, q) / 2);
                if (score > 0)
                {
                    uses.TryGetValue(app.Target, out int bonus);
                    results.Add(new SearchResult
                    {
                        Title = app.Name,
                        Subtitle = app.Target,
                        IconPath = app.IconPath,
                        App = app,
                        Score = score + Math.Min(bonus * 5, 50)
                    });
                }
            }

            return results.OrderByDescending(r => r.Score).ThenBy(r => r.Title).Take(12).ToList();
        }

        public static void RecordUse(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return;
            var list = LocalState.Current.SearchUses;
            SearchUse u = list.FirstOrDefault(x => x.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
            if (u == null) list.Add(new SearchUse { Key = key, Count = 1, Last = DateTime.UtcNow });
            else { u.Count++; u.Last = DateTime.UtcNow; }
            LocalState.Current.Save();
        }

        private static int MatchScore(string candidate, string query)
        {
            if (string.IsNullOrEmpty(candidate)) return 0;
            if (candidate.Equals(query, StringComparison.OrdinalIgnoreCase)) return 200;
            if (candidate.StartsWith(query, StringComparison.OrdinalIgnoreCase)) return 140;
            if (candidate.Contains(query, StringComparison.OrdinalIgnoreCase)) return 90;
            return 0;
        }
    }

    /// <summary>Prüft TCP-Erreichbarkeit von Servern (host:port) für Statuspunkte an Dock-Symbolen.</summary>
    public static class ServerCheckService
    {
        private static readonly ConcurrentDictionary<string, (bool Online, DateTime Checked)> Cache = new ConcurrentDictionary<string, (bool, DateTime)>(StringComparer.OrdinalIgnoreCase);

        public static bool? GetStatus(string hostPort)
        {
            if (string.IsNullOrWhiteSpace(hostPort)) return null;
            if (Cache.TryGetValue(hostPort, out var entry) && DateTime.UtcNow - entry.Checked < TimeSpan.FromSeconds(30))
                return entry.Online;
            _ = CheckAsync(hostPort);
            return Cache.TryGetValue(hostPort, out var old) ? old.Online : null;
        }

        private static async Task CheckAsync(string hostPort)
        {
            try
            {
                string[] parts = hostPort.Split(':');
                if (parts.Length != 2 || !int.TryParse(parts[1], out int port)) return;
                using var tcp = new TcpClient();
                using var cts = new CancellationTokenSource(1500);
                await tcp.ConnectAsync(parts[0].Trim(), port, cts.Token);
                Cache[hostPort] = (true, DateTime.UtcNow);
            }
            catch
            {
                Cache[hostPort] = (false, DateTime.UtcNow);
            }
        }
    }

    /// <summary>Führt Abläufe (Sequenzen) nacheinander mit Pausen aus.</summary>
    public static class SequenceRunner
    {
        public static async Task RunAsync(DockItem sequence, IPlatformServices platform)
        {
            if (sequence == null || sequence.Children.Count == 0) return;
            var open = platform.GetOpenWindows();
            foreach (DockItem step in sequence.Children)
            {
                if (step.Delay > 0) await Task.Delay(step.Delay * 1000);
                if (!step.StartAgain && open.Any(w => w.ProcessName.Contains(step.Name, StringComparison.OrdinalIgnoreCase)))
                    continue;
                if (step.Kind == ItemKind.System) platform.ExecuteSystemAction(step.Target);
                else platform.Launch(step.ExpandedTarget, step.Arguments, step.WorkingDirectory, step.RunAsAdmin);
            }
        }
    }

    /// <summary>Speichert und wendet Fensterlayouts an.</summary>
    public static class LayoutManagerService
    {
        public static WindowLayout CaptureCurrent(string name, IPlatformServices platform)
        {
            var monitors = platform.GetMonitors();
            var windows = platform.GetOpenWindows();
            var layout = new WindowLayout
            {
                Name = name,
                MonitorSignature = string.Join("|", monitors.Select(m => $"{m.Id}:{m.Width}x{m.Height}"))
            };
            foreach (AppWindowInfo w in windows)
            {
                if (string.IsNullOrWhiteSpace(w.ProcessName) || w.Width < 50 || w.Height < 50) continue;
                layout.Entries.Add(new LayoutEntry
                {
                    App = w.ProcessName,
                    Target = string.IsNullOrWhiteSpace(w.ExecutablePath) ? w.ProcessName : w.ExecutablePath,
                    Monitor = w.MonitorIndex,
                    X = w.X, Y = w.Y, Width = w.Width, Height = w.Height,
                    Maximized = w.IsMaximized
                });
            }
            LocalState.Current.Layouts.Add(layout);
            LocalState.Current.Save();
            return layout;
        }

        public static async Task ApplyAsync(WindowLayout layout, IPlatformServices platform)
        {
            if (layout == null) return;
            var open = platform.GetOpenWindows().ToList();
            var launched = false;
            foreach (LayoutEntry e in layout.Entries)
            {
                AppWindowInfo win = open.FirstOrDefault(w => w.ProcessName.Equals(e.App, StringComparison.OrdinalIgnoreCase));
                if (win == null && layout.LaunchMissing && !string.IsNullOrWhiteSpace(e.Target))
                {
                    platform.Launch(e.Target, e.Arguments);
                    launched = true;
                }
            }
            if (launched)
            {
                await Task.Delay(1800);
                open = platform.GetOpenWindows().ToList();
            }
            foreach (LayoutEntry e in layout.Entries)
            {
                AppWindowInfo win = open.FirstOrDefault(w => w.ProcessName.Equals(e.App, StringComparison.OrdinalIgnoreCase));
                if (win != null)
                {
                    platform.MoveWindow(win, e.X, e.Y, e.Width, e.Height, e.Maximized);
                    open.Remove(win);
                }
            }
        }
    }

    /// <summary>Automatisches Umschalten zwischen Docks anhand von Regeln.</summary>
    public sealed class DockSwitcherService : IDisposable
    {
        private readonly Func<DockConfig> _config;
        private readonly IPlatformServices _platform;
        private readonly Action<string> _choose;
        private readonly Timer _timer;
        private string _last;

        public DockSwitcherService(Func<DockConfig> config, IPlatformServices platform, Action<string> choose)
        {
            _config = config; _platform = platform; _choose = choose;
            _timer = new Timer(_ => Check(), null, 2000, 2000);
        }

        public void Reset() => _last = null;

        private void Check()
        {
            try
            {
                DockConfig cfg = _config();
                DockPage[] pages = cfg.Pages.ToArray();
                if (!cfg.Settings.AutoSwitch || pages.All(p => p.Rules.Count == 0)) { _last = null; return; }
                SystemStatusInfo status = _platform.GetSystemStatus();
                var now = new Surroundings
                {
                    Time = DateTime.Now,
                    Monitors = _platform.GetMonitors().Count,
                    RemoteDesktop = status.IsRemoteSession,
                    Battery = status.IsOnBattery,
                    Networks = _platform.GetConnectedNetworks(),
                    Program = _platform.GetForegroundProcessName()
                };
                string id = pages.FirstOrDefault(p => p.Matches(now))?.Id ?? cfg.DefaultId;
                if (id == _last) return;
                bool first = _last == null;
                _last = id;
                if (first && id == cfg.DefaultId) return;
                _choose(id);
            }
            catch { }
        }

        public void Dispose() => _timer.Dispose();
    }

    /// <summary>Optionale tägliche Update-Prüfung gegen GitHub Releases.</summary>
    public static class UpdateService
    {
        private const string Api = "https://api.github.com/repos/itmkoeln/GirAncora-Releases/releases/latest";
        public const string ReleasesPage = "https://github.com/itmkoeln/GirAncora-Releases/releases/latest";

        public static Version Available =>
            LocalState.Current.CheckUpdates == true && Version.TryParse(LocalState.Current.LatestVersion, out Version v) && v > AppInfo.Version ? v : null;

        public static async Task<Version> CheckIfDueAsync()
        {
            LocalState local = LocalState.Current;
            if (local.CheckUpdates != true || DateTime.UtcNow - local.LastCheck < TimeSpan.FromDays(1)) return null;
            local.LastCheck = DateTime.UtcNow;
            local.Save();
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd("GirAncora/" + AppInfo.Version);
                using var doc = JsonDocument.Parse(await http.GetStringAsync(Api));
                string tag = doc.RootElement.GetProperty("tag_name").GetString() ?? "";
                if (Version.TryParse(tag.TrimStart('v'), out Version latest))
                {
                    local.LatestVersion = AppInfo.Trim(latest).ToString();
                    local.Save();
                }
            }
            catch { }
            return Available;
        }
    }
}
