using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml.Linq;
using GirAncora.Platform;

namespace GirAncora.Desktop.Platform.Linux
{
    public sealed class LinuxPlatformServices : IPlatformServices
    {
        private readonly ConcurrentDictionary<string, byte[]> _iconCache = new ConcurrentDictionary<string, byte[]>(StringComparer.Ordinal);
        private readonly Dictionary<int, (uint keycode, uint mods, Action cb)> _hotkeys = new Dictionary<int, (uint, uint, Action)>();
        private IntPtr _xDisplay;
        private Thread _xThread;
        private volatile bool _running = true;

        public string PlatformName => IsWayland ? "Linux (Wayland)" : "Linux (X11)";
        public bool IsWayland { get; }

        public LinuxPlatformServices()
        {
            string session = Environment.GetEnvironmentVariable("XDG_SESSION_TYPE") ?? "";
            string wayland = Environment.GetEnvironmentVariable("WAYLAND_DISPLAY") ?? "";
            IsWayland = session.Equals("wayland", StringComparison.OrdinalIgnoreCase) || !string.IsNullOrEmpty(wayland);
            if (!IsWayland) TryStartX11HotkeyLoop();
        }

        // -------------------- App Discovery (.desktop) --------------------

        public IReadOnlyList<InstalledApp> DiscoverApps()
        {
            var result = new List<InstalledApp>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string[] dirs =
            {
                Path.Combine(home, ".local/share/applications"),
                Path.Combine(home, ".local/share/flatpak/exports/share/applications"),
                "/usr/local/share/applications",
                "/usr/share/applications",
                "/var/lib/flatpak/exports/share/applications",
                "/var/lib/snapd/desktop/applications"
            };

            foreach (string dir in dirs)
            {
                if (!Directory.Exists(dir)) continue;
                foreach (string file in Directory.EnumerateFiles(dir, "*.desktop", SearchOption.AllDirectories))
                {
                    InstalledApp app = ParseDesktopFile(file);
                    if (app != null && seen.Add(app.Name))
                        result.Add(app);
                }
            }
            return result.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        private static InstalledApp ParseDesktopFile(string file)
        {
            try
            {
                bool inEntry = false;
                string name = null, exec = null, icon = null, cat = "", keywords = "", type = "";
                bool noDisplay = false, hidden = false;
                string lang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

                foreach (string raw in File.ReadLines(file))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line[0] == '#') continue;
                    if (line[0] == '[') { inEntry = line.Equals("[Desktop Entry]", StringComparison.Ordinal); continue; }
                    if (!inEntry) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line[..eq].Trim();
                    string val = line[(eq + 1)..].Trim();

                    if (key == "Type") type = val;
                    else if (key == "NoDisplay") noDisplay = val.Equals("true", StringComparison.OrdinalIgnoreCase);
                    else if (key == "Hidden") hidden = val.Equals("true", StringComparison.OrdinalIgnoreCase);
                    else if (key == $"Name[{lang}]") name = val;
                    else if (key == "Name" && name == null) name = val;
                    else if (key == "Exec") exec = val;
                    else if (key == "Icon") icon = val;
                    else if (key == "Categories") cat = val;
                    else if (key == "Keywords") keywords = val;
                }

                if (type != "Application" || noDisplay || hidden || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(exec))
                    return null;

                string cleaned = Regex.Replace(exec, @"\s+%[fFuUdDnNickvm]", "").Trim();
                SplitCommand(cleaned, out string target, out string args);
                return new InstalledApp
                {
                    Name = name,
                    Target = target,
                    Arguments = args,
                    IconPath = icon ?? "",
                    Category = cat,
                    Keywords = keywords
                };
            }
            catch { return null; }
        }

        private static void SplitCommand(string cmd, out string target, out string args)
        {
            cmd = cmd.Trim();
            if (cmd.StartsWith('"'))
            {
                int end = cmd.IndexOf('"', 1);
                if (end > 1)
                {
                    target = cmd[1..end];
                    args = cmd[(end + 1)..].Trim();
                    return;
                }
            }
            int sp = cmd.IndexOf(' ');
            if (sp > 0) { target = cmd[..sp]; args = cmd[(sp + 1)..].Trim(); }
            else { target = cmd; args = ""; }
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
            if (Directory.Exists(target))
            {
                RevealInFileManager(target);
                return;
            }
            if (target.EndsWith(".desktop", StringComparison.OrdinalIgnoreCase) && File.Exists(target))
            {
                InstalledApp parsed = ParseDesktopFile(target);
                if (parsed != null) { target = parsed.Target; arguments = string.IsNullOrEmpty(arguments) ? parsed.Arguments : arguments; }
            }

            var psi = new ProcessStartInfo
            {
                FileName = runAsAdmin ? "pkexec" : target,
                Arguments = runAsAdmin ? $"\"{target}\" {arguments}".Trim() : (arguments ?? ""),
                WorkingDirectory = !string.IsNullOrWhiteSpace(workingDirectory) && Directory.Exists(workingDirectory) ? workingDirectory : "",
                UseShellExecute = false
            };
            Process.Start(psi);
        }

