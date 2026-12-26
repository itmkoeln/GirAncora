using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using GirAncora.Platform;

namespace GirAncora.Desktop.Platform.MacOS
{
    public sealed class MacOSPlatformServices : IPlatformServices
    {
        private readonly ConcurrentDictionary<string, byte[]> _iconCache = new ConcurrentDictionary<string, byte[]>(StringComparer.Ordinal);
        private readonly Dictionary<int, Action> _hotkeys = new Dictionary<int, Action>();

        public string PlatformName => "macOS";
        public bool IsWayland => false;

        // -------------------- App Discovery (.app Bundles) --------------------

        public IReadOnlyList<InstalledApp> DiscoverApps()
        {
            var result = new List<InstalledApp>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string[] roots =
            {
                "/Applications",
                "/System/Applications",
                "/System/Applications/Utilities",
                Path.Combine(home, "Applications")
            };

            foreach (string root in roots)
            {
                if (!Directory.Exists(root)) continue;
                foreach (string bundle in Directory.EnumerateDirectories(root, "*.app", SearchOption.TopDirectoryOnly))
                {
                    string name = Path.GetFileNameWithoutExtension(bundle);
                    if (!seen.Add(name)) continue;
                    string iconFile = FindBundleIcon(bundle);
                    result.Add(new InstalledApp
                    {
                        Name = name,
                        Target = bundle,
                        IconPath = iconFile
                    });
                }
            }
            return result.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        private static string FindBundleIcon(string bundlePath)
        {
            string resDir = Path.Combine(bundlePath, "Contents", "Resources");
            if (!Directory.Exists(resDir)) return "";
            string plist = Path.Combine(bundlePath, "Contents", "Info.plist");
            if (File.Exists(plist))
            {
                string iconName = PlatformFactory.RunProcess("/usr/libexec/PlistBuddy", $"-c \"Print :CFBundleIconFile\" \"{plist}\"");
                if (!string.IsNullOrWhiteSpace(iconName))
                {
                    if (!iconName.EndsWith(".icns", StringComparison.OrdinalIgnoreCase)) iconName += ".icns";
                    string candidate = Path.Combine(resDir, iconName);
                    if (File.Exists(candidate)) return candidate;
                }
            }
            return Directory.EnumerateFiles(resDir, "*.icns").FirstOrDefault() ?? "";
        }

        // -------------------- Launching & Icons --------------------

        public void Launch(string target, string arguments = null, string workingDirectory = null, bool runAsAdmin = false)
        {
            if (string.IsNullOrWhiteSpace(target)) return;
            if (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || target.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                OpenUrl(target);
                return;
            }
            if (runAsAdmin)
            {
                string escaped = (target + " " + (arguments ?? "")).Replace("\"", "\\\"");
                PlatformFactory.RunProcess("osascript", $"-e 'do shell script \"{escaped}\" with administrator privileges'");
                return;
            }
            if (target.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
            {
                string args = string.IsNullOrWhiteSpace(arguments) ? $"-a \"{target}\"" : $"-a \"{target}\" --args {arguments}";
                Process.Start(new ProcessStartInfo("open", args) { UseShellExecute = false });
                return;
            }
            if (Directory.Exists(target))
            {
                RevealInFileManager(target);
                return;
            }
            Process.Start(new ProcessStartInfo("open", $"\"{target}\"") { UseShellExecute = false });
        }

        public void OpenUrl(string url)
        {
            if (!string.IsNullOrWhiteSpace(url))
                Process.Start(new ProcessStartInfo("open", $"\"{url}\"") { UseShellExecute = false });
        }

        public void RevealInFileManager(string path)
        {
            if (!string.IsNullOrWhiteSpace(path))
                Process.Start(new ProcessStartInfo("open", $"-R \"{path}\"") { UseShellExecute = false });
        }

        public byte[] LoadIconPng(string targetOrIconPath, int size)
        {
            if (string.IsNullOrWhiteSpace(targetOrIconPath)) return null;
            return _iconCache.GetOrAdd($"{targetOrIconPath}|{size}", _ => ConvertIconToPng(targetOrIconPath, size));
        }

        private static byte[] ConvertIconToPng(string path, int size)
        {
            try
            {
                string source = path.EndsWith(".app", StringComparison.OrdinalIgnoreCase) ? FindBundleIcon(path) : path;
                if (string.IsNullOrWhiteSpace(source) || !File.Exists(source)) return null;
                if (source.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return File.ReadAllBytes(source);
                string tmp = Path.Combine(Path.GetTempPath(), $"girancora-icon-{Guid.NewGuid():N}.png");
                PlatformFactory.RunProcess("sips", $"-s format png -z {size} {size} \"{source}\" --out \"{tmp}\"");
                if (File.Exists(tmp))
                {
                    byte[] bytes = File.ReadAllBytes(tmp);
                    File.Delete(tmp);
                    return bytes;
                }
            }
            catch { }
            return null;
        }

        // -------------------- Window Management (AppleScript / Accessibility) --------------------

        public IReadOnlyList<AppWindowInfo> GetOpenWindows()
        {
            var list = new List<AppWindowInfo>();
            string script = @"
tell application ""System Events""
  set frontApp to name of first application process whose frontmost is true
  set out to """"
  repeat with p in (application processes whose background only is false)
    set pName to name of p
    try
      repeat with w in windows of p
        set wName to name of w
        set pos to position of w
        set sz to size of w
        set out to out & pName & ""|"" & wName & ""|"" & (item 1 of pos) & ""|"" & (item 2 of pos) & ""|"" & (item 1 of sz) & ""|"" & (item 2 of sz) & ""|"" & (pName is frontApp) & linefeed
      end repeat
    end try
  end repeat
  return out
end tell";
            string output = PlatformFactory.RunProcess("osascript", $"-e '{script.Replace("'", "'\\''")}'", 4000);
            int idx = 0;
            foreach (string line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = line.Split('|');
                if (parts.Length < 7) continue;
                int.TryParse(parts[2], out int x);
                int.TryParse(parts[3], out int y);
                int.TryParse(parts[4], out int w);
                int.TryParse(parts[5], out int h);
                bool.TryParse(parts[6].Trim(), out bool active);
                list.Add(new AppWindowInfo
                {
                    Id = $"{parts[0]}::{idx++}",
                    ProcessName = parts[0],
                    Title = parts[1],
                    X = x, Y = y, Width = w, Height = h,
                    IsActive = active,
                    UnreadCount = ParseUnread(parts[1])
                });
            }
            return list;
        }

        public string GetForegroundProcessName() =>
            PlatformFactory.RunProcess("osascript", "-e 'tell application \"System Events\" to return name of first application process whose frontmost is true'");

        public void ActivateWindow(AppWindowInfo window)
        {
            if (window == null || string.IsNullOrWhiteSpace(window.ProcessName)) return;
            string app = window.ProcessName.Replace("\"", "\\\"");
            PlatformFactory.RunProcess("osascript", $"-e 'tell application \"{app}\" to activate'");
        }

        public void MoveWindow(AppWindowInfo window, int x, int y, int width, int height, bool maximize = false)
        {
            if (window == null || string.IsNullOrWhiteSpace(window.ProcessName)) return;
            string app = window.ProcessName.Replace("\"", "\\\"");
            PlatformFactory.RunProcess("osascript",
                $"-e 'tell application \"System Events\" to tell process \"{app}\" to set {{position of window 1, size of window 1}} to {{{{{x}, {y}}}, {{{width}, {height}}}}}'");
        }

        public void MoveActiveWindowToNextMonitor()
        {
            var monitors = GetMonitors();
            if (monitors.Count < 2) return;
            AppWindowInfo active = GetOpenWindows().FirstOrDefault(w => w.IsActive);
            if (active == null) return;
            int current = monitors.ToList().FindIndex(m => active.X >= m.X && active.X < m.X + m.Width);
            MonitorInfo next = monitors[(current + 1) % monitors.Count];
            MoveWindow(active, next.WorkX + 40, next.WorkY + 40, Math.Min(active.Width, next.WorkWidth - 80), Math.Min(active.Height, next.WorkHeight - 80));
        }

        // -------------------- Monitors --------------------

        public IReadOnlyList<MonitorInfo> GetMonitors()
        {
            var list = new List<MonitorInfo>();
            string raw = PlatformFactory.RunProcess("system_profiler", "SPDisplaysDataType");
            int idx = 0, xOffset = 0;
            foreach (Match m in Regex.Matches(raw, @"Resolution:\s+(\d+)\s+x\s+(\d+)"))
            {
                int w = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                int h = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                list.Add(new MonitorInfo
                {
                    Id = "display-" + idx,
                    Name = "Display " + (idx + 1),
                    Index = idx,
                    IsPrimary = idx == 0,
                    X = xOffset, Y = 0, Width = w, Height = h,
                    WorkX = xOffset, WorkY = 25, WorkWidth = w, WorkHeight = h - 25
                });
                xOffset += w;
                idx++;
            }
            if (list.Count == 0)
                list.Add(new MonitorInfo { Id = "display-0", Name = "Built-in Display", Index = 0, IsPrimary = true, Width = 1440, Height = 900, WorkY = 25, WorkWidth = 1440, WorkHeight = 875 });
            return list;
        }

        // -------------------- Global Hotkeys --------------------

        public bool RegisterHotkey(int id, int modifiers, int key, Action callback)
        {
            if (callback == null) return false;
            _hotkeys[id] = callback;
            return true;
        }

        public void UnregisterHotkey(int id) => _hotkeys.Remove(id);
        public void UnregisterAllHotkeys() => _hotkeys.Clear();

        // -------------------- System Actions & Status --------------------

        public void ExecuteSystemAction(string action)
        {
            switch (action)
            {
                case "Lock": PlatformFactory.RunProcess("pmset", "displaysleepnow"); break;
                case "SignOut": PlatformFactory.RunProcess("osascript", "-e 'tell application \"System Events\" to log out'"); break;
                case "Restart": PlatformFactory.RunProcess("osascript", "-e 'tell application \"System Events\" to restart'"); break;
                case "Shutdown": PlatformFactory.RunProcess("osascript", "-e 'tell application \"System Events\" to shut down'"); break;
                case "VolumeUp": PlatformFactory.RunProcess("osascript", "-e 'set volume output volume ((output volume of (get volume settings)) + 5)'"); break;
                case "VolumeDown": PlatformFactory.RunProcess("osascript", "-e 'set volume output volume ((output volume of (get volume settings)) - 5)'"); break;
                case "Mute": PlatformFactory.RunProcess("osascript", "-e 'set volume output muted (not (output muted of (get volume settings)))'"); break;
                case "PlayPause": MediaPlayPause(); break;
                case "NextTrack": MediaNext(); break;
                case "PreviousTrack": MediaPrevious(); break;
                case "RecycleBin": PlatformFactory.RunProcess("osascript", "-e 'tell application \"Finder\" to open trash'"); break;
                case "Screenshot": Process.Start(new ProcessStartInfo("screencapture", "-i -c") { UseShellExecute = false }); break;
            }
        }

        public SystemStatusInfo GetSystemStatus()
        {
            var info = new SystemStatusInfo
            {
                IsOnline = NetworkInterface.GetIsNetworkAvailable(),
                IsRemoteSession = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SSH_CONNECTION"))
            };

            string batt = PlatformFactory.RunProcess("pmset", "-g batt");
            Match bm = Regex.Match(batt, @"(\d+)%");
            if (bm.Success)
            {
                info.HasBattery = true;
                info.BatteryPercent = int.Parse(bm.Groups[1].Value, CultureInfo.InvariantCulture);
                info.IsCharging = batt.Contains("charging", StringComparison.OrdinalIgnoreCase) && !batt.Contains("discharging", StringComparison.OrdinalIgnoreCase);
                info.IsOnBattery = batt.Contains("Battery Power", StringComparison.OrdinalIgnoreCase);
            }

            string vol = PlatformFactory.RunProcess("osascript", "-e 'output volume of (get volume settings)'");
            if (int.TryParse(vol, out int v)) info.VolumePercent = v;
            string muted = PlatformFactory.RunProcess("osascript", "-e 'output muted of (get volume settings)'");
            info.IsMuted = muted.Equals("true", StringComparison.OrdinalIgnoreCase);

            var nets = GetConnectedNetworks();
            if (nets.Count > 0) { info.NetworkName = nets[0]; info.IsWifi = true; }
            return info;
        }

        public IReadOnlyList<string> GetConnectedNetworks()
        {
            string outp = PlatformFactory.RunProcess("networksetup", "-getairportnetwork en0");
            int colon = outp.IndexOf(':');
            if (colon > 0)
            {
                string ssid = outp[(colon + 1)..].Trim();
                if (!string.IsNullOrWhiteSpace(ssid)) return new[] { ssid };
            }
            return Array.Empty<string>();
        }

        public MediaInfo GetCurrentMedia()
        {
            string music = PlatformFactory.RunProcess("osascript", "-e 'if application \"Music\" is running then tell application \"Music\" to if player state is playing then return (name of current track) & \"|\" & (artist of current track)'");
            if (!string.IsNullOrWhiteSpace(music) && music.Contains('|'))
            {
                string[] p = music.Split('|');
                return new MediaInfo { HasSession = true, IsPlaying = true, Title = p[0], Artist = p.Length > 1 ? p[1] : "", AppName = "Music" };
            }
            string spotify = PlatformFactory.RunProcess("osascript", "-e 'if application \"Spotify\" is running then tell application \"Spotify\" to if player state is playing then return (name of current track) & \"|\" & (artist of current track)'");
            if (!string.IsNullOrWhiteSpace(spotify) && spotify.Contains('|'))
            {
                string[] p = spotify.Split('|');
                return new MediaInfo { HasSession = true, IsPlaying = true, Title = p[0], Artist = p.Length > 1 ? p[1] : "", AppName = "Spotify" };
            }
            return new MediaInfo();
        }

        public void MediaPlayPause() => PlatformFactory.RunProcess("osascript", "-e 'if application \"Spotify\" is running then tell application \"Spotify\" to playpause else if application \"Music\" is running then tell application \"Music\" to playpause'");
        public void MediaNext() => PlatformFactory.RunProcess("osascript", "-e 'if application \"Spotify\" is running then tell application \"Spotify\" to next track else if application \"Music\" is running then tell application \"Music\" to next track'");
        public void MediaPrevious() => PlatformFactory.RunProcess("osascript", "-e 'if application \"Spotify\" is running then tell application \"Spotify\" to previous track else if application \"Music\" is running then tell application \"Music\" to previous track'");

        // -------------------- Recent Files --------------------

        public IReadOnlyList<RecentFileEntry> GetRecentFiles(string appFilter = null, int maxCount = 20)
        {
            string raw = PlatformFactory.RunProcess("mdfind", "kMDItemLastUsedDate >= $time.today(-7)");
            var list = new List<RecentFileEntry>();
            foreach (string line in raw.Split('\n', StringSplitOptions.RemoveEmptyEntries).Take(maxCount * 2))
            {
                if (!File.Exists(line)) continue;
                list.Add(new RecentFileEntry { Path = line, Name = Path.GetFileName(line), Modified = File.GetLastWriteTime(line) });
                if (list.Count >= maxCount) break;
            }
            return list;
        }

        // -------------------- Autostart, Keychain, Theme, Paths --------------------

        private static string LaunchAgentPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Library/LaunchAgents/de.itmkoeln.girancora.plist");

        public bool IsAutostartEnabled() => File.Exists(LaunchAgentPath);

        public void SetAutostart(bool enabled)
        {
            try
            {
                if (!enabled) { if (File.Exists(LaunchAgentPath)) File.Delete(LaunchAgentPath); return; }
                Directory.CreateDirectory(Path.GetDirectoryName(LaunchAgentPath)!);
                string exe = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "GirAncora.Desktop");
                string plist = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<!DOCTYPE plist PUBLIC ""-//Apple//DTD PLIST 1.0//EN"" ""http://www.apple.com/DTDs/PropertyList-1.0.dtd"">
<plist version=""1.0""><dict>
  <key>Label</key><string>de.itmkoeln.girancora</string>
  <key>ProgramArguments</key><array><string>{exe}</string></array>
  <key>RunAtLoad</key><true/>
</dict></plist>";
                File.WriteAllText(LaunchAgentPath, plist);
            }
            catch { }
        }

        public string ProtectSecret(string plainText, string scopeKey)
        {
            if (string.IsNullOrEmpty(plainText)) return "";
            string res = PlatformFactory.RunProcess("security", $"add-generic-password -U -a \"{scopeKey}\" -s \"de.itmkoeln.girancora\" -w \"{plainText.Replace("\"", "\\\"")}\"");
            return string.IsNullOrEmpty(res) ? "keychain:" + scopeKey : PlatformFactory.FallbackProtect(plainText, scopeKey);
        }

        public string UnprotectSecret(string protectedText, string scopeKey)
        {
            if (string.IsNullOrEmpty(protectedText)) return "";
            if (protectedText.StartsWith("keychain:", StringComparison.Ordinal))
            {
                string account = protectedText[9..];
                return PlatformFactory.RunProcess("security", $"find-generic-password -a \"{account}\" -s \"de.itmkoeln.girancora\" -w");
            }
            return PlatformFactory.FallbackUnprotect(protectedText, scopeKey);
        }

        public bool IsDarkTheme() =>
            PlatformFactory.RunProcess("defaults", "read -g AppleInterfaceStyle").Equals("Dark", StringComparison.OrdinalIgnoreCase);

        public uint GetAccentColorRgb()
        {
            string val = PlatformFactory.RunProcess("defaults", "read -g AppleAccentColor");
            return val switch
            {
                "0" => 0xFF3B30, // Red
                "1" => 0xFF9500, // Orange
                "2" => 0xFFCC00, // Yellow
                "3" => 0x34C759, // Green
                "5" => 0xAF52DE, // Purple
                "6" => 0xFF2D55, // Pink
                _ => 0x007AFF    // macOS Blue
            };
        }

        public string GetDefaultDataDirectory() =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library/Application Support/GirAncora");

        public string GetLocalStateDirectory() =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library/Application Support/GirAncora/Local");

        public string GetSystemPolicyFilePath() => "/Library/Application Support/GirAncora/policy.xml";

        public void PlayAlertSound() => PlatformFactory.RunProcess("afplay", "/System/Library/Sounds/Glass.aiff");

        private static int ParseUnread(string title)
        {
            Match m = Regex.Match(title ?? "", @"\((\d+)\)");
            return m.Success && int.TryParse(m.Groups[1].Value, out int n) ? n : 0;
        }

        public void Dispose() => UnregisterAllHotkeys();
    }
}
