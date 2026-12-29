using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Seite "Ruhe und Pausen".</summary>
    internal sealed partial class SettingsForm
    {
        private void Head(TableLayoutPanel t, string text) { Wide(t, new Label { Text = text, AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold), Margin = new Padding(3, t.RowCount == 0 ? 2 : 14, 3, 4) }); }
        private void Hint(TableLayoutPanel t, string text) { Wide(t, new Label { Text = text, AutoSize = true, Tag = "hinweis", MaximumSize = new Size(440, 0), Margin = new Padding(3, 0, 3, 4) }); }

        /// <summary>Finger und Stift; der Griff gilt nur für diesen PC.</summary>
        private void FillTouch(TableLayoutPanel t)
        {
            LocalState local = LocalState.Current;
            Combo(t, L.T("MiniDock"), local.Mini, v =>
                {
                    // Neu eingeschaltet: Das große Dock soll Platz machen, sonst hätte das kleine keinen Sinn. Danach frei einstellbar.
                    if (local.Mini == EdgeMode.Off && (EdgeMode)v != EdgeMode.Off && Result.AlwaysOpen && Result.Layer == DockLayer.Front && !Policy.Current.IsLocked("HideOnFocusLoss") && !Policy.Current.IsLocked("HideAfterLaunch")) Result.AlwaysOpen = false;
                    local.Mini = (EdgeMode)v; local.Save();
                },
                new[] { new Choice { Value = EdgeMode.Off, Text = L.T("DoNotUse") }, new Choice { Value = EdgeMode.Left, Text = L.T("EdgeLeft") }, new Choice { Value = EdgeMode.Right, Text = L.T("EdgeRight") },
                new Choice { Value = EdgeMode.Top, Text = L.T("EdgeTop") }, new Choice { Value = EdgeMode.Bottom, Text = L.T("EdgeBottom") } });
            Head(t, L.T("TouchHead"));
            Combo(t, L.T("Grip"), local.Grip, v => { local.Grip = (EdgeMode)v; local.Save(); },
                new[] { new Choice { Value = EdgeMode.Off, Text = L.T("DoNotUse") }, new Choice { Value = EdgeMode.Left, Text = L.T("EdgeLeft") }, new Choice { Value = EdgeMode.Right, Text = L.T("EdgeRight") },
                new Choice { Value = EdgeMode.Top, Text = L.T("EdgeTop") }, new Choice { Value = EdgeMode.Bottom, Text = L.T("EdgeBottom") } });
            Number(t, L.T("TouchPercent"), Result.TouchPercent, 100, 250, v => Result.TouchPercent = v);
        }

        private void FillFocus(TableLayoutPanel t)
        {
            if (Features.On(Features.Focus))
            {
                Head(t, L.T("Quiet"));
                Hint(t, L.T("QuietHint"));
                Check(t, L.T("QuietSchedule"), Result.QuietSchedule, v => Result.QuietSchedule = v);
                Period(t);
                Check(t, L.T("QuietInEvents"), Result.QuietInEvents, v => Result.QuietInEvents = v);
                Check(t, L.T("QuietWithWindows"), Result.QuietWithWindows, v => Result.QuietWithWindows = v);
                Head(t, L.T("Pomodoro"));
                Number(t, L.T("PomoWorkMinutes"), Result.PomoWork, 1, 180, v => Result.PomoWork = v);
                Number(t, L.T("PomoShortMinutes"), Result.PomoShort, 1, 60, v => Result.PomoShort = v);
                Number(t, L.T("PomoLongMinutes"), Result.PomoLong, 1, 120, v => Result.PomoLong = v);
                Number(t, L.T("PomoRounds"), Result.PomoRounds, 1, 12, v => Result.PomoRounds = v);
                Check(t, L.T("PomoQuiet"), Result.PomoQuiet, v => Result.PomoQuiet = v);
                if (Features.On(Features.Monitors)) Check(t, L.T("PomoDim"), Result.PomoDim, v => Result.PomoDim = v);
                Head(t, L.T("BreakTitle"));
                Number(t, L.T("BreakEvery"), Result.BreakEvery, 0, 240, v => Result.BreakEvery = v);
            }
            if (!Features.On(Features.Monitors)) return;
            Head(t, L.T("DimOthers"));
            Check(t, L.T("DimFullscreen"), Result.DimFullscreen, v => Result.DimFullscreen = v);
            Number(t, L.T("DimLevel"), Result.DimLevel, 20, 95, v => Result.DimLevel = v);
            Hint(t, L.T("DimHint"));
        }

        /// <summary>Von, bis und Wochentage für "Nicht stören".</summary>
        private void Period(TableLayoutPanel t)
        {
            if (!DockRule.TryPeriod(Result.QuietTime, out TimeSpan from, out TimeSpan to)) { from = TimeSpan.FromHours(22); to = TimeSpan.FromHours(7); }
            DateTimePicker Time(TimeSpan at, string name) => new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = L.Culture.DateTimeFormat.ShortTimePattern, ShowUpDown = true, Width = 90, Value = DateTime.Today + at, AccessibleName = name };
            DateTimePicker start = Time(from, L.T("QuietFrom")), end = Time(to, L.T("QuietTo"));
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            row.Controls.Add(start); row.Controls.Add(new Label { Text = "–", AutoSize = true, Margin = new Padding(2, 6, 2, 0) }); row.Controls.Add(end);
            if (Allow("QuietTime", start, end)) Row(t, "   " + L.T("QuietTime"), row);
            _apply.Add(() => Result.QuietTime = start.Value.ToString("HH:mm", CultureInfo.InvariantCulture) + "-" + end.Value.ToString("HH:mm", CultureInfo.InvariantCulture));
            CanReset("Result.QuietTime", start, v => { if (DockRule.TryPeriod((string)v, out TimeSpan a, out TimeSpan b)) { start.Value = DateTime.Today + a; end.Value = DateTime.Today + b; } });

            var days = new FlowLayoutPanel { AutoSize = true, MaximumSize = new Size(440, 0), Margin = new Padding(14, 0, 0, 4) };
            var boxes = new Dictionary<int, CheckBox>();
            for (int i = 0; i < 7; i++)
            {
                int day = ((int)L.Culture.DateTimeFormat.FirstDayOfWeek + i) % 7;
                var box = new Toggle { Text = L.Culture.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)day), AccessibleName = L.Culture.DateTimeFormat.GetDayName((DayOfWeek)day), Checked = (Result.QuietDays & 1 << day) != 0, AutoSize = true, Margin = new Padding(3, 4, 8, 0) };
                boxes[day] = box; days.Controls.Add(box);
            }
            if (Allow("QuietDays", boxes.Values.ToArray())) Wide(t, days);
            _apply.Add(() => Result.QuietDays = boxes.Sum(b => b.Value.Checked ? 1 << b.Key : 0));
            CanReset("Result.QuietDays", days, v => { foreach (KeyValuePair<int, CheckBox> b in boxes) b.Value.Checked = ((int)v & 1 << b.Key) != 0; });
        }
    }
}
