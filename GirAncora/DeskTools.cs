using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Am Schreibtisch: Hinweis-Verlauf, Besprechungen, Fensterplätze und Helfer, auf die man Dateien zieht.</summary>
    internal static class DeskTools
    {
        public const string Notices = "NoticeLog", Meeting = "Meeting", Snap = "SnapZones", FilePath = "CopyPath", Sum = "Checksum", Mail = "MailFiles", Pdf = "PdfTool";
        internal static readonly Gadget[] Gadgets =
        {
            new Gadget { Action = Notices, Feature = Features.Desk, Name = () => L.T("NoticeLog"), Rgb = 0xB5761C, Group = 0, Open = () => MiniForm.Open<NoticeForm>(), Live = () => NoticeLog.Live,
                Draw = (g, pen, brush) => { g.DrawBezier(pen, -20, 14, -12, 6, -18, -26, 0, -26); g.DrawBezier(pen, 0, -26, 18, -26, 12, 6, 20, 14); g.DrawLine(pen, -22, 14, 22, 14); g.DrawArc(pen, -7, 12, 14, 14, 10, 160); } },
            new Gadget { Action = Meeting, Feature = Features.Desk, Name = () => L.T("Meeting"), Rgb = 0x3E6A9E, Group = 0, Open = () => MiniForm.Open<MeetingForm>(), Live = () => Meetings.Live,
                Draw = (g, pen, brush) => { g.DrawEllipse(pen, -8, -26, 16, 16); g.DrawArc(pen, -14, -4, 28, 30, 180, 180); g.DrawEllipse(pen, -28, -16, 11, 11); g.DrawEllipse(pen, 17, -16, 11, 11); g.DrawLine(pen, -28, 14, 28, 14); } },
            new Gadget { Action = Snap, Feature = Features.Layouts, Name = () => L.T("SnapZones"), Rgb = 0x3A7CA5, Group = 2, Ring = SnapZones.Read, Empty = () => L.T("RunningEmpty"),
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -28, -22, 56, 44); g.DrawLine(pen, -9, -22, -9, 22); g.DrawLine(pen, -9, 0, 28, 0); g.FillRectangle(brush, -24, -18, 11, 36); } },
            new Gadget { Action = FilePath, Feature = Features.FileTools, Name = () => L.T("CopyPath"), Rgb = 0x5D6B7A, Group = 1, Take = files => { if (ToolBox.Copy(string.Join("\r\n", files)) is string) Helpers.Say(L.T("Copied"), 2); },
                Draw = (g, pen, brush) => { g.DrawLine(pen, -6, 24, 8, -24); g.DrawLine(pen, -26, 24, -12, -24); g.FillEllipse(brush, 16, 16, 9, 9); } },
            new Gadget { Action = Sum, Feature = Features.FileTools, Name = () => L.T("Checksum"), Rgb = 0x3F6F62, Group = 1, Take = Checksums.Show,
                Draw = (g, pen, brush) => { g.DrawLine(pen, -8, -26, -14, 26); g.DrawLine(pen, 14, -26, 8, 26); g.DrawLine(pen, -24, -10, 24, -10); g.DrawLine(pen, -26, 10, 22, 10); } },
            new Gadget { Action = Mail, Feature = Features.FileTools, Name = () => L.T("MailFiles"), Rgb = 0x2F6DB5, Group = 1, Take = MailSender.Send,
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -28, -14, 48, 34); g.DrawLines(pen, new[] { P(-28, -14), P(-4, 6), P(20, -14) }); g.DrawLine(pen, 22, -28, 22, -10); g.DrawLine(pen, 13, -19, 31, -19); } },
            new Gadget { Action = Pdf, Feature = Features.FileTools, Name = () => L.T("PdfTool"), Rgb = 0xB23B3B, Group = 1, Take = files => { PdfForm f = MiniForm.Open<PdfForm>(); f.Add(files); }, Open = () => MiniForm.Open<PdfForm>(),
                Draw = (g, pen, brush) => { g.DrawLines(pen, new[] { P(-22, -28), P(2, -28), P(12, -18), P(12, 14), P(-22, 14), P(-22, -28) }); g.DrawLines(pen, new[] { P(-10, 26), P(24, 26), P(24, -8) }); g.DrawLine(pen, -13, -8, 3, -8); g.DrawLine(pen, -13, 2, 3, 2); } }
        };

        /// <summary>Ohne abgelegte Dateien: danach fragen.</summary>
        public static void Ask(Action<string[]> take) { using (var d = new OpenFileDialog { Multiselect = true }) if (d.ShowDialog() == DialogResult.OK) take(d.FileNames); }
    }

    // ---------------------------------------------------------------------- Hinweise

    internal static class NoticeLog
    {
        internal sealed class Entry { public DateTime At; public string Title, Text; public Action Click; public bool Seen; }
        public static readonly List<Entry> All = new List<Entry>();
        public static string Live { get { int n = All.Count(e => !e.Seen); return n == 0 ? null : L.T("NoticeNew", n); } }
        private static Action<string, string, Action> _balloon;

        /// <summary>Hängt sich vor die Meldung von Windows: merken und auf Wunsch im Stil des Docks zeigen.</summary>
        public static void Start()
        {
            _balloon = Quiet.Tell;
            Quiet.Tell = (title, text, click) =>
            {
                All.Insert(0, new Entry { At = DateTime.Now, Title = title, Text = text, Click = click }); if (All.Count > 60) All.RemoveAt(60);
                if (Features.Settings().OwnNotices) ToastForm.Show(title, text, click); else _balloon(title, text, click);
            };
        }
    }

    /// <summary>Hinweis im Stil des Docks unten rechts; mehrere stapeln sich.</summary>
    internal sealed class ToastForm : Form
    {
        private static readonly List<ToastForm> Open = new List<ToastForm>();
        private readonly Timer _tick = new Timer { Interval = 250 };
        private int _left = 48; // Viertelsekunden
        protected override bool ShowWithoutActivation => true;

        public static void Show(string title, string text, Action click) { if (Open.Count > 3) Open[0].Close(); new ToastForm(title, text, click).Show(); }

        private ToastForm(string title, string text, Action click)
        {
            Dialogs.Setup(this, title.Length > 60 ? title.Substring(0, 59) + "…" : title);
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.MinimumSize = new Size(320, 0);
            t.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(380, 0), Text = text, UseMnemonic = false, Margin = new Padding(3, 4, 3, 8) });
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            void Put(string name, Action act) { var b = new Button { Text = name, AutoSize = true, MinimumSize = new Size(90, 28) }; b.Click += (s, e) => { Close(); act?.Invoke(); }; row.Controls.Add(b); }
            if (click != null) Put(L.T("Open"), click);
            Put(L.T("NoticeLater"), () => Later(title, text, click));
            Put(L.T("Close"), null);
            t.Controls.Add(row); Controls.Add(t);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink; ThemedControls.Apply(this); ResumeLayout(true);
            Load += (s, e) => { Rectangle a = Screen.PrimaryScreen.WorkingArea; Location = new Point(a.Right - Width - 12, Math.Max(a.Top, a.Bottom - Height - 12 - Open.Where(o => o != this).Sum(o => o.Height + 8))); };
            Shown += (s, e) => Native.KeepOnTop(Handle);
            _tick.Tick += (s, e) => { if (!Bounds.Contains(Cursor.Position) && --_left <= 0) Close(); };
            _tick.Start(); Open.Add(this);
            FormClosed += (s, e) => { Open.Remove(this); _tick.Dispose(); };
        }

        internal static void Later(string title, string text, Action click)
        {
            var again = new Timer { Interval = 15 * 60000 };
            again.Tick += (s, e) => { again.Dispose(); Quiet.Notice(title, text, click); };
            again.Start();
            Helpers.Say(L.T("NoticeAgain"), 2);
        }
    }

    internal sealed class NoticeForm : MiniForm
    {
        public NoticeForm() : base(L.T("NoticeLog"))
        {
            var list = new ListView { Width = 480, Height = 260, View = View.Details, FullRowSelect = true, MultiSelect = false, HeaderStyle = ColumnHeaderStyle.None, HideSelection = false, AccessibleName = L.T("NoticeLog") };
            list.Columns.Add("", 60); list.Columns.Add("", 390);
            foreach (NoticeLog.Entry e in NoticeLog.All) { list.Items.Add(new ListViewItem(new[] { e.At.ToString("t"), (e.Seen ? "" : "● ") + e.Title + (e.Text.Length > 0 ? ": " + e.Text.Replace("\n", " ") : "") }) { Tag = e, ToolTipText = e.Text }); e.Seen = true; }
            list.ShowItemToolTips = true;
            NoticeLog.Entry Chosen() { return list.SelectedItems.Count == 0 ? null : (NoticeLog.Entry)list.SelectedItems[0].Tag; }
            void Act() { NoticeLog.Entry e = Chosen(); if (e?.Click != null) { Close(); e.Click(); } }
            list.DoubleClick += (s, e) => Act();
            T.Controls.Add(list);
            T.Controls.Add(Row(Btn(L.T("Open"), Act), Btn(L.T("NoticeLater"), () => { if (Chosen() is NoticeLog.Entry e) ToastForm.Later(e.Title, e.Text, e.Click); }), Btn(L.T("ScreenTimeClear"), () => { NoticeLog.All.Clear(); list.Items.Clear(); })));
            Toggle own = null;
            own = Check(L.T("OwnNotices"), Features.Settings().OwnNotices, () => { Features.Settings().OwnNotices = own.Checked; Helpers.SaveConfig(); });
            T.Controls.Add(own); T.Controls.Add(Hint(L.T("NoticeHint"), 480));
            Finish();
        }
    }

    // ---------------------------------------------------------------------- Besprechungen

    internal static class Meetings
    {
        private static readonly HashSet<string> Prepared = new HashSet<string>();
        private static bool _hid;
        public static string Live { get { CalendarEvent e = Agenda.Next(); return e == null ? null : L.T("MeetingIn", Math.Max(0, (int)(e.Start - DateTime.Now).TotalMinutes)); } }

        /// <summary>Alle 30 Sekunden: fünf Minuten vorher Layout anwenden, währenddessen auf Wunsch aufräumen, dichte Folge melden.</summary>
        public static void Check(Action<WindowLayout> apply)
        {
            if (!Features.On(Features.Desk) || !Agenda.On && !_hid) return;
            DateTime now = DateTime.Now;
            CalendarEvent soon = Agenda.Next();
            if (soon != null && (soon.Start - now).TotalMinutes is > 0 and <= 5 && Prepared.Add(soon.Key + soon.Start))
            {
                if (ToolBox.Read("Meeting.Layout") is string id && Layouts.Active.Find(l => l.Id == id) is WindowLayout layout) apply(layout);
                CalendarEvent next = Agenda.Upcoming().Where(e => !e.AllDay && e.Start >= soon.End && (e.Start - soon.End).TotalMinutes < 10).OrderBy(e => e.Start).FirstOrDefault();
                if (next != null && ToolBox.Flag("Meeting.Gap")) Quiet.Notice(L.T("MeetingTight"), L.T("MeetingTightText", soon.End.ToString("t"), next.Start.ToString("t"), next.Title));
            }
            if (!ToolBox.Flag("Meeting.Hide")) return;
            // Agenda.On ist während des Vorführmodus aus, deshalb direkt in den Terminen nachsehen
            bool busy = Agenda.Events.Any(e => !e.AllDay && e.Join != null && e.Start <= now && e.End > now);
            if (busy && !Presenting.On && !_hid) { _hid = true; Presenting.Toggle(); }
            else if (!busy && _hid) { _hid = false; if (Presenting.On) Presenting.Toggle(); }
        }
    }

    internal sealed class MeetingForm : MiniForm
    {
        public MeetingForm() : base(L.T("Meeting"))
        {
            CalendarEvent e = Agenda.Upcoming().FirstOrDefault(x => !x.AllDay && x.End > DateTime.Now);
            if (e == null) T.Controls.Add(Hint(L.T("MeetingNone")));
            else
            {
                T.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(380, 0), UseMnemonic = false, Text = e.Title, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 13, FontStyle.Bold), Margin = new Padding(3, 4, 3, 2) });
                T.Controls.Add(Hint(Agenda.When(e) + (e.Location.Length > 0 ? "\r\n" + e.Location : "")));
                var row = Row(Btn(L.T("MeetingNote"), () => { NoteStore.Add(null, e.Title + "\n" + e.Start.ToString("g", L.Culture) + "\n\n"); Close(); }));
                if (e.Join != null) row.Controls.Add(Btn(L.T("CalendarJoin"), () => { Agenda.Join(e); Close(); }));
                T.Controls.Add(row);
            }
            T.Controls.Add(Dialogs.Heading(L.T("MeetingAuto")));
            List<WindowLayout> layouts = Layouts.Active.ToList();
            ComboBox layout = Combo(260, 1 + layouts.FindIndex(l => l.Id == ToolBox.Read("Meeting.Layout")), layouts.Select(l => l.Name).Prepend(L.T("MeetingNoLayout")).ToArray());
            layout.SelectedIndexChanged += (s, a) => ToolBox.Write("Meeting.Layout", layout.SelectedIndex <= 0 ? null : layouts[layout.SelectedIndex - 1].Id);
            T.Controls.Add(Row(Dialogs.Caption(L.T("MeetingLayout")), layout));
            Toggle Flag(string text, string key) { Toggle t = null; t = Check(text, ToolBox.Flag(key), () => ToolBox.Write(key, t.Checked ? "1" : null)); return t; }
            T.Controls.Add(Flag(L.T("MeetingHide"), "Meeting.Hide")); T.Controls.Add(Flag(L.T("MeetingGap"), "Meeting.Gap"));
            Finish();
        }
    }

    // ---------------------------------------------------------------------- Fensterplätze

    /// <summary>Schickt das zuletzt benutzte Fenster auf einen Teil seines Monitors, ordnet alle und holt den Stand davor zurück.</summary>
    internal static class SnapZones
    {
        [DllImport("user32.dll")] private static extern bool GetWindowPlacement(IntPtr window, ref PLACEMENT p);
        [DllImport("user32.dll")] private static extern bool SetWindowPlacement(IntPtr window, ref PLACEMENT p);
        [StructLayout(LayoutKind.Sequential)] private struct PLACEMENT { public int Length, Flags, Show; public Point Min, Max; public Native.RECT Normal; }
        private static List<(IntPtr Window, PLACEMENT Place)> _before;

        /// <summary>Stand aller Fenster merken; auch vor jedem Layout.</summary>
        public static void Keep()
        {
            _before = AppWindows.All().Select(w => { var p = new PLACEMENT { Length = Marshal.SizeOf<PLACEMENT>() }; GetWindowPlacement(w.Handle, ref p); return (w.Handle, p); }).ToList();
        }
        private static void Back()
        {
            List<(IntPtr Window, PLACEMENT Place)> old = _before; if (old == null) return;
            Keep(); // ein zweiter Klick holt den neuen Stand wieder
            foreach ((IntPtr window, PLACEMENT place) in Enumerable.Reverse(old)) { PLACEMENT p = place; SetWindowPlacement(window, ref p); }
        }

        public static List<DockItem> Read()
        {
            List<AppWindow> all = AppWindows.All();
            if (all.Count == 0) return new List<DockItem>();
            DockItem Zone(string name, float x, float y, float w, float h) { return Entry(name, DeskTools.Snap, _ => { Helpers.Ui.Post(s => { Keep(); if (AppWindows.All().FirstOrDefault() is AppWindow front) Put(front.Handle, x, y, w, h); }, null); return null; }); }
            DockItem Do(string name, string glyph, Action act) { return Entry(name, glyph, _ => { Helpers.Ui.Post(s => act(), null); return null; }); }
            var list = new List<DockItem>
            {
                Zone(L.T("ZoneLeft"), 0, 0, .5f, 1), Zone(L.T("ZoneRight"), .5f, 0, .5f, 1),
                Zone(L.T("ZoneThird1"), 0, 0, 1 / 3f, 1), Zone(L.T("ZoneThird2"), 1 / 3f, 0, 1 / 3f, 1), Zone(L.T("ZoneThird3"), 2 / 3f, 0, 1 / 3f, 1),
                Zone(L.T("ZoneMiddle"), .2f, .05f, .6f, .9f), Zone(L.T("ZoneTop"), 0, 0, 1, .5f), Zone(L.T("ZoneBottom"), 0, .5f, 1, .5f),
                Do(L.T("ZoneTile"), Helpers.ServerView, () => Arrange(false)), Do(L.T("ZoneStack"), DesktopTools.Glass, () => Arrange(true))
            };
            if (_before != null) list.Add(Do(L.T("ZoneBack"), RingTools.Closed, Back));
            return list;
        }

        private static void Put(IntPtr window, float x, float y, float w, float h)
        {
            Rectangle a = Screen.FromHandle(window).WorkingArea;
            if (Native.IsZoomed(window) || Native.IsIconic(window)) Native.ShowWindow(window, 9);
            // Windows 10 und 11 geben Fenstern einen unsichtbaren Rand; ohne Ausgleich blieben Lücken.
            int l = 0, t = 0, r = 0, b = 0;
            if (Native.GetWindowRect(window, out Native.RECT outer) && Native.DwmGetWindowAttribute(window, 9, out Native.RECT seen, 16) == 0) { l = seen.Left - outer.Left; t = seen.Top - outer.Top; r = outer.Right - seen.Right; b = outer.Bottom - seen.Bottom; }
            int x0 = a.X + (int)Math.Round(a.Width * x), y0 = a.Y + (int)Math.Round(a.Height * y), x1 = a.X + (int)Math.Round(a.Width * (x + w)), y1 = a.Y + (int)Math.Round(a.Height * (y + h));
            Native.SetWindowPos(window, IntPtr.Zero, x0 - l, y0 - t, x1 - x0 + l + r, y1 - y0 + t + b, 0x14);
        }

        private static void Arrange(bool stack)
        {
            Keep();
            string here = Screen.FromPoint(Cursor.Position).DeviceName;
            List<IntPtr> all = AppWindows.All().Select(w => w.Handle).Where(w => !Native.IsIconic(w) && Screen.FromHandle(w).DeviceName == here).Take(12).ToList();
            if (all.Count == 0) return;
            if (stack) { for (int i = 0; i < all.Count; i++) { float o = .035f * i; Put(all[all.Count - 1 - i], .04f + o, .04f + o, .6f, .62f); } return; }
            Rectangle a = Screen.FromPoint(Cursor.Position).WorkingArea;
            int columns = Math.Clamp((int)Math.Ceiling(Math.Sqrt(all.Count * (double)a.Width / a.Height / 1.4)), 1, all.Count), n = 0;
            for (int c = 0; c < columns; c++)
            {
                int rows = (all.Count - n + columns - c - 1) / (columns - c);
                for (int r = 0; r < rows; r++) Put(all[n++], c / (float)columns, r / (float)rows, 1f / columns, 1f / rows);
            }
        }
    }

    // ---------------------------------------------------------------------- Dateien

    internal static class Checksums
    {
        public static void Show(string[] files)
        {
            if (!files.Any(File.Exists)) return; // nur Ordner
            Helpers.Say("…", 30);
            Task.Run(() =>
            {
                var lines = new List<string>();
                foreach (string f in files.Where(File.Exists).Take(50))
                    try { using (FileStream s = File.OpenRead(f)) lines.Add(System.Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant() + "  " + Path.GetFileName(f)); }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { lines.Add(Path.GetFileName(f) + ": " + ex.Message); }
                Helpers.Ui.Post(_ => { if (lines.Count == 0) return; ToolBox.Copy(string.Join("\r\n", lines)); Helpers.Say(L.T("ChecksumDone"), 3); MiniForm.Open<ChecksumForm>().Fill(lines); }, null);
            });
        }
    }

    internal sealed class ChecksumForm : MiniForm
    {
        private readonly TextBox _text = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, Width = 520, Height = 130, Font = new Font(FontFamily.GenericMonospace, 9f), AccessibleName = "SHA-256" }, _other = new TextBox { Width = 520, PlaceholderText = L.T("ChecksumCompare") };
        private readonly Label _same = new Label { AutoSize = true, Margin = new Padding(3, 6, 3, 3) };
        public ChecksumForm() : base("SHA-256")
        {
            _other.TextChanged += (s, e) => { string wanted = Regex.Replace(_other.Text, @"[\s:-]", "").ToLowerInvariant(); _same.Text = wanted.Length == 0 ? "" : wanted.Length == 64 && _text.Text.Contains(wanted) ? "✓ " + L.T("ChecksumSame") : "✕ " + L.T("ChecksumDifferent"); };
            T.Controls.Add(_text); T.Controls.Add(_other); T.Controls.Add(_same); Finish();
        }
        public void Fill(List<string> lines) { _text.Text = string.Join("\r\n", lines); _other.Text = ""; }
    }

    /// <summary>Neue Mail mit Anhängen über die Mail-Schnittstelle von Windows; klappt das nicht, liegen die Dateien in der Zwischenablage.</summary>
    internal static class MailSender
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] private struct FileDesc { public int Reserved, Flags, Position; public string Path, Name; public IntPtr Type; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] private struct Message { public int Reserved; public string Subject, Text, Type, Date, Thread; public int Flags; public IntPtr From; public int ToCount; public IntPtr To; public int FileCount; public IntPtr Files; }
        [DllImport("mapi32.dll", CharSet = CharSet.Unicode)] private static extern int MAPISendMailW(IntPtr session, IntPtr window, ref Message message, int flags, int reserved);

        public static void Send(string[] files)
        {
            files = files.Where(File.Exists).ToArray();
            if (files.Length == 0) return;
            var thread = new System.Threading.Thread(() =>
            {
                int size = Marshal.SizeOf<FileDesc>(), result = -1;
                IntPtr list = Marshal.AllocHGlobal(size * files.Length);
                try
                {
                    for (int i = 0; i < files.Length; i++) Marshal.StructureToPtr(new FileDesc { Position = -1, Path = files[i], Name = Path.GetFileName(files[i]) }, list + i * size, false);
                    var m = new Message { Subject = files.Length == 1 ? Path.GetFileName(files[0]) : "", FileCount = files.Length, Files = list };
                    result = MAPISendMailW(IntPtr.Zero, IntPtr.Zero, ref m, 0x9, 0); // Dialog, bei Bedarf Anmeldung
                    for (int i = 0; i < files.Length; i++) Marshal.DestroyStructure<FileDesc>(list + i * size);
                }
                catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException) { }
                finally { Marshal.FreeHGlobal(list); }
                if (result == 0 || result == 1) return; // gesendet oder vom Benutzer abgebrochen
                Helpers.Ui.Post(_ => { try { Clipboard.SetData(DataFormats.FileDrop, files); } catch (ExternalException) { return; } ToolBox.Start("mailto:"); Helpers.Say(L.T("MailFilesPaste"), 8); }, null);
            }) { IsBackground = true };
            thread.SetApartmentState(System.Threading.ApartmentState.STA);
            thread.Start();
        }
    }

    // ---------------------------------------------------------------------- PDF

    internal sealed class PdfForm : MiniForm
    {
        private readonly ListBox _list = new ListBox { Width = 420, Height = 160, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle, AllowDrop = true, AccessibleName = "PDF" };
        private readonly TextBox _pages = new TextBox { Width = 160, PlaceholderText = "1-3, 7" };
        private readonly List<string> _files = new List<string>();

        public PdfForm() : base(L.T("PdfTool"))
        {
            _list.DragEnter += (s, e) => e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            _list.DragDrop += (s, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] f) Add(f); };
            T.Controls.Add(Hint(L.T("PdfHint"), 420)); T.Controls.Add(_list);
            void Move(int by) { int i = _list.SelectedIndex, to = i + by; if (i < 0 || to < 0 || to >= _files.Count) return; (_files[i], _files[to]) = (_files[to], _files[i]); Fill(to); }
            Button Small(string text, Action act) { Button b = Btn(text, act); b.MinimumSize = new Size(40, 30); return b; }
            T.Controls.Add(Row(Btn(L.T("ShoppingAdd"), () => { using (var d = new OpenFileDialog { Multiselect = true, Filter = "PDF|*.pdf" }) if (d.ShowDialog(this) == DialogResult.OK) Add(d.FileNames); }), Small("↑", () => Move(-1)), Small("↓", () => Move(1)), Small("✕", () => { if (_list.SelectedIndex >= 0) { _files.RemoveAt(_list.SelectedIndex); Fill(0); } })));
            T.Controls.Add(Btn(L.T("PdfMerge"), () => Save(files => PdfTool.Merge(files), _files)));
            T.Controls.Add(Row(Dialogs.Caption(L.T("PdfPages")), _pages, Btn(L.T("PdfTake"), () => { if (_files.Count > 0) Save(files => PdfTool.Take(files[0], Numbers(_pages.Text)), new List<string> { _files[Math.Max(0, _list.SelectedIndex)] }); })));
            Finish();
        }

        public void Add(string[] files) { _files.AddRange(files.Where(f => Path.GetExtension(f).Equals(".pdf", StringComparison.OrdinalIgnoreCase) && File.Exists(f))); Fill(_files.Count - 1); }
        private void Fill(int select) { _list.Items.Clear(); _list.Items.AddRange(_files.Select(f => (object)Path.GetFileName(f)).ToArray()); if (_files.Count > 0) _list.SelectedIndex = Math.Clamp(select, 0, _files.Count - 1); }

        /// <summary>"1-3, 7" in Seitennummern, auch rückwärts "3-1".</summary>
        internal static List<int> Numbers(string text)
        {
            var list = new List<int>();
            foreach (Match m in Regex.Matches(text, @"(\d{1,5})(?:\s*-\s*(\d{1,5}))?"))
            {
                int a = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), b = m.Groups[2].Success ? int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) : a;
                for (int i = a; a <= b ? i <= b : i >= b; i += a <= b ? 1 : -1) { list.Add(i); if (list.Count > 20000) return list; }
            }
            return list;
        }

        private async void Save(Func<List<byte[]>, byte[]> make, List<string> from)
        {
            if (from.Count == 0) return;
            using (var d = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = Path.GetFileNameWithoutExtension(from[0]) + "-2.pdf" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string to = d.FileName, failed = null; var files = from.ToList();
                Enabled = false;
                await Task.Run(() =>
                {
                    try { File.WriteAllBytes(to, make(files.Select(File.ReadAllBytes).ToList())); }
                    catch (NotSupportedException) { failed = L.T("PdfLocked"); }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { failed = ex.Message; }
                    catch (Exception ex) when (ex is FormatException || ex is InvalidDataException || ex is ArgumentException || ex is OverflowException || ex is NullReferenceException || ex is InvalidOperationException || ex is KeyNotFoundException || ex is OutOfMemoryException) { failed = L.T("PdfBroken"); } // beschädigte Datei
                });
                if (IsDisposed) return;
                Enabled = true;
                if (failed != null) Dialogs.Error(this, failed); else Launcher.ShowInExplorer(to);
            }
        }
    }
}
