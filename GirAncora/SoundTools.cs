using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Lautstärke je Programm und Wahl des Ausgabegeräts über die Tonschnittstelle von Windows (Core Audio).</summary>
    internal static class SoundTools
    {
        public const string Mixer = "Mixer";
        internal static readonly Gadget[] Gadgets =
        {
            new Gadget { Action = Mixer, Feature = Features.Sound, Name = () => L.T("Mixer"), Rgb = 0x1F865A, Group = 3, Open = MixerForm.Open,
                Draw = (g, pen, brush) => { for (int i = 0; i < 3; i++) { float x = -18 + i * 18, y = new[] { 6, -12, 10 }[i]; g.DrawLine(pen, x, -26, x, 26); g.FillEllipse(brush, x - 7, y - 7, 14, 14); } } }
        };

        internal sealed class Device { public string Id, Name; public bool Default; }
        internal sealed class Session { public string Name; public int Volume; public bool Muted; public List<uint> Processes = new List<uint>(); public bool System; }

        // ------------------------------------------------------------------ Lesen und Setzen; jeder Aufruf öffnet und schließt selbst

        private static T Use<T>(Func<IMMDeviceEnumerator, T> read, T failed)
        {
            object all = null;
            try { all = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"), true)); return read((IMMDeviceEnumerator)all); }
            catch (Exception ex) when (ex is COMException || ex is InvalidCastException || ex is TypeLoadException || ex is UnauthorizedAccessException) { Debug.WriteLine(ex.Message); return failed; }
            finally { Free(all); }
        }
        private static void Free(params object[] all) { foreach (object o in all) if (o != null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o); }

        private static string IdOf(IMMDevice d)
        {
            if (d.GetId(out IntPtr text) != 0) return "";
            try { return Marshal.PtrToStringUni(text) ?? ""; } finally { Marshal.FreeCoTaskMem(text); }
        }

        public static List<Device> Devices()
        {
            return Use(all =>
            {
                var list = new List<Device>();
                IMMDevice standard = null; IMMDeviceCollection found = null;
                try
                {
                    string now = all.GetDefaultAudioEndpoint(0, 1, out standard) == 0 ? IdOf(standard) : "";
                    if (all.EnumAudioEndpoints(0, 1, out found) != 0 || found.GetCount(out int count) != 0) return list;
                    for (int i = 0; i < count; i++)
                    {
                        if (found.Item(i, out IMMDevice d) != 0) continue;
                        IPropertyStore store = null;
                        try
                        {
                            string id = IdOf(d), name = null;
                            var key = new PropertyKey { Id = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), Number = 14 };
                            if (d.OpenPropertyStore(0, out store) == 0 && store.GetValue(ref key, out PropVariant v) == 0) { if (v.Type == 31) name = Marshal.PtrToStringUni(v.Value); PropVariantClear(ref v); }
                            list.Add(new Device { Id = id, Name = name ?? id, Default = id == now });
                        }
                        finally { Free(store, d); }
                    }
                    return list;
                }
                finally { Free(found, standard); }
            }, new List<Device>());
        }

        /// <summary>Windows bietet dafür keinen dokumentierten Weg; schlägt der übliche fehl, öffnet der Aufrufer die Toneinstellungen.</summary>
        public static bool SetDefault(string id)
        {
            object policy = null;
            try
            {
                policy = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9"), true));
                bool ok = true;
                for (int role = 0; role < 3; role++) ok &= ((IPolicyConfig)policy).SetDefaultEndpoint(id, role) == 0;
                return ok;
            }
            catch (Exception ex) when (ex is COMException || ex is InvalidCastException || ex is TypeLoadException || ex is UnauthorizedAccessException) { Debug.WriteLine(ex.Message); return false; }
            finally { Free(policy); }
        }

        /// <summary>Geht alle Tonsitzungen des Standardgeräts durch.</summary>
        private static void Each(Action<IAudioSessionControl2, ISimpleAudioVolume> act)
        {
            Use(all =>
            {
                IMMDevice device = null; object manager = null; IAudioSessionEnumerator sessions = null;
                try
                {
                    if (all.GetDefaultAudioEndpoint(0, 1, out device) != 0) return false;
                    Guid iid = typeof(IAudioSessionManager2).GUID;
                    if (device.Activate(ref iid, 23, IntPtr.Zero, out manager) != 0 || ((IAudioSessionManager2)manager).GetSessionEnumerator(out sessions) != 0 || sessions.GetCount(out int count) != 0) return false;
                    for (int i = 0; i < count; i++)
                    {
                        if (sessions.GetSession(i, out object session) != 0) continue;
                        try { if (session is IAudioSessionControl2 c && session is ISimpleAudioVolume v && c.GetState(out int state) == 0 && state != 2) act(c, v); }
                        finally { Free(session); }
                    }
                    return true;
                }
                finally { Free(sessions, manager, device); }
            }, false);
        }

        public static List<Session> Sessions()
        {
            var list = new List<Session>();
            Each((c, v) =>
            {
                c.GetProcessId(out uint pid);
                bool system = c.IsSystemSoundsSession() == 0 || pid == 0;
                string name = system ? L.T("MixerSystem") : NameOf(pid);
                if (name == null || v.GetMasterVolume(out float level) != 0) return;
                v.GetMute(out bool muted);
                Session same = list.Find(s => s.Name == name);
                if (same == null) list.Add(same = new Session { Name = name, Volume = (int)Math.Round(level * 100), Muted = muted, System = system });
                same.Processes.Add(pid);
            });
            return list.OrderBy(s => s.System).ThenBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        private static string NameOf(uint pid)
        {
            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                {
                    try { string about = p.MainModule?.FileVersionInfo.FileDescription; if (!string.IsNullOrWhiteSpace(about)) return about.Trim(); }
                    catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException || ex is NotSupportedException) { } // Programme mit höheren Rechten
                    return p.ProcessName;
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException) { return null; } // gerade beendet
        }

        public static void Set(Session s, int? volume, bool? muted)
        {
            Each((c, v) =>
            {
                c.GetProcessId(out uint pid);
                if (!s.Processes.Contains(pid)) return;
                Guid none = Guid.Empty;
                if (volume is int level) v.SetMasterVolume(Math.Clamp(level / 100f, 0, 1), ref none);
                if (muted is bool m) v.SetMute(m, ref none);
            });
        }

        private static IAudioMeterInformation _meter;
        private static long _meterAt;
        /// <summary>Pegel des Standardgeräts, 0 bis 1. Nur im UI-Thread.</summary>
        public static float Peak()
        {
            if (_meter == null || Environment.TickCount64 - _meterAt > 5000)
            {
                _meterAt = Environment.TickCount64;
                IAudioMeterInformation old = _meter; _meter = null;
                Use(all =>
                {
                    IMMDevice device = null;
                    try
                    {
                        if (all.GetDefaultAudioEndpoint(0, 1, out device) != 0) return false;
                        Guid iid = typeof(IAudioMeterInformation).GUID;
                        if (device.Activate(ref iid, 23, IntPtr.Zero, out object meter) == 0) _meter = (IAudioMeterInformation)meter;
                        return true;
                    }
                    finally { Free(device); }
                }, false);
                if (old != null) Free(old);
            }
            return _meter != null && _meter.GetPeakValue(out float peak) == 0 ? Math.Clamp(peak, 0, 1) : 0;
        }

        /// <summary>null: kein Mikrofon.</summary>
        public static bool? MicMuted() { bool? muted = null; Mic(v => { if (v.GetMute(out bool m) == 0) muted = m; }); return muted; }
        public static void MuteMic(bool mute) { Mic(v => { Guid none = Guid.Empty; v.SetMute(mute, ref none); }); }
        private static void Mic(Action<IAudioEndpointVolume> act)
        {
            Use(all =>
            {
                IMMDevice device = null; object volume = null;
                try
                {
                    if (all.GetDefaultAudioEndpoint(1, 2, out device) != 0) return false; // Aufnahme, Kommunikation
                    Guid iid = typeof(IAudioEndpointVolume).GUID;
                    if (device.Activate(ref iid, 23, IntPtr.Zero, out volume) == 0) act((IAudioEndpointVolume)volume);
                    return true;
                }
                finally { Free(volume, device); }
            }, false);
        }

        /// <summary>Schaltet das Ausgabegerät stumm, egal wie es vorher stand.</summary>
        public static void Silence()
        {
            Use(all =>
            {
                IMMDevice device = null; object volume = null;
                try
                {
                    if (all.GetDefaultAudioEndpoint(0, 1, out device) != 0) return false;
                    Guid iid = typeof(IAudioEndpointVolume).GUID, none = Guid.Empty;
                    return device.Activate(ref iid, 23, IntPtr.Zero, out volume) == 0 && ((IAudioEndpointVolume)volume).SetMute(true, ref none) >= 0;
                }
                finally { Free(volume, device); }
            }, false);
        }

        // ------------------------------------------------------------------ Schnittstellen

        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioMeterInformation { [PreserveSig] int GetPeakValue(out float peak); }
        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume { void A(); void B(); void C(); void D(); void E(); void F(); void G(); void H(); void I(); void J(); void K(); [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid context); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute); }

        [StructLayout(LayoutKind.Sequential)] private struct PropertyKey { public Guid Id; public int Number; }
        [StructLayout(LayoutKind.Explicit, Size = 24)] private struct PropVariant { [FieldOffset(0)] public short Type; [FieldOffset(8)] public IntPtr Value; }
        [DllImport("ole32.dll")] private static extern int PropVariantClear(ref PropVariant v);

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int flow, int mask, [MarshalAs(UnmanagedType.Interface)] out IMMDeviceCollection devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, [MarshalAs(UnmanagedType.Interface)] out IMMDevice device);
        }
        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceCollection { [PreserveSig] int GetCount(out int count); [PreserveSig] int Item(int index, [MarshalAs(UnmanagedType.Interface)] out IMMDevice device); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int context, IntPtr args, [MarshalAs(UnmanagedType.IUnknown)] out object result);
            [PreserveSig] int OpenPropertyStore(int access, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore store);
            [PreserveSig] int GetId(out IntPtr id);
        }
        [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyStore { [PreserveSig] int GetCount(out int count); [PreserveSig] int GetAt(int index, out PropertyKey key); [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value); }
        [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionManager2 { [PreserveSig] int GetAudioSessionControl(IntPtr id, int flags, out IntPtr control); [PreserveSig] int GetSimpleAudioVolume(IntPtr id, int flags, out IntPtr volume); [PreserveSig] int GetSessionEnumerator([MarshalAs(UnmanagedType.Interface)] out IAudioSessionEnumerator sessions); }
        [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionEnumerator { [PreserveSig] int GetCount(out int count); [PreserveSig] int GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session); }
        [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl2
        {
            [PreserveSig] int GetState(out int state);
            [PreserveSig] int GetDisplayName(out IntPtr name);
            [PreserveSig] int SetDisplayName(IntPtr name, IntPtr context);
            [PreserveSig] int GetIconPath(out IntPtr path);
            [PreserveSig] int SetIconPath(IntPtr path, IntPtr context);
            [PreserveSig] int GetGroupingParam(out Guid group);
            [PreserveSig] int SetGroupingParam(IntPtr group, IntPtr context);
            [PreserveSig] int RegisterAudioSessionNotification(IntPtr n);
            [PreserveSig] int UnregisterAudioSessionNotification(IntPtr n);
            [PreserveSig] int GetSessionIdentifier(out IntPtr id);
            [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr id);
            [PreserveSig] int GetProcessId(out uint pid);
            [PreserveSig] int IsSystemSoundsSession();
        }
        [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISimpleAudioVolume
        {
            [PreserveSig] int SetMasterVolume(float level, ref Guid context);
            [PreserveSig] int GetMasterVolume(out float level);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid context);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        }
        [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPolicyConfig
        {
            [PreserveSig] int A(); [PreserveSig] int B(); [PreserveSig] int C(); [PreserveSig] int D(); [PreserveSig] int E(); [PreserveSig] int F(); [PreserveSig] int G(); [PreserveSig] int H(); [PreserveSig] int I(); [PreserveSig] int J();
            [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
        }
    }

    /// <summary>Ein Regler je Programm, darüber das Ausgabegerät.</summary>
    internal sealed class MixerForm : Form
    {
        private static MixerForm _open;
        private readonly ComboBox _device = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 330 };
        private readonly Panel _page = new Panel { Width = 400, Height = 260, AutoScroll = true };
        private readonly Timer _timer = new Timer { Interval = 1500 };
        private List<SoundTools.Device> _devices = new List<SoundTools.Device>();
        private string _shown;
        private bool _filling;

        public static void Open()
        {
            if (_open == null) { _open = new MixerForm(); _open.FormClosed += (s, e) => _open = null; Helpers.Place(_open); _open.Show(); }
            _open.Activate();
        }

        private MixerForm()
        {
            Dialogs.Setup(this, L.T("Mixer"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(Dialogs.Heading(L.T("MixerDevice")));
            t.Controls.Add(_device);
            t.Controls.Add(Dialogs.Heading(L.T("MixerPrograms")));
            t.Controls.Add(_page);
            Controls.Add(t);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Fill();
            ThemedControls.Apply(this);
            ResumeLayout(true);
            _device.SelectedIndexChanged += (s, e) =>
            {
                if (_filling || _device.SelectedIndex < 0) return;
                if (!SoundTools.SetDefault(_devices[_device.SelectedIndex].Id)) WebSearch.Shell("ms-settings:sound");
                Fill();
            };
            _timer.Tick += (s, e) => { if (MouseButtons == MouseButtons.None && !_device.DroppedDown) Fill(); };
            _timer.Start();
            FormClosed += (s, e) => _timer.Dispose();
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        }

        private void Fill()
        {
            _filling = true;
            _devices = SoundTools.Devices();
            string devices = string.Join("|", _devices.Select(d => d.Id + d.Default));
            if (devices != _device.Tag as string)
            {
                _device.Tag = devices;
                _device.Items.Clear();
                _device.Items.AddRange(_devices.Select(d => (object)d.Name).ToArray());
                _device.SelectedIndex = _devices.FindIndex(d => d.Default);
                _device.Enabled = _devices.Count > 0;
            }
            _filling = false;
            List<SoundTools.Session> all = SoundTools.Sessions();
            string now = string.Join("|", all.Select(s => s.Name + ":" + s.Volume + s.Muted + string.Join(",", s.Processes)));
            if (now == _shown) return;
            _shown = now;
            (string, Type) had = ActiveControl is Control on && _page.Contains(on) ? (on.AccessibleName, on.GetType()) : default;
            _page.SuspendLayout();
            foreach (Control old in _page.Controls.Cast<Control>().ToList()) old.Dispose();
            var rows = new TableLayoutPanel { AutoSize = true, ColumnCount = 4, Location = Point.Empty };
            if (all.Count == 0) rows.Controls.Add(new Label { Text = L.T("MixerEmpty"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(360, 0), Margin = new Padding(3, 8, 3, 3) });
            foreach (SoundTools.Session s in all)
            {
                var name = new Label { Text = s.Name, AutoEllipsis = true, Width = 130, Height = 22, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(3, 5, 3, 3) };
                var bar = new TrackBar { Minimum = 0, Maximum = 100, Value = Math.Clamp(s.Volume, 0, 100), TickStyle = TickStyle.None, AutoSize = false, Width = 150, Height = 28, SmallChange = 2, LargeChange = 10, AccessibleName = s.Name };
                var percent = new Label { Text = s.Volume + " %", Width = 44, Height = 22, TextAlign = ContentAlignment.MiddleRight, Margin = new Padding(0, 5, 3, 3) };
                var mute = new CheckBox { Text = "", Checked = s.Muted, Width = 26, Height = 26, AccessibleName = L.T("MixerMute") + ": " + s.Name };
                bar.ValueChanged += (x, e) => { percent.Text = bar.Value + " %"; SoundTools.Set(s, bar.Value, null); };
                mute.CheckedChanged += (x, e) => SoundTools.Set(s, null, mute.Checked);
                rows.Controls.Add(name); rows.Controls.Add(bar); rows.Controls.Add(percent); rows.Controls.Add(mute);
            }
            if (all.Count > 0) { rows.Controls.Add(new Label { Text = L.T("MixerMuteHint"), AutoSize = true, Tag = "hinweis", Margin = new Padding(3, 4, 3, 3) }); rows.SetColumnSpan(rows.Controls[rows.Controls.Count - 1], 4); }
            _page.Controls.Add(rows);
            ThemedControls.Apply(this);
            _page.ResumeLayout(true);
            if (had.Item2 != null) rows.Controls.Cast<Control>().FirstOrDefault(c => (c.AccessibleName, c.GetType()) == had)?.Select(); // wer mit der Tastatur regelt, bleibt auf seinem Regler
        }
    }
}
