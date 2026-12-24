using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Akku, Netzwerk und Lautstärke für die Anzeige in der Mitte. Gelesen wird nur, was eingeschaltet ist.</summary>
    internal sealed class HubStatus
    {
        public enum Link { None, Wifi, Cable }

        public int Battery = -1;      // Prozent, -1 = kein Akku
        public bool Charging;
        public Link Network;
        public int Volume = -1;       // Prozent, -1 = kein Gerät
        public bool Muted;

        public bool SameAs(HubStatus o) { return o != null && Battery == o.Battery && Charging == o.Charging && Network == o.Network && Volume == o.Volume && Muted == o.Muted; }

        /// <summary>Läuft im Hintergrund, die Netzwerkabfrage kann dauern.</summary>
        public static HubStatus Read(bool battery, bool network, bool volume)
        {
            var s = new HubStatus();
            if (battery)
            {
                PowerStatus power = SystemInformation.PowerStatus;
                if ((power.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0 && power.BatteryLifePercent <= 1) s.Battery = (int)Math.Round(power.BatteryLifePercent * 100);
                s.Charging = power.PowerLineStatus == PowerLineStatus.Online;
            }
            if (network)
                try
                {
                    List<NetworkInterface> up = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.GetIPProperties().GatewayAddresses.Count > 0).ToList();
                    s.Network = up.Any(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) ? Link.Wifi : up.Count > 0 ? Link.Cable : Link.None;
                }
                catch (NetworkInformationException) { }
            if (volume) ReadVolume(s);
            return s;
        }

        private static void ReadVolume(HubStatus s)
        {
            object enumerator = null, device = null, endpoint = null;
            try
            {
                enumerator = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"), true));
                if (((IMMDeviceEnumerator)enumerator).GetDefaultAudioEndpoint(0, 1, out IMMDevice d) != 0) return;
                device = d;
                Guid iid = typeof(IAudioEndpointVolume).GUID;
                if (d.Activate(ref iid, 23, IntPtr.Zero, out endpoint) != 0) return;
                var v = (IAudioEndpointVolume)endpoint;
                if (v.GetMasterVolumeLevelScalar(out float level) == 0) s.Volume = (int)Math.Round(level * 100);
                v.GetMute(out s.Muted);
            }
            catch (Exception ex) when (ex is COMException || ex is InvalidCastException || ex is TypeLoadException) { Debug.WriteLine(ex.Message); }
            finally { foreach (object o in new[] { endpoint, device, enumerator }) if (o != null) Marshal.ReleaseComObject(o); }
        }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, [MarshalAs(UnmanagedType.Interface)] out IMMDevice device);
        }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice { [PreserveSig] int Activate(ref Guid iid, int context, IntPtr args, [MarshalAs(UnmanagedType.IUnknown)] out object result); }
        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            [PreserveSig] int RegisterControlChangeNotify(IntPtr n);
            [PreserveSig] int UnregisterControlChangeNotify(IntPtr n);
            [PreserveSig] int GetChannelCount(out int count);
            [PreserveSig] int SetMasterVolumeLevel(float db, IntPtr context);
            [PreserveSig] int SetMasterVolumeLevelScalar(float level, IntPtr context);
            [PreserveSig] int GetMasterVolumeLevel(out float db);
            [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
            [PreserveSig] int SetChannelVolumeLevel(int channel, float db, IntPtr context);
            [PreserveSig] int SetChannelVolumeLevelScalar(int channel, float level, IntPtr context);
            [PreserveSig] int GetChannelVolumeLevel(int channel, out float db);
            [PreserveSig] int GetChannelVolumeLevelScalar(int channel, out float level);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, IntPtr context);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        }

        /// <summary>Zeichen nebeneinander, mittig um x = 0. h = Höhe.</summary>
        public void Draw(Graphics g, float y, float h, Color color, Settings s)
        {
            var parts = new List<Action<float>>();
            float w = h * 1.25f, line = Math.Max(1, h * 0.12f);
            using (var pen = new Pen(color, line) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var weak = new Pen(Color.FromArgb(color.A / 3, color), line) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var brush = new SolidBrush(color))
            {
                if (s.HubNetwork) parts.Add(x =>
                {
                    if (Network == Link.Cable) { g.DrawRectangle(pen, x - h * 0.42f, y - h * 0.38f, h * 0.84f, h * 0.55f); g.DrawLine(pen, x, y + h * 0.17f, x, y + h * 0.42f); g.DrawLine(pen, x - h * 0.25f, y + h * 0.42f, x + h * 0.25f, y + h * 0.42f); return; }
                    for (int i = 1; i <= 3; i++) g.DrawArc(Network == Link.Wifi ? pen : weak, x - h * 0.22f * i, y + h * 0.32f - h * 0.22f * i, h * 0.44f * i, h * 0.44f * i, 225, 90);
                    if (Network == Link.None) g.DrawLine(pen, x - h * 0.35f, y - h * 0.4f, x + h * 0.35f, y + h * 0.4f);
                });
                if (s.HubVolume && Volume >= 0) parts.Add(x =>
                {
                    g.FillPolygon(brush, new[] { new PointF(x - h * 0.5f, y - h * 0.15f), new PointF(x - h * 0.3f, y - h * 0.15f), new PointF(x - h * 0.05f, y - h * 0.4f), new PointF(x - h * 0.05f, y + h * 0.4f), new PointF(x - h * 0.3f, y + h * 0.15f), new PointF(x - h * 0.5f, y + h * 0.15f) });
                    if (Muted || Volume == 0) { g.DrawLine(pen, x + h * 0.15f, y - h * 0.18f, x + h * 0.5f, y + h * 0.18f); g.DrawLine(pen, x + h * 0.15f, y + h * 0.18f, x + h * 0.5f, y - h * 0.18f); }
                    else for (int i = 1; i <= 2; i++) g.DrawArc(Volume > (i - 1) * 50 ? pen : weak, x - h * 0.2f * i, y - h * 0.22f * i, h * 0.44f * i, h * 0.44f * i, -45, 90);
                });
                if (s.HubBattery && Battery >= 0) parts.Add(x =>
                {
                    var box = new RectangleF(x - h * 0.52f, y - h * 0.28f, h * 0.92f, h * 0.56f);
                    g.DrawRectangle(pen, box.X, box.Y, box.Width, box.Height);
                    g.FillRectangle(brush, box.Right + line * 0.6f, y - h * 0.12f, h * 0.1f, h * 0.24f);
                    using (var level = new SolidBrush(Battery <= 15 && !Charging ? Color.FromArgb(0xE0, 0x3C, 0x31) : color)) g.FillRectangle(level, box.X + line, box.Y + line, (box.Width - line * 2) * Battery / 100f, box.Height - line * 2);
                });
                for (int i = 0; i < parts.Count; i++) parts[i]((i - (parts.Count - 1) / 2f) * w * 1.25f);
            }
        }

        /// <summary>Für den Screenreader.</summary>
        public string Describe(Settings s)
        {
            var t = new List<string>();
            if (s.HubBattery && Battery >= 0) t.Add(L.T("HubBattery") + " " + Battery + " %");
            if (s.HubVolume && Volume >= 0) t.Add(L.T("HubVolume") + " " + (Muted ? 0 : Volume) + " %");
            return string.Join(", ", t);
        }
    }

    /// <summary>Kleine Bilder offener Fenster für den Fensterring.</summary>
    internal static class WindowPreview
    {
        public static Bitmap Capture(IntPtr window, int size)
        {
            if (Native.IsIconic(window) || !Native.GetWindowRect(window, out Native.RECT r)) return null;
            int w = r.Right - r.Left, h = r.Bottom - r.Top;
            if (w < 20 || h < 20 || w > 8000 || h > 8000) return null;
            using (var full = new Bitmap(w, h, PixelFormat.Format32bppRgb))
            {
                using (Graphics g = Graphics.FromImage(full))
                {
                    IntPtr dc = g.GetHdc();
                    bool ok = Native.PrintWindow(window, dc, 2); // PW_RENDERFULLCONTENT: auch Fenster mit Grafikbeschleunigung
                    g.ReleaseHdc(dc);
                    if (!ok) return null;
                }
                float f = Math.Min((float)size / w, (float)size / h);
                var small = new Bitmap(Math.Max(1, (int)(w * f)), Math.Max(1, (int)(h * f)), PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(small)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(full, new Rectangle(0, 0, small.Width, small.Height), 0, 0, w, h, GraphicsUnit.Pixel); }
                return small;
            }
        }
    }

    /// <summary>
    /// Gamepad über XInput, ab Werk aus. Ansicht- und Menütaste gleichzeitig holen das Dock; alle übrigen Tasten
    /// wirken nur, solange das Dock den Fokus hat, damit es in Spielen nichts auslöst.
    /// </summary>
    internal sealed class GamepadWatcher : IDisposable
    {
        public enum Button { Toggle, Left, Right, Start, Back, NextDock, PreviousDock, Menu }
        private readonly Thread _thread;
        private volatile bool _closed;

        public GamepadWatcher(SynchronizationContext ui, Action<Button> pressed)
        {
            _thread = new Thread(() => Run(b => ui.Post(_ => pressed(b), null))) { IsBackground = true, Name = "Gamepad" };
            _thread.Start();
        }

        public void Dispose() { _closed = true; }

        private void Run(Action<Button> pressed)
        {
            int before = 0;
            long repeatAt = 0;
            var clock = Stopwatch.StartNew();
            while (!_closed)
            {
                int now = 0;
                bool any = false;
                try
                {
                    for (int i = 0; i < 4 && !any; i++)
                        if (Native.XInputGetState(i, out Native.XINPUT_STATE state) == 0)
                        {
                            any = true;
                            now = state.Buttons;
                            if (state.LeftX < -16000) now |= 4; else if (state.LeftX > 16000) now |= 8; // Stick wie Steuerkreuz
                        }
                }
                catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException) { return; }
                int fresh = now & ~before;
                bool combo = (now & 0x30) == 0x30;
                if (combo && (before & 0x30) != 0x30) pressed(Button.Toggle);
                else if (!combo)
                {
                    int direction = now & 0xC;
                    if ((fresh & 0xC) != 0) { pressed((fresh & 4) != 0 ? Button.Left : Button.Right); repeatAt = clock.ElapsedMilliseconds + 420; }
                    else if (direction != 0 && clock.ElapsedMilliseconds > repeatAt) { pressed((direction & 4) != 0 ? Button.Left : Button.Right); repeatAt = clock.ElapsedMilliseconds + 130; }
                    if ((fresh & 0x1000) != 0) pressed(Button.Start);
                    if ((fresh & 0x2000) != 0) pressed(Button.Back);
                    if ((fresh & 0x4000) != 0) pressed(Button.Menu);
                    if ((fresh & 0x200) != 0) pressed(Button.NextDock);
                    if ((fresh & 0x100) != 0) pressed(Button.PreviousDock);
                }
                before = now;
                Thread.Sleep(any ? 30 : 3000); // ohne Gamepad kaum Aufwand
            }
        }
    }
}
