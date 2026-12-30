using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace GirAncora
{
    /// <summary>Symbole, die etwas anzeigen: Auslastung, Akkus, Weltuhr, Nicht stören und Pomodoro.</summary>
    internal sealed partial class DockForm
    {
        private string _live = "";

        private bool Shows(string action) { return _cells.Any(c => c.Item.Kind == ItemKind.System && c.Item.Target == action); }

        /// <summary>Mehrmals je Sekunde: das Nötige anfordern und nur bei sichtbaren Änderungen neu zeichnen.</summary>
        private void WatchDisplays()
        {
            if (!Visible) return;
            if (Shows(SysLoad.Action)) SysLoad.Want();
            if (Shows(Batteries.Action) || S.HubDevices && Features.On(Features.Displays)) Batteries.Want();
            string now = "";
            if (Pomodoro.Now != Pomodoro.Phase.Off) now = Pomodoro.Remaining;
            if (Shows(Quiet.Action)) now += "|" + Quiet.Active + (Quiet.Until is DateTime u ? ((int)(u - DateTime.UtcNow).TotalMinutes).ToString() : "");
            if (Shows(WorldClock.Action)) now += "|" + DateTime.UtcNow.Minute + WorldClock.Places.Count;
            if (now == _live) return;
            _live = now;
            if (!_anim.Enabled) Render();
        }

        private void DisplaysChanged()
        {
            try { if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(() => { if (Visible && !_anim.Enabled && (Shows(SysLoad.Action) || Shows(Batteries.Action) || S.HubDevices)) Render(); })); }
            catch (InvalidOperationException) { } // das Dock schließt gerade
        }

        private void DisplaysOn(bool on)
        {
            if (on) { SysLoad.Changed += DisplaysChanged; Batteries.Changed += DisplaysChanged; Quiet.Changed += Redraw; Pomodoro.Changed += Redraw; }
            else { SysLoad.Changed -= DisplaysChanged; Batteries.Changed -= DisplaysChanged; Quiet.Changed -= Redraw; Pomodoro.Changed -= Redraw; }
        }

        /// <summary>Beschriftung unter der Maus; null = wie sonst.</summary>
        private static string DisplayLabel(DockItem item)
        {
            if (item.Kind != ItemKind.System) return null;
            if (item.Target.StartsWith(Countdown.Prefix, StringComparison.Ordinal)) return item.Name + "\n" + Countdown.Text(item.Target);
            if (item.Target == Helpers.Weather && Storms.Now is List<StormWarning> storms && storms.Count > 0) return item.Name + "\n" + string.Join("\n", storms.Take(3).Select(w => "⚠ " + w.Title + "  " + Storms.Span(w)));
            switch (item.Target)
            {
                case SysLoad.Action: return SysLoad.Now.Ram < 0 ? item.Name : SysLoad.Text();
                case Batteries.Action: return Batteries.Text();
                case WorldClock.Action: return WorldClock.Text();
                case Quiet.Action: return item.Name + "  ·  " + Quiet.Text();
                case Pomodoro.Action: return Pomodoro.Now == Pomodoro.Phase.Off ? item.Name : Pomodoro.NameOf(Pomodoro.Now) + "  ·  " + Pomodoro.Remaining;
                default: return Gadgets.Of(item.Target)?.Live?.Invoke() is string live ? item.Name + "  ·  " + live : null;
            }
        }

        private bool DrawDisplay(Graphics g, DockItem item, RectangleF box, float opacity)
        {
            if (item.Kind != ItemKind.System) return false;
            float s = box.Width;
            Color Safe(Color c) => _colors.HighContrast ? _colors.Accent : Contrast.Ensure(c, _colors.Back, _colors.Text, Contrast.Graphic);
            void Icon(string action, float share) { float w = s * share; SystemIcons.Draw(g, action, SystemIcons.StyleFor(S, Design), new RectangleF(box.X + (s - w) / 2, box.Y + (s - w) / 2, w, w), _colors.Accent, opacity); }
            void Ring(float inset, float width, double share, Color color)
            {
                RectangleF r = RectangleF.Inflate(box, -s * inset - s * width / 2, -s * inset - s * width / 2);
                using (var track = new Pen(Color.FromArgb((int)(50 * opacity), TextColor), s * width)) g.DrawEllipse(track, r);
                if (share > 0.004) using (var pen = new Pen(Color.FromArgb((int)(255 * opacity), color), s * width) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(pen, r, -90, (float)(360 * Math.Min(1, share)));
            }
            if (Countdown.DayOf(item.Target) is DateTime until)
            {
                int left = (until - DateTime.Today).Days;
                DrawTile(g, box, opacity);
                int a = (int)(255 * opacity);
                string number = Math.Abs(left).ToString();
                DrawLine(g, left == 0 ? "★" : number, new RectangleF(box.X, box.Y + s * 0.10f, s, s * 0.56f), s * (number.Length > 3 ? 0.30f : number.Length > 2 ? 0.38f : 0.48f), Color.FromArgb(a, left == 0 ? _colors.Accent : TextColor), true);
                DrawLine(g, left == 0 ? L.T("Today") : left == 1 ? L.T("CountdownOne") : left > 0 ? L.T("CountdownUnit") : L.T("CountdownAgo"), new RectangleF(box.X, box.Y + s * 0.64f, s, s * 0.26f), s * 0.17f, Color.FromArgb(a * 8 / 10, TextColor), false);
                return true;
            }
            switch (item.Target)
            {
                case SysLoad.Action:
                {
                    // von außen nach innen: Prozessor, Arbeitsspeicher, Netz, Grafik
                    SysLoad.Sample now = SysLoad.Now;
                    double[] values = now.Gpu < 0 ? new[] { now.Cpu, now.Ram, now.Net } : new[] { now.Cpu, now.Ram, now.Net, now.Gpu };
                    for (int i = 0; i < values.Length; i++) Ring(0.01f + i * 0.115f, 0.085f, values[i], Safe(LoadForm.Colors[i]));
                    return true;
                }
                case Batteries.Action:
                {
                    DeviceBattery low = Batteries.Lowest;
                    if (low == null) { Icon(item.Target, 1); return true; }
                    Ring(0, 0.06f, low.Percent / 100.0, Safe(BatteriesForm.ColorOf(low.Percent)));
                    Icon(item.Target, 0.68f);
                    return true;
                }
                case WorldClock.Action:
                    StyleIcons.Hard(g, SystemIcons.StyleFor(S, Design), box, opacity, (f, r, o) => WorldClock.Draw(f, r, o, _colors.Accent));
                    return true;
                case Quiet.Action:
                    if (!Quiet.Active) { Icon(item.Target, 1); return true; }
                    Ring(0, 0.06f, 1, Safe(Color.FromArgb(0x7A, 0x6F, 0xE0)));
                    Icon(item.Target, 0.68f);
                    return true;
                case Pomodoro.Action:
                    if (Pomodoro.Now == Pomodoro.Phase.Off) { Icon(item.Target, 1); return true; }
                    Ring(0, 0.06f, 1 - Pomodoro.Share, Safe(Pomodoro.Now == Pomodoro.Phase.Work ? Color.FromArgb(0xD8, 0x4A, 0x38) : Color.FromArgb(0x2E, 0x9E, 0x5B)));
                    Icon(item.Target, 0.68f);
                    return true;
                default: return false;
            }
        }

        private bool HubDevice => S.HubDevices && Features.On(Features.Displays) && Batteries.LowestDevice != null;

        /// <summary>Zusätzliche Zeilen der Mitte.</summary>
        private void AddHubRows(Graphics g, float r, Color color, Action<float, Action<float, float>> row)
        {
            if (Pomodoro.Now != Pomodoro.Phase.Off)
                row(0.27f, (y, h) => DrawLine(g, (Pomodoro.Now == Pomodoro.Phase.Work ? "● " : "○ ") + Pomodoro.Remaining, new RectangleF(-r, y - h * 0.66f, r * 2, h * 1.32f), h * 0.84f, color, true, Chord(r, Math.Abs(y) + h * 0.34f) * 0.88f));
            if (Times.Now != null)
                row(0.27f, (y, h) => DrawLine(g, "● " + DayTools.Hours(Times.Elapsed), new RectangleF(-r, y - h * 0.66f, r * 2, h * 1.32f), h * 0.84f, color, true, Chord(r, Math.Abs(y) + h * 0.34f) * 0.92f)); // ohne Kunden, das Dock sehen auch andere
            if (HubDevice)
            {
                DeviceBattery b = Batteries.LowestDevice;
                row(0.22f, (y, h) => DrawLine(g, b.Name + "  " + b.Percent + " %", new RectangleF(-r, y - h * 0.66f, r * 2, h * 1.32f), h * 0.80f, Color.FromArgb(210, color), false, Chord(r, Math.Abs(y) + h * 0.34f) * 0.86f));
            }
        }
    }
}
