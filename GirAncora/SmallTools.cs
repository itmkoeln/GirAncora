using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Kleine Werkzeuge: Kennwort, QR-Code, Stoppuhr, Tee-Timer, Ausschalten nach Zeit, Schnell-Terminal, Lupe, Farbpalette, Umrechner, Zählen, Netzwerk-Rechner, Spickzettel.</summary>
    internal static class SmallTools
    {
        public const string Password = "Password", Qr = "QrCode", Stopwatch = "Stopwatch", Tea = "TeaTimer", PowerOff = "PowerTimer", Terminal = "Terminal", Lens = "Magnifier", Palette = "Palette", Convert = "Converter", Count = "TextCount", Subnet = "Subnet", Cheat = "CheatSheet";
        private static Gadget New(string action, Func<string> name, int rgb, int group, Action open, Action<GlyphInk, Pen, SolidBrush> draw)
        {
            return new Gadget { Action = action, Feature = Features.Tools, Name = name, Rgb = rgb, Group = group, Open = open, Draw = draw };
        }
        internal static readonly Gadget[] Gadgets =
        {
            New(Password, () => L.T("Password"), 0x4B5FA8, 5, () => MiniForm.Open<PasswordForm>(), (g, pen, brush) => { g.DrawRectangle(pen, -28, -12, 56, 24); foreach (int x in new[] { -16, 0, 16 }) g.FillEllipse(brush, x - 4, -4, 8, 8); }),
            New(Qr, () => L.T("QrCode"), 0x2F3640, 5, () => MiniForm.Open<QrForm>(), (g, pen, brush) => { foreach ((int x, int y) in new[] { (-26, -26), (6, -26), (-26, 6) }) { g.DrawRectangle(pen, x, y, 20, 20); g.FillRectangle(brush, x + 7, y + 7, 6, 6); } foreach ((int x, int y) in new[] { (6, 6), (20, 6), (13, 13), (6, 20), (20, 20) }) g.FillRectangle(brush, x, y, 7, 7); }),
            With(New(Stopwatch, () => L.T("Stopwatch"), 0xC0502A, 0, () => MiniForm.Open<StopwatchForm>(), (g, pen, brush) => { g.DrawEllipse(pen, -22, -16, 44, 44); g.DrawLine(pen, 0, -16, 0, -27); g.DrawLine(pen, -8, -27, 8, -27); g.DrawLine(pen, 0, 6, 9, -4); }), () => StopwatchForm.Live),
            With(new Gadget { Action = Tea, Feature = Features.Tools, Name = () => L.T("TeaTimer"), Rgb = 0x3D7A4E, Group = 0, Ring = TeaTimer.Ring, Setup = TeaTimer.Setup,
                Draw = (g, pen, brush) => { g.DrawLines(pen, new[] { P(-24, -8), P(-20, 20), P(12, 20), P(16, -8), P(-24, -8) }); g.DrawBezier(pen, 15, -3, 32, -6, 30, 14, 13, 12); g.DrawBezier(pen, -12, -15, -16, -21, -8, -23, -12, -29); g.DrawBezier(pen, 4, -15, 0, -21, 8, -23, 4, -29); } }, null),
            With(New(PowerOff, () => L.T("PowerTimer"), 0x9C2F3B, 0, () => MiniForm.Open<PowerTimerForm>(), (g, pen, brush) => { g.DrawArc(pen, -23, -21, 46, 46, -55, 290); g.DrawLine(pen, 0, -27, 0, 0); }), () => PowerTimer.Live),
            New(Terminal, () => L.T("Terminal"), 0x30343B, 5, QuickTerminal.Toggle, (g, pen, brush) => { g.DrawRectangle(pen, -28, -23, 56, 46); g.DrawLine(pen, -28, -11, 28, -11); g.DrawLines(pen, new[] { P(-17, -2), P(-8, 5), P(-17, 12) }); g.DrawLine(pen, -2, 13, 11, 13); }),
            New(Lens, () => L.T("Magnifier"), 0x2272A8, 2, () => LensForm.Toggle(), (g, pen, brush) => { g.DrawEllipse(pen, -26, -26, 36, 36); g.DrawLine(pen, 6, 6, 26, 26); g.DrawLine(pen, -8, -16, -8, 0); g.DrawLine(pen, -16, -8, 0, -8); }),
            New(Palette, () => L.T("Palette"), 0xA83A84, 2, () => MiniForm.Open<PaletteForm>(), (g, pen, brush) => { g.DrawEllipse(pen, -28, -24, 56, 48); foreach ((int x, int y) in new[] { (-16, -4), (-6, -14), (8, -13), (17, -3) }) g.FillEllipse(brush, x - 4, y - 4, 8, 8); g.DrawEllipse(pen, -4, 5, 14, 11); }),
            New(Convert, () => L.T("Converter"), 0x35806F, 5, () => MiniForm.Open<ConverterForm>(), (g, pen, brush) => { g.DrawLine(pen, -25, -10, 25, -10); g.DrawLines(pen, new[] { P(13, -22), P(25, -10), P(13, 2) }); g.DrawLine(pen, -25, 14, 25, 14); g.DrawLines(pen, new[] { P(-13, 2), P(-25, 14), P(-13, 26) }); }),
            New(Count, () => L.T("TextCount"), 0x59616E, 5, () => MiniForm.Open<CountForm>(), (g, pen, brush) => { g.DrawLine(pen, -26, -20, 26, -20); g.DrawLine(pen, -26, -6, 26, -6); g.DrawLine(pen, -26, 8, 4, 8); g.DrawLine(pen, 14, 10, 8, 26); g.DrawLine(pen, 24, 10, 18, 26); g.DrawLine(pen, 7, 14, 27, 14); g.DrawLine(pen, 5, 22, 25, 22); }),
            New(Subnet, () => L.T("Subnet"), 0x1E7BA0, 4, () => MiniForm.Open<SubnetForm>(), (g, pen, brush) => { g.DrawEllipse(pen, -26, -26, 52, 52); g.DrawLine(pen, -26, 0, 26, 0); g.DrawEllipse(pen, -11, -26, 22, 52); }),
            New(Cheat, () => L.T("CheatSheet"), 0xB07A1E, 5, () => MiniForm.Open<CheatForm>(), (g, pen, brush) => { g.DrawRectangle(pen, -28, -16, 56, 34); foreach (int x in new[] { -18, -6, 6, 18 }) g.FillRectangle(brush, x - 3, -8, 6, 6); g.DrawLine(pen, -14, 9, 14, 9); })
        };
        private static Gadget With(Gadget g, Func<string> live) { g.Live = live; return g; }
    }

    // ---------------------------------------------------------------------- Kennwort

    /// <summary>Legt Text so in die Zwischenablage, dass Windows ihn weder im Verlauf behält noch auf andere Geräte überträgt, und räumt ihn wieder weg.</summary>
    internal static class SecretCopy
    {
        [DllImport("user32.dll")] private static extern int GetClipboardSequenceNumber();
        private static int _mine;
        private static Timer _timer;

        public static void Put(string text, int seconds)
        {
            var data = new DataObject();
            data.SetText(text);
            foreach (string f in new[] { "ExcludeClipboardContentFromMonitorProcessing", "CanIncludeInClipboardHistory", "CanUploadToCloudClipboard" }) data.SetData(f, false, new MemoryStream(new byte[4]));
            try { Clipboard.SetDataObject(data, true); } catch (ExternalException) { return; }
            _mine = GetClipboardSequenceNumber();
            if (_timer == null) { _timer = new Timer(); _timer.Tick += (s, e) => Clear(); Application.ApplicationExit += (s, e) => Clear(); }
            _timer.Stop(); _timer.Interval = seconds * 1000; _timer.Start();
        }

        private static void Clear()
        {
            _timer.Stop();
            if (_mine == 0 || GetClipboardSequenceNumber() != _mine) return; // inzwischen liegt etwas anderes darin
            _mine = 0;
            try { Clipboard.Clear(); } catch (ExternalException) { }
        }
    }

    internal sealed class PasswordForm : MiniForm
    {
        private readonly TextBox _text = new TextBox { Width = 380, ReadOnly = true, Font = new Font(FontFamily.GenericMonospace, 12f) };
        private readonly NumericUpDown _length = new NumericUpDown { Minimum = 8, Maximum = 64, Value = 20, Width = 60 };
        private readonly Toggle _digits, _signs, _clear;

        public PasswordForm() : base(L.T("Password"))
        {
            _text.AccessibleName = L.T("Password");
            _digits = Check(L.T("PasswordDigits"), true, Make); _signs = Check(L.T("PasswordSigns"), true, Make); _clear = Check(L.T("PasswordClear"), true, Make);
            T.Controls.Add(_text);
            T.Controls.Add(Row(Dialogs.Caption(L.T("PasswordLength")), _length));
            foreach (Control c in new Control[] { _digits, _signs, _clear }) T.Controls.Add(c);
            T.Controls.Add(Row(Btn(L.T("PutCopy"), () => { SecretCopy.Put(_text.Text, 30); Helpers.Say(L.T("PasswordCopied"), 3); }), Btn(L.T("DockNew"), Make)));
            T.Controls.Add(Hint(L.T("PasswordHint")));
            _length.ValueChanged += (s, e) => Make();
            Finish();
            Make();
        }

        private void Make() { _text.Text = Create((int)_length.Value, _digits.Checked, _signs.Checked, _clear.Checked); }

        internal static string Create(int length, bool digits, bool signs, bool clear)
        {
            var sets = new List<string> { "abcdefghijklmnopqrstuvwxyz", "ABCDEFGHIJKLMNOPQRSTUVWXYZ" };
            if (digits) sets.Add("0123456789");
            if (signs) sets.Add("!#$%&*+-=?@_.:;");
            if (clear) sets = sets.Select(s => new string(s.Where(c => "lI1O0oB8S5Z2.:;".IndexOf(c) < 0).ToArray())).ToList();
            string all = string.Concat(sets);
            while (true)
            {
                // Alle Zeichen gleich wahrscheinlich; fehlt eine gewünschte Art, ganz neu würfeln statt nachbessern.
                string result = RandomNumberGenerator.GetString(all, length);
                if (sets.All(s => result.IndexOfAny(s.ToCharArray()) >= 0)) return result;
            }
        }
    }

    // ---------------------------------------------------------------------- QR-Code

    internal sealed class QrForm : MiniForm
    {
        private readonly ComboBox _kind;
        private readonly TextBox _text = new TextBox { Multiline = true, Width = 300, Height = 70, MaxLength = 2331 }, _name = new TextBox { Width = 300, MaxLength = 32 }, _key = new TextBox { Width = 300, MaxLength = 63 };
        private readonly Control _wifi;
        private readonly PictureBox _picture = new PictureBox { Width = 300, Height = 300, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White, Margin = new Padding(3, 8, 3, 3), AccessibleName = L.T("QrCode") };
        private readonly Label _failed = Hint(L.T("QrTooLong"), 300);

        public QrForm() : base(L.T("QrCode"))
        {
            _kind = Combo(300, 0, L.T("QrText"), L.T("QrWifi"));
            var wifi = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Visible = false, Margin = Padding.Empty };
            wifi.Controls.Add(Hint(L.T("QrWifiName"), 300)); wifi.Controls.Add(_name); wifi.Controls.Add(Hint(L.T("QrWifiKey"), 300)); wifi.Controls.Add(_key);
            _wifi = wifi; _failed.Visible = false;
            try { string clip = Clipboard.ContainsText() ? Clipboard.GetText().Trim() : ""; if (clip.Length < 300 && Uri.TryCreate(clip, UriKind.Absolute, out Uri u) && u.Scheme.StartsWith("http", StringComparison.Ordinal)) _text.Text = clip; } catch (ExternalException) { }
            foreach (Control c in new[] { _kind, _text, _wifi, _picture, _failed }) T.Controls.Add(c);
            T.Controls.Add(Row(Btn(L.T("PutCopy"), () => { using (Bitmap b = Make(12)) if (b != null) try { Clipboard.SetImage(b); Helpers.Say(L.T("Copied"), 1.5); } catch (ExternalException) { } }), Btn(L.T("QrSave"), Save)));
            _kind.SelectedIndexChanged += (s, e) => { _text.Visible = _kind.SelectedIndex == 0; _wifi.Visible = !_text.Visible; Render(); };
            foreach (TextBox t in new[] { _text, _name, _key }) t.TextChanged += (s, e) => Render();
            FormClosed += (s, e) => _picture.Image?.Dispose();
            Finish();
            Render();
        }

        private string Value()
        {
            if (_kind.SelectedIndex == 0) return _text.Text;
            string Safe(string t) { return Regex.Replace(t, @"([\\;,:""])", @"\$1"); }
            return _name.TextLength == 0 ? "" : "WIFI:T:" + (_key.TextLength == 0 ? "nopass" : "WPA") + ";S:" + Safe(_name.Text) + ";" + (_key.TextLength == 0 ? "" : "P:" + Safe(_key.Text) + ";") + ";";
        }
        private Bitmap Make(int pixel) { string v = Value(); return v.Length == 0 ? null : QrCode.Of(v)?.Draw(pixel); }
        private void Render() { Image old = _picture.Image; _picture.Image = Make(6); old?.Dispose(); _failed.Visible = _picture.Image == null && Value().Length > 0; }
        private void Save()
        {
            using (Bitmap b = Make(12))
            {
                if (b == null) return;
                using (var dialog = new SaveFileDialog { Filter = "PNG|*.png", FileName = "QR.png" })
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                        try { b.Save(dialog.FileName, ImageFormat.Png); }
                        catch (Exception ex) when (ex is ExternalException || ex is IOException || ex is UnauthorizedAccessException) { Dialogs.Error(this, ex.Message); }
            }
        }
    }

    // ---------------------------------------------------------------------- Stoppuhr und Tee

    internal sealed class StopwatchForm : MiniForm
    {
        private static readonly Stopwatch Watch = new Stopwatch(); // läuft weiter, wenn das Fenster zu ist
        private static readonly List<TimeSpan> Rounds = new List<TimeSpan>();
        public static string Live => Watch.Elapsed == TimeSpan.Zero ? null : (Watch.IsRunning ? "" : "❚❚ ") + Alarms.Format(TimeSpan.FromSeconds(Math.Floor(Watch.Elapsed.TotalSeconds)));

        private readonly Label _time = new Label { AutoSize = true, Font = new Font(FontFamily.GenericMonospace, 24f, FontStyle.Bold), Text = "00:00:00.0", Margin = new Padding(3, 6, 3, 6) };
        private readonly ListBox _list = new ListBox { Width = 340, Height = 120, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle, AccessibleName = L.T("StopwatchRound") };
        private readonly Button _go;
        private readonly Timer _tick = new Timer { Interval = 100 };

        public StopwatchForm() : base(L.T("Stopwatch"))
        {
            _go = Btn(L.T("AlarmStart"), () => { if (Watch.IsRunning) Watch.Stop(); else Watch.Start(); Render(); });
            T.Controls.Add(_time);
            T.Controls.Add(Row(_go, Btn(L.T("StopwatchRound"), () => { if (Watch.IsRunning) { Rounds.Add(Watch.Elapsed); Fill(); } }), Btn(L.T("StopwatchReset"), () => { Watch.Reset(); Rounds.Clear(); Fill(); Render(); })));
            T.Controls.Add(_list);
            T.Controls.Add(Btn(L.T("PutCopy"), () => Copy(string.Join("\r\n", Lines()))));
            _tick.Tick += (s, e) => Render(); _tick.Start();
            FormClosed += (s, e) => _tick.Dispose();
            Finish(); Fill(); Render();
        }
        private static string Show(TimeSpan t) { return t.ToString(@"hh\:mm\:ss\.f", CultureInfo.InvariantCulture); }
        private static IEnumerable<string> Lines() { return Rounds.Select((r, i) => (i + 1) + ".  " + Show(r - (i == 0 ? TimeSpan.Zero : Rounds[i - 1])) + "   " + Show(r)); }
        private void Fill() { _list.Items.Clear(); _list.Items.AddRange(Lines().Reverse().ToArray()); }
        private void Render() { _time.Text = Show(Watch.Elapsed); _go.Text = Watch.IsRunning ? L.T("StopwatchPause") : L.T("AlarmStart"); }
    }

    /// <summary>Fertige Zeiten auf einen Klick; mehrere laufen nebeneinander und tragen ihren Namen.</summary>
    internal static class TeaTimer
    {
        private static string Standard => L.T("TeaPresets").Replace("; ", "\n");
        public static void Setup() { LinesForm.Edit(SmallTools.Tea, L.T("TeaTimer"), L.T("TeaHint"), Standard); }

        public static List<DockItem> Ring()
        {
            var list = new List<DockItem>();
            foreach (string line in (ToolBox.Read(SmallTools.Tea) ?? Standard).Split('\n'))
            {
                Match m = Regex.Match(line.Trim(), @"^(.*\S)\s+(\d{1,3})(?::(\d\d))?$");
                if (!m.Success) continue;
                var time = new TimeSpan(0, int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture), m.Groups[3].Success ? int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture) : 0);
                string name = m.Groups[1].Value;
                if (time > TimeSpan.Zero) list.Add(Entry(name + "\n" + Alarms.Format(time), SmallTools.Tea, _ => { Alarms.Add(new Alarm { Due = DateTime.UtcNow + time, Text = name }); return name + "  " + Alarms.Format(time); }));
            }
            return list.Take(20).ToList();
        }
    }

    // ---------------------------------------------------------------------- Ausschalten nach Zeit

    internal static class PowerTimer
    {
        [DllImport("powrprof.dll", SetLastError = true)] private static extern bool SetSuspendState(bool hibernate, bool force, bool disableWake);
        public static readonly string[] Ways = { SystemActions.Shutdown, SystemActions.Restart, "Sleep", "Hibernate", SystemActions.Lock, SystemActions.SignOut };
        public static DateTime? Due { get; private set; }
        public static string Way { get; private set; }
        private static readonly Timer Clock = new Timer { Interval = 1000 };
        private static bool _warned;

        static PowerTimer() { Clock.Tick += (s, e) => Check(); }
        public static string Live => Due is DateTime d ? NameOf(Way) + "  " + Alarms.Format(d - DateTime.UtcNow) : null;
        public static string NameOf(string way) { return way == "Sleep" ? L.T("PowerSleep") : way == "Hibernate" ? L.T("PowerHibernate") : SystemActions.Name(way); }
        public static void Start(string way, DateTime due) { Way = way; Due = due; _warned = false; Clock.Start(); }
        public static void Stop() { Due = null; Clock.Stop(); }

        private static void Check()
        {
            if (!(Due is DateTime due)) { Clock.Stop(); return; }
            TimeSpan left = due - DateTime.UtcNow;
            if (left < TimeSpan.FromMinutes(-2)) { Stop(); return; } // der PC hat geschlafen: nicht nachholen
            if (left <= TimeSpan.FromMinutes(1) && !_warned) { _warned = true; MiniForm.Open<PowerWarnForm>(); }
            if (left > TimeSpan.Zero) return;
            string way = Way;
            Stop();
            // Ohne Zwang: Programme mit ungespeicherter Arbeit dürfen das Herunterfahren aufhalten.
            if (way == "Sleep" || way == "Hibernate") SetSuspendState(way == "Hibernate", false, false);
            else SystemActions.Run(way, _ => true);
        }
    }

    internal sealed class PowerTimerForm : MiniForm
    {
        private readonly Label _state = new Label { AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
        private readonly Button _stop;
        private readonly Timer _tick = new Timer { Interval = 1000 };

        public PowerTimerForm() : base(L.T("PowerTimer"))
        {
            string[] ways = PowerTimer.Ways.Where(w => !Policy.Current.IsOff(Policy.SystemPrefix + w)).ToArray();
            ComboBox way = Combo(220, 0, ways.Select(PowerTimer.NameOf).ToArray());
            var minutes = new NumericUpDown { Minimum = 1, Maximum = 1440, Value = 60, Width = 70 };
            var at = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true, Width = 80, Value = DateTime.Now.AddHours(1) };
            T.Controls.Add(way);
            T.Controls.Add(Row(Dialogs.Caption(L.T("PowerIn")), minutes, Btn(L.T("AlarmStart"), () => Go(way, ways, DateTime.UtcNow.AddMinutes((double)minutes.Value)))));
            T.Controls.Add(Row(Dialogs.Caption(L.T("PowerAt")), at, Btn(L.T("AlarmStart"), () => { DateTime t = DateTime.Today + at.Value.TimeOfDay; if (t <= DateTime.Now) t = t.AddDays(1); Go(way, ways, t.ToUniversalTime()); })));
            T.Controls.Add(_state);
            T.Controls.Add(_stop = Btn(L.T("SpaceStop"), () => { PowerTimer.Stop(); Render(); }));
            T.Controls.Add(Hint(L.T("PowerHint")));
            _tick.Tick += (s, e) => Render(); _tick.Start();
            FormClosed += (s, e) => _tick.Dispose();
            Finish(); Render();
        }
        private void Go(ComboBox way, string[] ways, DateTime due) { if (way.SelectedIndex >= 0) PowerTimer.Start(ways[way.SelectedIndex], due); Render(); }
        private void Render() { _state.Text = PowerTimer.Live ?? L.T("PowerNone"); _stop.Enabled = PowerTimer.Due != null; }
    }

    internal sealed class PowerWarnForm : MiniForm
    {
        private readonly Timer _tick = new Timer { Interval = 500 };
        protected override bool ShowWithoutActivation => true;

        public PowerWarnForm() : base(L.T("PowerTimer"))
        {
            var text = new Label { AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 15, FontStyle.Bold), Margin = new Padding(3, 6, 3, 6), Text = PowerTimer.Live ?? "" };
            T.Controls.Add(text);
            T.Controls.Add(Row(Btn(L.T("SpaceStop"), () => { PowerTimer.Stop(); Close(); }), Btn(L.T("PowerLater"), () => { if (PowerTimer.Due is DateTime d) PowerTimer.Start(PowerTimer.Way, d.AddMinutes(15)); Close(); })));
            _tick.Tick += (s, e) => { if (PowerTimer.Due == null) Close(); else text.Text = PowerTimer.Live; };
            _tick.Start();
            Shown += (s, e) => Native.KeepOnTop(Handle);
            FormClosed += (s, e) => _tick.Dispose();
            Finish();
        }
    }

    // ---------------------------------------------------------------------- Schnell-Terminal

    /// <summary>Ein Terminal neben dem Dock: erster Klick öffnet es, weitere holen es her oder schicken es weg.</summary>
    internal static class QuickTerminal
    {
        private static IntPtr _window;

        private static List<IntPtr> Find()
        {
            var list = new List<IntPtr>();
            Native.EnumWindows((h, p) => { var name = new StringBuilder(64); Native.GetClassName(h, name, 64); if (Native.IsWindowVisible(h) && (name.ToString() == "CASCADIA_HOSTING_WINDOW_CLASS" || name.ToString() == "ConsoleWindowClass")) list.Add(h); return true; }, IntPtr.Zero);
            return list;
        }

        public static async void Toggle()
        {
            List<IntPtr> before = Find();
            if (_window != IntPtr.Zero && before.Contains(_window))
            {
                if (Native.IsIconic(_window)) { Native.ShowWindow(_window, 9); Native.ForceForeground(_window); } else Native.ShowWindow(_window, 6);
                return;
            }
            _window = IntPtr.Zero;
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), modern = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\wt.exe");
            string failed = File.Exists(modern) ? ToolBox.Start(modern, "-w new", false, home) : ToolBox.Start(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"), "-NoLogo", false, home);
            if (failed != null) { Helpers.Say(failed, 4); return; }
            for (int i = 0; i < 40; i++)
            {
                await System.Threading.Tasks.Task.Delay(200);
                IntPtr found = Find().Except(before).FirstOrDefault();
                if (found == IntPtr.Zero) continue;
                _window = found;
                await System.Threading.Tasks.Task.Delay(150);
                float u = Native.ScaleAt(Cursor.Position);
                using (var place = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Size = new Size((int)(760 * u), (int)(460 * u)) })
                {
                    Helpers.Place(place);
                    Native.SetWindowPos(found, IntPtr.Zero, place.Left, place.Top, place.Width, place.Height, 0x14);
                }
                Native.ForceForeground(found);
                return;
            }
        }
    }

    // ---------------------------------------------------------------------- Lupe

    /// <summary>Folgt der Maus und zeigt die Umgebung vergrößert. + und - ändern die Stufe, Esc oder ein zweiter Klick auf das Symbol beendet.</summary>
    internal sealed class LensForm : Form
    {
        private static LensForm _open;
        private readonly Timer _tick = new Timer { Interval = 33 };
        private Bitmap _part;
        private bool _hidden;
        private int _zoom = 3;

        public static void Toggle()
        {
            if (_open != null) { _open.Close(); return; }
            _open = new LensForm();
            _open.FormClosed += (s, e) => { _open._tick.Dispose(); _open._part?.Dispose(); _open = null; };
            _open.Show(); _open.Activate();
        }

        private LensForm()
        {
            Text = L.T("Magnifier"); AccessibleName = Text;
            AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; DoubleBuffered = true; KeyPreview = true;
            float u = Native.ScaleAt(Cursor.Position);
            Size = new Size((int)(340 * u), (int)(220 * u));
            Follow();
            _tick.Tick += (s, e) => { Follow(); Invalidate(); };
            Shown += (s, e) => { _hidden = Native.SetWindowDisplayAffinity(Handle, 0x11); _tick.Start(); }; // ab Windows 10 2004 nimmt sich die Lupe nicht selbst auf
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) Close();
                else if (e.KeyCode == Keys.Add || e.KeyCode == Keys.Oemplus) _zoom = Math.Min(12, _zoom + 1);
                else if (e.KeyCode == Keys.Subtract || e.KeyCode == Keys.OemMinus) _zoom = Math.Max(2, _zoom - 1);
            };
            MouseWheel += (s, e) => _zoom = Math.Clamp(_zoom + Math.Sign(e.Delta), 2, 12);
        }

        private void Follow()
        {
            Point m = Cursor.Position;
            Rectangle area = Screen.FromPoint(m).Bounds;
            int gap = Math.Max(Width, Height) / _zoom / 2 + 16, x = m.X + gap, y = m.Y + gap;
            if (x + Width > area.Right) x = m.X - gap - Width;
            if (y + Height > area.Bottom) y = m.Y - gap - Height;
            Location = new Point(x, y);
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            int w = Width / _zoom + 1, h = Height / _zoom + 1;
            if (_part == null || _part.Width != w || _part.Height != h) { _part?.Dispose(); _part = new Bitmap(w, h, PixelFormat.Format32bppRgb); }
            Point m = Cursor.Position;
            try { using (Graphics g = Graphics.FromImage(_part)) g.CopyFromScreen(m.X - w / 2, m.Y - h / 2, 0, 0, _part.Size); }
            catch (System.ComponentModel.Win32Exception) { return; } // gesperrter Bildschirm
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor; e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            e.Graphics.DrawImage(_part, 0, 0, w * _zoom, h * _zoom);
            Color accent = ThemedControls.Current?.Accent ?? Color.DodgerBlue;
            using (var pen = new Pen(accent, 3)) { e.Graphics.DrawRectangle(pen, 1, 1, Width - 3, Height - 3); e.Graphics.DrawRectangle(pen, w / 2 * _zoom, h / 2 * _zoom, _zoom, _zoom); }
            using (var back = new SolidBrush(accent)) using (var font = new Font("Segoe UI", 12f * Width / 340, FontStyle.Bold, GraphicsUnit.Pixel)) { e.Graphics.FillRectangle(back, 0, 0, 34 * Width / 340, 18 * Width / 340); e.Graphics.DrawString(_zoom + "×", font, accent.GetBrightness() > .55f ? Brushes.Black : Brushes.White, 6, 1); }
        }
    }

    // ---------------------------------------------------------------------- Farbpalette

    internal sealed class PaletteForm : MiniForm
    {
        private readonly FlowLayoutPanel _swatches = new FlowLayoutPanel { Width = 372, Height = 124, AutoScroll = true, Margin = new Padding(3) };
        private readonly Label _sample = new Label { AutoSize = false, Width = 372, Height = 50, TextAlign = ContentAlignment.MiddleCenter, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 13f, FontStyle.Bold), Tag = "farbe" }, _ratio = new Label { AutoSize = true, Margin = new Padding(3, 6, 3, 3) };
        private List<string> _colors = ToolBox.Lines(SmallTools.Palette).Where(c => Regex.IsMatch(c, "^#[0-9A-Fa-f]{6}$")).ToList();
        private string _back, _front;

        public PaletteForm() : base(L.T("Palette"))
        {
            T.Controls.Add(Hint(L.T("PaletteHint")));
            T.Controls.Add(_swatches); T.Controls.Add(_sample); T.Controls.Add(_ratio);
            T.Controls.Add(Row(Btn(L.T("PalettePick"), () => { Hide(); ColorPickerForm.Pick(text => { Match m = Regex.Match(text ?? "", "#[0-9A-Fa-f]{6}"); if (m.Success) Add(m.Value.ToUpperInvariant()); }, Show); }), Btn("CSS", () => Copy(":root {\r\n" + string.Concat(_colors.Select((c, i) => "  --color-" + (i + 1) + ": " + c.ToLowerInvariant() + ";\r\n")) + "}"))));
            T.Controls.Add(Btn(L.T("Remove"), () => { if (_back == null) return; _colors.Remove(_back); Save(); }));
            Finish(); Fill();
        }

        private void Add(string color) { if (_colors.Contains(color)) return; _colors.Add(color); if (_colors.Count > 48) _colors.RemoveAt(0); Save(); }
        private void Save() { ToolBox.Write(SmallTools.Palette, string.Join("\n", _colors)); Fill(); }

        private void Fill()
        {
            if (!_colors.Contains(_back ?? "")) _back = _colors.FirstOrDefault();
            if (!_colors.Contains(_front ?? "")) _front = _colors.LastOrDefault();
            while (_swatches.Controls.Count > 0) _swatches.Controls[0].Dispose();
            foreach (string c in _colors)
            {
                var p = new Panel { Size = LogicalToDeviceUnits(new Size(34, 34)), BackColor = ColorTranslator.FromHtml(c), Margin = new Padding(3), Cursor = Cursors.Hand, AccessibleName = c, Tag = "farbe" };
                p.MouseUp += (s, e) => { if (e.Button == MouseButtons.Right) _front = c; else { _back = c; Copy(c); } Compare(); };
                _swatches.Controls.Add(p);
            }
            Compare();
        }

        private void Compare()
        {
            _sample.Visible = _ratio.Visible = _back != null;
            if (_back == null) return;
            _sample.BackColor = ColorTranslator.FromHtml(_back); _sample.ForeColor = ColorTranslator.FromHtml(_front); _sample.Text = _front + " / " + _back;
            double r = Contrast(_sample.BackColor, _sample.ForeColor);
            _ratio.Text = L.T("PaletteContrast", r.ToString("0.0", CultureInfo.CurrentCulture), r >= 7 ? "AAA" : r >= 4.5 ? "AA" : r >= 3 ? L.T("PaletteLarge") : L.T("PaletteWeak"));
        }

        /// <summary>Kontrastverhältnis nach WCAG 2.</summary>
        internal static double Contrast(Color a, Color b)
        {
            double Light(Color c) { double F(int v) { double x = v / 255.0; return x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4); } return .2126 * F(c.R) + .7152 * F(c.G) + .0722 * F(c.B); }
            double p = Light(a), q = Light(b);
            return (Math.Max(p, q) + .05) / (Math.Min(p, q) + .05);
        }
    }

    // ---------------------------------------------------------------------- Umrechner

    internal sealed class ConverterForm : MiniForm
    {
        private static readonly string[] Order = { "l", "g", "v", "a", "s", "t", "d", "z", "p", "e", "w" };
        public ConverterForm() : base(L.T("Converter"))
        {
            // Einheiten
            string[] names = L.T("ConverterKinds").Split(',').Select(n => n.Trim()).ToArray();
            Dictionary<string, List<string>> kinds = Answers.Kinds().ToDictionary(k => k.Kind, k => k.Symbols);
            ComboBox kind = Combo(180, -1, names), from = Combo(90, -1), to = Combo(90, -1);
            var value = new TextBox { Width = 110, Text = "1", AccessibleName = L.T("Converter") };
            var result = new TextBox { Width = 200, ReadOnly = true, AccessibleName = "=" };
            void Work() { try { result.Text = from.SelectedItem == null || to.SelectedItem == null ? "" : Answers.Convert(Answers.Number(value.Text.Replace(" ", "").TrimStart('-')) * (value.Text.TrimStart().StartsWith('-') ? -1 : 1), (string)from.SelectedItem, (string)to.SelectedItem) + " " + to.SelectedItem; } catch (FormatException) { result.Text = ""; } }
            kind.SelectedIndexChanged += (s, e) =>
            {
                object[] all = kinds[Order[kind.SelectedIndex]].Cast<object>().ToArray();
                from.Items.Clear(); to.Items.Clear(); from.Items.AddRange(all); to.Items.AddRange(all);
                from.SelectedIndex = 0; to.SelectedIndex = Math.Min(1, all.Length - 1); Work();
            };
            from.SelectedIndexChanged += (s, e) => Work(); to.SelectedIndexChanged += (s, e) => Work(); value.TextChanged += (s, e) => Work();
            T.Controls.Add(Dialogs.Heading(L.T("ConverterUnits")));
            T.Controls.Add(kind); T.Controls.Add(Row(value, from, Dialogs.Caption("→"), to)); T.Controls.Add(result);

            // Datum
            var day = new DateTimePicker { Width = 200, Value = DateTime.Today }; var second = new DateTimePicker { Width = 200, Value = DateTime.Today };
            var about = new Label { AutoSize = true, Margin = new Padding(3, 6, 3, 3) };
            void Days()
            {
                DateTime a = day.Value.Date, b = second.Value.Date;
                about.Text = L.T("ConverterWeek", ISOWeek.GetWeekOfYear(a), a.DayOfYear) + "\r\n" + L.T("ConverterDays", Math.Abs((b - a).Days));
            }
            day.ValueChanged += (s, e) => Days(); second.ValueChanged += (s, e) => Days();
            T.Controls.Add(Dialogs.Heading(L.T("HubDate")));
            T.Controls.Add(Row(day, second)); T.Controls.Add(about);

            // Länder
            var country = new TextBox { Width = 200, PlaceholderText = L.T("ConverterCountryHint") };
            var found = new Label { AutoSize = true, MaximumSize = new Size(410, 0), Margin = new Padding(3, 6, 3, 3) };
            country.TextChanged += (s, e) => found.Text = string.Join("\r\n", Countries.Find(country.Text).Take(5));
            T.Controls.Add(Dialogs.Heading(L.T("ConverterCountry"))); T.Controls.Add(country); T.Controls.Add(found);
            Finish();
            kind.SelectedIndex = 0; Days();
        }
    }

    /// <summary>Vorwahlen; Ländernamen und Währungen kennt Windows selbst in der eingestellten Sprache.</summary>
    internal static class Countries
    {
        private const string Codes = "DE49 AT43 CH41 LI423 LU352 BE32 NL31 FR33 MC377 IT39 SM378 VA39 ES34 AD376 PT351 GB44 IE353 DK45 NO47 SE46 FI358 IS354 FO298 GL299 EE372 LV371 LT370 PL48 CZ420 SK421 HU36 SI386 HR385 BA387 RS381 ME382 MK389 AL355 XK383 GR30 CY357 MT356 BG359 RO40 MD373 UA380 BY375 RU7 KZ7 TR90 GE995 AM374 AZ994 US1 CA1 MX52 GT502 BZ501 SV503 HN504 NI505 CR506 PA507 CU53 JM1876 HT509 DO1809 PR1787 TT1868 BB1246 BS1242 CO57 VE58 GY592 SR597 EC593 PE51 BO591 BR55 PY595 UY598 AR54 CL56 MA212 DZ213 TN216 LY218 EG20 SD249 SS211 ET251 ER291 DJ253 SO252 KE254 UG256 TZ255 RW250 BI257 CD243 CG242 GA241 GQ240 CM237 CF236 TD235 NE227 NG234 BJ229 TG228 GH233 CI225 LR231 SL232 GN224 GW245 SN221 GM220 ML223 BF226 MR222 CV238 AO244 ZM260 MW265 MZ258 ZW263 BW267 NA264 ZA27 LS266 SZ268 MG261 MU230 SC248 KM269 IL972 PS970 JO962 LB961 SY963 IQ964 KW965 SA966 YE967 OM968 AE971 QA974 BH973 IR98 AF93 PK92 IN91 LK94 MV960 NP977 BT975 BD880 MM95 TH66 LA856 KH855 VN84 MY60 SG65 BN673 ID62 TL670 PH63 CN86 HK852 MO853 TW886 KR82 KP850 JP81 MN976 UZ998 TM993 TJ992 KG996 AU61 NZ64 PG675 FJ679 SB677 VU678 WS685 TO676 KI686 TV688 NR674 PW680 FM691 MH692";
        private static List<(string Iso, string Code, string Name, string Money)> _all;

        public static IEnumerable<string> Find(string text)
        {
            text = text.Trim();
            if (text.Length < 2) return Array.Empty<string>();
            if (_all == null)
            {
                _all = new List<(string, string, string, string)>();
                foreach (string c in Codes.Split(' ')) try { var r = new RegionInfo(c.Substring(0, 2)); _all.Add((c.Substring(0, 2), c.Substring(2), r.DisplayName, r.ISOCurrencySymbol)); } catch (ArgumentException) { }
            }
            string digits = Regex.Replace(text, @"^(\+|00)", "");
            return _all.Where(c => digits.All(char.IsDigit) ? digits.StartsWith(c.Code, StringComparison.Ordinal) || c.Code.StartsWith(digits, StringComparison.Ordinal) : c.Name.Contains(text, StringComparison.CurrentCultureIgnoreCase) || c.Iso.Equals(text, StringComparison.OrdinalIgnoreCase))
                .OrderBy(c => c.Name.StartsWith(text, StringComparison.CurrentCultureIgnoreCase) ? 0 : 1).ThenBy(c => c.Name, StringComparer.CurrentCulture)
                .Select(c => c.Name + ":  +" + c.Code + ",  ." + (c.Iso == "GB" ? "uk" : c.Iso.ToLowerInvariant()) + ",  " + c.Money);
        }
    }

    // ---------------------------------------------------------------------- Wörter und Zeichen

    internal sealed class CountForm : MiniForm
    {
        public CountForm() : base(L.T("TextCount"))
        {
            var text = new TextBox { Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, Width = 400, Height = 200, MaxLength = 2000000, AccessibleName = L.T("TextCount") };
            var result = new Label { AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
            void Work()
            {
                string t = text.Text.Replace("\r", "");
                int words = Regex.Matches(t, @"[\p{L}\p{N}]+(?:['’\-][\p{L}\p{N}]+)*").Count, signs = new StringInfo(t.Replace("\n", "")).LengthInTextElements, bare = new StringInfo(Regex.Replace(t, @"\s", "")).LengthInTextElements;
                result.Text = L.T("TextCountResult", words.ToString("N0"), signs.ToString("N0"), bare.ToString("N0"), t.Length == 0 ? "0" : t.Split('\n').Length.ToString("N0"), Math.Max(words > 0 ? 1 : 0, (int)Math.Round(words / 230.0)));
            }
            text.TextChanged += (s, e) => Work();
            T.Controls.Add(text); T.Controls.Add(result);
            T.Controls.Add(Btn(L.T("TextCountPaste"), () => { try { if (Clipboard.ContainsText()) text.Text = Clipboard.GetText(); } catch (ExternalException) { } }));
            Finish(); Work();
        }
    }

    // ---------------------------------------------------------------------- Netzwerk-Rechner

    internal sealed class SubnetForm : MiniForm
    {
        public SubnetForm() : base(L.T("Subnet"))
        {
            var text = new TextBox { Width = 260, Text = "192.168.1.0/24", AccessibleName = L.T("Subnet") };
            var result = new TextBox { Multiline = true, ReadOnly = true, Width = 360, Height = 150, Font = new Font(FontFamily.GenericMonospace, 10f), AccessibleName = "=" };
            text.TextChanged += (s, e) => result.Text = Work(text.Text);
            T.Controls.Add(Hint(L.T("SubnetHint"))); T.Controls.Add(text); T.Controls.Add(result);
            T.Controls.Add(Btn(L.T("PutCopy"), () => Copy(result.Text)));
            Finish(); result.Text = Work(text.Text);
        }

        internal static string Work(string text)
        {
            Match m = Regex.Match(text.Trim(), @"^(\d{1,3}(?:\.\d{1,3}){3})(?:\s*/\s*|\s+)(\d{1,2}|\d{1,3}(?:\.\d{1,3}){3})$");
            if (!m.Success || !IPAddress.TryParse(m.Groups[1].Value, out IPAddress ip)) return L.T("SubnetWrong");
            uint Of(IPAddress a) { byte[] b = a.GetAddressBytes(); return (uint)(b[0] << 24 | b[1] << 16 | b[2] << 8 | b[3]); }
            string Show(uint v) { return (v >> 24) + "." + (v >> 16 & 255) + "." + (v >> 8 & 255) + "." + (v & 255); }
            int bits;
            if (m.Groups[2].Value.Contains('.'))
            {
                if (!IPAddress.TryParse(m.Groups[2].Value, out IPAddress maskText)) return L.T("SubnetWrong");
                uint raw = Of(maskText); bits = System.Numerics.BitOperations.PopCount(raw);
                if (raw != (bits == 0 ? 0 : uint.MaxValue << 32 - bits)) return L.T("SubnetWrong");
            }
            else bits = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            if (bits > 32) return L.T("SubnetWrong");
            uint mask = bits == 0 ? 0 : uint.MaxValue << 32 - bits, net = Of(ip) & mask, last = net | ~mask;
            ulong hosts = bits >= 31 ? 1ul << 32 - bits : (1ul << 32 - bits) - 2;
            var rows = new List<(string, string)> { (L.T("SubnetNet"), Show(net) + "/" + bits), (L.T("SubnetMask"), Show(mask)), (L.T("SubnetWild"), Show(~mask)), (L.T("SubnetFirst"), Show(bits >= 31 ? net : net + 1)), (L.T("SubnetLast"), Show(bits >= 31 ? last : last - 1)) };
            if (bits < 31) rows.Add(("Broadcast", Show(last)));
            rows.Add((L.T("SubnetHosts"), hosts.ToString("N0")));
            int width = rows.Max(r => r.Item1.Length) + 2;
            return string.Join("\r\n", rows.Select(r => r.Item1.PadRight(width) + r.Item2));
        }
    }

    // ---------------------------------------------------------------------- Spickzettel

    /// <summary>Tasten von Windows und eigene Merkzeilen je Programm; öffnet gleich beim Programm, das gerade vorn war.</summary>
    internal sealed class CheatForm : MiniForm
    {
        public CheatForm() : base(L.T("CheatSheet"))
        {
            AppWindow front = AppWindows.All().FirstOrDefault();
            string program = front == null ? "" : ProgramOf(front.Handle);
            string[] known = LocalState.Current.GadgetNotes.Select(n => n.Key).Where(k => k.StartsWith("Cheat:", StringComparison.Ordinal)).Select(k => k.Substring(6)).Append(program).Where(k => k.Length > 0).Distinct().OrderBy(k => k).Prepend("Windows").ToArray();
            ComboBox which = Combo(420, -1, known);
            var text = new TextBox { Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, Width = 420, Height = 280, AccessibleName = L.T("CheatSheet") };
            bool filling = false;
            which.SelectedIndexChanged += (s, e) =>
            {
                filling = true;
                text.ReadOnly = which.SelectedIndex == 0;
                text.Text = which.SelectedIndex == 0 ? L.T("CheatWindows").Replace("; ", "\r\n") : (ToolBox.Read("Cheat:" + which.SelectedItem) ?? "").Replace("\n", "\r\n");
                filling = false;
            };
            string changed = null;
            text.TextChanged += (s, e) => { if (!filling) changed = "Cheat:" + which.SelectedItem; };
            void Keep() { if (changed != null) ToolBox.Write(changed, text.Text.Replace("\r", "").Trim()); changed = null; }
            text.Leave += (s, e) => Keep(); FormClosing += (s, e) => Keep(); which.DropDown += (s, e) => Keep();
            T.Controls.Add(Hint(L.T("CheatHint"), 420)); T.Controls.Add(which); T.Controls.Add(text);
            Finish();
            which.SelectedIndex = Math.Max(0, Array.IndexOf(known, program));
        }

        private static string ProgramOf(IntPtr window)
        {
            try { Native.GetWindowThreadProcessId(window, out int id); using (Process p = Process.GetProcessById(id)) return p.ProcessName; }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException) { return ""; }
        }
    }
}
