using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Helfer für den Tag und den Alltag. Alles liegt in Local.xml auf diesem PC und geht nirgendwohin.</summary>
    internal static class DayTools
    {
        public const string Overview = "DayOverview", Habit = "Habits", Week = "WeekReview", WorkEnd = "WorkEnd", Ring = "DayRing", Water = "Water", Dates = "Deadlines", Parcel = "Parcels", Cards = "Flashcards", Budget = "Budget", Study = "StudyTime", Shopping = "Shopping", Advent = "Advent", Care = "BatteryCare";
        private static Gadget New(string action, Func<string> name, int rgb, Action open, Action<GlyphInk, Pen, SolidBrush> draw, Func<string> live = null, Action setup = null)
        {
            return new Gadget { Action = action, Feature = Features.Day, Name = name, Rgb = rgb, Group = 6, Open = open, Draw = draw, Live = live, Setup = setup };
        }
        internal static readonly Gadget[] Gadgets =
        {
            New(Overview, () => L.T("DayOverview"), 0xD08A1E, () => MiniForm.Open<DayForm>(), (g, pen, brush) => { g.DrawArc(pen, -13, -9, 26, 26, 180, 180); g.DrawLine(pen, -28, 5, 28, 5); g.DrawLine(pen, -18, 16, 18, 16); g.DrawLine(pen, 0, -26, 0, -17); g.DrawLine(pen, -23, -17, -17, -11); g.DrawLine(pen, 23, -17, 17, -11); }),
            New(Habit, () => L.T("Habits"), 0x2E8B57, () => MiniForm.Open<HabitForm>(), (g, pen, brush) => { g.DrawEllipse(pen, -26, -26, 52, 52); g.DrawLines(pen, new[] { P(-12, 1), P(-3, 10), P(13, -9) }); }, () => Habits.Live, Habits.Setup),
            New(Week, () => L.T("WeekReview"), 0x5C6BC0, () => MiniForm.Open<WeekForm>(), (g, pen, brush) => { g.DrawRectangle(pen, -26, -22, 52, 46); g.DrawLine(pen, -26, -9, 26, -9); g.FillRectangle(brush, -17, 8, 7, 9); g.FillRectangle(brush, -4, 0, 7, 17); g.FillRectangle(brush, 9, 4, 7, 13); }),
            New(WorkEnd, () => L.T("WorkEnd"), 0x7A5230, () => MiniForm.Open<WorkEndForm>(), (g, pen, brush) => { g.DrawRectangle(pen, -27, -12, 40, 36); g.DrawArc(pen, 6, -4, 20, 20, -90, 180); g.DrawBezier(pen, -14, -18, -18, -24, -10, -25, -14, -31); g.DrawBezier(pen, 0, -18, -4, -24, 4, -25, 0, -31); }, () => WorkDay.Live),
            New(Ring, () => L.T("DayRing"), 0x2B6CC4, () => MiniForm.Open<DayRingForm>(), (g, pen, brush) => { g.DrawArc(pen, -25, -25, 50, 50, -80, 95); g.DrawArc(pen, -25, -25, 50, 50, 40, 120); g.DrawArc(pen, -25, -25, 50, 50, 185, 70); g.FillEllipse(brush, -6, -6, 12, 12); }),
            new Gadget { Action = Times.Action, Feature = Features.Day, Name = () => L.T("TimeTracking"), Rgb = 0x2F7F86, Group = 0, Ring = Times.Ring, Setup = () => MiniForm.Open<TimeForm>(), Ready = () => Times.Book.Projects.Any(p => !p.Gone), Live = () => Times.Now == null ? null : Times.Live + (Presenting.On ? "" : "  " + Times.Book.Title(Times.Book.Project(Times.Now.Project))),
                Draw = (g, pen, brush) => { g.DrawEllipse(pen, -27, -18, 40, 40); g.DrawLines(pen, new[] { P(-7, -8), P(-7, 3), P(1, 8) }); g.DrawLine(pen, 14, -22, 28, -22); g.DrawLine(pen, 19, -10, 28, -10); g.DrawLine(pen, 20, 2, 28, 2); g.DrawLine(pen, 17, 14, 28, 14); } },
            New(Water, () => L.T("Water"), 0x1E88C8, Drink.Add, (g, pen, brush) => { g.DrawLines(pen, new[] { P(-18, -26), P(-13, 26), P(13, 26), P(18, -26), P(-18, -26) }); g.DrawBezier(pen, -16, -4, -6, -12, 6, 4, 16, -4); }, () => Drink.Live, () => { using (var f = new DrinkForm()) f.ShowDialog(); }),
            New(Dates, () => L.T("Deadlines"), 0xA94442, () => MiniForm.Open<DeadlineForm>(), (g, pen, brush) => { g.DrawLines(pen, new[] { P(-20, -28), P(10, -28), P(22, -16), P(22, 28), P(-20, 28), P(-20, -28) }); g.DrawLine(pen, -9, -8, 11, -8); g.DrawLine(pen, 1, 2, 1, 11); g.FillEllipse(brush, -3, 16, 8, 8); }, () => Deadlines.Live),
            new Gadget { Action = Parcel, Feature = Features.Day, Name = () => L.T("Parcels"), Rgb = 0xB07A32, Group = 6, Ring = Parcels.Read, Setup = Parcels.Setup, Ready = () => ToolBox.Lines(Parcel).Count > 0,
                Draw = (g, pen, brush) => { g.DrawPolygon(pen, new[] { P(0, -28), P(25, -15), P(25, 14), P(0, 28), P(-25, 14), P(-25, -15) }); g.DrawLines(pen, new[] { P(-25, -15), P(0, -2), P(25, -15) }); g.DrawLine(pen, 0, -2, 0, 28); } },
            New(Cards, () => L.T("Flashcards"), 0x7E57C2, () => MiniForm.Open<CardsForm>(), (g, pen, brush) => { g.DrawRectangle(pen, -17, -25, 44, 32); g.DrawLines(pen, new[] { P(-27, -12), P(-27, 22), P(16, 22), P(16, 16) }); g.DrawLine(pen, -6, -9, 16, -9); }, null, FlashcardBox.Setup),
            New(Budget, () => L.T("Budget"), 0x3A8F5C, () => MiniForm.Open<BudgetForm>(), (g, pen, brush) => { g.DrawEllipse(pen, -26, -26, 52, 52); g.DrawArc(pen, -10, -14, 26, 28, 50, 260); g.DrawLine(pen, -17, -4, 4, -4); g.DrawLine(pen, -17, 5, 4, 5); }),
            New(Study, () => L.T("StudyTime"), 0x455A8C, () => MiniForm.Open<StudyForm>(), (g, pen, brush) => { g.DrawLines(pen, new[] { P(0, -16), P(-12, -22), P(-28, -20), P(-28, 18), P(-12, 16), P(0, 22), P(12, 16), P(28, 18), P(28, -20), P(12, -22), P(0, -16) }); g.DrawLine(pen, 0, -16, 0, 22); }, () => StudyClock.Live),
            new Gadget { Action = Shopping, Feature = Features.Tasks, Name = () => L.T("Shopping"), Rgb = 0xC2562E, Group = 6, Ring = ShoppingList.Read, Setup = ShoppingList.Add,
                Draw = (g, pen, brush) => { g.DrawLines(pen, new[] { P(-28, -22), P(-19, -22), P(-11, 9), P(17, 9), P(25, -13), P(-16, -13) }); g.FillEllipse(brush, -11, 15, 10, 10); g.FillEllipse(brush, 9, 15, 10, 10); } },
            New(Advent, () => L.T("Advent"), 0x1F6B3B, () => MiniForm.Open<AdventForm>(), (g, pen, brush) => { g.DrawPolygon(pen, new[] { P(0, -28), P(12, -10), P(7, -10), P(20, 14), P(-20, 14), P(-7, -10), P(-12, -10) }); g.DrawLine(pen, 0, 14, 0, 26); g.FillEllipse(brush, -8, 1, 6, 6); g.FillEllipse(brush, 3, 4, 6, 6); }),
            New(Care, () => L.T("BatteryCare"), 0x4C8C2B, () => MiniForm.Open<CareForm>(), (g, pen, brush) => { g.DrawRectangle(pen, -28, -14, 48, 28); g.FillRectangle(brush, 22, -6, 6, 12); g.FillRectangle(brush, -21, -7, 24, 14); })
        };

        /// <summary>Alle 30 Sekunden im UI-Thread.</summary>
        public static void Tick()
        {
            if (Features.On(Features.Day)) { WorkDay.Check(); Drink.Check(); Deadlines.Check(); BatteryGuard.Check(); Morning(); }
        }

        private static void Morning()
        {
            string today = Key(DateTime.Today);
            if (ToolBox.Read("Day.Last") == today || Native.GetForegroundWindow() == IntPtr.Zero) return; // gesperrt: erst nach dem Entsperren
            ToolBox.Write("Day.Last", today);
            if (ToolBox.Read("Day.Birthday") == DateTime.Today.ToString("MM-dd", CultureInfo.InvariantCulture)) Quiet.Notice(L.T("OwnBirthday"), L.T("OwnBirthdayText"));
            if (ToolBox.Flag("Day.Auto")) MiniForm.Open<DayForm>();
            if (ToolBox.Flag("Week.Auto") && DateTime.Today.DayOfWeek == DayOfWeek.Friday) MiniForm.Open<WeekForm>();
        }

        internal static string Key(DateTime d) { return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        internal static bool Day(string text, out DateTime day) { return DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day); }
        internal static string Hours(TimeSpan t) { return (int)t.TotalHours + ":" + t.Minutes.ToString("00") + " h"; }
        /// <summary>Beginn der Woche, wie Windows sie rechnet.</summary>
        internal static DateTime WeekStart(DateTime day) { return day.Date.AddDays(-((7 + (int)day.DayOfWeek - (int)L.Culture.DateTimeFormat.FirstDayOfWeek) % 7)); }
    }

    // ---------------------------------------------------------------------- Tagesübersicht, Wochenrückblick, Tagesring

    internal sealed class DayForm : MiniForm
    {
        public DayForm() : base(L.T("DayOverview"))
        {
            DateTime now = DateTime.Now, today = DateTime.Today;
            T.Controls.Add(new Label { AutoSize = true, Text = now.ToString("dddd, d. MMMM", L.Culture), Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 15, FontStyle.Bold), Margin = new Padding(3, 4, 3, 2) });
            T.Controls.Add(Hint(L.T("ConverterWeek", ISOWeek.GetWeekOfYear(today), today.DayOfYear)));
            WeatherDay sky = Weather.Upcoming().FirstOrDefault();
            if (sky != null) Section(L.T("HelperWeather"), new[] { Weather.Name(sky.Symbol) + ", " + Weather.Degrees(sky.Min) + " – " + Weather.Degrees(sky.Max) + (sky.Rain >= .1 ? ", " + Weather.Rain(sky.Rain) : "") });
            if (Agenda.On) Section(L.T("HelperCalendar"), Agenda.Upcoming().Where(e => e.Start.Date <= today).Take(8).Select(e => (e.AllDay ? "" : e.Start.ToString("t") + "  ") + e.Title));
            if (TaskStore.Allowed) Section(L.T("HelperTasks"), TaskStore.Open().Where(t => t.Due?.Date <= today).Take(8).Select(t => (t.HasTime ? t.Due.Value.ToString("t") + "  " : "") + t.Title));
            Section(L.T("Deadlines"), Deadlines.All().Where(d => d.Date >= today && d.Date <= today.AddDays(d.Before)).Take(5).Select(d => d.Name + ", " + d.Date.ToString("d", L.Culture)));
            Section(L.T("Habits"), Habits.Names.Count == 0 ? Array.Empty<string>() : new[] { Habits.Live });
            if (T.Controls.Count <= 2) T.Controls.Add(Hint(L.T("DayEmpty")));
            Toggle auto = null, own = null;
            var birthday = new DateTimePicker { Width = 150, Format = DateTimePickerFormat.Custom, CustomFormat = "d. MMMM", ShowUpDown = true, Margin = new Padding(24, 0, 3, 3) };
            string saved = ToolBox.Read("Day.Birthday");
            if (saved != null && DateTime.TryParseExact("2000-" + saved, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime b)) birthday.Value = b;
            void Keep() { ToolBox.Write("Day.Birthday", own.Checked ? birthday.Value.ToString("MM-dd", CultureInfo.InvariantCulture) : null); birthday.Enabled = own.Checked; }
            auto = Check(L.T("DayAuto"), ToolBox.Flag("Day.Auto"), () => ToolBox.Write("Day.Auto", auto.Checked ? "1" : null));
            own = Check(L.T("OwnBirthdayTell"), saved != null, Keep);
            birthday.Enabled = saved != null; birthday.ValueChanged += (s, e) => { if (own.Checked) Keep(); };
            auto.Margin = new Padding(3, 14, 3, 3);
            T.Controls.Add(auto); T.Controls.Add(own); T.Controls.Add(birthday);
            Finish();
        }

        private void Section(string title, IEnumerable<string> lines)
        {
            string text = string.Join("\r\n", lines);
            if (text.Length == 0) return;
            T.Controls.Add(Dialogs.Heading(title));
            T.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(380, 0), Text = text, UseMnemonic = false, Margin = new Padding(3, 0, 3, 3) });
        }
    }

    internal sealed class WeekForm : MiniForm
    {
        public WeekForm() : base(L.T("WeekReview"))
        {
            DateTime from = DayTools.WeekStart(DateTime.Today), to = from.AddDays(7);
            List<string> done = TaskStore.Allowed ? TaskStore.Lists.SelectMany(TaskStore.Items).Where(t => t.Done && t.DoneAt?.ToLocalTime() >= from).Select(t => t.Title).ToList() : new List<string>();
            TimeSpan learned = StudyClock.Between(from, to);
            var rows = new List<string> { L.T("WeekTasks", done.Count) };
            if (Agenda.On) rows.Add(L.T("WeekEvents", Agenda.Events.Count(e => !e.AllDay && e.Start >= from && e.Start < DateTime.Now)));
            if (learned > TimeSpan.Zero) rows.Add(L.T("StudyTime") + ": " + DayTools.Hours(learned));
            foreach (string h in Habits.Names) rows.Add(h + ": " + Enumerable.Range(0, 7).Count(i => Habits.Done(h, from.AddDays(i))) + " / 7");
            T.Controls.Add(new Label { AutoSize = true, Text = from.ToString("d. MMM", L.Culture) + " – " + to.AddDays(-1).ToString("d. MMM", L.Culture), Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 13, FontStyle.Bold), Margin = new Padding(3, 4, 3, 6) });
            T.Controls.Add(new Label { AutoSize = true, Text = string.Join("\r\n", rows), UseMnemonic = false, Margin = new Padding(3) });
            if (done.Count > 0) T.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(380, 0), Text = string.Join("\r\n", done.Take(14).Select(d => "✓ " + d)), UseMnemonic = false, Margin = new Padding(3, 8, 3, 3) });
            T.Controls.Add(Btn(L.T("PutCopy"), () => Copy(string.Join("\r\n", rows.Concat(done.Select(d => "- " + d))))));
            Toggle auto = null;
            auto = Check(L.T("WeekAuto"), ToolBox.Flag("Week.Auto"), () => ToolBox.Write("Week.Auto", auto.Checked ? "1" : null));
            T.Controls.Add(auto);
            Finish();
        }
    }

    /// <summary>24 Stunden als Ring: Termine als Bögen, der Zeiger ist jetzt.</summary>
    internal sealed class DayRingForm : MiniForm
    {
        private readonly Timer _tick = new Timer { Interval = 30000 };
        public DayRingForm() : base(L.T("DayRing"))
        {
            var ring = new Canvas(340, 340, L.T("DayRing"), Draw);
            T.Controls.Add(ring);
            _tick.Tick += (s, e) => ring.Invalidate(); _tick.Start();
            FormClosed += (s, e) => _tick.Dispose();
            Finish();
        }

        private static void Draw(Graphics g, Size size)
        {
            Modern.Tones p = Modern.Now();
            float s = Math.Min(size.Width, size.Height), c = s / 2, r = s * .36f, w = s * .1f;
            float Angle(double hours) { return (float)(hours * 15 - 90); }
            var box = new RectangleF(c - r, c - r, r * 2, r * 2);
            using (var pen = new Pen(Color.FromArgb(50, p.Text), w)) g.DrawEllipse(pen, box);
            DateTime today = DateTime.Today, now = DateTime.Now;
            List<CalendarEvent> events = Agenda.On ? Agenda.Events.Where(e => !e.AllDay && e.Start < today.AddDays(1) && e.End > today).ToList() : new List<CalendarEvent>();
            foreach (CalendarEvent e in events)
            {
                double a = Math.Max(0, (e.Start - today).TotalHours), b = Math.Min(24, (e.End - today).TotalHours);
                using (var pen = new Pen(e.Color != 0 ? Color.FromArgb(255, Color.FromArgb(e.Color)) : (ThemedControls.Current?.Accent ?? p.Text), w)) g.DrawArc(pen, box, Angle(a), (float)Math.Max(3, (b - a) * 15));
            }
            using (var font = new Font("Segoe UI", s * .034f, GraphicsUnit.Pixel)) using (var bold = new Font("Segoe UI", s * .1f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var text = new SolidBrush(p.Text)) using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int h = 0; h < 24; h += 3) { double a = Angle(h) * Math.PI / 180; g.DrawString(h.ToString(), font, text, c + (float)Math.Cos(a) * r * 1.27f, c + (float)Math.Sin(a) * r * 1.27f, f); }
                g.DrawString(now.ToString("t"), bold, text, c, c - s * .03f, f);
                CalendarEvent next = events.Where(e => e.Start > now).OrderBy(e => e.Start).FirstOrDefault();
                if (next != null) g.DrawString(next.Start.ToString("t") + "  " + (next.Title.Length > 22 ? next.Title.Substring(0, 21) + "…" : next.Title), font, text, new RectangleF(c - r * .75f, c + s * .04f, r * 1.5f, s * .1f), f);
            }
            double t = Angle(now.TimeOfDay.TotalHours) * Math.PI / 180;
            using (var pen = new Pen(Color.FromArgb(0xE5, 0x48, 0x3B), s * .012f)) g.DrawLine(pen, c + (float)Math.Cos(t) * r * .82f, c + (float)Math.Sin(t) * r * .82f, c + (float)Math.Cos(t) * r * 1.18f, c + (float)Math.Sin(t) * r * 1.18f);
        }
    }

    // ---------------------------------------------------------------------- Gewohnheiten

    internal static class Habits
    {
        public static List<string> Names => ToolBox.Lines(DayTools.Habit).Take(12).ToList();
        private static HashSet<string> Log() { return new HashSet<string>(ToolBox.Lines("Habits.Log")); }
        public static bool Done(string name, DateTime day) { return Log().Contains(DayTools.Key(day) + " " + name); }
        public static string Live { get { List<string> all = Names; HashSet<string> log = Log(); return all.Count == 0 ? null : L.T("HabitsLive", all.Count(n => log.Contains(DayTools.Key(DateTime.Today) + " " + n)), all.Count); } }
        public static void Setup() { LinesForm.Edit(DayTools.Habit, L.T("Habits"), L.T("HabitsHint")); }

        public static void Set(string name, DateTime day, bool done)
        {
            HashSet<string> log = Log();
            string key = DayTools.Key(day) + " " + name, oldest = DayTools.Key(DateTime.Today.AddDays(-400));
            if (done) log.Add(key); else log.Remove(key);
            ToolBox.Write("Habits.Log", string.Join("\n", log.Where(l => string.CompareOrdinal(l, oldest) > 0).OrderBy(l => l, StringComparer.Ordinal)));
        }

        /// <summary>Tage in Folge; heute zählt mit, bricht die Serie aber noch nicht.</summary>
        public static int Streak(string name)
        {
            HashSet<string> log = Log();
            DateTime day = DateTime.Today;
            if (!log.Contains(DayTools.Key(day) + " " + name)) day = day.AddDays(-1);
            int n = 0;
            while (log.Contains(DayTools.Key(day) + " " + name)) { n++; day = day.AddDays(-1); }
            return n;
        }
    }

    internal sealed class HabitForm : MiniForm
    {
        public HabitForm() : base(L.T("Habits"), 3)
        {
            if (Habits.Names.Count == 0) Habits.Setup();
            foreach (string name in Habits.Names)
            {
                Label streak = new Label { AutoSize = true, Margin = new Padding(16, 7, 3, 3), Tag = "hinweis" };
                Toggle done = null;
                var days = new Canvas(110, 18, L.T("HabitsWeek"), (g, size) =>
                {
                    Modern.Tones p = Modern.Now();
                    for (int i = 0; i < 7; i++) { bool on = Habits.Done(name, DateTime.Today.AddDays(i - 6)); using (var b = new SolidBrush(on ? (ThemedControls.Current?.Accent ?? p.Text) : Color.FromArgb(60, p.Text))) g.FillEllipse(b, i * size.Width / 7f + 2, size.Height * .15f, size.Height * .7f, size.Height * .7f); }
                }) { Margin = new Padding(12, 6, 3, 3) };
                void Show() { int n = Habits.Streak(name); streak.Text = n > 0 ? L.T("HabitsStreak", n) : ""; days.Invalidate(); }
                done = Check(name, Habits.Done(name, DateTime.Today), () => { Habits.Set(name, DateTime.Today, done.Checked); Show(); });
                T.Controls.Add(done); T.Controls.Add(days); T.Controls.Add(streak);
                Show();
            }
            Button edit = Btn(L.T("GadgetSetup"), () => { Habits.Setup(); Close(); Open<HabitForm>(); });
            T.Controls.Add(edit); T.SetColumnSpan(edit, 3);
            Finish();
        }
    }

    // ---------------------------------------------------------------------- Feierabend

    internal static class WorkDay
    {
        /// <summary>Uhrzeit und Wochentage (Bit 0 = Sonntag); null = aus.</summary>
        public static (TimeSpan At, int Days)? Plan
        {
            get
            {
                string[] p = (ToolBox.Read(DayTools.WorkEnd) ?? "").Split('|');
                return p.Length == 2 && TimeSpan.TryParseExact(p[0], @"hh\:mm", CultureInfo.InvariantCulture, out TimeSpan t) && int.TryParse(p[1], out int d) ? (t, d) : ((TimeSpan, int)?)null;
            }
            set => ToolBox.Write(DayTools.WorkEnd, value == null ? null : value.Value.At.ToString(@"hh\:mm", CultureInfo.InvariantCulture) + "|" + value.Value.Days);
        }
        private static TimeSpan? Left() { return Plan is (TimeSpan at, int days) && (days >> (int)DateTime.Today.DayOfWeek & 1) != 0 ? at - DateTime.Now.TimeOfDay : (TimeSpan?)null; }
        public static string Live => Left() is TimeSpan t ? t > TimeSpan.Zero ? L.T("WorkEndLeft", DayTools.Hours(t + TimeSpan.FromSeconds(59))) : L.T("WorkEndNow") : null;

        public static void Check()
        {
            if (!(Left() is TimeSpan t) || t > TimeSpan.Zero || t < TimeSpan.FromMinutes(-10) || ToolBox.Read("WorkEnd.Told") == DayTools.Key(DateTime.Today)) return;
            ToolBox.Write("WorkEnd.Told", DayTools.Key(DateTime.Today));
            int open = TaskStore.Allowed ? TaskStore.Open().Count(x => x.Due?.Date <= DateTime.Today) : 0;
            Quiet.Notice(L.T("WorkEndNow"), open > 0 ? L.T("WorkEndOpen", open) : L.T("WorkEndText"));
        }
    }

    internal sealed class WorkEndForm : MiniForm
    {
        public WorkEndForm() : base(L.T("WorkEnd"))
        {
            (TimeSpan At, int Days)? plan = WorkDay.Plan;
            var at = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true, Width = 80, Value = DateTime.Today + (plan?.At ?? TimeSpan.FromHours(17)) };
            var state = new Label { AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
            Toggle on = null; var days = new List<CheckBox>();
            void Keep()
            {
                int bits = 0; foreach (CheckBox d in days) if (d.Checked) bits |= 1 << int.Parse(d.Name);
                WorkDay.Plan = on.Checked ? (at.Value.TimeOfDay, bits) : ((TimeSpan, int)?)null;
                state.Text = WorkDay.Live ?? "";
            }
            on = Check(L.T("WorkEndOn"), plan != null, Keep);
            var row = Row();
            for (int i = 0; i < 7; i++) { int d = ((int)L.Culture.DateTimeFormat.FirstDayOfWeek + i) % 7; var c = new Toggle { AutoSize = true, Margin = new Padding(3, 4, 6, 0), Text = L.Culture.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)d), AccessibleName = L.Culture.DateTimeFormat.GetDayName((DayOfWeek)d), Name = d.ToString(), Checked = ((plan?.Days ?? 0x3E) >> d & 1) != 0 }; c.CheckedChanged += (s, e) => Keep(); days.Add(c); row.Controls.Add(c); }
            at.ValueChanged += (s, e) => Keep();
            foreach (Control c in new Control[] { on, at, row, state }) T.Controls.Add(c);
            Finish(); state.Text = WorkDay.Live ?? "";
        }
    }

    // ---------------------------------------------------------------------- Trinken

    internal static class Drink
    {
        private static string TodayKey => DayTools.Key(DateTime.Today);
        private static string[] Now { get { string[] p = (ToolBox.Read("Water.Now") ?? "").Split('|'); return p.Length == 3 && p[0] == TodayKey ? p : new[] { TodayKey, "0", "" }; } }
        public static int Goal => int.TryParse(ToolBox.Read("Water.Goal"), out int g) ? Math.Clamp(g, 1, 30) : 8;
        /// <summary>Erinnerung nach so vielen Minuten; 0 = nie.</summary>
        public static int Every => int.TryParse(ToolBox.Read("Water.Every"), out int e) ? Math.Clamp(e, 0, 480) : 0;
        public static string Live => L.T("WaterLive", Now[1], Goal);
        private static void Store(int count) { ToolBox.Write("Water.Now", TodayKey + "|" + count + "|" + DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture)); }

        public static void Add()
        {
            int n = int.Parse(Now[1], CultureInfo.InvariantCulture) + 1;
            Store(n);
            Helpers.Say(n == Goal ? L.T("WaterDone", n) : Live, 2.5);
        }

        public static void Check()
        {
            if (Every == 0) return;
            string[] now = Now;
            if (int.Parse(now[1], CultureInfo.InvariantCulture) >= Goal) return;
            if (!TimeSpan.TryParseExact(now[2], @"hh\:mm", CultureInfo.InvariantCulture, out TimeSpan last)) { Store(0); return; } // zählt ab dem Einschalten des PCs
            if (DateTime.Now.TimeOfDay - last < TimeSpan.FromMinutes(Every)) return;
            Store(int.Parse(now[1], CultureInfo.InvariantCulture));
            Quiet.Notice(L.T("Water"), L.T("WaterTime", now[1], Goal), Add);
        }
    }

    internal sealed class DrinkForm : Form
    {
        public DrinkForm()
        {
            Dialogs.Setup(this, L.T("Water"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(2);
            var goal = new NumericUpDown { Minimum = 1, Maximum = 30, Value = Drink.Goal, Width = 70 }; var every = new NumericUpDown { Minimum = 0, Maximum = 480, Increment = 15, Value = Drink.Every, Width = 70 };
            t.Controls.Add(Dialogs.Caption(L.T("WaterGoal")), 0, 0); t.Controls.Add(goal, 1, 0);
            t.Controls.Add(Dialogs.Caption(L.T("WaterEvery")), 0, 1); t.Controls.Add(every, 1, 1);
            Controls.Add(t); Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this); ResumeLayout(true);
            FormClosed += (s, e) => { if (DialogResult != DialogResult.OK) return; ToolBox.Write("Water.Goal", ((int)goal.Value).ToString()); ToolBox.Write("Water.Every", ((int)every.Value).ToString()); };
        }
    }

    // ---------------------------------------------------------------------- Fristen: Verträge, Garantien, Belege

    internal static class Deadlines
    {
        internal sealed class Entry { public string Name; public DateTime Date; public int Before; public string File = ""; }

        public static List<Entry> All()
        {
            var list = new List<Entry>();
            foreach (string line in ToolBox.Lines(DayTools.Dates))
            {
                string[] p = line.Split('\t');
                if (p.Length == 4 && DayTools.Day(p[1], out DateTime d) && int.TryParse(p[2], out int before)) list.Add(new Entry { Name = p[0], Date = d, Before = before, File = p[3] });
            }
            return list.OrderBy(e => e.Date).ToList();
        }
        public static string In(int days) { return days == 0 ? L.T("Today") : days == 1 ? L.T("Tomorrow") : L.T("DeadlineDays", days); }
        public static void Store(IEnumerable<Entry> all) { ToolBox.Write(DayTools.Dates, string.Join("\n", all.Select(e => e.Name.Replace('\t', ' ') + "\t" + DayTools.Key(e.Date) + "\t" + e.Before + "\t" + (e.File.Length == 0 ? "-" : e.File)))); }
        public static string Live { get { Entry e = All().Find(x => x.Date >= DateTime.Today); return e == null ? null : e.Name + ", " + Deadlines.In((e.Date - DateTime.Today).Days); } }

        public static void Check()
        {
            string today = DayTools.Key(DateTime.Today);
            if (ToolBox.Read("Deadlines.Told") == today || DateTime.Now.Hour < 8) return;
            ToolBox.Write("Deadlines.Told", today);
            foreach (Entry e in All())
            {
                int left = (e.Date - DateTime.Today).Days;
                if (left == e.Before || left == 1 || left == 0) Quiet.Notice(L.T("Deadlines"), e.Name + ", " + Deadlines.In(left));
            }
        }
    }

    internal sealed class DeadlineForm : MiniForm
    {
        private readonly ListView _list = new ListView { Width = 460, Height = 180, View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false, AccessibleName = L.T("Deadlines") };
        private List<Deadlines.Entry> _all = Deadlines.All();

        public DeadlineForm() : base(L.T("Deadlines"))
        {
            var name = new TextBox { Width = 200, MaxLength = 100, PlaceholderText = L.T("DeadlineName") };
            var day = new DateTimePicker { Width = 130, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddYears(1) };
            var before = new NumericUpDown { Minimum = 0, Maximum = 365, Value = 30, Width = 60 };
            string file = "";
            Button receipt = null;
            receipt = Btn(L.T("DeadlineFile"), () => { using (var d = new OpenFileDialog()) if (d.ShowDialog(this) == DialogResult.OK) { file = d.FileName; receipt.Text = Path.GetFileName(file).Length > 24 ? Path.GetFileName(file).Substring(0, 23) + "…" : Path.GetFileName(file); } });
            _list.Columns.Add(L.T("Name"), 220); _list.Columns.Add(L.T("DeadlineEnd"), 100); _list.Columns.Add(L.T("DeadlineLeft"), 110);
            T.Controls.Add(Hint(L.T("DeadlineHint"), 460)); T.Controls.Add(_list);
            T.Controls.Add(Row(Btn(L.T("DeadlineOpen"), OpenFile), Btn(L.T("Remove"), () => { if (Chosen is Deadlines.Entry e) { _all.Remove(e); Keep(); } })));
            T.Controls.Add(Dialogs.Heading(L.T("DockNew")));
            T.Controls.Add(Row(name, day)); T.Controls.Add(Row(Dialogs.Caption(L.T("DeadlineBefore")), before, receipt));
            T.Controls.Add(Btn(L.T("DeadlineAdd"), () =>
            {
                if (name.Text.Trim().Length == 0) { name.Focus(); return; }
                _all.Add(new Deadlines.Entry { Name = name.Text.Trim(), Date = day.Value.Date, Before = (int)before.Value, File = file });
                name.Text = ""; file = ""; receipt.Text = L.T("DeadlineFile"); Keep();
            }));
            _list.DoubleClick += (s, e) => OpenFile();
            Finish(); Fill();
        }
        private Deadlines.Entry Chosen => _list.SelectedItems.Count == 0 ? null : (Deadlines.Entry)_list.SelectedItems[0].Tag;
        private void Keep() { _all = _all.OrderBy(e => e.Date).ToList(); Deadlines.Store(_all); Fill(); }
        private void Fill()
        {
            _list.Items.Clear();
            foreach (Deadlines.Entry e in _all) _list.Items.Add(new ListViewItem(new[] { e.Name, e.Date.ToString("d", L.Culture), Deadlines.In((e.Date - DateTime.Today).Days) }) { Tag = e, ToolTipText = e.File });
        }
        private void OpenFile() { if (Chosen?.File is string f && f.Length > 1) { if (File.Exists(f)) { string failed = ToolBox.Start("explorer.exe", "/select,\"" + f + "\""); if (failed != null) Dialogs.Error(this, failed); } else Dialogs.Error(this, L.T("DeadlineGone")); } }
    }

    // ---------------------------------------------------------------------- Pakete

    internal static class Parcels
    {
        private static readonly Dictionary<string, string> Services = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["DHL"] = "https://www.dhl.de/de/privatkunden/pakete-empfangen/verfolgen.html?piececode=", ["Post"] = "https://www.deutschepost.de/de/s/sendungsverfolgung/verfolgen.html?piececode=",
            ["DPD"] = "https://tracking.dpd.de/status/de_DE/parcel/", ["Hermes"] = "https://www.myhermes.de/empfangen/sendungsverfolgung/sendungsinformation#", ["GLS"] = "https://gls-group.eu/DE/de/paketverfolgung?match=",
            ["UPS"] = "https://www.ups.com/track?tracknum=", ["FedEx"] = "https://www.fedex.com/fedextrack/?trknbr="
        };
        public static void Setup() { LinesForm.Edit(DayTools.Parcel, L.T("Parcels"), L.T("ParcelsHint", string.Join(", ", Services.Keys))); }

        public static List<DockItem> Read()
        {
            var list = new List<DockItem>();
            foreach (string line in ToolBox.Lines(DayTools.Parcel).Take(20))
            {
                string[] p = line.Split(new[] { ' ' }, 3, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length < 2 || !Services.TryGetValue(p[0], out string url) || !Regex.IsMatch(p[1], "^[A-Za-z0-9-]{5,40}$")) continue;
                list.Add(Gadgets.Entry((p.Length == 3 ? p[2] : p[0]) + "\n" + p[0] + " " + p[1], DayTools.Parcel, _ => WebSearch.Shell(url + p[1])));
            }
            return list;
        }
    }

    // ---------------------------------------------------------------------- Karteikarten

    /// <summary>Lernkartei mit fünf Fächern: gewusst rückt weiter und kommt nach 1, 2, 4, 8 und 16 Tagen wieder.</summary>
    internal static class FlashcardBox
    {
        internal sealed class Card { public string Front, Back; public int Box; public DateTime Due; }
        public static void Setup() { LinesForm.Edit(DayTools.Cards, L.T("Flashcards"), L.T("FlashcardsHint")); }

        public static List<Card> All()
        {
            Dictionary<string, string> state = ToolBox.Lines("Flashcards.State").Select(l => l.Split('\t')).Where(p => p.Length == 2).GroupBy(p => p[0]).ToDictionary(g => g.Key, g => g.First()[1]);
            var list = new List<Card>();
            foreach (string line in ToolBox.Lines(DayTools.Cards))
            {
                int cut = line.IndexOf('='); if (cut < 1 || cut == line.Length - 1) continue;
                var card = new Card { Front = line.Substring(0, cut).Trim(), Back = line.Substring(cut + 1).Trim(), Due = DateTime.Today };
                if (state.TryGetValue(card.Front, out string s) && s.Length > 2 && int.TryParse(s.Substring(0, 1), out int box) && DayTools.Day(s.Substring(2), out DateTime due)) { card.Box = Math.Clamp(box, 0, 5); card.Due = due; }
                list.Add(card);
            }
            return list;
        }
        public static void Store(List<Card> all) { ToolBox.Write("Flashcards.State", string.Join("\n", all.Where(c => c.Box > 0 || c.Due != DateTime.Today).Select(c => c.Front + "\t" + c.Box + " " + DayTools.Key(c.Due)))); }
        public static void Answer(Card c, bool known) { c.Box = known ? Math.Min(5, c.Box + 1) : 0; c.Due = known ? DateTime.Today.AddDays(1 << c.Box - 1) : DateTime.Today; }
    }

    internal sealed class CardsForm : MiniForm
    {
        private readonly Label _text = new Label { AutoSize = false, Width = 380, Height = 150, TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 15f) }, _left = Hint("");
        private readonly Button _turn, _yes, _no;
        private List<FlashcardBox.Card> _all;
        private readonly Queue<FlashcardBox.Card> _due = new Queue<FlashcardBox.Card>();

        public CardsForm() : base(L.T("Flashcards"))
        {
            _turn = Btn(L.T("FlashcardTurn"), () => { _text.Text = _due.Peek().Front + "\r\n\r\n" + _due.Peek().Back; State(true); });
            _yes = Btn(L.T("FlashcardYes"), () => Answer(true)); _no = Btn(L.T("FlashcardNo"), () => Answer(false));
            T.Controls.Add(_text); T.Controls.Add(Row(_turn, _yes, _no)); T.Controls.Add(_left);
            T.Controls.Add(Btn(L.T("GadgetSetup"), () => { FlashcardBox.Setup(); Reload(); }));
            Finish(); Reload();
        }
        private void Reload() { _all = FlashcardBox.All(); _due.Clear(); foreach (FlashcardBox.Card c in _all.Where(c => c.Due <= DateTime.Today).OrderBy(c => Random.Shared.Next())) _due.Enqueue(c); Next(); }
        private void Answer(bool known) { FlashcardBox.Card c = _due.Dequeue(); FlashcardBox.Answer(c, known); if (!known) _due.Enqueue(c); FlashcardBox.Store(_all); Next(); }
        private void Next() { _text.Text = _due.Count > 0 ? _due.Peek().Front : _all.Count == 0 ? L.T("FlashcardsNone") : L.T("FlashcardsDone"); _left.Text = L.T("FlashcardsLeft", _due.Count, _all.Count); State(false); }
        private void State(bool turned) { _turn.Enabled = _due.Count > 0 && !turned; _yes.Enabled = _no.Enabled = _due.Count > 0 && turned; }
    }

    // ---------------------------------------------------------------------- Haushaltsplan

    internal sealed class BudgetForm : MiniForm
    {
        private readonly ListView _list = new ListView { Width = 440, Height = 200, View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false, AccessibleName = L.T("Budget") };
        private readonly Label _sum = new Label { AutoSize = true, Margin = new Padding(3, 6, 3, 6) };
        private DateTime _month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        private readonly Label _title = new Label { AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold), Margin = new Padding(10, 12, 10, 3) };
        private List<string[]> _all = ToolBox.Lines(DayTools.Budget).Select(l => l.Split('\t')).Where(p => p.Length == 3).ToList(); // Tag, Betrag, Text

        public BudgetForm() : base(L.T("Budget"))
        {
            var amount = new TextBox { Width = 90, PlaceholderText = L.T("BudgetAmount") }; var text = new TextBox { Width = 220, MaxLength = 80, PlaceholderText = L.T("BudgetWhat") };
            ComboBox way = Combo(110, 0, L.T("BudgetOut"), L.T("BudgetIn"));
            _list.Columns.Add(L.T("HubDate"), 90); _list.Columns.Add(L.T("BudgetWhat"), 220); _list.Columns.Add(L.T("BudgetAmount"), 100, HorizontalAlignment.Right);
            T.Controls.Add(Row(Small("‹", () => { _month = _month.AddMonths(-1); Fill(); }), _title, Small("›", () => { _month = _month.AddMonths(1); Fill(); })));
            T.Controls.Add(_list); T.Controls.Add(_sum);
            T.Controls.Add(Row(way, amount, text));
            T.Controls.Add(Row(Btn(L.T("DeadlineAdd"), () =>
            {
                double v; try { v = Answers.Number(amount.Text.Replace(" ", "").Replace("€", "")); } catch (FormatException) { amount.Focus(); return; }
                DateTime day = _month.Year == DateTime.Today.Year && _month.Month == DateTime.Today.Month ? DateTime.Today : _month;
                _all.Add(new[] { DayTools.Key(day), (way.SelectedIndex == 0 ? -v : v).ToString("0.00", CultureInfo.InvariantCulture), text.Text.Trim().Replace('\t', ' ').Length == 0 ? "-" : text.Text.Trim().Replace('\t', ' ') });
                amount.Text = text.Text = ""; Keep(); amount.Focus();
            }), Btn(L.T("Remove"), () => { if (_list.SelectedItems.Count > 0) { _all.Remove((string[])_list.SelectedItems[0].Tag); Keep(); } }), Btn("CSV…", Export)));
            Finish(); Fill();
        }
        private static Button Small(string text, Action click) { Button b = Btn(text, click); b.MinimumSize = new Size(36, 30); return b; }
        private static double Value(string[] r) { return double.Parse(r[1], CultureInfo.InvariantCulture); }
        private void Keep() { ToolBox.Write(DayTools.Budget, string.Join("\n", _all.Select(r => string.Join("\t", r)))); Fill(); }
        private void Fill()
        {
            _title.Text = _month.ToString("MMMM yyyy", L.Culture);
            _list.Items.Clear();
            List<string[]> rows = _all.Where(r => r[0].StartsWith(_month.ToString("yyyy-MM", CultureInfo.InvariantCulture), StringComparison.Ordinal)).OrderBy(r => r[0], StringComparer.Ordinal).ToList();
            foreach (string[] r in rows) _list.Items.Add(new ListViewItem(new[] { DayTools.Day(r[0], out DateTime d) ? d.ToString("d", L.Culture) : r[0], r[2], Value(r).ToString("N2", L.Culture) }) { Tag = r });
            _sum.Text = L.T("BudgetSum", rows.Where(r => Value(r) > 0).Sum(Value).ToString("N2", L.Culture), Math.Abs(rows.Where(r => Value(r) < 0).Sum(Value)).ToString("N2", L.Culture), rows.Sum(Value).ToString("N2", L.Culture));
        }
        private void Export()
        {
            using (var dialog = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "GirAncora.csv" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                // Formelzeichen am Anfang entschärfen: Tabellenprogramme würden sie sonst ausführen.
                string Cell(string t) { return "\"" + ((t.Length > 0 && "=+-@".IndexOf(t[0]) >= 0 ? "'" : "") + t).Replace("\"", "\"\"") + "\""; }
                try { File.WriteAllText(dialog.FileName, string.Join("\r\n", _all.OrderBy(r => r[0], StringComparer.Ordinal).Select(r => r[0] + ";" + Value(r).ToString("0.00", L.Culture) + ";" + Cell(r[2]))) + "\r\n", new UTF8Encoding(true)); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Dialogs.Error(this, ex.Message); }
            }
        }
    }

    // ---------------------------------------------------------------------- Lernzeit

    internal static class StudyClock
    {
        private static DateTime? _since;
        public static string Subject { get; private set; }
        public static bool Running => _since != null;
        public static string Live => _since is DateTime s ? Subject + "  " + Alarms.Format(TimeSpan.FromSeconds(Math.Floor((DateTime.UtcNow - s).TotalSeconds))) : null;

        private static IEnumerable<(DateTime Day, string Subject, TimeSpan Time)> Log()
        {
            foreach (string[] p in ToolBox.Lines(DayTools.Study).Select(l => l.Split('\t')))
                if (p.Length == 3 && DayTools.Day(p[0], out DateTime d) && int.TryParse(p[1], out int seconds)) yield return (d, p[2], TimeSpan.FromSeconds(seconds));
        }
        public static List<string> Subjects => Log().OrderByDescending(l => l.Day).Select(l => l.Subject).Distinct().Take(12).ToList();
        public static TimeSpan Between(DateTime from, DateTime to, string subject = null) { return TimeSpan.FromSeconds(Log().Where(l => l.Day >= from && l.Day < to && (subject == null || l.Subject == subject)).Sum(l => l.Time.TotalSeconds)); }
        public static void Start(string subject) { Stop(); Subject = subject; _since = DateTime.UtcNow; }
        public static void Stop()
        {
            if (!(_since is DateTime since)) return;
            _since = null;
            int seconds = (int)(DateTime.UtcNow - since).TotalSeconds;
            if (seconds < 20) return;
            var sums = Log().Append((DateTime.Today, Subject, TimeSpan.FromSeconds(seconds))).Where(l => l.Item1 > DateTime.Today.AddYears(-2)).GroupBy(l => (l.Item1, l.Item2));
            ToolBox.Write(DayTools.Study, string.Join("\n", sums.Select(g => DayTools.Key(g.Key.Item1) + "\t" + (int)g.Sum(l => l.Item3.TotalSeconds) + "\t" + g.Key.Item2)));
        }
    }

    internal sealed class StudyForm : MiniForm
    {
        private readonly Timer _tick = new Timer { Interval = 1000 };
        private readonly Label _now = new Label { AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 14, FontStyle.Bold), Margin = new Padding(3, 8, 3, 3) }, _sums = new Label { AutoSize = true, UseMnemonic = false, Margin = new Padding(3, 8, 3, 3) };
        public StudyForm() : base(L.T("StudyTime"))
        {
            var subject = new ComboBox { Width = 260, MaxLength = 40 };
            subject.Items.AddRange(StudyClock.Subjects.ToArray()); subject.Text = StudyClock.Subject ?? StudyClock.Subjects.FirstOrDefault() ?? "";
            Button go = null;
            go = Btn(L.T("AlarmStart"), () => { if (StudyClock.Running) StudyClock.Stop(); else StudyClock.Start(subject.Text.Trim().Replace('\t', ' ') is string t && t.Length > 0 ? t : L.T("StudyDefault")); Fill(); });
            void Tick() { _now.Text = StudyClock.Live ?? ""; go.Text = StudyClock.Running ? L.T("StudyStop") : L.T("AlarmStart"); subject.Enabled = !StudyClock.Running; }
            T.Controls.Add(Hint(L.T("StudyHint"))); T.Controls.Add(Row(subject, go)); T.Controls.Add(_now); T.Controls.Add(_sums);
            _tick.Tick += (s, e) => Tick(); _tick.Start(); go.Click += (s, e) => Tick();
            FormClosed += (s, e) => _tick.Dispose();
            Finish(); Fill(); Tick();
        }
        private void Fill()
        {
            DateTime today = DateTime.Today, week = DayTools.WeekStart(today);
            _sums.Text = string.Join("\r\n", StudyClock.Subjects.Take(8).Select(x => x + ":  " + L.T("StudySum", DayTools.Hours(StudyClock.Between(today, today.AddDays(1), x)), DayTools.Hours(StudyClock.Between(week, week.AddDays(7), x)))));
        }
    }

    // ---------------------------------------------------------------------- Einkaufsliste

    /// <summary>Eine gewöhnliche Aufgabenliste mit dem Namen "Einkaufsliste", dadurch auch über Datenordner oder Nextcloud gemeinsam.</summary>
    internal static class ShoppingList
    {
        private static TaskList Find() { return TaskStore.Lists.Find(l => string.Equals(l.Name, L.T("Shopping"), StringComparison.CurrentCultureIgnoreCase)); }

        public static void Add()
        {
            if (TaskStore.Lists.Count == 0 && !TaskStore.Allowed) return;
            using (var form = new LinesForm(L.T("Shopping"), L.T("ShoppingHint"), ""))
            {
                if (form.ShowDialog() != DialogResult.OK) return;
                TaskList list = Find();
                if (list == null) { string before = LocalState.Current.TaskList; list = TaskStore.AddList(L.T("Shopping"), TaskPlace.Local); LocalState.Current.TaskList = before; }
                foreach (string line in form.Value.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0)) _ = TaskStore.Store(list, new TaskItem { Id = Guid.NewGuid().ToString(), List = list.Id, Title = line });
            }
        }

        public static List<DockItem> Read()
        {
            var items = new List<DockItem>();
            Helpers.Ui.Send(_ =>
            {
                if (Find() is TaskList list) foreach (TaskItem t in TaskStore.Sort(TaskStore.Items(list)).Where(t => !t.Done).Take(24)) { TaskItem one = t; items.Add(Entry(one.Title, DayTools.Shopping, x => { TaskStore.Toggle(one); return "✓ " + one.Title; }, true)); }
                items.Add(Entry(L.T("ShoppingAdd"), "Plus", x => { Add(); return null; }, true));
            }, null);
            return items;
        }
    }

    // ---------------------------------------------------------------------- Adventskalender

    /// <summary>24 Türchen; dahinter stecken die gezeichneten Symbole von GirAncora in Weihnachtsfarben. Aufmachen geht erst am Tag.</summary>
    internal sealed class AdventForm : MiniForm
    {
        private static readonly int[] Places = { 7, 19, 3, 14, 22, 10, 1, 17, 12, 5, 24, 8, 20, 15, 2, 11, 23, 6, 18, 9, 13, 4, 21, 16 };
        private readonly HashSet<string> _open = new HashSet<string>(ToolBox.Lines("Advent." + Year));
        private static int Year => DateTime.Today.Year;

        public AdventForm() : base(L.T("Advent"))
        {
            var board = new Canvas(480, 330, L.T("Advent"), Draw) { Cursor = Cursors.Hand };
            board.MouseClick += (s, e) =>
            {
                int day = Places[Math.Clamp(e.Y * 4 / board.Height, 0, 3) * 6 + Math.Clamp(e.X * 6 / board.Width, 0, 5)];
                if (DateTime.Today < new DateTime(Year, 12, day)) { Helpers.Say(L.T("AdventEarly"), 2.5); return; }
                if (_open.Add(day.ToString())) ToolBox.Write("Advent." + Year, string.Join("\n", _open));
                board.Invalidate();
            };
            T.Controls.Add(board);
            T.Controls.Add(Hint(DateTime.Today.Month == 12 ? L.T("AdventHint") : L.T("AdventWait", (new DateTime(Year, 12, 1) - DateTime.Today).Days), 460));
            Finish();
        }

        private void Draw(Graphics g, Size size)
        {
            float w = size.Width / 6f, h = size.Height / 4f;
            Gadget[] all = GirAncora.Gadgets.All;
            using (var back = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(Point.Empty, size), Color.FromArgb(0x0E, 0x3B, 0x24), Color.FromArgb(0x5C, 0x12, 0x18), 60f)) g.FillRectangle(back, 0, 0, size.Width, size.Height);
            using (var font = new Font("Segoe UI", h * .3f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                for (int i = 0; i < 24; i++)
                {
                    int day = Places[i];
                    var box = new RectangleF(i % 6 * w + 4, i / 6 * h + 4, w - 8, h - 8);
                    bool open = _open.Contains(day.ToString());
                    using (var door = new SolidBrush(open ? Color.FromArgb(0xFB, 0xF1, 0xD6) : i % 2 == 0 ? Color.FromArgb(0xB3, 0x24, 0x2C) : Color.FromArgb(0x1E, 0x6B, 0x3C))) g.FillRectangle(door, box);
                    using (var edge = new Pen(Color.FromArgb(0xE2, 0xB9, 0x4B), 2)) g.DrawRectangle(edge, box.X, box.Y, box.Width, box.Height);
                    if (!open) { g.DrawString(day.ToString(), font, Brushes.White, box, f); continue; }
                    System.Drawing.Drawing2D.GraphicsState state = g.Save();
                    g.TranslateTransform(box.X + box.Width / 2, box.Y + box.Height / 2);
                    float k = Math.Min(box.Width, box.Height) / 74f; g.ScaleTransform(k, k);
                    Color ink = day % 2 == 0 ? Color.FromArgb(0xB3, 0x24, 0x2C) : Color.FromArgb(0x1E, 0x6B, 0x3C);
                    using (var pen = new Pen(ink, 5) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round, LineJoin = System.Drawing.Drawing2D.LineJoin.Round }) using (var brush = new SolidBrush(ink)) all[(day * 7 + Year) % all.Length].Draw(new DirectInk(g), pen, brush);
                    g.Restore(state);
                }
        }
    }

    // ---------------------------------------------------------------------- Akku-Pflege

    internal static class BatteryGuard
    {
        private static int _told; // 1 = voll genug, 2 = bald leer
        public static bool On => ToolBox.Flag(DayTools.Care);
        public static void Check()
        {
            if (!On) return;
            PowerStatus p = SystemInformation.PowerStatus;
            if ((p.BatteryChargeStatus & (BatteryChargeStatus.NoSystemBattery | BatteryChargeStatus.Unknown)) != 0 || p.BatteryLifePercent > 1) return;
            bool plugged = p.PowerLineStatus == PowerLineStatus.Online;
            int percent = (int)Math.Round(p.BatteryLifePercent * 100), now = plugged && percent >= 80 ? 1 : !plugged && percent <= 20 ? 2 : 0;
            if (now == _told) return;
            _told = now;
            if (now != 0) Quiet.Notice(L.T("BatteryCare"), now == 1 ? L.T("BatteryCareFull", percent) : L.T("BatteryCareLow", percent));
        }
    }

    internal sealed class CareForm : MiniForm
    {
        public CareForm() : base(L.T("BatteryCare"))
        {
            Toggle on = null;
            on = Check(L.T("BatteryCareOn"), BatteryGuard.On, () => ToolBox.Write(DayTools.Care, on.Checked ? "1" : null));
            T.Controls.Add(on); T.Controls.Add(Hint(L.T("BatteryCareHint")));
            Button report = null;
            report = Btn(L.T("BatteryCareReport"), async () =>
            {
                report.Enabled = false;
                string file = Path.Combine(Path.GetTempPath(), "GirAncora-Akku.html");
                await System.Threading.Tasks.Task.Run(() => ToolBox.Ask(Path.Combine(Environment.SystemDirectory, "powercfg.exe"), 30, null, "/batteryreport", "/output", file));
                if (!IsDisposed) report.Enabled = true;
                if (File.Exists(file)) ToolBox.Start(file); else Helpers.Say(L.T("BatteryCareNone"), 4);
            });
            T.Controls.Add(report);
            Finish();
        }
    }
}
