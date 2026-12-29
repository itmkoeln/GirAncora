using System;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Sicherheit und Überblick: Kamera und Mikrofon, Sicherheits-Check, eigene Verbindungen, Nutzung, Dock als Bild oder auf Papier.</summary>
    internal static class SafeTools
    {
        public const string Eyes = "CameraMic", Check = "SecurityCheck", Traffic = "NetLog", Usage = "UsageStats", Picture = "DockPicture", Print = "DockPrint";
        private static Gadget New(string action, Func<string> name, int rgb, int group, Action open, Action<GlyphInk, Pen, SolidBrush> draw, Func<string> live = null) { return new Gadget { Action = action, Feature = Features.Safety, Name = name, Rgb = rgb, Group = group, Open = open, Draw = draw, Live = live }; }
        /// <summary>Gesetzt von TrayApp.</summary>
        public static Func<DockForm> Dock;

        internal static readonly Gadget[] Gadgets =
        {
            new Gadget { Action = Eyes, Feature = Features.Safety, Name = () => L.T("CameraMic"), Rgb = 0x8C3B4A, Group = 4, Ring = Capture.Ring, Live = () => Capture.Live,
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -28, -16, 38, 32); g.DrawPolygon(pen, new[] { P(10, -2), P(27, -14), P(27, 14), P(10, 2) }); g.DrawEllipse(pen, -17, -8, 16, 16); } },
            New(Check, () => L.T("SecurityCheck"), 0x2F7D4F, 4, () => MiniForm.Open<SecurityForm>(), (g, pen, brush) => { g.DrawLines(pen, new[] { P(0, -28), P(23, -19), P(21, 6), P(0, 28), P(-21, 6), P(-23, -19), P(0, -28) }); g.DrawLines(pen, new[] { P(-9, -1), P(-2, 7), P(11, -9) }); }),
            New(Traffic, () => L.T("NetLog"), 0x4A6A8A, 4, () => MiniForm.Open<NetLogForm>(), (g, pen, brush) => { g.DrawLine(pen, -14, -24, -14, 24); g.DrawLines(pen, new[] { P(-24, -13), P(-14, -24), P(-4, -13) }); g.DrawLine(pen, 14, -24, 14, 24); g.DrawLines(pen, new[] { P(4, 13), P(14, 24), P(24, 13) }); }),
            New(Usage, () => L.T("UsageStats"), 0x6B6F3A, 3, () => MiniForm.Open<UsageForm>(), (g, pen, brush) => { g.DrawLines(pen, new[] { P(-26, -24), P(-26, 24), P(26, 24) }); g.FillRectangle(brush, -17, 4, 9, 14); g.FillRectangle(brush, -3, -10, 9, 28); g.FillRectangle(brush, 11, -20, 9, 38); }),
            New(Picture, () => L.T("DockPicture"), 0x3D6F9E, 2, () => { using (Bitmap b = Dock?.Invoke()?.Portrait()) if (b != null) try { Clipboard.SetImage(b); Helpers.Say(L.T("DockPictureDone"), 3); } catch (ExternalException) { } }, (g, pen, brush) => { g.DrawRectangle(pen, -27, -22, 54, 44); g.DrawEllipse(pen, -15, -15, 30, 30); g.FillEllipse(brush, -5, -5, 10, 10); }),
            New(Print, () => L.T("DockPrint"), 0x5A5F66, 2, Paper.Print, (g, pen, brush) => { g.DrawRectangle(pen, -27, -8, 54, 22); g.DrawRectangle(pen, -16, -27, 32, 19); g.DrawRectangle(pen, -16, 6, 32, 20); g.FillEllipse(brush, 15, -4, 6, 6); })
        };
    }

    // ---------------------------------------------------------------------- Kamera und Mikrofon

    /// <summary>Wer gerade zuhört oder zusieht. Windows führt darüber selbst Buch; GirAncora liest nur mit.</summary>
    internal static class Capture
    {
        private const string Store = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\";

        /// <summary>Programme, die das Gerät gerade benutzen oder zuletzt benutzt haben.</summary>
        private static List<(string Name, bool Now, DateTime Last)> Of(string what)
        {
            var list = new List<(string, bool, DateTime)>();
            void Read(RegistryKey root, bool plain)
            {
                foreach (string id in root?.GetSubKeyNames() ?? Array.Empty<string>())
                {
                    if (id == "NonPackaged") { using (RegistryKey inner = root.OpenSubKey(id)) Read(inner, true); continue; }
                    using (RegistryKey k = root.OpenSubKey(id))
                    {
                        if (!(k?.GetValue("LastUsedTimeStart") is long start) || start <= 0) continue;
                        bool now = k.GetValue("LastUsedTimeStop") is long stop && stop == 0;
                        string name = plain ? Path.GetFileNameWithoutExtension(id.Replace('#', '\\')) : id.Split('_')[0].Split('.').Last();
                        list.Add((name, now, DateTime.FromFileTimeUtc(start).ToLocalTime()));
                    }
                }
            }
            try { using (RegistryKey root = Registry.CurrentUser.OpenSubKey(Store + what)) Read(root, false); }
            catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is IOException || ex is ArgumentException) { }
            return list.OrderByDescending(x => x.Item2).ThenByDescending(x => x.Item3).ToList();
        }

        public static string Live
        {
            get
            {
                string cam = Of("webcam").Where(x => x.Now).Select(x => x.Name).FirstOrDefault(), mic = Of("microphone").Where(x => x.Now).Select(x => x.Name).FirstOrDefault();
                return cam != null ? L.T("CameraUsed", cam) : mic != null ? L.T("MicUsed", mic) : L.T("CaptureNone");
            }
        }

        public static List<DockItem> Ring()
        {
            bool? muted = null; Helpers.Ui.Send(_ => muted = SoundTools.MicMuted(), null);
            var list = new List<DockItem>();
            if (muted != null) list.Add(Entry((muted == true ? "✕ " : "● ") + (muted == true ? L.T("MicOff") : L.T("MicOn")), SafeTools.Eyes, _ => { SoundTools.MuteMic(muted != true); return null; }, true));
            foreach ((string what, string title) in new[] { ("webcam", L.T("Camera")), ("microphone", L.T("Microphone")) })
                foreach (var x in Of(what).Take(5)) list.Add(Entry((x.Now ? "● " : "") + x.Name + "\n" + title + ", " + (x.Now ? L.T("CaptureNow") : x.Last.ToString("g", L.Culture)), SafeTools.Eyes, _ => { SystemActions.Run(WindowsSettings.Prefix + (what == "webcam" ? "privacy-webcam" : "privacy-microphone"), null); return null; }));
            return list;
        }
    }

    // ---------------------------------------------------------------------- Sicherheits-Check

    internal sealed class SecurityForm : MiniForm
    {
        [DllImport("wscapi.dll")] private static extern int WscGetSecurityProviderHealth(int providers, out int health);

        public SecurityForm() : base(L.T("SecurityCheck"), 2)
        {
            void Line(string name, bool? good, string page)
            {
                T.Controls.Add(new Label { AutoSize = true, Margin = new Padding(3, 8, 24, 3), Text = (good == true ? "✓  " : good == false ? "⚠  " : "–  ") + name + (good == false ? ": " + L.T("CheckBad") : good == null ? ": " + L.T("CheckUnknown") : "") });
                var b = new Button { Text = L.T("Open"), AutoSize = true, MinimumSize = new Size(90, 28) };
                b.Click += (s, e) => { string failed = ToolBox.Start(page); if (failed != null) Dialogs.Error(this, failed); };
                T.Controls.Add(b);
            }
            bool? Health(int what) { try { return WscGetSecurityProviderHealth(what, out int h) == 0 ? h == 0 : (bool?)null; } catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException) { return null; } }
            Line(L.T("CheckVirus"), Health(4), "windowsdefender://threat");
            Line(L.T("CheckFirewall"), Health(1), "windowsdefender://network");
            Line(L.T("CheckUpdates"), DailyChecks.RestartDue() ? false : Health(2), "ms-settings:windowsupdate");
            Line(L.T("CheckUac"), Health(32), "UserAccountControlSettings.exe");
            Line(L.T("CheckDisk"), Encrypted(), "ms-settings:deviceencryption");
            Line(L.T("CheckSecureBoot"), SecureBoot(), "windowsdefender://devicesecurity");
            Label hint = Hint(L.T("CheckHint")); T.Controls.Add(hint); T.SetColumnSpan(hint, 2);
            Finish();
        }

        /// <summary>BitLocker am Windows-Laufwerk, wie der Explorer es anzeigt; geht ohne Administratorrechte.</summary>
        private static bool? Encrypted()
        {
            object shell = null;
            try
            {
                Type type = Type.GetTypeFromProgID("Shell.Application");
                if (type == null) return null;
                shell = Activator.CreateInstance(type);
                object folder = type.InvokeMember("NameSpace", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { Path.GetPathRoot(Environment.SystemDirectory) });
                object self = folder?.GetType().InvokeMember("Self", System.Reflection.BindingFlags.GetProperty, null, folder, null);
                object value = self?.GetType().InvokeMember("ExtendedProperty", System.Reflection.BindingFlags.InvokeMethod, null, self, new object[] { "System.Volume.BitLockerProtection" });
                return value == null ? (bool?)null : System.Convert.ToInt32(value, CultureInfo.InvariantCulture) is 1 or 3 or 5;
            }
            catch (Exception ex) when (ex is COMException || ex is System.Reflection.TargetInvocationException || ex is MissingMemberException || ex is InvalidCastException || ex is FormatException) { return null; }
            finally { if (shell != null && Marshal.IsComObject(shell)) Marshal.ReleaseComObject(shell); }
        }
        private static bool? SecureBoot() { try { using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State")) return k?.GetValue("UEFISecureBootEnabled") is int v ? v == 1 : (bool?)null; } catch (System.Security.SecurityException) { return null; } }
    }

    // ---------------------------------------------------------------------- Eigene Verbindungen

    /// <summary>Hört mit, welche Server GirAncora selbst anspricht. Nur im Arbeitsspeicher, nur Name und Uhrzeit, nie Adressen mit Kennungen.</summary>
    internal sealed class NetLog : EventListener
    {
        private static NetLog _me;
        private static readonly LinkedList<(DateTime At, string Host)> All = new LinkedList<(DateTime, string)>();
        public static void Start() { _me ??= new NetLog(); }
        public static List<(DateTime At, string Host)> Entries() { lock (All) return All.ToList(); }

        protected override void OnEventSourceCreated(EventSource source) { if (source.Name == "System.Net.Http") EnableEvents(source, EventLevel.Informational); }
        protected override void OnEventWritten(EventWrittenEventArgs e)
        {
            if (e.EventName != "RequestStart" || e.Payload == null || e.Payload.Count < 3) return;
            Add(e.Payload[0] + "://" + e.Payload[1] + (e.Payload[2] is int port && port != 443 && port != 80 ? ":" + port : ""));
        }
        public static void Add(string host) { Journal.Write("Netz " + host); lock (All) { All.AddFirst((DateTime.Now, host)); while (All.Count > 400) All.RemoveLast(); } }
    }

    internal sealed class NetLogForm : MiniForm
    {
        public NetLogForm() : base(L.T("NetLog"))
        {
            List<(DateTime At, string Host)> all = NetLog.Entries();
            var text = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Width = 440, Height = 260, AccessibleName = L.T("NetLog"), Text = all.Count == 0 ? L.T("NetLogEmpty") : string.Join("\r\n", all.Select(a => a.At.ToString("G", L.Culture) + "   " + a.Host)) };
            T.Controls.Add(Hint(L.T("NetLogHint"), 440)); T.Controls.Add(text);
            T.Controls.Add(Btn(L.T("PutCopy"), () => Copy(text.Text)));
            Finish(); text.Select(0, 0);
        }
    }

    // ---------------------------------------------------------------------- Nutzung

    internal sealed class UsageForm : MiniForm
    {
        public UsageForm() : base(L.T("UsageStats"))
        {
            List<ItemUse> uses = LocalState.Current.ItemUses.Where(u => u.Item != null).OrderByDescending(u => u.Score).Take(10).ToList();
            double most = uses.Count == 0 ? 1 : uses.Max(u => u.Score);
            if (uses.Count == 0) T.Controls.Add(Hint(L.T("UsageNone")));
            else T.Controls.Add(new Canvas(420, uses.Count * 28 + 6, L.T("UsageStats"), (g, size) =>
            {
                Modern.Tones p = Modern.Now(); float h = size.Height / (float)uses.Count;
                using (var font = new Font("Segoe UI", h * .45f, GraphicsUnit.Pixel)) using (var text = new SolidBrush(p.Text)) using (var bar = new SolidBrush(ThemedControls.Current?.Accent ?? p.Text)) using (var cut = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter, LineAlignment = StringAlignment.Center })
                    for (int i = 0; i < uses.Count; i++) { g.DrawString(uses[i].Item.Name, font, text, new RectangleF(0, i * h, size.Width * .4f, h), cut); g.FillRectangle(bar, size.Width * .42f, i * h + h * .28f, (float)(size.Width * .56f * uses[i].Score / most), h * .44f); }
            }));
            T.Controls.Add(DisplayTools.Source(L.T("UsageHint")));
            T.Controls.Add(Btn(L.T("ScreenTimeClear"), () => { MostUsed.Clear(); Close(); }));
            Finish();
        }
    }

    // ---------------------------------------------------------------------- Papier

    internal static class Paper
    {
        /// <summary>Bild des Docks und darunter, was darin liegt.</summary>
        public static void Print()
        {
            DockForm dock = SafeTools.Dock?.Invoke();
            if (dock == null) return;
            List<string> lines = dock.Contents();
            Bitmap picture = dock.Portrait();
            int at = 0;
            using (picture) using (var document = new PrintDocument { DocumentName = "GirAncora" }) using (var dialog = new PrintDialog { Document = document, UseEXDialog = true })
            {
                document.PrintPage += (s, e) =>
                {
                    float y = e.MarginBounds.Top;
                    if (at == 0 && picture != null) { float side = Math.Min(e.MarginBounds.Width, e.MarginBounds.Height * .5f), k = side / Math.Max(picture.Width, picture.Height); e.Graphics.DrawImage(picture, e.MarginBounds.Left + (e.MarginBounds.Width - picture.Width * k) / 2, y, picture.Width * k, picture.Height * k); y += picture.Height * k + 20; }
                    using (var font = new Font("Segoe UI", 10)) while (at < lines.Count && y + font.GetHeight(e.Graphics) < e.MarginBounds.Bottom) { e.Graphics.DrawString(lines[at++], font, Brushes.Black, e.MarginBounds.Left, y); y += font.GetHeight(e.Graphics); }
                    e.HasMorePages = at < lines.Count;
                };
                if (dialog.ShowDialog() != DialogResult.OK) return;
                try { document.Print(); } catch (InvalidPrinterException ex) { Dialogs.Error(null, ex.Message); } catch (System.ComponentModel.Win32Exception ex) { Dialogs.Error(null, ex.Message); }
            }
        }
    }

    // ---------------------------------------------------------------------- Abgesicherter Start

    /// <summary>Nach zwei Abstürzen hintereinander, oder mit --safe, bietet GirAncora an, nur das Aussehen auf den Anfang zu stellen.</summary>
    internal static class SafeStart
    {
        private static string Marker => Path.Combine(LocalState.Folder, "Absturz.txt");
        private static bool _asked;
        public static void Crashed() { try { File.AppendAllText(Marker, "x"); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } }
        /// <summary>Läuft seit einer Weile gut: vergessen.</summary>
        public static void Well() { try { if (File.Exists(Marker)) File.Delete(Marker); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } }

        public static void Check(Settings s)
        {
            if (_asked) return;
            _asked = true;
            bool wanted = Environment.GetCommandLineArgs().Any(a => a.Equals("--safe", StringComparison.OrdinalIgnoreCase));
            try { wanted |= File.Exists(Marker) && new FileInfo(Marker).Length >= 2; } catch (IOException) { }
            if (!wanted || !MessageForm.Ask(null, "GirAncora", L.T("SafeStartQuestion"))) return;
            var fresh = new Settings();
            s.Design = fresh.Design; s.Shape = fresh.Shape; s.IconPack = fresh.IconPack; s.LiveBack = fresh.LiveBack; s.BackgroundImage = s.HubImage = null; s.IconSize = fresh.IconSize; s.InnerRadius = fresh.InnerRadius; s.Splash = s.StartSound = s.Orbit = s.Swing = false; s.Animations = false;
            Well();
        }
    }

    // ---------------------------------------------------------------------- Eigenes Symbol

    /// <summary>Baukasten: Zeichen, Farben und Form ergeben ein Symbol, das als PNG bei den eigenen Symbolen liegt.</summary>
    internal sealed class IconMakerForm : Form
    {
        private readonly TextBox _text = new TextBox { Width = 120, MaxLength = 6, Text = "⚓" };
        private readonly ComboBox _shape = new ComboBox { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Button _one = new Button { Width = 60, Height = 28, Tag = "farbe" }, _two = new Button { Width = 60, Height = 28, Tag = "farbe" }, _ink = new Button { Width = 60, Height = 28, Tag = "farbe" };
        private readonly Canvas _view;
        public string Result { get; private set; }

        public IconMakerForm(string name)
        {
            Dialogs.Setup(this, L.T("IconMaker"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(2);
            if (!string.IsNullOrWhiteSpace(name)) _text.Text = StringInfo.GetNextTextElement(name.Trim()).ToUpper(L.Culture);
            _one.BackColor = Color.FromArgb(0x3A, 0x7B, 0xD5); _two.BackColor = Color.FromArgb(0x1B, 0x3F, 0x8B); _ink.BackColor = Color.White;
            _shape.Items.AddRange(new object[] { L.T("IconRound"), L.T("ShapeCircle"), L.T("ShapeSquare"), L.T("ShapeHoneycomb"), L.T("IconBare") }); _shape.SelectedIndex = 0;
            _view = new Canvas(128, 128, L.T("IconMaker"), (g, size) => Draw(g, Math.Min(size.Width, size.Height)));
            t.Controls.Add(_view, 0, 0); t.SetColumnSpan(_view, 2);
            void Add(string caption, Control c) { t.Controls.Add(Dialogs.Caption(caption)); t.Controls.Add(c); }
            var colors = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty }; colors.Controls.Add(_one); colors.Controls.Add(_two);
            Add(L.T("IconSign"), _text); Add(L.T("IconForm"), _shape); Add(L.T("IconColors"), colors); Add(L.T("IconInk"), _ink);
            foreach (Button b in new[] { _one, _two, _ink }) b.Click += (s, e) => { using (var d = new ColorDialog { Color = b.BackColor, FullOpen = true }) if (d.ShowDialog(this) == DialogResult.OK) { b.BackColor = d.Color; _view.Invalidate(); } };
            _text.TextChanged += (s, e) => _view.Invalidate(); _shape.SelectedIndexChanged += (s, e) => _view.Invalidate();
            Controls.Add(t); Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this); ResumeLayout(true);
        }

        private void Draw(Graphics g, float s)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            var box = new RectangleF(s * .04f, s * .04f, s * .92f, s * .92f);
            using (var path = new GraphicsPath()) using (var fill = new LinearGradientBrush(new RectangleF(0, 0, s, s), _one.BackColor, _two.BackColor, 60f))
            {
                float d = s * .42f;
                switch (_shape.SelectedIndex)
                {
                    case 0: path.AddArc(box.X, box.Y, d, d, 180, 90); path.AddArc(box.Right - d, box.Y, d, d, 270, 90); path.AddArc(box.Right - d, box.Bottom - d, d, d, 0, 90); path.AddArc(box.X, box.Bottom - d, d, d, 90, 90); path.CloseFigure(); break;
                    case 1: path.AddEllipse(box); break;
                    case 2: path.AddRectangle(box); break;
                    case 3: path.AddPolygon(Enumerable.Range(0, 6).Select(i => new PointF(s / 2 + (float)Math.Cos((i * 60 - 90) * Math.PI / 180) * s * .48f, s / 2 + (float)Math.Sin((i * 60 - 90) * Math.PI / 180) * s * .48f)).ToArray()); break;
                }
                if (path.PointCount > 0) g.FillPath(fill, path);
            }
            string text = _text.Text.Trim();
            if (text.Length == 0) return;
            int signs = new StringInfo(text).LengthInTextElements;
            float size = s * (_shape.SelectedIndex == 4 ? .78f : signs == 1 ? .56f : signs == 2 ? .42f : .28f);
            using (var font = new Font("Segoe UI Emoji", size, FontStyle.Bold, GraphicsUnit.Pixel)) using (var ink = new SolidBrush(_ink.BackColor)) using (var f = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                g.DrawString(text, font, ink, new RectangleF(0, 0, s, s * 1.02f), f);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            try
            {
                Directory.CreateDirectory(ConfigStore.IconsDir);
                string file = Path.Combine(ConfigStore.IconsDir, "Eigen-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".png");
                using (var b = new Bitmap(256, 256, PixelFormat.Format32bppArgb)) { using (Graphics g = Graphics.FromImage(b)) Draw(g, 256); b.Save(file, ImageFormat.Png); }
                Result = file;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ExternalException) { Dialogs.Error(this, ex.Message); e.Cancel = true; }
        }
    }
}
