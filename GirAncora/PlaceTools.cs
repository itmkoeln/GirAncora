using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Zuhause, Firma und unterwegs: FRITZ!Box, Selbsthilfe, Meldungen, WLAN, Wege, Bildschirmauflösung.</summary>
    internal static class PlaceTools
    {
        public const string Fritz = "FritzBox", Help = "HelpDesk", News = "Announcements", Wifi = "WifiProfiles", Way = "Commute", Mode = "ScreenMode";
        private static Gadget New(string action, Func<string> name, int rgb, int group, Func<List<DockItem>> ring, Func<string> empty, Action<GlyphInk, Pen, SolidBrush> draw, Action setup = null) { return new Gadget { Action = action, Feature = Features.Places, Name = name, Rgb = rgb, Group = group, Ring = ring, Empty = empty, Draw = draw, Setup = setup, Ready = setup == null ? (Func<bool>)null : () => ToolBox.Read(action) != null }; }

        internal static readonly Gadget[] Gadgets =
        {
            new Gadget { Action = Fritz, Feature = Features.Places, Name = () => "FRITZ!Box", Rgb = 0xB0341F, Group = 4, Open = () => MiniForm.Open<RouterForm>(),
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -28, 0, 56, 20); g.DrawLine(pen, -18, 0, -18, -24); g.DrawLine(pen, 18, 0, 18, -24); foreach (int x in new[] { -16, -4, 8 }) g.FillEllipse(brush, x, 7, 6, 6); g.DrawArc(pen, -10, -22, 20, 20, 200, 140); } },
            New(Help, () => L.T("HelpDesk"), 0x3C6E8F, 4, HelpDesk.Ring, null, (g, pen, brush) => { g.DrawEllipse(pen, -26, -26, 52, 52); g.DrawEllipse(pen, -11, -11, 22, 22); foreach (int a in new[] { 45, 135, 225, 315 }) g.DrawLine(pen, (float)Math.Cos(a * Math.PI / 180) * 12, (float)Math.Sin(a * Math.PI / 180) * 12, (float)Math.Cos(a * Math.PI / 180) * 25, (float)Math.Sin(a * Math.PI / 180) * 25); }),
            new Gadget { Action = News, Feature = Features.Places, Name = () => L.T("Announcements"), Rgb = 0xC77D1E, Group = 4, Open = Announce.Open, Setup = Announce.Setup, Live = () => Announce.Live,
                Draw = (g, pen, brush) => { g.DrawPolygon(pen, new[] { P(-24, -8), P(-10, -8), P(16, -24), P(16, 20), P(-10, 6), P(-24, 6) }); g.DrawLine(pen, -14, 8, -10, 25); g.DrawArc(pen, 12, -12, 16, 20, -70, 140); } },
            New(Wifi, () => L.T("WifiProfiles"), 0x2E7FB8, 4, WifiList.Read, () => L.T("WifiEmpty"), (g, pen, brush) => { g.DrawArc(pen, -30, -22, 60, 60, 225, 90); g.DrawArc(pen, -20, -10, 40, 40, 225, 90); g.DrawArc(pen, -10, 2, 20, 20, 225, 90); g.FillEllipse(brush, -4, 16, 8, 8); }),
            New(Way, () => L.T("Commute"), 0x4F7A3A, 6, Ways, () => L.T("CommuteHint"), (g, pen, brush) => { g.DrawLines(pen, new[] { P(-24, 26), P(-9, -26) }); g.DrawLines(pen, new[] { P(24, 26), P(9, -26) }); g.DrawLine(pen, 0, -22, 0, -12); g.DrawLine(pen, 0, -3, 0, 7); g.DrawLine(pen, 0, 16, 0, 26); }, () => LinesForm.Edit(Way, L.T("Commute"), L.T("CommuteHint"))),
            New(Mode, () => L.T("ScreenMode"), 0x4B4F8F, 2, ScreenModes.Read, null, (g, pen, brush) => { g.DrawRectangle(pen, -28, -22, 56, 36); g.DrawLine(pen, -12, 24, 12, 24); g.DrawLines(pen, new[] { P(-16, -4), P(-16, -12), P(-8, -12) }); g.DrawLines(pen, new[] { P(16, -4), P(16, 4), P(8, 4) }); })
        };

        /// <summary>"Arbeit = Musterstraße 1, Köln > Bahnhofstraße 5, Bonn": öffnet den Weg mit Verkehrslage im Browser.</summary>
        private static List<DockItem> Ways()
        {
            var list = new List<DockItem>();
            foreach (string line in ToolBox.Lines(Way).Take(20))
            {
                int name = line.IndexOf('='), to = line.IndexOf('>');
                if (name < 1 || to < name) continue;
                string url = "https://www.google.com/maps/dir/?api=1&origin=" + Uri.EscapeDataString(line.Substring(name + 1, to - name - 1).Trim()) + "&destination=" + Uri.EscapeDataString(line.Substring(to + 1).Trim());
                list.Add(Entry(line.Substring(0, name).Trim(), Way, _ => WebSearch.Shell(url)));
            }
            return list;
        }
    }

    // ---------------------------------------------------------------------- FRITZ!Box

    /// <summary>Was die FRITZ!Box im Heimnetz ohne Kennwort über die Internetverbindung verrät (UPnP, IGD).</summary>
    internal sealed class RouterForm : MiniForm
    {
        private readonly Label _state = new Label { AutoSize = true, Text = "…", Margin = new Padding(3, 6, 3, 6) };
        public RouterForm() : base("FRITZ!Box")
        {
            T.Controls.Add(_state);
            T.Controls.Add(Row(Btn(L.T("FritzOpen"), () => WebSearch.Shell("http://fritz.box/")), Btn(L.T("PutCopy"), () => Copy(_state.Text))));
            T.Controls.Add(Hint(L.T("FritzHint")));
            Finish();
            Shown += async (s, e) => { string text = await Task.Run(Read); if (!IsDisposed) _state.Text = text; };
        }

        private static string Read()
        {
            try
            {
                using (HttpClient http = DisplayTools.Client(6))
                {
                    Dictionary<string, string> Ask(string service, string path, string action)
                    {
                        using (var request = new HttpRequestMessage(HttpMethod.Post, "http://fritz.box:49000/igdupnp/control/" + path))
                        {
                            request.Content = new StringContent("<?xml version=\"1.0\"?><s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\" s:encodingStyle=\"http://schemas.xmlsoap.org/soap/encoding/\"><s:Body><u:" + action + " xmlns:u=\"" + service + "\"/></s:Body></s:Envelope>", Encoding.UTF8, "text/xml");
                            request.Headers.TryAddWithoutValidation("SOAPACTION", "\"" + service + "#" + action + "\"");
                            using (HttpResponseMessage r = http.Send(request)) using (Stream body = r.EnsureSuccessStatusCode().Content.ReadAsStream()) return XDocument.Load(body).Descendants().Where(x => !x.HasElements).GroupBy(x => x.Name.LocalName).ToDictionary(x => x.Key, x => x.First().Value);
                        }
                    }
                    const string ip = "urn:schemas-upnp-org:service:WANIPConnection:1", link = "urn:schemas-upnp-org:service:WANCommonInterfaceConfig:1";
                    var status = Ask(ip, "WANIPConn1", "GetStatusInfo"); var address = Ask(ip, "WANIPConn1", "GetExternalIPAddress"); var line = Ask(link, "WANCommonIFC1", "GetCommonLinkProperties");
                    string Speed(string key) { return line.TryGetValue(key, out string v) && double.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out double b) ? (b / 1e6).ToString("0.#", L.Culture) + " Mbit/s" : "–"; }
                    var up = TimeSpan.FromSeconds(double.TryParse(status.GetValueOrDefault("NewUptime"), out double s) ? s : 0);
                    return (status.GetValueOrDefault("NewConnectionStatus") == "Connected" ? "● " + L.T("FritzOnline") : "○ " + L.T("FritzOffline")) + "\r\n" + L.T("FritzSince", (int)up.TotalDays, up.Hours, up.Minutes) + "\r\nIPv4: " + address.GetValueOrDefault("NewExternalIPAddress", "–") + "\r\n↓ " + Speed("NewLayer1DownstreamMaxBitRate") + "   ↑ " + Speed("NewLayer1UpstreamMaxBitRate");
                }
            }
            catch (Exception ex) when (DisplayTools.Offline(ex)) { return L.T("FritzMissing"); }
        }
    }

    // ---------------------------------------------------------------------- Selbsthilfe

    /// <summary>Was die Hotline zuerst fragt und zuerst rät.</summary>
    internal static class HelpDesk
    {
        [DllImport("mpr.dll", CharSet = CharSet.Unicode)] private static extern int WNetRestoreSingleConnectionW(IntPtr window, string device, bool ui);

        public static List<DockItem> Ring()
        {
            DockItem Slow(string name, Func<string> work) { return Entry(name, PlaceTools.Help, _ => { Task.Run(() => { string text; try { text = work(); } catch (Exception ex) { ErrorLog.Write(ex); text = ex.Message; } Helpers.Ui.Post(x => Helpers.Say(text, 6), null); }); return "…"; }); }
            var list = new List<DockItem>
            {
                Entry(L.T("HelpProfile"), PlaceTools.Help, _ => ToolBox.Copy(Profile()) is string ? L.T("HelpProfileDone") : null),
                Slow(L.T("HelpDrives"), Drives), Slow(L.T("HelpPolicy"), () => ToolBox.Ask(Path.Combine(Environment.SystemDirectory, "gpupdate.exe"), 120, Encoding.GetEncoding(0), "/wait:100") == null ? L.T("HelpPolicyFailed") : L.T("HelpPolicyDone")),
                Slow(L.T("HelpPassword"), Password), Entry(L.T("HelpPrinters"), PlaceTools.Help, _ => ToolBox.Start("ms-settings:printers")), Entry(L.T("HelpNet"), PlaceTools.Help, _ => ToolBox.Start("ms-settings:network-status")), Entry(L.T("HelpRemote"), PlaceTools.Help, _ => ToolBox.Start("quickassist.exe") ?? null)
            };
            return list;
        }

        private static string Profile()
        {
            var b = new StringBuilder();
            void Line(string name, string value) { b.Append(name).Append(": ").Append(value).Append("\r\n"); }
            Line(L.T("NetComputer"), Environment.MachineName); Line(L.T("HelpUser"), Environment.UserDomainName + "\\" + Environment.UserName);
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) Line("Windows", (Environment.OSVersion.Version.Build >= 22000 ? "11 / " : "") + k?.GetValue("ProductName") + " " + k?.GetValue("DisplayVersion") + " (" + Environment.OSVersion.Version.Build + "." + k?.GetValue("UBR") + ")");
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS")) Line(L.T("HelpModel"), k?.GetValue("SystemManufacturer") + " " + k?.GetValue("SystemProductName"));
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0")) Line("CPU", (k?.GetValue("ProcessorNameString") as string ?? "").Trim());
            Line("RAM", Math.Round(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1073741824.0) + " GB");
            foreach (DriveInfo d in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady)) Line(d.Name.TrimEnd('\\'), L.T("HelpFree", (d.AvailableFreeSpace / 1073741824.0).ToString("0"), (d.TotalSize / 1073741824.0).ToString("0")));
            foreach (Screen s in Screen.AllScreens) Line(L.T("HelpScreen"), s.Bounds.Width + " x " + s.Bounds.Height);
            foreach (DockItem i in NetInfo.Read().Skip(1).Take(5)) { string[] p = i.Name.Split('\n'); if (p.Length == 2) Line(p[0], p[1]); }
            Line(L.T("HelpUptime"), TimeSpan.FromMilliseconds(Environment.TickCount64).ToString(@"d\.hh\:mm"));
            Line("GirAncora", Updates.Installed.ToString());
            return b.ToString();
        }

        private static string Drives()
        {
            int found = 0, back = 0;
            using (Microsoft.Win32.RegistryKey net = Microsoft.Win32.Registry.CurrentUser.OpenSubKey("Network"))
                foreach (string letter in net?.GetSubKeyNames() ?? Array.Empty<string>()) { found++; if (new DriveInfo(letter + ":").IsReady || WNetRestoreSingleConnectionW(IntPtr.Zero, letter + ":", false) == 0) back++; }
            return found == 0 ? L.T("HelpDrivesNone") : L.T("HelpDrivesDone", back, found);
        }

        /// <summary>Wann das Kennwort in der Domäne abläuft; gefragt wird der Domänencontroller über ADSI, wie es der Explorer auch täte.</summary>
        private static string Password()
        {
            if (Environment.UserDomainName.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase)) return L.T("HelpPasswordLocal");
            Type type = Type.GetTypeFromProgID("ADSystemInfo");
            object info = type == null ? null : Activator.CreateInstance(type);
            string me = info == null ? null : type.InvokeMember("UserName", System.Reflection.BindingFlags.GetProperty, null, info, null) as string;
            if (string.IsNullOrEmpty(me)) return L.T("HelpPasswordLocal");
            object user = Marshal.BindToMoniker("LDAP://" + me.Replace("/", "\\/"));
            user.GetType().InvokeMember("GetInfoEx", System.Reflection.BindingFlags.InvokeMethod, null, user, new object[] { new object[] { "msDS-UserPasswordExpiryTimeComputed" }, 0 });
            object big = user.GetType().InvokeMember("Get", System.Reflection.BindingFlags.InvokeMethod, null, user, new object[] { "msDS-UserPasswordExpiryTimeComputed" });
            long high = System.Convert.ToInt32(big.GetType().InvokeMember("HighPart", System.Reflection.BindingFlags.GetProperty, null, big, null)), low = System.Convert.ToInt32(big.GetType().InvokeMember("LowPart", System.Reflection.BindingFlags.GetProperty, null, big, null));
            long ticks = high << 32 | (uint)low;
            if (ticks <= 0 || ticks == long.MaxValue) return L.T("HelpPasswordNever");
            DateTime at = DateTime.FromFileTime(ticks);
            return L.T("HelpPasswordUntil", at.ToString("d", L.Culture), Math.Max(0, (int)(at - DateTime.Now).TotalDays));
        }
    }

    // ---------------------------------------------------------------------- Meldungen der Firma

    /// <summary>Eine Textdatei auf einer Freigabe oder einem Webserver; Neues darin meldet GirAncora einmal.</summary>
    internal static class Announce
    {
        private static DateTime _next;
        private static bool _busy;
        private static string Text { get => ToolBox.Read("Announcements.Text"); set => ToolBox.Write("Announcements.Text", value); }
        public static string Live => Text?.Split('\n')[0] is string t ? t.Length > 60 ? t.Substring(0, 59) + "…" : t : null;
        public static void Setup() { if (LinesForm.Edit(PlaceTools.News, L.T("Announcements"), L.T("AnnounceHint"))) { _next = DateTime.MinValue; Check(true); } }
        public static void Open() { if (ToolBox.Read(PlaceTools.News) == null) { Setup(); return; } MiniForm.Open<AnnounceForm>(); }

        /// <summary>Alle zehn Minuten im Hintergrund.</summary>
        public static void Check(bool show = false)
        {
            string from = ToolBox.Read(PlaceTools.News)?.Split('\n')[0].Trim();
            if (_busy || string.IsNullOrEmpty(from) || DateTime.UtcNow < _next || !Features.On(Features.Places)) return;
            _busy = true; _next = DateTime.UtcNow.AddMinutes(10);
            Task.Run(() =>
            {
                string text = null;
                try
                {
                    if (from.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) using (HttpClient http = DisplayTools.Client(12)) { http.MaxResponseContentBufferSize = 200000; text = http.GetStringAsync(from).GetAwaiter().GetResult(); }
                    else if (Path.IsPathFullyQualified(from) && File.Exists(from) && new FileInfo(from).Length < 200000) text = File.ReadAllText(from);
                }
                catch (Exception ex) when (DisplayTools.Offline(ex) || ex is UnauthorizedAccessException) { }
                Helpers.Ui.Post(_ =>
                {
                    _busy = false;
                    if (text == null) return;
                    if (text.TrimStart().StartsWith('<')) text = L.T("AnnounceNoText"); // eine Webseite statt eines Textes
                    text = text.Replace("\r", "").Trim(); if (text.Length > 4000) text = text.Substring(0, 4000);
                    if (text == (Text ?? "")) return;
                    Text = text;
                    if (text.Length > 0 && !show) Quiet.Notice(L.T("Announcements"), Live, () => MiniForm.Open<AnnounceForm>());
                }, null);
            });
        }
        internal static string Current => Text ?? L.T("AnnounceNone");
    }

    internal sealed class AnnounceForm : MiniForm
    {
        public AnnounceForm() : base(L.T("Announcements"))
        {
            var text = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Width = 440, Height = 240, Text = Announce.Current.Replace("\n", "\r\n"), AccessibleName = L.T("Announcements") };
            T.Controls.Add(text); Finish(); text.Select(0, 0);
        }
    }

    // ---------------------------------------------------------------------- WLAN

    /// <summary>Bekannte WLANs von Windows; ein Klick verbindet. Kennwörter liest GirAncora nicht.</summary>
    internal static class WifiList
    {
        [DllImport("wlanapi.dll")] private static extern int WlanOpenHandle(int version, IntPtr reserved, out int negotiated, out IntPtr handle);
        [DllImport("wlanapi.dll")] private static extern int WlanCloseHandle(IntPtr handle, IntPtr reserved);
        [DllImport("wlanapi.dll")] private static extern int WlanEnumInterfaces(IntPtr handle, IntPtr reserved, out IntPtr list);
        [DllImport("wlanapi.dll")] private static extern int WlanGetProfileList(IntPtr handle, ref Guid adapter, IntPtr reserved, out IntPtr list);
        [DllImport("wlanapi.dll")] private static extern int WlanConnect(IntPtr handle, ref Guid adapter, ref CONNECT how, IntPtr reserved);
        [DllImport("wlanapi.dll")] private static extern void WlanFreeMemory(IntPtr p);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] private struct CONNECT { public int Mode; public string Profile; public IntPtr Ssid, Bssids; public int Kind, Flags; }

        private static void Use(Action<IntPtr, Guid> each)
        {
            IntPtr handle = IntPtr.Zero, list = IntPtr.Zero;
            try
            {
                if (WlanOpenHandle(2, IntPtr.Zero, out _, out handle) != 0 || WlanEnumInterfaces(handle, IntPtr.Zero, out list) != 0) return;
                int count = Marshal.ReadInt32(list);
                for (int i = 0; i < count; i++) each(handle, Marshal.PtrToStructure<Guid>(list + 8 + i * 532)); // WLAN_INTERFACE_INFO: GUID, 256 Zeichen, Zustand
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException) { } // Server ohne WLAN-Dienst
            finally { if (list != IntPtr.Zero) WlanFreeMemory(list); if (handle != IntPtr.Zero) WlanCloseHandle(handle, IntPtr.Zero); }
        }

        public static List<DockItem> Read()
        {
            var items = new List<DockItem>();
            Use((handle, adapter) =>
            {
                if (WlanGetProfileList(handle, ref adapter, IntPtr.Zero, out IntPtr profiles) != 0) return;
                try
                {
                    int count = Marshal.ReadInt32(profiles);
                    for (int i = 0; i < Math.Min(count, 36); i++)
                    {
                        string name = Marshal.PtrToStringUni(profiles + 8 + i * 516); // 256 Zeichen und Merker
                        if (!string.IsNullOrEmpty(name) && !items.Any(x => x.Name == name)) items.Add(Entry(name, PlaceTools.Wifi, _ => { Task.Run(() => Connect(name)); return L.T("WifiJoining", name); }));
                    }
                }
                finally { WlanFreeMemory(profiles); }
            });
            return items;
        }
        private static void Connect(string name) { Use((handle, adapter) => { var how = new CONNECT { Mode = 0, Profile = name, Kind = 3 }; WlanConnect(handle, ref adapter, ref how, IntPtr.Zero); }); }
    }

    // ---------------------------------------------------------------------- Auflösung

    /// <summary>Auflösung und Bildwiederholrate des Monitors unter dem Dock; ohne Bestätigung springt es nach 15 Sekunden zurück.</summary>
    internal static class ScreenModes
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device; public short Spec, Driver, Size, Extra; public int Fields, X, Y, Orientation, FixedOutput; public short Color, Duplex, YRes, TT, Collate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Form; public short LogPixels; public int Bits, Width, Height, Flags, Hz, A, B, C, D, E, F, G, H;
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool EnumDisplaySettingsW(string device, int mode, ref DEVMODE info);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int ChangeDisplaySettingsExW(string device, ref DEVMODE info, IntPtr window, int flags, IntPtr param);
        private static DEVMODE Of(string device, int mode, out bool ok) { var m = new DEVMODE { Size = (short)Marshal.SizeOf<DEVMODE>() }; ok = EnumDisplaySettingsW(device, mode, ref m); return m; }

        public static List<DockItem> Read()
        {
            string device = Screen.FromPoint(Cursor.Position).DeviceName;
            DEVMODE now = Of(device, -1, out bool known);
            var all = new List<DEVMODE>();
            for (int i = 0; known && i < 2000; i++) { DEVMODE m = Of(device, i, out bool ok); if (!ok) break; if (m.Bits == now.Bits) all.Add(m); }
            List<DEVMODE> show = all.Where(m => m.Width == now.Width && m.Height == now.Height).GroupBy(m => m.Hz).Select(g => g.First()).OrderByDescending(m => m.Hz).Take(8)
                .Concat(all.Where(m => m.Width != now.Width || m.Height != now.Height).Where(m => m.Width >= 1024 && m.Height >= 720).GroupBy(m => (m.Width, m.Height)).OrderByDescending(g => g.Key.Width * g.Key.Height).Take(10).Select(g => g.OrderByDescending(m => m.Hz).First())).ToList();
            return show.Select(m => Entry((m.Width == now.Width && m.Height == now.Height && m.Hz == now.Hz ? "● " : "") + m.Width + " x " + m.Height + "\n" + m.Hz + " Hz", PlaceTools.Mode, _ => { Helpers.Ui.Post(x => Change(device, now, m), null); return null; })).ToList();
        }

        private static void Change(string device, DEVMODE before, DEVMODE to)
        {
            to.Fields = 0x80000 | 0x100000 | 0x400000; // Breite, Höhe, Hz
            if (ChangeDisplaySettingsExW(device, ref to, IntPtr.Zero, 2, IntPtr.Zero) != 0 || ChangeDisplaySettingsExW(device, ref to, IntPtr.Zero, 0, IntPtr.Zero) != 0) { Helpers.Say(L.T("ScreenModeFailed"), 4); return; }
            using (var ask = new KeepForm(15))
                if (ask.ShowDialog() == DialogResult.OK) { ChangeDisplaySettingsExW(device, ref to, IntPtr.Zero, 1, IntPtr.Zero); return; } // jetzt erst dauerhaft
            before.Fields = to.Fields;
            ChangeDisplaySettingsExW(device, ref before, IntPtr.Zero, 0, IntPtr.Zero);
        }

        private sealed class KeepForm : Form
        {
            public KeepForm(int seconds)
            {
                Dialogs.Setup(this, L.T("ScreenMode"));
                SuspendLayout();
                TableLayoutPanel t = Dialogs.Table(1);
                var text = new Label { AutoSize = true, Margin = new Padding(3, 6, 3, 10), Text = L.T("ScreenModeKeep", seconds) };
                t.Controls.Add(text); Controls.Add(t); Controls.Add(Dialogs.OkCancel(this, L.T("ScreenModeYes")));
                AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink; ThemedControls.Apply(this); ResumeLayout(true);
                var tick = new Timer { Interval = 1000 };
                tick.Tick += (s, e) => { if (--seconds <= 0) { DialogResult = DialogResult.Cancel; Close(); } else text.Text = L.T("ScreenModeKeep", seconds); };
                tick.Start(); FormClosed += (s, e) => tick.Dispose();
            }
        }
    }

    // ---------------------------------------------------------------------- Unterwegs, Sparen, Wohnzimmer

    /// <summary>Zustände, die das Dock als Ganzes ändern.</summary>
    internal static class States
    {
        private static bool _offline;
        public static bool LivingRoom => ToolBox.Flag("LivingRoom");
        /// <summary>Reisemodus oder fast leerer Akku: keine Animationen, kein bewegter Hintergrund.</summary>
        public static bool Saving
        {
            get
            {
                if (Environment.TickCount64 - _at > 5000) { _at = Environment.TickCount64; PowerStatus p = SystemInformation.PowerStatus; _saving = ToolBox.Flag("Travel") || ToolBox.Flag("SaveLow") && p.PowerLineStatus == PowerLineStatus.Offline && p.BatteryLifePercent < .2f; }
                return _saving;
            }
        }
        private static long _at = -100000;
        private static bool _saving;
        public static void Flip(string key) { ToolBox.Write(key, ToolBox.Flag(key) ? null : "1"); _at = -100000; Changed?.Invoke(); }
        public static event Action Changed;

        public static void Tick()
        {
            bool offline = !NetworkInterface.GetIsNetworkAvailable();
            if (offline == _offline) return;
            _offline = offline;
            if (ToolBox.Flag("Offline.Tell")) Helpers.Say(offline ? L.T("OfflineNow") : L.T("OnlineAgain"), 4);
        }
    }
}
