using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Kleine Werkzeuge, die sich wie Systemaktionen ins Dock legen lassen.</summary>
    internal static class Helpers
    {
        public const string Timer = "Timer", Notes = "Notes", Picker = "ColorPicker", Ruler = "Ruler", Weather = "Weather", Calendar = "Calendar", Tasks = "Tasks", Drives = GirAncora.Drives.Ring, ServerView = ServersForm.Action;
        public static readonly string[] All = new[] { Timer, Notes, Picker, Ruler, Weather, Calendar, Tasks, Drives, ServerView, SysLoad.Action, Batteries.Action, WorldClock.Action, Quiet.Action, Pomodoro.Action, WindowSwap.Action, ScreenDimmer.Action, Brightness.Action, Shelf.Action, DownloadList.Action, Printers.Default, Countdown.Empty, MostUsed.Action, Projects.Action, Bookmarks.Action }.Concat(Gadgets.All.Select(g => g.Action)).ToArray();
        public static bool Has(string action) { return Array.IndexOf(All, action) >= 0 || Printers.Is(action) || Countdown.Is(action); }

        /// <summary>Gesetzt von TrayApp; Fenster dürfen nur dort entstehen.</summary>
        public static System.Threading.SynchronizationContext Ui;
        public static event Action<string> Copied;
        /// <summary>Konfiguration speichern, nachdem ein Helfer Einstellungen geändert hat.</summary>
        public static Action SaveConfig = () => { };
        /// <summary>Setzt ein Fenster neben das Dock statt dahinter.</summary>
        public static Action<Form> Place = f => { };

        /// <summary>Hinweis im Dock, das gerade zu sehen ist; ohne Dock als Meldung.</summary>
        public static Action<string, double> Say = (text, seconds) => { };

        public static void Open(string action)
        {
            Ui?.Post(_ =>
            {
                if (Gadgets.Of(action)?.Open is Action open) { open(); return; }
                if (Gadgets.Of(action)?.Take is Action<string[]> take) { DeskTools.Ask(take); return; }
                switch (action)
                {
                    case Timer: AlarmForm.Open(); break;
                    case Notes: NoteStore.Toggle(); break;
                    case Picker: ColorPickerForm.Pick(text => Copied?.Invoke(text)); break;
                    case Ruler: RulerForm.Toggle(); break;
                    case Weather: WeatherForm.Open(); break;
                    case Calendar: CalendarForm.Open(); break;
                    case Tasks: TaskForm.Open(); break;
                    case ServerView: ServersForm.Open(); break;
                    case SysLoad.Action: LoadForm.Open(); break;
                    case Batteries.Action: BatteriesForm.Open(); break;
                    case WorldClock.Action: WorldClockForm.Open(); break;
                    case Quiet.Action: Quiet.Toggle(); break;
                    case Pomodoro.Action: PomodoroForm.Open(); break;
                    case WindowSwap.Action: WindowSwap.Start(); break;
                    case ScreenDimmer.Action: ScreenDimmer.Toggle(); break;
                    case Brightness.Action: BrightnessForm.Open(); break;
                }
            }, null);
        }
    }

    // ---------------------------------------------------------------------- Timer und Wecker

    public class Alarm
    {
        /// <summary>Nächster Termin, UTC.</summary>
        [XmlAttribute] public DateTime Due { get; set; }
        [XmlAttribute] public string Text { get; set; } = "";
        /// <summary>Wecker, der jeden Tag klingelt.</summary>
        [XmlAttribute] public bool Daily { get; set; }
        /// <summary>Wecker mit Uhrzeit statt Timer mit Dauer.</summary>
        [XmlAttribute] public bool Clock { get; set; }

        /// <summary>Derselbe Zeitpunkt am nächsten Tag nach Ortszeit, auch über die Zeitumstellung hinweg.</summary>
        internal static DateTime Next(DateTime local, DateTime nowLocal)
        {
            DateTime at = nowLocal.Date + local.TimeOfDay;
            if (at <= nowLocal) at = at.AddDays(1);
            TimeZoneInfo zone = TimeZoneInfo.Local;
            while (zone.IsInvalidTime(at)) at = at.AddMinutes(30);
            return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(at, DateTimeKind.Unspecified), zone);
        }
    }

    /// <summary>Klingelt, auch wenn das Dock ausgeblendet ist. Termine überstehen einen Neustart.</summary>
    internal static class Alarms
    {
        private static readonly System.Windows.Forms.Timer Clock = new System.Windows.Forms.Timer { Interval = 500 };
        private static List<Alarm> List => LocalState.Current.Alarms;
        public static event Action Tick;

        public static void Start()
        {
            Clock.Tick += (s, e) => Check();
            Clock.Enabled = List.Count > 0;
        }

        public static void Add(Alarm alarm) { List.Add(alarm); Save(); }
        public static void Remove(Alarm alarm) { List.Remove(alarm); Save(); }
        public static IEnumerable<Alarm> Sorted() { return List.OrderBy(a => a.Due); }
        private static void Save() { LocalState.Current.Save(); Clock.Enabled = List.Count > 0; Tick?.Invoke(); }

        /// <summary>Restzeit des nächsten Timers für das Symbol im Dock; null = keiner.</summary>
        public static string Remaining()
        {
            Alarm next = Sorted().FirstOrDefault();
            if (next == null) return null;
            if (next.Clock) return next.Due.ToLocalTime().ToString("t");
            return Format(next.Due - DateTime.UtcNow);
        }

        public static string Format(TimeSpan left)
        {
            int s = Math.Max(0, (int)Math.Ceiling(left.TotalSeconds));
            return s >= 3600 ? string.Format("{0}:{1:00}:{2:00}", s / 3600, s / 60 % 60, s % 60) : string.Format("{0}:{1:00}", s / 60, s % 60);
        }

        private static void Check()
        {
            DateTime now = DateTime.UtcNow;
            foreach (Alarm a in List.Where(a => a.Due <= now).ToList())
            {
                bool late = now - a.Due > TimeSpan.FromHours(12); // PC war lange aus: nicht mehr klingeln
                if (a.Daily) a.Due = Alarm.Next(a.Due.ToLocalTime(), DateTime.Now); else List.Remove(a);
                Save();
                if (!late) RingForm.Ring(a);
            }
            Tick?.Invoke();
        }
    }

    internal sealed class AlarmForm : Form
    {
        private static AlarmForm _open;
        private readonly TextBox _text = new TextBox { Width = 330 };
        private readonly NumericUpDown _hours = Number(23), _minutes = Number(59), _seconds = Number(59);
        private readonly NumericUpDown _atHour = Number(23), _atMinute = Number(59);
        private readonly CheckBox _daily = new Toggle { Text = L.T("AlarmDaily"), AutoSize = true, Margin = new Padding(10, 5, 3, 3) };
        private readonly ListView _list = new ListView { Width = 430, Height = 130, View = View.Details, FullRowSelect = true, MultiSelect = false, HeaderStyle = ColumnHeaderStyle.None, HideSelection = false };

        public static void Open()
        {
            if (_open == null) { _open = new AlarmForm(); _open.Show(); }
            _open.Activate();
        }

        private static NumericUpDown Number(int max) { return new NumericUpDown { Maximum = max, Width = 48 }; }

        private AlarmForm()
        {
            Dialogs.Setup(this, L.T("HelperTimer"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(Line(Dialogs.Caption(L.T("AlarmText")), _text));
            var quick = Line();
            foreach (int m in new[] { 1, 5, 10, 15, 30, 60 })
            {
                var b = new Button { Text = L.T("AlarmMinutes", m), AutoSize = true, MinimumSize = new Size(64, 28), Margin = new Padding(3, 3, 3, 3) };
                b.Click += (s, e) => StartTimer(TimeSpan.FromMinutes(m));
                quick.Controls.Add(b);
            }
            t.Controls.Add(quick);
            _minutes.Value = 25;
            t.Controls.Add(Line(Dialogs.Caption(L.T("AlarmTimer")), _hours, Small(":"), _minutes, Small(":"), _seconds, Go(() => StartTimer(new TimeSpan((int)_hours.Value, (int)_minutes.Value, (int)_seconds.Value)))));
            _atHour.Value = 7;
            t.Controls.Add(Line(Dialogs.Caption(L.T("AlarmClock")), _atHour, Small(":"), _atMinute, _daily, Go(() => { Alarms.Add(new Alarm { Clock = true, Daily = _daily.Checked, Text = _text.Text.Trim(), Due = Alarm.Next(DateTime.Today.AddHours((int)_atHour.Value).AddMinutes((int)_atMinute.Value), DateTime.Now) }); Fill(); })));
            _list.Columns.Add("", 150); _list.Columns.Add("", 250);
            t.Controls.Add(_list);
            var remove = new Button { Text = L.T("Remove"), AutoSize = true, MinimumSize = new Size(110, 28) };
            remove.Click += (s, e) => { if (_list.SelectedItems.Count == 1) { Alarms.Remove((Alarm)_list.SelectedItems[0].Tag); Fill(); } };
            var close = new Button { Text = L.T("Close"), AutoSize = true, MinimumSize = new Size(110, 28) };
            close.Click += (s, e) => Close();
            t.Controls.Add(Line(remove, close));
            Controls.Add(t);
            CancelButton = close;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            Fill();
            Alarms.Tick += Fill;
            Load += (s, e) => Helpers.Place(this);
            FormClosed += (s, e) => { Alarms.Tick -= Fill; _open = null; Dispose(); };
        }

        private static Label Small(string text) { return new Label { Text = text, AutoSize = true, Margin = new Padding(0, 6, 0, 0) }; }
        private static Button Go(Action click) { var b = new Button { Text = L.T("AlarmStart"), AutoSize = true, MinimumSize = new Size(80, 27), Margin = new Padding(12, 1, 3, 3) }; b.Click += (s, e) => click(); return b; }
        private static FlowLayoutPanel Line(params Control[] controls) { var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 3, 0, 3) }; row.Controls.AddRange(controls); return row; }

        private void StartTimer(TimeSpan length)
        {
            if (length < TimeSpan.FromSeconds(1)) return;
            Alarms.Add(new Alarm { Due = DateTime.UtcNow + length, Text = _text.Text.Trim() });
            Fill();
        }

        private void Fill()
        {
            List<Alarm> alarms = Alarms.Sorted().ToList();
            if (_list.Items.Count != alarms.Count || alarms.Where((a, i) => _list.Items[i].Tag != a).Any())
            {
                _list.BeginUpdate();
                _list.Items.Clear();
                foreach (Alarm a in alarms) _list.Items.Add(new ListViewItem(new[] { "", a.Text }) { Tag = a });
                _list.EndUpdate();
            }
            for (int i = 0; i < alarms.Count; i++)
            {
                string text = alarms[i].Clock ? alarms[i].Due.ToLocalTime().ToString(alarms[i].Daily ? "t" : "g") + (alarms[i].Daily ? ", " + L.T("AlarmDaily") : "") : Alarms.Format(alarms[i].Due - DateTime.UtcNow);
                if (_list.Items[i].Text != text) _list.Items[i].Text = text;
            }
        }
    }

    /// <summary>Klingelt, bis man es ausschaltet, höchstens zwei Minuten.</summary>
    internal sealed class RingForm : Form
    {
        private readonly System.Windows.Forms.Timer _sound = new System.Windows.Forms.Timer { Interval = 2500 };
        private int _rings;

        /// <summary>Nimmt keinem Programm die Tastatur weg; versehentliches Tippen soll nichts abschalten.</summary>
        protected override bool ShowWithoutActivation => true;

        public static void Ring(Alarm alarm) { new RingForm(alarm).Show(); }

        private RingForm(Alarm alarm)
        {
            Dialogs.Setup(this, alarm.Clock ? L.T("AlarmClock") : L.T("AlarmTimer"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = alarm.Clock ? DateTime.Now.ToString("t") : L.T("AlarmDone"), AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 18, FontStyle.Bold), Margin = new Padding(3, 6, 3, 6) });
            if (alarm.Text.Length > 0) t.Controls.Add(new Label { Text = alarm.Text, AutoSize = true, MaximumSize = new Size(380, 0), Margin = new Padding(3, 0, 3, 10) });
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            var stop = new Button { Text = L.T("AlarmStop"), AutoSize = true, MinimumSize = new Size(120, 34) };
            var snooze = new Button { Text = L.T("AlarmSnooze"), AutoSize = true, MinimumSize = new Size(150, 34) };
            stop.Click += (s, e) => Close();
            snooze.Click += (s, e) => { Alarms.Add(new Alarm { Due = DateTime.UtcNow.AddMinutes(5), Text = alarm.Text }); Close(); };
            row.Controls.Add(stop); row.Controls.Add(snooze);
            t.Controls.Add(row);
            Controls.Add(t);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            _sound.Tick += (s, e) => Sound();
            Load += (s, e) => Helpers.Place(this);
            Shown += (s, e) => { Native.KeepOnTop(Handle); Sound(); _sound.Start(); };
            FormClosed += (s, e) => { _sound.Dispose(); Dispose(); };
        }

        private void Sound()
        {
            if (++_rings > 48) { _sound.Stop(); return; }
            if (Quiet.Active) return; // zeigt sich, bleibt aber still
            if (Sounds.On) Sounds.Play(Sounds.Kind.Timer, Features.Settings().Design); else Native.PlaySoundFile(@"Media\Windows Notify Calendar.wav");
        }
    }

    // ---------------------------------------------------------------------- Notizzettel

    internal sealed class NoteForm : Form
    {
        private static readonly int[] Colors = { 0xFFF2A8, 0xFFD3E0, 0xCDE9FF, 0xD3F2C8, 0xE6D9FF, 0xEDEDED };
        private readonly Note _note;
        public Note Note => _note;
        private readonly TextBox _text = new TextBox { Multiline = true, BorderStyle = BorderStyle.None, Dock = DockStyle.Fill, AcceptsReturn = true, ScrollBars = ScrollBars.None, MaxLength = 200000 };
        private readonly Panel _head = new Panel { Dock = DockStyle.Top, Height = 30, Cursor = Cursors.SizeAll };
        private bool _ready;
        /// <summary>Vom Abgleich gebrachte Zettel nehmen niemandem beim Tippen den Fokus.</summary>
        protected override bool ShowWithoutActivation => _quiet;
        private readonly bool _quiet;
        private readonly bool _fresh; // neu und nicht neben einem anderen Zettel: neben das Dock

        public NoteForm(Note note, bool fresh = false, bool quiet = false)
        {
            _quiet = quiet;
            _fresh = fresh;
            _note = note;
            SuspendLayout();
            Text = L.T("HelperNotes");
            Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 10.5f);
            Icon = TrayApp.AppIcon;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96, 96);
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false; TopMost = true;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(260, 220);
            Padding = new Padding(1);
            _text.Text = note.Text.Replace("\n", Environment.NewLine); // gespeichert wird nur mit \n
            _text.ReadOnly = note.ReadOnly;
            _body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 4, 10, 14) };
            _body.Controls.Add(_text); _body.Controls.Add(_ink);
            _ink.Data = note.Ink; _ink.Visible = note.InkOpen;
            _ink.Changed += () => { _note.Ink = _ink.Data; NoteStore.SaveSoon(); };
            _body.Resize += (s, e) => PlaceInk();
            Controls.Add(_body); Controls.Add(_head);
            _head.Controls.Add(HeadButton("●", L.T("NoteColor"), DockStyle.Left, () => { _note.Color = (_note.Color + 1) % Colors.Length; Paint2(); NoteStore.SaveSoon(); }));
            _head.Controls.Add(HeadButton("+", L.T("NoteNew"), DockStyle.Left, () => NoteStore.Add(_note)));
            _head.Controls.Add(HeadButton("✎", L.T("NoteDraw"), DockStyle.Left, ToggleInk));
            _head.Controls.Add(HeadButton("☑", L.T("NoteCheck"), DockStyle.Left, ToggleCheck));
            _text.MouseClick += (s, e) => Tick(e.Location); _text.KeyDown += Typing;
            _body.Controls.Add(_picture); _picture.Paint += PaintPicture; ShowPicture();
            _head.Controls.Add(_place = HeadButton("", L.T("NotePlace"), DockStyle.Right, () => PlaceMenu().Show(_place, new Point(0, _place.Height))));
            _head.Controls.Add(HeadButton("✕", L.T("NoteDelete"), DockStyle.Right, Delete));
            ShowPlace();
            Paint2();
            ResumeLayout(true);
            _text.TextChanged += (s, e) => { string now = Note.Lines(_text.Text); if (_note.Text == now) return; _note.Text = now; NoteStore.SaveSoon(); };
            _head.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { _head.Capture = false; Native.SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero); } };
        }

        private readonly Panel _body;
        private readonly InkPad _ink = new InkPad { Dock = DockStyle.Bottom, Height = 10 };

        /// <summary>Die Zeichenfläche liegt unter dem Text und nimmt gut die Hälfte des Zettels ein.</summary>
        private void PlaceInk() { if (_ink.Visible || _note.InkOpen) _ink.Height = Math.Max(LogicalToDeviceUnits(40), (int)((_body.ClientSize.Height - _body.Padding.Vertical) * (_text.TextLength == 0 ? 0.75 : 0.58))); }

        private void ToggleInk()
        {
            _note.InkOpen = !_note.InkOpen;
            if (_note.InkOpen && Height < LogicalToDeviceUnits(240)) Height = LogicalToDeviceUnits(240);
            _ink.Visible = _note.InkOpen;
            PlaceInk();
            NoteStore.SaveSoon();
        }

        // Checkliste: Zeilen beginnen mit einem Kästchen; ein Klick darauf hakt ab. Als Text bleibt sie überall lesbar.
        private void ToggleCheck()
        {
            if (_text.ReadOnly) return;
            string[] lines = _text.Lines;
            int from = _text.GetLineFromCharIndex(_text.SelectionStart), to = _text.GetLineFromCharIndex(_text.SelectionStart + _text.SelectionLength), at = _text.SelectionStart;
            if (_text.SelectionLength == 0 && lines.Length > 0 && !lines.Any(IsCheck)) { from = 0; to = lines.Length - 1; } // beim ersten Mal der ganze Zettel
            // Umbrochene Zeilen zählen in der Anzeige mehrfach: über die Zeichen zurückrechnen
            int Logical(int index) { return _text.Text.Substring(0, Math.Min(index, _text.TextLength)).Count(c => c == '\n'); }
            if (_text.SelectionLength > 0 || lines.Any(IsCheck)) { from = Logical(at); to = Logical(at + _text.SelectionLength); }
            if (lines.Length == 0) lines = new[] { "" };
            to = Math.Min(to, lines.Length - 1);
            bool off = lines.Skip(from).Take(to - from + 1).All(IsCheck);
            for (int i = from; i <= to; i++) lines[i] = off ? lines[i].Substring(2) : IsCheck(lines[i]) ? lines[i] : "☐ " + lines[i];
            _text.Text = string.Join(Environment.NewLine, lines);
            _text.SelectionStart = Math.Min(_text.TextLength, at + (off ? 0 : 2)); _text.Focus();
        }
        private static bool IsCheck(string line) { return line.StartsWith("☐ ", StringComparison.Ordinal) || line.StartsWith("☑ ", StringComparison.Ordinal); }

        private void Tick(Point p)
        {
            int i = _text.GetCharIndexFromPosition(p);
            if (_text.ReadOnly || i < 0 || i >= _text.TextLength || i > 0 && _text.Text[i - 1] != '\n' || _text.Text[i] != '☐' && _text.Text[i] != '☑') return;
            if (Math.Abs(p.X - _text.GetPositionFromCharIndex(i).X) > _text.Font.Height * 1.4f) return;
            _text.Text = _text.Text.Substring(0, i) + (_text.Text[i] == '☐' ? '☑' : '☐') + _text.Text.Substring(i + 1);
            _text.SelectionStart = Math.Min(_text.TextLength, i + 2);
        }

        private void Typing(object sender, KeyEventArgs e)
        {
            try { if (e.KeyCode == Keys.V && e.Control && !_text.ReadOnly && Clipboard.ContainsImage() && !Clipboard.ContainsText()) { e.SuppressKeyPress = true; TakePicture(Clipboard.GetImage); return; } }
            catch (System.Runtime.InteropServices.ExternalException) { return; } // Zwischenablage gerade belegt
            if (e.KeyCode != Keys.Return || e.Modifiers != Keys.None || _text.ReadOnly) return;
            int start = _text.SelectionStart == 0 ? 0 : _text.Text.LastIndexOf('\n', _text.SelectionStart - 1) + 1;
            string line = _text.Text.Substring(start, _text.SelectionStart - start);
            if (!IsCheck(line)) return;
            e.SuppressKeyPress = true;
            if (line.Length == 2) { _text.Select(start, 2); _text.SelectedText = ""; } // leere Zeile beendet die Liste
            else _text.SelectedText = Environment.NewLine + "☐ ";
        }

        private readonly Panel _picture = new Panel { Dock = DockStyle.Bottom, Visible = false };
        private Image _shown;
        private static string PictureFolder => System.IO.Path.Combine(LocalState.Folder, "Zettelbilder");

        private void TakePicture(Func<Image> source)
        {
            try
            {
                using (Image i = source())
                {
                    if (i == null) return;
                    float k = Math.Min(1, 1600f / Math.Max(i.Width, i.Height));
                    Forget(_note);
                    System.IO.Directory.CreateDirectory(PictureFolder);
                    string name = Guid.NewGuid().ToString("N") + ".png";
                    using (var small = new Bitmap(i, Math.Max(1, (int)(i.Width * k)), Math.Max(1, (int)(i.Height * k)))) small.Save(System.IO.Path.Combine(PictureFolder, name), ImageFormat.Png);
                    _note.Picture = name;
                }
                if (Height < LogicalToDeviceUnits(260)) Height = LogicalToDeviceUnits(260);
                ShowPicture(); NoteStore.SaveSoon();
            }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is OutOfMemoryException || ex is System.Runtime.InteropServices.ExternalException) { Dialogs.Error(this, ex.Message); }
        }

        private void ShowPicture()
        {
            _shown?.Dispose(); _shown = null;
            // nur Dateinamen, die GirAncora selbst vergeben hat
            if (_note.Picture != null && System.Text.RegularExpressions.Regex.IsMatch(_note.Picture, "^[0-9a-f]{32}\\.png$"))
                try { _shown = Image.FromStream(new System.IO.MemoryStream(System.IO.File.ReadAllBytes(System.IO.Path.Combine(PictureFolder, _note.Picture)))); }
                catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException || ex is ArgumentException) { }
            _picture.Visible = _shown != null;
            _picture.Height = LogicalToDeviceUnits(120);
            _picture.Invalidate();
        }
        private void PaintPicture(object sender, PaintEventArgs e)
        {
            if (_shown == null) return;
            float k = Math.Min((float)_picture.Width / _shown.Width, (float)_picture.Height / _shown.Height);
            e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(_shown, (_picture.Width - _shown.Width * k) / 2, (_picture.Height - _shown.Height * k) / 2, _shown.Width * k, _shown.Height * k);
        }
        /// <summary>Löscht das Bild eines Zettels.</summary>
        internal static void Forget(Note n)
        {
            if (n.Picture == null) return;
            string name = n.Picture; n.Picture = null;
            if (!System.Text.RegularExpressions.Regex.IsMatch(name, "^[0-9a-f]{32}\\.png$")) return;
            try { System.IO.File.Delete(System.IO.Path.Combine(PictureFolder, name)); } catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException) { }
        }

        private readonly ToolTip _tips = new ToolTip();
        private readonly Label _place;

        /// <summary>Zeigt, wo der Zettel liegt, und warnt, wenn der Abgleich nicht klappt.</summary>
        public void ShowPlace()
        {
            string problem = NoteStore.Problem(_note.Place);
            _place.Text = problem != null ? "⚠" : _note.Place == NotePlace.Cloud ? "☁" : _note.Place == NotePlace.Shared ? "⇄" : "⋯";
            string where = _note.Place == NotePlace.Cloud ? L.T("NoteCloud") : _note.Place == NotePlace.Shared ? L.T("NoteShared") : L.T("NoteLocal");
            _place.AccessibleName = L.T("NotePlace") + ": " + where + (problem == null ? "" : ". " + problem);
            _tips.SetToolTip(_place, _place.AccessibleName);
        }

        /// <summary>Nach einem Abgleich: Text und Farbe übernehmen, die Schreibmarke bleibt stehen.</summary>
        public void Reload()
        {
            if (Note.Lines(_text.Text) != _note.Text)
            {
                int at = _text.SelectionStart;
                _text.Text = _note.Text.Replace("\n", Environment.NewLine);
                _text.SelectionStart = Math.Min(at, _text.TextLength);
            }
            _text.ReadOnly = _note.ReadOnly;
            Paint2(); ShowPlace();
        }

        private ContextMenuStrip PlaceMenu()
        {
            var m = new ContextMenuStrip();
            ThemedControls.Style(m);
            string problem = NoteStore.Problem(_note.Place);
            if (problem != null) { m.Items.Add("⚠ " + problem).Enabled = false; m.Items.Add(new ToolStripSeparator()); }
            void Place(string text, NotePlace place, Func<bool> ready = null)
            {
                var item = new ToolStripMenuItem(text) { Checked = _note.Place == place, Enabled = place == NotePlace.Local || NoteStore.Shares };
                item.Click += (s, e) => { if (ready != null && !ready()) return; if (!IsDisposed) NoteStore.Move(_note, place); };
                m.Items.Add(item);
            }
            Place(L.T("NoteLocal"), NotePlace.Local);
            Place(L.T("NoteShared"), NotePlace.Shared);
            Place(NoteStore.Connected ? L.T("NoteCloud") : L.T("NoteCloud") + "…", NotePlace.Cloud, () => NoteStore.Connected || NoteCloudForm.Connect(this));
            if (NoteStore.Connected && NoteStore.Shares)
            {
                m.Items.Add(new ToolStripSeparator());
                m.Items.Add(L.T("NoteCloudChange"), null, (s, e) => NoteCloudForm.Connect(this));
                m.Items.Add(L.T("NoteCloudDetach"), null, (s, e) => { if (MessageForm.Ask(this, L.T("HelperNotes"), L.T("NoteCloudDetachQuestion"))) NoteStore.Disconnect(); });
            }
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(L.T("NotePicture"), null, (s, e) => { using (var d = new OpenFileDialog { Filter = "PNG, JPG, BMP, GIF|*.png;*.jpg;*.jpeg;*.bmp;*.gif" }) if (d.ShowDialog(this) == DialogResult.OK) TakePicture(() => Image.FromFile(d.FileName)); });
            if (_note.Picture != null) m.Items.Add(L.T("NotePictureDrop"), null, (s, e) => { Forget(_note); ShowPicture(); NoteStore.SaveSoon(); });
            string program = _note.Program ?? AppWindows.All().Select(w => { Native.GetWindowThreadProcessId(w.Handle, out int id); return System.IO.Path.GetFileName(AppWindows.ProcessPath(id)); }).FirstOrDefault(p => !string.IsNullOrEmpty(p));
            if (program != null) m.Items.Add(new ToolStripMenuItem(L.T("NoteProgram", System.IO.Path.GetFileNameWithoutExtension(program)), null, (s, e) => { _note.Program = _note.Program == null ? program : null; NoteStore.SaveSoon(); }) { Checked = _note.Program != null });
            if (!_ink.Empty) { m.Items.Add(new ToolStripSeparator()); m.Items.Add(L.T("NoteInkClear"), null, (s, e) => _ink.Clear()); }
            m.Closed += (s, e) => { if (IsHandleCreated) BeginInvoke(new Action(m.Dispose)); };
            return m;
        }

        /// <summary>Beschriftung statt Schaltfläche: Im Dunkelmodus malt Windows Schaltflächen immer dunkel, der Zettel bleibt aber hell.</summary>
        private Label HeadButton(string text, string tip, DockStyle side, Action click)
        {
            var b = new Label { Text = text, Dock = side, Width = 32, AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand, AccessibleName = tip, AccessibleRole = AccessibleRole.PushButton, UseMnemonic = false, ForeColor = Color.FromArgb(0x20, 0x20, 0x20) };
            b.Click += (s, e) => click();
            b.MouseEnter += (s, e) => b.BackColor = Contrast.Mix(_head.BackColor, Color.Black, 0.14f);
            b.MouseLeave += (s, e) => b.BackColor = _head.BackColor;
            _tips.SetToolTip(b, tip);
            return b;
        }

        private void Paint2()
        {
            Color c = Palette.Rgb(Colors[Math.Max(0, Math.Min(Colors.Length - 1, _note.Color))]);
            BackColor = Contrast.Mix(c, Color.Black, 0.25f);
            _head.BackColor = Contrast.Mix(c, Color.Black, 0.08f);
            foreach (Control x in Controls) if (x != _head) x.BackColor = c;
            foreach (Label b in _head.Controls.OfType<Label>()) b.BackColor = _head.BackColor;
            _text.BackColor = _ink.BackColor = c;
            _text.ForeColor = _ink.ForeColor = _head.ForeColor = Color.FromArgb(0x20, 0x20, 0x20);
        }

        private void Delete()
        {
            if ((_text.Text.Trim().Length > 0 || !_ink.Empty || _note.Picture != null) && !MessageForm.Ask(this, L.T("HelperNotes"), _note.Place == NotePlace.Local ? L.T("NoteDeleteQuestion") : L.T("NoteDeleteEverywhere"))) return;
            NoteStore.Delete(_note);
            Close();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            var size = _note.Width > 0 ? new Size(Math.Max(140, _note.Width), Math.Max(100, _note.Height)) : Size;
            var r = new Rectangle(new Point(_note.X, _note.Y), size);
            // Monitor nicht mehr da: auf den Hauptmonitor holen
            Rectangle work = Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(new Rectangle(r.X, r.Y, r.Width, 30))) ? Screen.FromRectangle(r).WorkingArea : Screen.PrimaryScreen.WorkingArea;
            r.X = Math.Max(work.Left, Math.Min(work.Right - r.Width, r.X)); r.Y = Math.Max(work.Top, Math.Min(work.Bottom - r.Height, r.Y));
            Bounds = r;
            if (_note.Width == 0 && _fresh) Helpers.Place(this);
            _ready = true;
            Remember();
            _text.Select(_text.TextLength, 0);
        }

        protected override void OnMove(EventArgs e) { base.OnMove(e); Remember(); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Remember(); }
        private void Remember()
        {
            if (!_ready || WindowState != FormWindowState.Normal) return;
            _note.X = Left; _note.Y = Top; _note.Width = Width; _note.Height = Height;
            NoteStore.SaveSoon();
        }

        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= Native.WS_EX_TOOLWINDOW; p.ClassStyle |= 0x20000; return p; } } // Schatten

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // Griff liegt über dem Textfeld und reicht das Ziehen an Windows weiter.
            var grip = new Label { Text = "◢", AutoSize = false, Size = new Size(LogicalToDeviceUnits(16), LogicalToDeviceUnits(16)), TextAlign = ContentAlignment.BottomRight, Cursor = Cursors.SizeNWSE, Anchor = AnchorStyles.Right | AnchorStyles.Bottom, BackColor = _text.BackColor, ForeColor = Color.FromArgb(120, 120, 120), Font = new Font(Font.FontFamily, 7) };
            grip.Location = new Point(ClientSize.Width - grip.Width - 1, ClientSize.Height - grip.Height - 1);
            grip.MouseDown += (s, a) => { if (a.Button == MouseButtons.Left) { grip.Capture = false; Native.SendMessage(Handle, 0xA1, new IntPtr(17), IntPtr.Zero); } };
            Controls.Add(grip);
            grip.BringToFront();
            MinimumSize = new Size(LogicalToDeviceUnits(150), LogicalToDeviceUnits(100));
            _text.BackColorChanged += (s, a) => grip.BackColor = _text.BackColor;
        }

        protected override void OnFormClosed(FormClosedEventArgs e) { base.OnFormClosed(e); _tips.Dispose(); _shown?.Dispose(); }
    }

    // ---------------------------------------------------------------------- Farbpipette

    /// <summary>Eingefrorenes Bild aller Monitore mit Lupe; Klick kopiert die Farbe.</summary>
    internal sealed class ColorPickerForm : Form
    {
        private readonly Bitmap _screen;
        private readonly Action<string> _done;
        private Point _at;
        private static bool _busy;

        /// <summary>closed läuft auch nach Abbruch.</summary>
        public static void Pick(Action<string> done, Action closed = null)
        {
            if (_busy) return;
            _busy = true;
            ColorPickerForm form;
            try { form = new ColorPickerForm(done); }
            catch (System.ComponentModel.Win32Exception) { _busy = false; closed?.Invoke(); return; } // gesperrter Bildschirm: nichts aufzunehmen
            if (closed != null) form.FormClosed += (s, e) => closed();
            form.Show();
        }

        private ColorPickerForm(Action<string> done)
        {
            _done = done;
            Rectangle all = SystemInformation.VirtualScreen;
            _screen = new Bitmap(all.Width, all.Height, PixelFormat.Format32bppRgb);
            using (Graphics g = Graphics.FromImage(_screen)) g.CopyFromScreen(all.Location, Point.Empty, all.Size);
            Text = L.T("HelperPicker");
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            Bounds = all;
            DoubleBuffered = true; KeyPreview = true; Cursor = Cursors.Cross;
            _at = new Point(Cursor.Position.X - all.X, Cursor.Position.Y - all.Y);
            FormClosed += (s, e) => { _busy = false; _screen.Dispose(); Dispose(); };
            Shown += (s, e) => { Bounds = all; Native.ForceForeground(Handle); };
        }

        private Color ColorAt(Point p) { return _screen.GetPixel(Math.Max(0, Math.Min(_screen.Width - 1, p.X)), Math.Max(0, Math.Min(_screen.Height - 1, p.Y))); }
        private static string Hex(Color c) { return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }
        private static string Rgb(Color c) { return "rgb(" + c.R + ", " + c.G + ", " + c.B + ")"; }

        private float Unit => Native.ScaleAt(PointToScreen(_at));
        private Rectangle Loupe()
        {
            float u = Unit;
            int w = (int)(170 * u), h = (int)(224 * u), gap = (int)(24 * u);
            Rectangle work = Screen.FromPoint(PointToScreen(_at)).Bounds;
            work.Offset(-Left, -Top);
            int x = _at.X + gap + w > work.Right ? _at.X - gap - w : _at.X + gap, y = _at.Y + gap + h > work.Bottom ? _at.Y - gap - h : _at.Y + gap;
            return new Rectangle(x, y, w, h);
        }

        private Rectangle _old;
        private void MoveTo(Point p)
        {
            _at = new Point(Math.Max(0, Math.Min(Width - 1, p.X)), Math.Max(0, Math.Min(Height - 1, p.Y)));
            Invalidate(_old);
            _old = Rectangle.Inflate(Loupe(), 4, 4);
            Invalidate(_old);
        }

        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (e.Location != _at) MoveTo(e.Location); }
        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.DrawImage(_screen, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);
            Rectangle box = Loupe();
            _old = Rectangle.Inflate(box, 4, 4);
            float u = Unit;
            Palette p = ThemedControls.Current;
            using (var back = new SolidBrush(p.Back)) g.FillRectangle(back, box);
            const int n = 17;
            int cell = box.Width / n, side = cell * n, left = box.X + (box.Width - side) / 2, top = box.Y + (box.Width - side) / 2;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var from = new Point(_at.X + x - n / 2, _at.Y + y - n / 2);
                    bool outside = from.X < 0 || from.Y < 0 || from.X >= _screen.Width || from.Y >= _screen.Height;
                    using (var b = new SolidBrush(outside ? p.Back : ColorAt(from))) g.FillRectangle(b, left + x * cell, top + y * cell, cell, cell);
                }
            Color c = ColorAt(_at);
            var mid = new Rectangle(left + n / 2 * cell, top + n / 2 * cell, cell, cell);
            g.DrawRectangle(Pens.Black, Rectangle.Inflate(mid, 2, 2)); g.DrawRectangle(Pens.White, Rectangle.Inflate(mid, 1, 1));
            int pad = (int)(8 * u), sw = (int)(34 * u), y0 = box.Y + box.Width + (int)(8 * u);
            using (var b = new SolidBrush(c)) g.FillRectangle(b, box.X + pad, y0, sw, sw);
            using (var pen = new Pen(p.Text)) { g.DrawRectangle(pen, box.X + pad, y0, sw, sw); g.DrawRectangle(pen, box); }
            using (var bold = new Font("Segoe UI", 13 * u, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var small = new Font("Segoe UI", 11 * u, GraphicsUnit.Pixel))
            using (var text = new SolidBrush(p.Text))
            {
                g.DrawString(Hex(c), bold, text, box.X + pad * 2 + sw, y0 - u);
                g.DrawString(Rgb(c), small, text, box.X + pad * 2 + sw, y0 + 17 * u);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) Take(); else Close();
        }

        private void Take()
        {
            string text = (ModifierKeys & Keys.Shift) != 0 ? Rgb(ColorAt(_at)) : Hex(ColorAt(_at));
            try { Clipboard.SetText(text); }
            catch (System.Runtime.InteropServices.ExternalException) { return; } // gerade von einem anderen Programm belegt
            Close();
            _done(text);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            Size step = e.KeyCode == Keys.Left ? new Size(-1, 0) : e.KeyCode == Keys.Right ? new Size(1, 0) : e.KeyCode == Keys.Up ? new Size(0, -1) : e.KeyCode == Keys.Down ? new Size(0, 1) : Size.Empty;
            if (e.KeyCode == Keys.Escape) Close();
            else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) Take();
            else if (step != Size.Empty) { MoveTo(_at + step); Cursor.Position = PointToScreen(_at); }
        }
    }

    // ---------------------------------------------------------------------- Bildschirmlineal

    /// <summary>Lineal in echten Bildschirmpixeln: ziehen verschiebt, die Enden ändern die Länge, Leertaste dreht.</summary>
    internal sealed class RulerForm : Form
    {
        private static RulerForm _open;
        private bool _vertical;
        private int _mouse = -1;

        public static void Toggle()
        {
            if (_open != null) { _open.Close(); return; }
            _open = new RulerForm();
            _open.Show(); _open.Activate();
        }

        private RulerForm()
        {
            Text = L.T("HelperRuler");
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true; ResizeRedraw = true; Opacity = 0.9; Cursor = Cursors.SizeAll;
            Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
            Size = new Size(Math.Min(800, work.Width - 40), Thickness);
            Location = new Point(work.Left + (work.Width - Width) / 2, work.Top + work.Height / 4);
            var menu = new ContextMenuStrip();
            ThemedControls.Style(menu);
            menu.Items.Add(L.T("RulerTurn"), null, (s, e) => Turn());
            menu.Items.Add(L.T("Close"), null, (s, e) => Close());
            ContextMenuStrip = menu;
            FormClosed += (s, e) => { _open = null; menu.Dispose(); Dispose(); };
        }

        private int Thickness => (int)(58 * Native.ScaleAt(Cursor.Position));
        private int Length => _vertical ? Height : Width;

        private void Turn()
        {
            _vertical = !_vertical;
            Rectangle work = Screen.FromControl(this).WorkingArea;
            Size = _vertical ? new Size(Height, Math.Min(Width, work.Height)) : new Size(Math.Min(Height, work.Width), Width);
            Location = new Point(Math.Max(work.Left, Math.Min(work.Right - Width, Left)), Math.Max(work.Top, Math.Min(work.Bottom - Height, Top)));
            _mouse = -1;
            Invalidate();
        }

        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= Native.WS_EX_TOOLWINDOW; return p; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Palette p = ThemedControls.Current;
            float u = (_vertical ? Width : Height) / 58f;
            g.Clear(p.Control);
            if (_vertical) { g.TranslateTransform(Width, 0); g.RotateTransform(90); } // Skala läuft nach unten
            int length = Length, thick = _vertical ? Width : Height;
            using (var pen = new Pen(p.Text))
            using (var accent = new Pen(p.Accent, Math.Max(1, u)))
            using (var font = new Font("Segoe UI", 10.5f * u, GraphicsUnit.Pixel))
            using (var bold = new Font("Segoe UI", 13 * u, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var text = new SolidBrush(p.Text))
            using (var plate = new SolidBrush(p.Control))
            {
                for (int x = 0; x < length; x += 2)
                {
                    float tick = x % 100 == 0 ? 18 : x % 50 == 0 ? 14 : x % 10 == 0 ? 9 : 4;
                    g.DrawLine(pen, x, 0, x, tick * u);
                    if (x % 100 == 0 && x > 0) g.DrawString(x.ToString(), font, text, x + u, 11 * u);
                }
                g.DrawRectangle(pen, 0, 0, length - 1, thick - 1);
                string label = _mouse >= 0 ? _mouse + " px  ·  " + length + " px" : length + " px";
                SizeF s = g.MeasureString(label, bold);
                g.DrawString(label, bold, text, (length - s.Width) / 2, thick - s.Height - 3 * u);
                if (_mouse >= 0) g.DrawLine(accent, _mouse, 0, _mouse, thick);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int at = _vertical ? e.Y : e.X; if (at != _mouse) { _mouse = at; Invalidate(); } }
        protected override void OnMouseDoubleClick(MouseEventArgs e) { base.OnMouseDoubleClick(e); Turn(); }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != 0x84) return; // WM_NCHITTEST
            Point p = PointToClient(new Point(unchecked((short)(long)m.LParam), unchecked((short)((long)m.LParam >> 16))));
            int at = _vertical ? p.Y : p.X, grip = 10;
            if (at < grip) m.Result = new IntPtr(_vertical ? 12 : 10);
            else if (at >= Length - grip) m.Result = new IntPtr(_vertical ? 15 : 11);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Clicks == 1) { Capture = false; Native.SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero); }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            int step = (key & Keys.Shift) != 0 ? 10 : 1;
            bool size = (key & Keys.Control) != 0;
            switch (key & Keys.KeyCode)
            {
                case Keys.Escape: Close(); return true;
                case Keys.Space: Turn(); return true;
                case Keys.Left: if (size) Resize2(-step); else Left -= step; return true;
                case Keys.Right: if (size) Resize2(step); else Left += step; return true;
                case Keys.Up: if (size) Resize2(-step); else Top -= step; return true;
                case Keys.Down: if (size) Resize2(step); else Top += step; return true;
            }
            return base.ProcessCmdKey(ref msg, key);
        }

        private void Resize2(int by) { int to = Math.Max(60, Length + by); if (_vertical) Height = to; else Width = to; }
    }
}