        public void OpenUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            Process.Start(new ProcessStartInfo("xdg-open", $"\"{url}\"") { UseShellExecute = false });
        }

        public void RevealInFileManager(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            string dir = Directory.Exists(path) ? path : Path.GetDirectoryName(path) ?? path;
            Process.Start(new ProcessStartInfo("xdg-open", $"\"{dir}\"") { UseShellExecute = false });
        }

        public byte[] LoadIconPng(string targetOrIconPath, int size)
        {
            if (string.IsNullOrWhiteSpace(targetOrIconPath)) return null;
            return _iconCache.GetOrAdd($"{targetOrIconPath}|{size}", _ => ResolveIconBytes(targetOrIconPath, size));
        }

        private static byte[] ResolveIconBytes(string iconRef, int size)
        {
            try
            {
                if (File.Exists(iconRef) && iconRef.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                    return File.ReadAllBytes(iconRef);

                string name = Path.GetFileNameWithoutExtension(iconRef);
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string[] roots =
                {
                    Path.Combine(home, ".local/share/icons"),
                    "/usr/share/icons/hicolor",
                    "/usr/share/icons/Adwaita",
                    "/usr/share/icons/breeze",
                    "/usr/share/icons/Papirus",
                    "/usr/share/pixmaps"
                };
                string[] sizes = { "128x128", "64x64", "48x48", "256x256", "32x32" };
                foreach (string root in roots)
                {
                    if (!Directory.Exists(root)) continue;
                    string direct = Path.Combine(root, name + ".png");
                    if (File.Exists(direct)) return File.ReadAllBytes(direct);
                    foreach (string s in sizes)
                    {
                        foreach (string cat in new[] { "apps", "places", "actions", "categories", "mimetypes" })
                        {
                            string candidate = Path.Combine(root, s, cat, name + ".png");
                            if (File.Exists(candidate)) return File.ReadAllBytes(candidate);
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        // -------------------- Window Management --------------------

        public IReadOnlyList<AppWindowInfo> GetOpenWindows()
        {
            var windows = new List<AppWindowInfo>();
            if (IsWayland)
            {
                // Hyprland / Sway IPC fallback on Wayland
                if (PlatformFactory.CommandExists("hyprctl"))
                    return ParseHyprlandWindows();
                return windows;
            }

            // X11 via wmctrl -lGp
            string output = PlatformFactory.RunProcess("wmctrl", "-lGp");
            if (string.IsNullOrWhiteSpace(output)) return windows;

            string activeHex = PlatformFactory.RunProcess("xdotool", "getactivewindow");
            long.TryParse(activeHex, out long activeId);

            foreach (string line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = Regex.Split(line.Trim(), @"\s+");
                if (parts.Length < 8) continue;
                if (!long.TryParse(parts[0].Replace("0x", ""), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out long wid)) continue;
                int.TryParse(parts[2], out int pid);
                int.TryParse(parts[3], out int x);
                int.TryParse(parts[4], out int y);
                int.TryParse(parts[5], out int w);
                int.TryParse(parts[6], out int h);
                string title = string.Join(' ', parts.Skip(8));
                string proc = GetProcessName(pid);

                windows.Add(new AppWindowInfo
                {
                    Handle = new IntPtr(wid),
                    Id = parts[0],
                    Title = title,
                    ProcessName = proc,
                    ExecutablePath = GetProcessExe(pid),
                    X = x,
                    Y = y,
                    Width = w,
                    Height = h,
                    IsActive = wid == activeId,
                    UnreadCount = ParseUnreadFromTitle(title)
                });
            }
            return windows;
        }

        private static IReadOnlyList<AppWindowInfo> ParseHyprlandWindows()
        {
            var list = new List<AppWindowInfo>();
            try
            {
                string json = PlatformFactory.RunProcess("hyprctl", "clients -j");
                if (string.IsNullOrWhiteSpace(json)) return list;
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                foreach (var el in doc.RootElement.EnumerateArray())
                {
                    string title = el.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "";
                    string cls = el.TryGetProperty("class", out var c) ? c.GetString() ?? "" : "";
                    string addr = el.TryGetProperty("address", out var a) ? a.GetString() ?? "" : "";
                    list.Add(new AppWindowInfo
                    {
                        Id = addr,
                        Title = title,
                        ProcessName = cls,
                        UnreadCount = ParseUnreadFromTitle(title)
                    });
                }
            }
            catch { }
            return list;
        }

        public string GetForegroundProcessName()
        {
            if (IsWayland) return "";
            string pidStr = PlatformFactory.RunProcess("xdotool", "getactivewindow getwindowpid");
            return int.TryParse(pidStr, out int pid) ? GetProcessName(pid) : "";
        }

        public void ActivateWindow(AppWindowInfo window)
        {
            if (window == null) return;
            if (IsWayland)
            {
                if (!string.IsNullOrEmpty(window.Id) && PlatformFactory.CommandExists("hyprctl"))
                    PlatformFactory.RunProcess("hyprctl", $"dispatch focuswindow address:{window.Id}");
                return;
            }
            if (!string.IsNullOrEmpty(window.Id))
                PlatformFactory.RunProcess("wmctrl", $"-i -a {window.Id}");
        }

        public void MoveWindow(AppWindowInfo window, int x, int y, int width, int height, bool maximize = false)
        {
            if (window == null || IsWayland || string.IsNullOrEmpty(window.Id)) return;
            PlatformFactory.RunProcess("wmctrl", $"-i -r {window.Id} -b remove,maximized_vert,maximized_horz");
            PlatformFactory.RunProcess("wmctrl", $"-i -r {window.Id} -e 0,{x},{y},{width},{height}");
            if (maximize)
                PlatformFactory.RunProcess("wmctrl", $"-i -r {window.Id} -b add,maximized_vert,maximized_horz");
        }

        public void MoveActiveWindowToNextMonitor()
        {
            var monitors = GetMonitors();
            if (monitors.Count < 2 || IsWayland) return;
            AppWindowInfo active = GetOpenWindows().FirstOrDefault(w => w.IsActive);
            if (active == null) return;
            int current = monitors.ToList().FindIndex(m => active.X >= m.X && active.X < m.X + m.Width);
            MonitorInfo next = monitors[(current + 1) % monitors.Count];
            MoveWindow(active, next.WorkX + 40, next.WorkY + 40, Math.Min(active.Width, next.WorkWidth - 80), Math.Min(active.Height, next.WorkHeight - 80));
        }

        // -------------------- Monitors --------------------

        public IReadOnlyList<MonitorInfo> GetMonitors()
        {
            var result = new List<MonitorInfo>();
            string output = PlatformFactory.RunProcess("xrandr", "--query");
            int idx = 0;
            foreach (Match m in Regex.Matches(output, @"^(\S+)\s+connected\s+(primary\s+)?(\d+)x(\d+)\+(\d+)\+(\d+)", RegexOptions.Multiline))
            {
                int w = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
                int h = int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);
                int x = int.Parse(m.Groups[5].Value, CultureInfo.InvariantCulture);
                int y = int.Parse(m.Groups[6].Value, CultureInfo.InvariantCulture);
                result.Add(new MonitorInfo
                {
                    Id = m.Groups[1].Value,
                    Name = m.Groups[1].Value,
                    Index = idx++,
                    IsPrimary = !string.IsNullOrEmpty(m.Groups[2].Value),
                    X = x, Y = y, Width = w, Height = h,
                    WorkX = x, WorkY = y, WorkWidth = w, WorkHeight = h
                });
            }
            if (result.Count == 0)
                result.Add(new MonitorInfo { Id = "default", Name = "Monitor 1", Index = 0, IsPrimary = true, Width = 1920, Height = 1080, WorkWidth = 1920, WorkHeight = 1080 });
            return result;
        }

        // -------------------- Global Hotkeys (X11) --------------------

        [DllImport("libX11.so.6")] private static extern IntPtr XOpenDisplay(IntPtr display);
        [DllImport("libX11.so.6")] private static extern IntPtr XDefaultRootWindow(IntPtr display);
        [DllImport("libX11.so.6")] private static extern uint XKeysymToKeycode(IntPtr display, ulong keysym);
        [DllImport("libX11.so.6")] private static extern int XGrabKey(IntPtr display, int keycode, uint modifiers, IntPtr grabWindow, bool ownerEvents, int pointerMode, int keyboardMode);
        [DllImport("libX11.so.6")] private static extern int XUngrabKey(IntPtr display, int keycode, uint modifiers, IntPtr grabWindow);
        [DllImport("libX11.so.6")] private static extern int XPending(IntPtr display);
        [DllImport("libX11.so.6")] private static extern int XNextEvent(IntPtr display, byte[] xevent);
        [DllImport("libX11.so.6")] private static extern int XCloseDisplay(IntPtr display);

        private void TryStartX11HotkeyLoop()
        {
            try
            {
                _xDisplay = XOpenDisplay(IntPtr.Zero);
                if (_xDisplay == IntPtr.Zero) return;
                _xThread = new Thread(X11Loop) { IsBackground = true, Name = "GirAncora.X11Hotkeys" };
                _xThread.Start();
            }
            catch { _xDisplay = IntPtr.Zero; }
        }

        private void X11Loop()
        {
            byte[] ev = new byte[192];
            while (_running && _xDisplay != IntPtr.Zero)
            {
                try
                {
                    if (XPending(_xDisplay) > 0)
                    {
                        XNextEvent(_xDisplay, ev);
                        int type = BitConverter.ToInt32(ev, 0);
                        if (type == 2) // KeyPress
                        {
                            uint state = BitConverter.ToUInt32(ev, 80) & 0x4D; // Shift|Control|Mod1|Mod4
                            uint code = BitConverter.ToUInt32(ev, 84);
                            lock (_hotkeys)
                            {
                                foreach (var kv in _hotkeys.Values)
                                    if (kv.keycode == code && kv.mods == state)
                                        ThreadPool.QueueUserWorkItem(_ => kv.cb());
                            }
                        }
                    }
                    else Thread.Sleep(25);
                }
                catch { Thread.Sleep(100); }
            }
        }

        public bool RegisterHotkey(int id, int modifiers, int key, Action callback)
        {
            if (_xDisplay == IntPtr.Zero || callback == null) return false;
            try
            {
                uint xMods = 0;
                if ((modifiers & 1) != 0) xMods |= 8;  // Alt -> Mod1
                if ((modifiers & 2) != 0) xMods |= 4;  // Ctrl -> Control
                if ((modifiers & 4) != 0) xMods |= 1;  // Shift -> Shift
                if ((modifiers & 8) != 0) xMods |= 64; // Super -> Mod4
                ulong keysym = key == 0x20 ? 0x0020UL : (ulong)char.ToLowerInvariant((char)key);
                uint code = XKeysymToKeycode(_xDisplay, keysym);
                if (code == 0) return false;
                IntPtr root = XDefaultRootWindow(_xDisplay);
                XGrabKey(_xDisplay, (int)code, xMods, root, true, 1, 1);
                lock (_hotkeys) _hotkeys[id] = (code, xMods, callback);
                return true;
            }
            catch { return false; }
        }

        public void UnregisterHotkey(int id)
        {
            if (_xDisplay == IntPtr.Zero) return;
            lock (_hotkeys)
            {
                if (_hotkeys.Remove(id, out var entry))
                    try { XUngrabKey(_xDisplay, (int)entry.keycode, entry.mods, XDefaultRootWindow(_xDisplay)); } catch { }
            }
        }

        public void UnregisterAllHotkeys()
        {
            lock (_hotkeys)
            {
                foreach (int id in _hotkeys.Keys.ToList()) UnregisterHotkey(id);
            }
        }

        // -------------------- System Actions & Status --------------------

        public void ExecuteSystemAction(string action)
        {
            switch (action)
            {
                case "Lock": PlatformFactory.RunProcess("loginctl", "lock-session"); break;
                case "SignOut": PlatformFactory.RunProcess("loginctl", "terminate-user " + Environment.UserName); break;
                case "Restart": PlatformFactory.RunProcess("systemctl", "reboot"); break;
                case "Shutdown": PlatformFactory.RunProcess("systemctl", "poweroff"); break;
                case "VolumeUp": AdjustVolume("+5%"); break;
                case "VolumeDown": AdjustVolume("-5%"); break;
                case "Mute": ToggleMute(); break;
                case "PlayPause": MediaPlayPause(); break;
                case "NextTrack": MediaNext(); break;
                case "PreviousTrack": MediaPrevious(); break;
                case "RecycleBin": OpenUrl("trash:///"); break;
                case "Screenshot": TakeScreenshot(); break;
            }
        }

        private static void AdjustVolume(string delta)
        {
            if (PlatformFactory.CommandExists("wpctl"))
                PlatformFactory.RunProcess("wpctl", $"set-volume @DEFAULT_AUDIO_SINK@ {(delta.StartsWith('+') ? "5%+" : "5%-")}");
            else
                PlatformFactory.RunProcess("pactl", $"set-sink-volume @DEFAULT_SINK@ {delta}");
        }

        private static void ToggleMute()
        {
            if (PlatformFactory.CommandExists("wpctl"))
                PlatformFactory.RunProcess("wpctl", "set-mute @DEFAULT_AUDIO_SINK@ toggle");
            else
                PlatformFactory.RunProcess("pactl", "set-sink-mute @DEFAULT_SINK@ toggle");
        }

        private static void TakeScreenshot()
        {
            if (PlatformFactory.CommandExists("gnome-screenshot")) Process.Start("gnome-screenshot", "-i");
            else if (PlatformFactory.CommandExists("spectacle")) Process.Start("spectacle");
            else if (PlatformFactory.CommandExists("flameshot")) Process.Start("flameshot", "gui");
            else if (PlatformFactory.CommandExists("grim")) Process.Start("grim");
        }

        public SystemStatusInfo GetSystemStatus()
        {
            var info = new SystemStatusInfo
            {
                IsOnline = NetworkInterface.GetIsNetworkAvailable(),
                IsRemoteSession = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SSH_CONNECTION"))
                    || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("XRDP_SESSION"))
            };

            // Battery from /sys/class/power_supply
            try
            {
                string ps = "/sys/class/power_supply";
                if (Directory.Exists(ps))
                {
                    string bat = Directory.GetDirectories(ps, "BAT*").FirstOrDefault();
                    if (bat != null)
                    {
                        info.HasBattery = true;
                        if (int.TryParse(File.ReadAllText(Path.Combine(bat, "capacity")).Trim(), out int cap))
                            info.BatteryPercent = cap;
                        string status = File.ReadAllText(Path.Combine(bat, "status")).Trim();
                        info.IsCharging = status.Equals("Charging", StringComparison.OrdinalIgnoreCase);
                        info.IsOnBattery = status.Equals("Discharging", StringComparison.OrdinalIgnoreCase);
                    }
                }
            }
            catch { }

            // Network name
            var nets = GetConnectedNetworks();
            if (nets.Count > 0) { info.NetworkName = nets[0]; info.IsWifi = true; }

            // Volume
            if (PlatformFactory.CommandExists("wpctl"))
            {
                string vol = PlatformFactory.RunProcess("wpctl", "get-volume @DEFAULT_AUDIO_SINK@");
                Match m = Regex.Match(vol, @"(\d+\.\d+)");
                if (m.Success && double.TryParse(m.Groups[1].Value, CultureInfo.InvariantCulture, out double v))
                    info.VolumePercent = (int)Math.Round(v * 100);
                info.IsMuted = vol.Contains("MUTED", StringComparison.OrdinalIgnoreCase);
            }

            return info;
        }

        public IReadOnlyList<string> GetConnectedNetworks()
        {
            var list = new List<string>();
            if (PlatformFactory.CommandExists("nmcli"))
            {
                string outp = PlatformFactory.RunProcess("nmcli", "-t -f NAME connection show --active");
                foreach (string line in outp.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                    if (!string.IsNullOrWhiteSpace(line)) list.Add(line.Trim());
            }
            return list;
        }

        public MediaInfo GetCurrentMedia()
        {
            if (!PlatformFactory.CommandExists("playerctl")) return new MediaInfo();
            string status = PlatformFactory.RunProcess("playerctl", "status");
            if (string.IsNullOrWhiteSpace(status)) return new MediaInfo();
            string title = PlatformFactory.RunProcess("playerctl", "metadata title");
            string artist = PlatformFactory.RunProcess("playerctl", "metadata artist");
            return new MediaInfo
            {
                HasSession = true,
                IsPlaying = status.Equals("Playing", StringComparison.OrdinalIgnoreCase),
                Title = title,
                Artist = artist
            };
        }

        public void MediaPlayPause() => PlatformFactory.RunProcess("playerctl", "play-pause");
        public void MediaNext() => PlatformFactory.RunProcess("playerctl", "next");
        public void MediaPrevious() => PlatformFactory.RunProcess("playerctl", "previous");

        // -------------------- Recent Files (XBEL) --------------------

        public IReadOnlyList<RecentFileEntry> GetRecentFiles(string appFilter = null, int maxCount = 20)
        {
            var result = new List<RecentFileEntry>();
            string xbel = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local/share/recently-used.xbel");
            if (!File.Exists(xbel)) return result;
            try
            {
                XDocument doc = XDocument.Load(xbel);
                foreach (XElement bm in doc.Descendants("bookmark"))
                {
                    string href = (string)bm.Attribute("href") ?? "";
                    if (!href.StartsWith("file://", StringComparison.OrdinalIgnoreCase)) continue;
                    string localPath = Uri.UnescapeDataString(new Uri(href).LocalPath);
                    if (!File.Exists(localPath)) continue;
                    string apps = string.Join(" ", bm.Descendants().Where(e => e.Name.LocalName == "application").Select(e => (string)e.Attribute("name") ?? ""));
                    if (!string.IsNullOrEmpty(appFilter) && !apps.Contains(appFilter, StringComparison.OrdinalIgnoreCase)) continue;
                    DateTime.TryParse((string)bm.Attribute("modified"), out DateTime mod);
                    result.Add(new RecentFileEntry { Path = localPath, Name = Path.GetFileName(localPath), AppHint = apps, Modified = mod });
                }
            }
            catch { }
            return result.OrderByDescending(r => r.Modified).Take(maxCount).ToList();
        }

        // -------------------- Autostart, Secrets, Theme, Paths --------------------

        private static string AutostartFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config/autostart/girancora.desktop");

        public bool IsAutostartEnabled() => File.Exists(AutostartFile);

        public void SetAutostart(bool enabled)
        {
            try
            {
                if (!enabled) { if (File.Exists(AutostartFile)) File.Delete(AutostartFile); return; }
                Directory.CreateDirectory(Path.GetDirectoryName(AutostartFile)!);
                string exe = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "GirAncora.Desktop");
                File.WriteAllText(AutostartFile,
                    $"[Desktop Entry]\nType=Application\nName=GirAncora\nExec=\"{exe}\"\nX-GNOME-Autostart-enabled=true\n");
            }
            catch { }
        }

        public string ProtectSecret(string plainText, string scopeKey) => PlatformFactory.FallbackProtect(plainText, scopeKey);
        public string UnprotectSecret(string protectedText, string scopeKey) => PlatformFactory.FallbackUnprotect(protectedText, scopeKey);

        public bool IsDarkTheme()
        {
            string scheme = PlatformFactory.RunProcess("gsettings", "get org.gnome.desktop.interface color-scheme");
            if (scheme.Contains("dark", StringComparison.OrdinalIgnoreCase)) return true;
            string gtk = PlatformFactory.RunProcess("gsettings", "get org.gnome.desktop.interface gtk-theme");
            return gtk.Contains("dark", StringComparison.OrdinalIgnoreCase);
        }

        public uint GetAccentColorRgb() => 0x4CC2FF;

        public string GetDefaultDataDirectory()
        {
            string xdg = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            string root = !string.IsNullOrWhiteSpace(xdg) ? xdg : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
            return Path.Combine(root, "GirAncora");
        }

        public string GetLocalStateDirectory()
        {
            string xdg = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
            string root = !string.IsNullOrWhiteSpace(xdg) ? xdg : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local/share");
            return Path.Combine(root, "GirAncora");
        }

        public string GetSystemPolicyFilePath() => "/etc/girancora/policy.xml";

        public void PlayAlertSound()
        {
            if (PlatformFactory.CommandExists("paplay"))
                PlatformFactory.RunProcess("paplay", "/usr/share/sounds/freedesktop/stereo/complete.oga");
            else
                Console.Beep();
        }

        private static string GetProcessName(int pid)
        {
            try { return File.ReadAllText($"/proc/{pid}/comm").Trim(); }
            catch { return ""; }
        }

        private static string GetProcessExe(int pid)
        {
            try { return File.ResolveLinkTarget($"/proc/{pid}/exe", true)?.FullName ?? ""; }
            catch { return ""; }
        }

        private static int ParseUnreadFromTitle(string title)
        {
            Match m = Regex.Match(title ?? "", @"\((\d+)\)");
            return m.Success && int.TryParse(m.Groups[1].Value, out int n) ? n : 0;
        }

        public void Dispose()
        {
            _running = false;
            UnregisterAllHotkeys();
            if (_xDisplay != IntPtr.Zero)
            {
                try { XCloseDisplay(_xDisplay); } catch { }
                _xDisplay = IntPtr.Zero;
            }
        }
    }
}
