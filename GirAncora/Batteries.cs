using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace GirAncora
{
    internal sealed class DeviceBattery { public string Name = ""; public int Percent; public bool Charging, Rough; }

    /// <summary>
    /// Akkustände von Bluetooth-Geräten (Kopfhörer, Maus, Tastatur, Stift), Xbox-Controllern und dem PC selbst, soweit Windows sie kennt.
    /// Geräte mit eigenem Funkempfänger melden ihren Stand meist nur der Software des Herstellers.
    /// </summary>
    internal static class Batteries
    {
        public const string Action = "Batteries";
        public static List<DeviceBattery> All { get; private set; } = new List<DeviceBattery>();
        /// <summary>Kommt aus einem Hintergrund-Thread.</summary>
        public static event Action Changed;
        private static DateTime _next;
        private static int _busy;
        private static readonly HashSet<string> Warned = new HashSet<string>();

        /// <summary>Der Akku, der als Erster leer ist.</summary>
        public static DeviceBattery Lowest => All.Where(b => !b.Charging).OrderBy(b => b.Percent).FirstOrDefault() ?? All.OrderBy(b => b.Percent).FirstOrDefault();
        public static DeviceBattery LowestDevice => Devices.OrderBy(b => b.Percent).FirstOrDefault();
        private static IEnumerable<DeviceBattery> Devices => All.Where(b => b.Name != L.T("BatteryPc"));

        public static void Want()
        {
            if (DateTime.UtcNow < _next || Interlocked.Exchange(ref _busy, 1) == 1) return;
            _next = DateTime.UtcNow.AddSeconds(60);
            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    List<DeviceBattery> now = Read();
                    bool same = now.Count == All.Count && now.Zip(All, (a, b) => a.Name == b.Name && a.Percent == b.Percent && a.Charging == b.Charging).All(x => x);
                    All = now;
                    if (!same) Changed?.Invoke();
                }
                catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is ArgumentException) { ErrorLog.Write(ex); }
                finally { Interlocked.Exchange(ref _busy, 0); }
            });
        }

        /// <summary>Einmal je Gerät, erst wieder nach dem Aufladen.</summary>
        public static IEnumerable<DeviceBattery> TakeWarnings(int below)
        {
            foreach (DeviceBattery b in Devices.ToList())
                if (b.Charging || b.Percent > below + 10) Warned.Remove(b.Name);
                else if (b.Percent <= below && Warned.Add(b.Name)) yield return b;
        }

        public static string Describe(DeviceBattery b) { return b.Name + "  " + (b.Rough ? "~ " : "") + b.Percent + " %" + (b.Charging ? "  ⚡" : ""); }
        public static string Text() { return All.Count == 0 ? L.T("BatteryNone") : string.Join("\n", All.Select(Describe)); }

        private static List<DeviceBattery> Read()
        {
            var found = new List<DeviceBattery>();
            PowerStatus power = SystemInformation.PowerStatus;
            if ((power.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0 && power.BatteryChargeStatus != BatteryChargeStatus.Unknown && power.BatteryLifePercent <= 1)
                found.Add(new DeviceBattery { Name = L.T("BatteryPc"), Percent = (int)Math.Round(power.BatteryLifePercent * 100), Charging = power.PowerLineStatus == PowerLineStatus.Online });
            foreach (string bus in new[] { "BTHENUM", "BTHLE", "BTHLEDEVICE" }) ReadBus(bus, found);
            for (int i = 0; i < 4; i++)
                try
                {
                    if (XInputGetBatteryInformation(i, 0, out XINPUT_BATTERY b) == 0 && (b.Type == 2 || b.Type == 3)) // 1 = Kabel, 255 = unbekannt
                        found.Add(new DeviceBattery { Name = L.T("BatteryController", i + 1), Percent = new[] { 5, 30, 65, 100 }[Math.Min((int)b.Level, 3)], Rough = true });
                }
                catch (DllNotFoundException) { break; }
            return found.GroupBy(b => b.Name).Select(g => g.First()).OrderBy(b => b.Name == L.T("BatteryPc") ? 0 : 1).ThenBy(b => b.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        private static readonly PROPERTYKEY Level = new PROPERTYKEY(new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), 2), Connected = new PROPERTYKEY(new Guid("83DA6326-97A6-4088-9453-A1923F573B29"), 15), Label = new PROPERTYKEY(new Guid("B725F130-47EF-101A-A5F1-02608C9EEBAC"), 10);

        private static void ReadBus(string bus, List<DeviceBattery> found)
        {
            IntPtr set = SetupDiGetClassDevs(IntPtr.Zero, bus, IntPtr.Zero, 0x2 | 0x4); // vorhandene, alle Klassen
            if (set == new IntPtr(-1)) return;
            try
            {
                var info = new SP_DEVINFO_DATA { Size = Marshal.SizeOf<SP_DEVINFO_DATA>() };
                for (int i = 0; SetupDiEnumDeviceInfo(set, i, ref info); i++)
                {
                    byte[] level = Property(set, ref info, Level);
                    if (level == null || level.Length < 1 || level[0] > 100) continue;
                    byte[] on = Property(set, ref info, Connected);
                    if (on != null && on.Length > 0 && on[0] == 0) continue; // gekoppelt, aber gerade nicht verbunden: alter Stand
                    byte[] name = Property(set, ref info, Label);
                    string text = name == null ? "" : Encoding.Unicode.GetString(name).TrimEnd('\0').Trim();
                    foreach (string tail in new[] { " Hands-Free AG", " Hands-Free", " Stereo", " Avrcp Transport" }) if (text.EndsWith(tail, StringComparison.OrdinalIgnoreCase)) text = text.Substring(0, text.Length - tail.Length);
                    if (text.Length > 0) found.Add(new DeviceBattery { Name = text, Percent = level[0] });
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
        }

        private static byte[] Property(IntPtr set, ref SP_DEVINFO_DATA info, PROPERTYKEY key)
        {
            var buffer = new byte[1024];
            return SetupDiGetDeviceProperty(set, ref info, ref key, out _, buffer, buffer.Length, out int size, 0) && size <= buffer.Length ? buffer.Take(size).ToArray() : null;
        }

        [StructLayout(LayoutKind.Sequential)] private struct PROPERTYKEY { public Guid Set; public int Id; public PROPERTYKEY(Guid set, int id) { Set = set; Id = id; } }
        [StructLayout(LayoutKind.Sequential)] private struct SP_DEVINFO_DATA { public int Size; public Guid Class; public int DevInst; public IntPtr Reserved; }
        [StructLayout(LayoutKind.Sequential)] private struct XINPUT_BATTERY { public byte Type, Level; }
        [DllImport("xinput1_4.dll")] private static extern int XInputGetBatteryInformation(int user, byte device, out XINPUT_BATTERY battery);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, EntryPoint = "SetupDiGetClassDevsW")] private static extern IntPtr SetupDiGetClassDevs(IntPtr type, string enumerator, IntPtr owner, int flags);
        [DllImport("setupapi.dll")] private static extern bool SetupDiEnumDeviceInfo(IntPtr set, int index, ref SP_DEVINFO_DATA info);
        [DllImport("setupapi.dll", EntryPoint = "SetupDiGetDevicePropertyW")] private static extern bool SetupDiGetDeviceProperty(IntPtr set, ref SP_DEVINFO_DATA info, ref PROPERTYKEY key, out int type, byte[] buffer, int size, out int needed, int flags);
        [DllImport("setupapi.dll")] private static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
    }

    internal sealed class BatteriesForm : Form
    {
        private static BatteriesForm _open;
        private readonly DrawBox _box;

        public static void Open()
        {
            if (_open != null) _open.Close();
            _open = new BatteriesForm();
            _open.FormClosed += (s, e) => _open = null;
            _open.Show(); _open.Activate();
        }

        private BatteriesForm()
        {
            Dialogs.Setup(this, L.T("Batteries"));
            SuspendLayout();
            List<DeviceBattery> all = Batteries.All;
            TableLayoutPanel t = Dialogs.Table(1);
            _box = new DrawBox(360, Math.Max(40, all.Count * 34 + 4), Batteries.Text(), (g, u, s, p) =>
            {
                if (all.Count == 0) DrawBox.Text(g, L.T("BatteryNone"), 2, 8, 356, 13, p.Text);
                for (int i = 0; i < all.Count; i++)
                {
                    float y = 4 + i * 34;
                    DrawBox.Text(g, all[i].Name, 2, y, 270, 13, p.Text);
                    DrawBox.Text(g, (all[i].Rough ? "~ " : "") + all[i].Percent + " %" + (all[i].Charging ? " ⚡" : ""), 260, y, 98, 13, p.SecondaryText, false, StringAlignment.Far);
                    using (var rail = new SolidBrush(Contrast.Mix(p.Back, p.Text, 0.14f))) g.FillRectangle(rail, 4, y + 21, 352, 5);
                    using (var bar = new SolidBrush(p.HighContrast ? p.Accent : ColorOf(all[i].Percent))) g.FillRectangle(bar, 4, y + 21, 352 * all[i].Percent / 100f, 5);
                }
            });
            t.Controls.Add(_box);
            t.Controls.Add(new Label { Text = L.T("BatteryHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(360, 0), Margin = new Padding(3, 8, 3, 6) });
            var close = new Button { Text = L.T("Close"), AutoSize = true, MinimumSize = new Size(100, 30), Anchor = AnchorStyles.Right };
            close.Click += (s, e) => Close();
            t.Controls.Add(close);
            Controls.Add(t);
            CancelButton = close;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            Load += (s, e) => Helpers.Place(this);
        }

        public static Color ColorOf(int percent) { return percent <= 15 ? Color.FromArgb(0xD1, 0x3B, 0x3B) : percent <= 35 ? Color.FromArgb(0xD8, 0x8A, 0x10) : Color.FromArgb(0x2E, 0x9E, 0x5B); }
    }
}
