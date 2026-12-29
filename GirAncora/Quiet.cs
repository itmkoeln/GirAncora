using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>
    /// Nicht stören: von Hand für eine Zeit, nach Zeitplan, während eines Termins oder zusammen mit Windows. Hinweise werden gesammelt und
    /// danach einmal gezeigt; Zahlen und Blinken am Dock ruhen. Selbst gestellte Timer zeigen sich weiter, aber lautlos.
    /// </summary>
    internal static class Quiet
    {
        public const string Action = "Quiet";
        private static readonly List<(string Title, string Text, Action Click)> Missed = new List<(string, string, Action)>();
        private static bool _was, _windows;
        /// <summary>Titel, Text, Klick. Gesetzt von TrayApp.</summary>
        public static Action<string, string, Action> Tell = (a, b, c) => { };
        public static event Action Changed;

        private static Settings S => Features.Settings();
        public static bool Offered => Features.On(Features.Focus);

        public static DateTime? Until
        {
            get => LocalState.Current.QuietUntil is DateTime t && t > DateTime.UtcNow ? t : (DateTime?)null;
            private set { LocalState.Current.QuietUntil = value; LocalState.Current.Save(); Check(); }
        }

        public static bool Active => Offered && (Until != null || Reason() != null || Pomodoro.Quiets);

        /// <summary>Warum es ohne Zutun still ist; null = gar nicht.</summary>
        public static string Reason()
        {
            Settings s = S;
            if (LocalState.Current.QuietSkip is DateTime skip && skip > DateTime.UtcNow) return null; // von Hand aufgehoben
            if (s.QuietSchedule && InPeriod(s.QuietTime, s.QuietDays, DateTime.Now)) return L.T("QuietBySchedule");
            if (s.QuietInEvents && Agenda.On && Agenda.Events.Any(e => !e.AllDay && e.Start <= DateTime.Now && e.End > DateTime.Now)) return L.T("QuietByEvent");
            if (AutoRules.QuietBy is string rule) return L.T("QuietByRule", rule);
            if (s.QuietWithWindows && _windows) return L.T("QuietByWindows");
            return null;
        }

        /// <summary>Über Mitternacht zählt der Tag, an dem es beginnt. days: Bit 0 = Sonntag.</summary>
        internal static bool InPeriod(string period, int days, DateTime now)
        {
            if (!DockRule.TryPeriod(period, out TimeSpan from, out TimeSpan to) || from == to) return false;
            bool Day(DateTime d) => (days & 1 << (int)d.DayOfWeek) != 0;
            TimeSpan t = now.TimeOfDay;
            return from < to ? Day(now) && t >= from && t < to : Day(now) && t >= from || Day(now.AddDays(-1)) && t < to;
        }

        public static void For(TimeSpan time) { LocalState.Current.QuietSkip = null; Until = DateTime.UtcNow + time; }

        public static void Off()
        {
            // Was der Zeitplan oder ein Termin eingeschaltet hat, bleibt höchstens einen halben Tag aufgehoben.
            if (Reason() != null) LocalState.Current.QuietSkip = DateTime.UtcNow.AddHours(12);
            Until = null;
        }

        /// <summary>Alle paar Sekunden: Hat sich etwas geändert? Danach kommt der gesammelte Hinweis.</summary>
        public static void Check()
        {
            _windows = S.QuietWithWindows && WindowsQuiet();
            if (LocalState.Current.QuietSkip != null)
            {
                // Sobald der Grund einmal weg ist, gilt die Automatik wieder
                DateTime? skip = LocalState.Current.QuietSkip;
                LocalState.Current.QuietSkip = null;
                if (Reason() != null && skip > DateTime.UtcNow) LocalState.Current.QuietSkip = skip; else LocalState.Current.Save();
            }
            bool now = Active;
            if (now == _was) return;
            _was = now;
            Changed?.Invoke();
            if (now || Missed.Count == 0) return;
            List<(string Title, string Text, Action Click)> all = Missed.ToList();
            Missed.Clear();
            if (all.Count == 1) Tell(all[0].Title, all[0].Text, all[0].Click);
            else Tell(L.T("QuietMissed", all.Count), string.Join("\n", all.Take(5).Select(m => "• " + m.Title)) + (all.Count > 5 ? "\n…" : ""), all[all.Count - 1].Click);
        }

        /// <summary>Hinweis, um den niemand gerade gebeten hat. evenNow: trotzdem sofort zeigen.</summary>
        public static void Notice(string title, string text, Action click = null, bool evenNow = false)
        {
            if (!Active || evenNow) { Tell(title, text, click); return; }
            Missed.RemoveAll(m => m.Title == title);
            Missed.Add((title, text, click));
            if (Missed.Count > 50) Missed.RemoveAt(0);
        }

        /// <summary>"Nicht stören" von Windows 10 und 11. Dafür gibt es keine offizielle Abfrage; geht sie nicht, gilt: aus.</summary>
        private static bool WindowsQuiet()
        {
            try
            {
                ulong name = 0x0D83063EA3BF1C75; // WNF_SHEL_QUIETHOURS_ACTIVE_PROFILE_CHANGED
                int size = 4;
                return NtQueryWnfStateData(ref name, IntPtr.Zero, IntPtr.Zero, out _, out int profile, ref size) == 0 && size == 4 && profile > 0;
            }
            catch (Exception ex) when (ex is EntryPointNotFoundException || ex is DllNotFoundException) { return false; }
        }
        [DllImport("ntdll.dll")] private static extern int NtQueryWnfStateData(ref ulong name, IntPtr type, IntPtr scope, out int stamp, out int data, ref int size);

        /// <summary>Klick auf das Symbol: ist es an, geht es aus, sonst kommt die Auswahl der Dauer.</summary>
        public static void Toggle()
        {
            if (Until != null || Reason() != null) { Off(); return; }
            Popup.Show(Menu());
        }

        private static ContextMenuStrip Menu()
        {
            var menu = new ContextMenuStrip();
            void Add(string text, Func<TimeSpan> time) => menu.Items.Add(text, null, (s, e) => For(time()));
            foreach (int m in new[] { 30, 60, 120, 240 }) Add(m < 60 ? L.T("QuietMinutes", m) : m == 60 ? L.T("QuietHour") : L.T("QuietHours", m / 60), () => TimeSpan.FromMinutes(m));
            Add(L.T("QuietTomorrow"), () => DateTime.Today.AddDays(1).AddHours(8) - DateTime.Now);
            return menu;
        }

        public static string Text()
        {
            if (Until is DateTime until) return L.T("QuietUntil", until.ToLocalTime().Date == DateTime.Today ? until.ToLocalTime().ToString("t", L.Culture) : until.ToLocalTime().ToString("ddd", L.Culture) + " " + until.ToLocalTime().ToString("t", L.Culture));
            return Reason() ?? (Pomodoro.Quiets ? L.T("Pomodoro") : L.T("QuietOff"));
        }
    }

    /// <summary>Menü an der Maus ohne Fenster dahinter. Es muss den Fokus selbst holen, sonst hört es weder auf Tasten noch auf Klicks daneben.</summary>
    internal static class Popup
    {
        public static void Show(ContextMenuStrip menu)
        {
            menu.Closed += (s, e) => menu.BeginInvoke((Action)menu.Dispose);
            menu.Show(Cursor.Position);
            Native.ForceForeground(menu.Handle);
            menu.Focus();
        }
    }

    /// <summary>Arbeiten und Pausen im Wechsel. Übersteht einen Neustart.</summary>
    public static class Pomodoro
    {
        public const string Action = "Pomodoro";
        public enum Phase { Off, Work, Short, Long }

        public static event Action Changed;
        private static LocalState Local => LocalState.Current;
        private static Settings S => Features.Settings();

        public static Phase Now => Features.On(Features.Focus) ? Local.PomoPhase : Phase.Off;
        public static bool Paused => Local.PomoLeft > 0;
        public static bool Quiets => Now == Phase.Work && !Paused && S.PomoQuiet;
        public static bool Dims => Now == Phase.Work && !Paused && S.PomoDim;
        /// <summary>Wievielte Arbeitsrunde seit der letzten langen Pause, ab 1.</summary>
        public static int Round => Local.PomoRound + 1;

        private static int Minutes(Phase p) { return Math.Max(1, p == Phase.Work ? S.PomoWork : p == Phase.Short ? S.PomoShort : S.PomoLong); }
        public static TimeSpan Left => Paused ? TimeSpan.FromSeconds(Local.PomoLeft) : Local.PomoEnd - DateTime.UtcNow;
        /// <summary>Vergangener Anteil der Phase.</summary>
        public static double Share => Now == Phase.Off ? 0 : Math.Clamp(1 - Left.TotalMinutes / Minutes(Now), 0, 1);
        public static string Remaining => Now == Phase.Off ? null : (Paused ? "‖ " : "") + Alarms.Format(Left);
        public static string NameOf(Phase p) { return p == Phase.Work ? L.T("PomoWork") : p == Phase.Short ? L.T("PomoShort") : p == Phase.Long ? L.T("PomoLong") : L.T("PomoOff"); }

        public static void Start() { Local.PomoRound = 0; Begin(Phase.Work); }
        public static void Stop() { Local.PomoPhase = Phase.Off; Local.PomoLeft = 0; Store(); }
        public static void TogglePause()
        {
            if (Now == Phase.Off) { Start(); return; }
            if (Paused) { Local.PomoEnd = DateTime.UtcNow.AddSeconds(Local.PomoLeft); Local.PomoLeft = 0; }
            else Local.PomoLeft = Math.Max(1, (int)Left.TotalSeconds);
            Store();
        }
        public static void Skip() { if (Now != Phase.Off) Begin(Following()); }

        private static Phase Following()
        {
            if (Local.PomoPhase != Phase.Work) { if (Local.PomoPhase == Phase.Long) Local.PomoRound = 0; return Phase.Work; }
            Local.PomoRound++;
            return Local.PomoRound >= Math.Max(1, S.PomoRounds) ? Phase.Long : Phase.Short;
        }

        private static void Begin(Phase p) { Local.PomoPhase = p; Local.PomoLeft = 0; Local.PomoEnd = DateTime.UtcNow.AddMinutes(Minutes(p)); Store(); }
        private static void Store() { Local.Save(); Changed?.Invoke(); Quiet.Check(); ScreenDimmer.Check(); }

        /// <summary>Jede Sekunde.</summary>
        public static void Tick()
        {
            if (Now == Phase.Off || Paused || Left > TimeSpan.Zero) return;
            if (Left < TimeSpan.FromMinutes(-10)) { Stop(); return; } // PC war aus oder schlief: nicht mitten in einer alten Runde weitermachen
            Phase next = Following();
            Begin(next);
            Native.PlaySoundFile(@"Media\Windows Notify Calendar.wav");
            Quiet.Notice(next == Phase.Work ? L.T("PomoBackTitle") : L.T("PomoBreakTitle"), next == Phase.Work ? L.T("PomoBackText", Minutes(next), Round, S.PomoRounds) : L.T("PomoBreakText", Minutes(next)), PomodoroForm.Open, true);
        }
    }

    /// <summary>Erinnert nach langer Arbeit am Stück an eine Pause. Fünf Minuten ohne Eingabe zählen als Pause.</summary>
    internal static class Breaks
    {
        private static DateTime _since = DateTime.UtcNow;

        public static void Check()
        {
            int every = Features.Settings().BreakEvery;
            double idle = Native.IdleSeconds();
            if (every <= 0 || !Features.On(Features.Focus) || Pomodoro.Now != Pomodoro.Phase.Off || idle > 300) { _since = DateTime.UtcNow; return; }
            int minutes = (int)(DateTime.UtcNow - _since).TotalMinutes;
            if (minutes < every) return;
            _since = DateTime.UtcNow; // das nächste Mal nach derselben Zeit, nicht jede Minute
            Quiet.Notice(L.T("BreakTitle"), L.T("BreakText", minutes));
        }
    }

    internal sealed class PomodoroForm : Form
    {
        private static PomodoroForm _open;
        private readonly DrawBox _face;
        private readonly Button _go = Make(110), _skip = Make(110), _stop = Make(90);
        private readonly Timer _timer = new Timer { Interval = 500 };

        private static Button Make(int width) { return new Button { AutoSize = true, MinimumSize = new Size(width, 32), Margin = new Padding(3, 3, 6, 3) }; }

        public static void Open()
        {
            if (_open == null) { _open = new PomodoroForm(); _open.FormClosed += (s, e) => _open = null; _open.Show(); }
            _open.Activate();
        }

        private PomodoroForm()
        {
            Dialogs.Setup(this, L.T("Pomodoro"));
            SuspendLayout();
            var t = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Padding = new Padding(14, 10, 14, 10), Dock = DockStyle.Fill };
            _face = new DrawBox(340, 170, "", Face);
            t.Controls.Add(_face);
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 6, 0, 6) };
            _skip.Text = L.T("PomoSkip"); _stop.Text = L.T("PomoStop");
            _go.Click += (s, e) => { Pomodoro.TogglePause(); Renew(); };
            _skip.Click += (s, e) => { Pomodoro.Skip(); Renew(); };
            _stop.Click += (s, e) => { Pomodoro.Stop(); Renew(); };
            row.Controls.Add(_go); row.Controls.Add(_skip); row.Controls.Add(_stop);
            t.Controls.Add(row);
            t.Controls.Add(new Label { Text = L.T("PomoHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(340, 0), Margin = new Padding(3, 4, 3, 2) });
            Controls.Add(t);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Renew();
            ThemedControls.Apply(this);
            ResumeLayout(true);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Load += (s, e) => Helpers.Place(this);
            _timer.Tick += (s, e) => Renew();
            _timer.Start();
        }

        protected override void Dispose(bool disposing) { if (disposing) _timer.Dispose(); base.Dispose(disposing); }

        private void Renew()
        {
            bool off = Pomodoro.Now == Pomodoro.Phase.Off;
            string go = off ? L.T("PomoStart") : Pomodoro.Paused ? L.T("PomoResume") : L.T("PomoPause");
            if (_go.Text != go) _go.Text = go;
            _skip.Enabled = _stop.Enabled = !off;
            _face.AccessibleName = Pomodoro.NameOf(Pomodoro.Now) + (off ? "" : ", " + Pomodoro.Remaining);
            _face.Invalidate();
        }

        private void Face(Graphics g, float u, SizeF size, Palette p)
        {
            var r = new RectangleF(size.Width / 2 - 74, 8, 148, 148);
            using (var rail = new Pen(Contrast.Mix(p.Back, p.Text, 0.15f), 8)) g.DrawEllipse(rail, r);
            if (Pomodoro.Now != Pomodoro.Phase.Off) using (var arc = new Pen(ColorOf(p), 8)) g.DrawArc(arc, r, -90, (float)(360 * (1 - Pomodoro.Share)));
            string time = Pomodoro.Now == Pomodoro.Phase.Off ? Alarms.Format(TimeSpan.FromMinutes(Features.Settings().PomoWork)) : Alarms.Format(Pomodoro.Left);
            DrawBox.Text(g, time, r.X, r.Y + 42, r.Width, 32, p.Text, true, StringAlignment.Center);
            DrawBox.Text(g, Pomodoro.NameOf(Pomodoro.Now), r.X, r.Y + 88, r.Width, 13, p.SecondaryText, false, StringAlignment.Center);
            // Eine Punktreihe für die Runden bis zur langen Pause
            int rounds = Math.Clamp(Features.Settings().PomoRounds, 1, 12);
            for (int i = 0; i < rounds; i++)
                using (var dot = new SolidBrush(Pomodoro.Now != Pomodoro.Phase.Off && i < LocalState.Current.PomoRound ? ColorOf(p) : Contrast.Mix(p.Back, p.Text, 0.25f))) g.FillEllipse(dot, size.Width / 2 - rounds * 6 + i * 12 + 2, r.Y + 114, 8, 8);
        }

        public static Color ColorOf(Palette p) { return p.HighContrast ? p.Accent : Pomodoro.Now == Pomodoro.Phase.Work ? Color.FromArgb(0xD8, 0x4A, 0x38) : Color.FromArgb(0x2E, 0x9E, 0x5B); }
    }
}
