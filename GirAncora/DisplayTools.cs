using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Weitere Anzeigen: Internet-Tempo, Bildschirmzeit, Sonne und Mond, Pollenflug, Wechselkurse, Regenradar, Wetter anderer Orte. Ins Netz geht jede nur, wenn man sie öffnet.</summary>
    internal static class DisplayTools
    {
        public const string Speed = "NetSpeed", Screen = "ScreenTime", Sky = "SunMoon", Pollen = "Pollen", Rates = "Rates", Radar = "RainRadar", Places = "WeatherPlaces";
        private static Gadget New(string action, Func<string> name, int rgb, Action open, Action<GlyphInk, Pen, SolidBrush> draw, Func<string> live = null, string feature = null) { return new Gadget { Action = action, Feature = feature ?? Features.Displays, Name = name, Rgb = rgb, Group = 3, Open = open, Draw = draw, Live = live }; }

        internal static readonly Gadget[] Gadgets =
        {
            New(Speed, () => L.T("NetSpeed"), 0x2A6FB0, () => MiniForm.Open<SpeedForm>(), (g, pen, brush) => { g.DrawArc(pen, -26, -20, 52, 52, 160, 220); g.DrawLine(pen, 0, 6, 14, -10); g.FillEllipse(brush, -5, 1, 10, 10); }),
            New(Screen, () => L.T("ScreenTime"), 0x5B5FC7, () => MiniForm.Open<ScreenTimeForm>(), (g, pen, brush) => { g.DrawRectangle(pen, -28, -22, 56, 36); g.DrawLine(pen, -12, 24, 12, 24); g.DrawEllipse(pen, -11, -15, 22, 22); g.DrawLine(pen, 0, -4, 0, -11); g.DrawLine(pen, 0, -4, 6, -4); }, () => ScreenTime.Live),
            New(Sky, () => L.T("SunMoon"), 0x2F3E6B, () => MiniForm.Open<SkyForm>(), (g, pen, brush) => { g.DrawArc(pen, -26, -14, 32, 32, 60, 290); g.DrawArc(pen, -14, -20, 30, 30, 110, 170); g.FillEllipse(brush, 12, -20, 12, 12); g.DrawLine(pen, 18, 6, 18, 12); g.DrawLine(pen, 26, -2, 28, 2); }, () => Moon.Name(DateTime.UtcNow)),
            New(Pollen, () => L.T("Pollen"), 0xB59A1E, () => MiniForm.Open<PollenForm>(), (g, pen, brush) => { for (int i = 0; i < 5; i++) { double a = i * Math.PI * 2 / 5 - Math.PI / 2; g.DrawEllipse(pen, (float)Math.Cos(a) * 13 - 9, (float)Math.Sin(a) * 13 - 13, 18, 18); } g.FillEllipse(brush, -5, -9, 10, 10); g.FillEllipse(brush, 18, 18, 6, 6); g.FillEllipse(brush, -26, 20, 6, 6); }, null, Features.Weather),
            New(Rates, () => L.T("Rates"), 0x3A7D44, () => MiniForm.Open<RatesForm>(), (g, pen, brush) => { g.DrawLines(pen, new[] { P(-26, 14), P(-12, -2), P(0, 8), P(24, -18) }); g.DrawLines(pen, new[] { P(11, -19), P(25, -19), P(25, -5) }); g.DrawLine(pen, -26, 26, 26, 26); }),
            New(Radar, () => L.T("RainRadar"), 0x1F7A8C, () => MiniForm.Open<RadarForm>(), (g, pen, brush) => { g.DrawArc(pen, -24, -18, 24, 24, 130, 190); g.DrawArc(pen, -8, -26, 28, 28, 200, 190); g.DrawLine(pen, -18, 6, 20, 6); foreach (int x in new[] { -14, 0, 14 }) g.DrawLine(pen, x, 14, x - 5, 26); }, null, Features.Weather),
            new Gadget { Action = Places, Feature = Features.Weather, Name = () => L.T("WeatherPlaces"), Rgb = 0x2E86C1, Group = 3, Ring = PlaceWeather.Read, Empty = () => L.T("WeatherPlacesNone"), Ready = () => ToolBox.Lines(Places).Count > 0,
                Setup = () => LinesForm.Edit(Places, L.T("WeatherPlaces"), L.T("WeatherPlacesHint")),
                Draw = (g, pen, brush) => { g.DrawBezier(pen, 0, 26, -34, -10, -16, -28, 0, -28); g.DrawBezier(pen, 0, 26, 34, -10, 16, -28, 0, -28); g.FillEllipse(brush, -7, -15, 14, 14); } }
        };

        internal static HttpClient Client(int seconds)
        {
            var http = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate }) { Timeout = TimeSpan.FromSeconds(seconds) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("GirAncora/" + Updates.Installed + " (+https://github.com/itmkoeln/GirAncora)");
            return http;
        }
        internal static bool Offline(Exception ex) { return ex is HttpRequestException || ex is TaskCanceledException || ex is IOException || ex is JsonException || ex is System.Xml.XmlException || ex is KeyNotFoundException || ex is InvalidOperationException || ex is FormatException || ex is ArgumentException; }
        internal static Label Source(string text) { return new Label { Text = text, AutoSize = true, Tag = "hinweis", MaximumSize = new Size(420, 0), Margin = new Padding(3, 8, 3, 3) }; }
    }

    // ---------------------------------------------------------------------- Internet-Tempo

    internal sealed class SpeedForm : MiniForm
    {
        // eine alte Ausgabe von GirAncora: liegt fest, enthält nichts Persönliches und wird nur gemessen, nicht gespeichert
        private const string Sample = "https://github.com/itmkoeln/GirAncora-Releases/releases/download/v1.35.1/GirAncora-1.35.1-ARM64.exe";
        private readonly Label _now = new Label { AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 22, FontStyle.Bold), Text = "–", Margin = new Padding(3, 6, 3, 6) }, _old = new Label { AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
        private readonly Button _go;
        private readonly CancellationTokenSource _stop = new CancellationTokenSource();

        public SpeedForm() : base(L.T("NetSpeed"))
        {
            T.Controls.Add(_now); T.Controls.Add(_go = Btn(L.T("SpeedStart"), Measure)); T.Controls.Add(_old); T.Controls.Add(DisplayTools.Source(L.T("SpeedHint")));
            FormClosed += (s, e) => _stop.Cancel();
            Finish(); Past();
        }
        private void Past() { _old.Text = string.Join("\r\n", ToolBox.Lines(DisplayTools.Speed).AsEnumerable().Reverse().Take(8)); }

        private async void Measure()
        {
            _go.Enabled = false; _now.Text = "…";
            try
            {
                using (HttpClient http = DisplayTools.Client(20))
                {
                    double ping = double.MaxValue;
                    for (int i = 0; i < 4; i++) { long t = Stopwatch.GetTimestamp(); using (await http.SendAsync(new HttpRequestMessage(HttpMethod.Head, "https://github.com/robots.txt"), _stop.Token)) { } if (i > 0) ping = Math.Min(ping, Stopwatch.GetElapsedTime(t).TotalMilliseconds); } // der erste Aufruf baut die Verbindung auf
                    long bytes = 0, begin = 0; double best = 0;
                    using (HttpResponseMessage r = await http.GetAsync(Sample, HttpCompletionOption.ResponseHeadersRead, _stop.Token))
                    using (Stream s = await r.EnsureSuccessStatusCode().Content.ReadAsStreamAsync(_stop.Token))
                    {
                        var buffer = new byte[256 << 10]; long lap = 0, lapAt = Stopwatch.GetTimestamp(); begin = lapAt;
                        int n;
                        while ((n = await s.ReadAsync(buffer, _stop.Token)) > 0)
                        {
                            bytes += n; lap += n;
                            double part = Stopwatch.GetElapsedTime(lapAt).TotalSeconds;
                            if (part >= .5) { best = Math.Max(best, lap * 8 / part / 1e6); _now.Text = (lap * 8 / part / 1e6).ToString("0") + " Mbit/s"; lap = 0; lapAt = Stopwatch.GetTimestamp(); }
                            if (Stopwatch.GetElapsedTime(begin).TotalSeconds > 8) break;
                        }
                        if (best == 0) best = bytes * 8 / Stopwatch.GetElapsedTime(begin).TotalSeconds / 1e6;
                    }
                    _now.Text = best.ToString(best < 10 ? "0.0" : "0", L.Culture) + " Mbit/s, " + ping.ToString("0") + " ms";
                    ToolBox.Write(DisplayTools.Speed, string.Join("\n", ToolBox.Lines(DisplayTools.Speed).TakeLast(29).Append(DateTime.Now.ToString("g", L.Culture) + "   " + _now.Text)));
                    Past();
                }
            }
            catch (Exception ex) when (DisplayTools.Offline(ex)) { if (!IsDisposed) _now.Text = L.T("GitHubOffline"); }
            if (!IsDisposed) _go.Enabled = true;
        }
    }

    // ---------------------------------------------------------------------- Bildschirmzeit

    /// <summary>Zählt nach dem Einschalten je Tag und Programm, wie lange damit gearbeitet wurde. Nur auf diesem PC, 60 Tage.</summary>
    internal static class ScreenTime
    {
        private static Dictionary<string, int> _today;
        private static string _day;
        private static int _unsaved;
        private static bool _hooked;
        public static bool On => ToolBox.Flag("ScreenTime.On");
        public static string Live => On ? DayTools.Hours(TimeSpan.FromSeconds(Of(DateTime.Today).Values.Sum())) : null;

        public static Dictionary<string, int> Of(DateTime day)
        {
            string key = DayTools.Key(day);
            if (key == _day && _today != null) return _today;
            var result = new Dictionary<string, int>();
            foreach (string[] p in ToolBox.Lines(DisplayTools.Screen).Select(l => l.Split('\t')).Where(p => p.Length == 3 && p[0] == key)) if (int.TryParse(p[1], out int s)) result[p[2]] = s;
            return result;
        }

        /// <summary>Alle 30 Sekunden.</summary>
        public static void Tick()
        {
            if (!On || !Features.On(Features.Displays)) return;
            if (!_hooked) { _hooked = true; Application.ApplicationExit += (s, e) => Save(); }
            string key = DayTools.Key(DateTime.Today);
            if (_day != key) { Save(); _today = Of(DateTime.Today); _day = key; }
            if (Native.IdleSeconds() > 180 || !(AppWindows.ForegroundProgram() is string path)) return;
            string name = Path.GetFileNameWithoutExtension(path);
            _today[name] = _today.GetValueOrDefault(name) + 30;
            if (++_unsaved >= 10) Save();
        }
        public static void Save()
        {
            _unsaved = 0;
            if (_day == null || _today == null) return;
            string oldest = DayTools.Key(DateTime.Today.AddDays(-60));
            ToolBox.Write(DisplayTools.Screen, string.Join("\n", ToolBox.Lines(DisplayTools.Screen).Where(l => string.CompareOrdinal(l, oldest) > 0 && !l.StartsWith(_day, StringComparison.Ordinal)).Concat(_today.Select(t => _day + "\t" + t.Value + "\t" + t.Key))));
        }
        public static void Clear() { _today = null; _day = null; ToolBox.Write(DisplayTools.Screen, null); }
    }

    internal sealed class ScreenTimeForm : MiniForm
    {
        public ScreenTimeForm() : base(L.T("ScreenTime"))
        {
            Toggle on = null;
            on = Check(L.T("ScreenTimeOn"), ScreenTime.On, () => ToolBox.Write("ScreenTime.On", on.Checked ? "1" : null));
            Dictionary<string, int> today = ScreenTime.Of(DateTime.Today);
            var chart = new Canvas(420, 130, L.T("HabitsWeek"), (g, size) =>
            {
                Modern.Tones p = Modern.Now();
                int[] sums = Enumerable.Range(0, 7).Select(i => ScreenTime.Of(DateTime.Today.AddDays(i - 6)).Values.Sum()).ToArray();
                int most = Math.Max(3600, sums.Max());
                float w = size.Width / 7f, h = size.Height - size.Height * .32f;
                using (var font = new Font("Segoe UI", size.Height * .1f, GraphicsUnit.Pixel)) using (var text = new SolidBrush(p.Text)) using (var bar = new SolidBrush(ThemedControls.Current?.Accent ?? p.Text)) using (var f = new StringFormat { Alignment = StringAlignment.Center })
                    for (int i = 0; i < 7; i++)
                    {
                        float b = h * sums[i] / most, top = size.Height * .16f + h - b;
                        g.FillRectangle(bar, i * w + w * .22f, top, w * .56f, Math.Max(1, b));
                        if (sums[i] > 0) g.DrawString(DayTools.Hours(TimeSpan.FromSeconds(sums[i])).Replace(" h", ""), font, text, i * w + w / 2, top - size.Height * .15f, f);
                        g.DrawString(DateTime.Today.AddDays(i - 6).ToString("ddd", L.Culture), font, text, i * w + w / 2, size.Height * .86f, f);
                    }
            });
            T.Controls.Add(on); T.Controls.Add(chart);
            T.Controls.Add(Dialogs.Heading(L.T("Today")));
            T.Controls.Add(new Label { AutoSize = true, UseMnemonic = false, Margin = new Padding(3), Text = today.Count == 0 ? "–" : string.Join("\r\n", today.OrderByDescending(t => t.Value).Take(10).Select(t => DayTools.Hours(TimeSpan.FromSeconds(t.Value)) + "   " + t.Key)) });
            T.Controls.Add(Btn(L.T("ScreenTimeClear"), () => { ScreenTime.Clear(); Close(); }));
            T.Controls.Add(DisplayTools.Source(L.T("ScreenTimeHint")));
            Finish();
        }
    }

    // ---------------------------------------------------------------------- Sonne und Mond

    internal static class Moon
    {
        /// <summary>Alter des Mondes als Anteil von 0 (Neumond) über 0,5 (Vollmond) bis 1.</summary>
        public static double Phase(DateTime utc) { double d = (utc - new DateTime(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc)).TotalDays / 29.530588853; return d - Math.Floor(d); }
        public static double Lit(DateTime utc) { return (1 - Math.Cos(Phase(utc) * Math.PI * 2)) / 2; }
        public static string Name(DateTime utc)
        {
            string[] names = L.T("MoonPhases").Split(',');
            return names[(int)Math.Floor(Phase(utc) * 8 + .5) % 8].Trim();
        }
        public static DateTime Next(DateTime utc, double phase) { double wait = phase - Phase(utc); if (wait <= 0) wait += 1; return utc.AddDays(wait * 29.530588853).ToLocalTime(); }

        public static void Draw(Graphics g, RectangleF box, double phase)
        {
            using (var dark = new SolidBrush(Color.FromArgb(0x2A, 0x2E, 0x3A))) g.FillEllipse(dark, box);
            float r = box.Width / 2, cx = box.X + r, cy = box.Y + r, k = (float)Math.Cos(phase * Math.PI * 2);
            using (var lit = new GraphicsPath()) using (var light = new SolidBrush(Color.FromArgb(0xF2, 0xEC, 0xD8)))
            {
                // halber Rand auf der beleuchteten Seite, dann die Schattengrenze als Ellipse zurück
                bool waxing = phase < .5;
                var points = new List<PointF>();
                for (int i = 0; i <= 40; i++) { double a = -Math.PI / 2 + Math.PI * i / 40; points.Add(new PointF(cx + (waxing ? 1 : -1) * (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r)); }
                for (int i = 40; i >= 0; i--) { double a = -Math.PI / 2 + Math.PI * i / 40; points.Add(new PointF(cx + (waxing ? 1 : -1) * (float)Math.Cos(a) * r * k, cy + (float)Math.Sin(a) * r)); }
                lit.AddPolygon(points.ToArray()); g.FillPath(light, lit);
            }
        }
    }

    internal sealed class SkyForm : MiniForm
    {
        public SkyForm() : base(L.T("SunMoon"))
        {
            DateTime now = DateTime.UtcNow;
            var moon = new Canvas(110, 110, Moon.Name(now), (g, size) => Moon.Draw(g, new RectangleF(4, 4, size.Width - 8, size.Height - 8), Moon.Phase(now)));
            T.Controls.Add(Row(moon, new Label { AutoSize = true, Margin = new Padding(14, 20, 3, 3), Text = Moon.Name(now) + "\r\n" + L.T("MoonLit", Math.Round(Moon.Lit(now) * 100)) + "\r\n" + L.T("MoonFull", Moon.Next(now, .5).ToString("d. MMM", L.Culture)) + "\r\n" + L.T("MoonNew", Moon.Next(now, 0).ToString("d. MMM", L.Culture)) }));
            WeatherPlace place = LocalState.Current.Place;
            string sun = L.T("SunNoPlace");
            if (place != null)
            {
                var today = Weather.Sun(DateTime.Today, place.Lat, place.Lon); var tomorrow = Weather.Sun(DateTime.Today.AddDays(1), place.Lat, place.Lon);
                if (today == null) sun = L.T("SunNever");
                else
                {
                    TimeSpan length = today.Value.Set - today.Value.Rise;
                    sun = L.T("SunTimes", today.Value.Rise.ToString("t"), today.Value.Set.ToString("t"), DayTools.Hours(length));
                    if (tomorrow != null) { double more = (tomorrow.Value.Set - tomorrow.Value.Rise - length).TotalMinutes; sun += "\r\n" + (more >= 0 ? L.T("SunLonger", more.ToString("0.0", L.Culture)) : L.T("SunShorter", (-more).ToString("0.0", L.Culture))); }
                }
                T.Controls.Add(Dialogs.Heading(place.Name.Split(',')[0]));
            }
            T.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(380, 0), Text = sun, Margin = new Padding(3) });
            Finish();
        }
    }

    // ---------------------------------------------------------------------- Pollenflug

    internal sealed class PollenForm : MiniForm
    {
        private const string Url = "https://opendata.dwd.de/climate_environment/health/alerts/s31fg.json";
        private static JsonElement? _data;
        private static DateTime _at;
        private readonly ComboBox _where = Combo(400, -1);
        private readonly TableLayoutPanel _rows = new TableLayoutPanel { AutoSize = true, ColumnCount = 3, Margin = new Padding(0, 8, 0, 0) };
        private readonly Label _state = Hint("…");
        private static readonly string[] Kinds = { "Hasel", "Erle", "Esche", "Birke", "Graeser", "Roggen", "Beifuss", "Ambrosia" };

        public PollenForm() : base(L.T("Pollen"))
        {
            T.Controls.Add(_where); T.Controls.Add(_state); T.Controls.Add(_rows); T.Controls.Add(DisplayTools.Source(L.T("PollenSource")));
            _where.SelectedIndexChanged += (s, e) => { ToolBox.Write(DisplayTools.Pollen, _where.Text); Fill(); };
            Finish();
            Shown += async (s, e) =>
            {
                try
                {
                    if (_data == null || DateTime.UtcNow - _at > TimeSpan.FromHours(3)) using (HttpClient http = DisplayTools.Client(15)) using (JsonDocument d = JsonDocument.Parse(await http.GetStringAsync(Url))) { _data = d.RootElement.Clone(); _at = DateTime.UtcNow; }
                    if (IsDisposed) return;
                    _state.Text = _data.Value.GetProperty("last_update").GetString();
                    foreach (JsonElement r in _data.Value.GetProperty("content").EnumerateArray()) _where.Items.Add(NameOf(r));
                    _where.SelectedIndex = Math.Max(0, _where.Items.IndexOf(ToolBox.Read(DisplayTools.Pollen) ?? ""));
                }
                catch (Exception ex) when (DisplayTools.Offline(ex)) { if (!IsDisposed) _state.Text = L.T("GitHubOffline"); }
            };
        }
        private static string NameOf(JsonElement r) { string part = r.GetProperty("partregion_name").GetString(); return r.GetProperty("region_name").GetString() + (string.IsNullOrEmpty(part) ? "" : ", " + part); }

        /// <summary>"0-1" zwischen den Stufen: 0 bis 6.</summary>
        internal static int Level(string text) { string[] p = (text ?? "").Split('-'); return p.All(x => int.TryParse(x, out _)) && p[0].Length > 0 ? p.Sum(int.Parse) + (p.Length == 1 ? int.Parse(p[0]) : 0) : -1; }

        private void Fill()
        {
            JsonElement here = _data.Value.GetProperty("content").EnumerateArray().First(r => NameOf(r) == _where.Text).GetProperty("Pollen");
            string[] names = L.T("PollenKinds").Split(','), levels = L.T("PollenLevels").Split(',');
            _rows.SuspendLayout();
            while (_rows.Controls.Count > 0) _rows.Controls[0].Dispose();
            _rows.Controls.Add(new Label { AutoSize = true, Text = "" }); _rows.Controls.Add(Dialogs.Heading(L.T("Today"))); _rows.Controls.Add(Dialogs.Heading(L.T("Tomorrow")));
            for (int i = 0; i < Kinds.Length; i++)
            {
                if (!here.TryGetProperty(Kinds[i], out JsonElement k)) continue;
                _rows.Controls.Add(Dialogs.Caption(names[i].Trim()));
                foreach (string day in new[] { "today", "tomorrow" })
                {
                    int level = Level(k.GetProperty(day).GetString());
                    _rows.Controls.Add(new Label { AutoSize = true, Margin = new Padding(3, 6, 24, 3), Text = level < 0 || level >= levels.Length ? "–" : levels[level].Trim(), Font = new Font(Font, level >= 3 ? FontStyle.Bold : FontStyle.Regular) });
                }
            }
            ThemedControls.Apply(this);
            _rows.ResumeLayout(true);
        }
    }

    // ---------------------------------------------------------------------- Wechselkurse

    internal sealed class RatesForm : MiniForm
    {
        private const string Url = "https://www.ecb.europa.eu/stats/eurofxref/eurofxref-hist-90d.xml";
        private static List<(DateTime Day, Dictionary<string, double> Rates)> _days;
        private static DateTime _at;
        private readonly ComboBox _which = Combo(120, -1);
        private readonly Canvas _chart;
        private readonly Label _state = new Label { AutoSize = true, Text = "…", Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 13, FontStyle.Bold), Margin = new Padding(3, 8, 3, 6) };

        public RatesForm() : base(L.T("Rates"))
        {
            T.Controls.Add(_which); T.Controls.Add(_state); T.Controls.Add(_chart = new Canvas(440, 170, L.T("Rates"), Draw)); T.Controls.Add(DisplayTools.Source(L.T("RatesSource")));
            _which.SelectedIndexChanged += (s, e) => { ToolBox.Write(DisplayTools.Rates, _which.Text); double[] v = Values(); if (v.Length > 1) _state.Text = "1 EUR = " + v[^1].ToString("0.####", L.Culture) + " " + _which.Text + "   " + ((v[^1] / v[0] - 1) * 100).ToString("+0.0;-0.0", L.Culture) + " %"; _chart.Invalidate(); };
            Finish();
            Shown += async (s, e) =>
            {
                try
                {
                    if (_days == null || DateTime.UtcNow - _at > TimeSpan.FromHours(6))
                        using (HttpClient http = DisplayTools.Client(20))
                        {
                            XDocument x = XDocument.Parse(await http.GetStringAsync(Url));
                            _days = x.Descendants().Where(c => c.Attribute("time") != null).Select(c => (DateTime.ParseExact(c.Attribute("time").Value, "yyyy-MM-dd", CultureInfo.InvariantCulture), c.Elements().ToDictionary(r => r.Attribute("currency").Value, r => double.Parse(r.Attribute("rate").Value, CultureInfo.InvariantCulture)))).OrderBy(d => d.Item1).ToList();
                            _at = DateTime.UtcNow;
                        }
                    if (IsDisposed || _days.Count == 0) return;
                    _which.Items.AddRange(_days[^1].Rates.Keys.OrderBy(k => k).Cast<object>().ToArray());
                    _which.SelectedIndex = Math.Max(0, _which.Items.IndexOf(ToolBox.Read(DisplayTools.Rates) ?? "USD"));
                }
                catch (Exception ex) when (DisplayTools.Offline(ex)) { if (!IsDisposed) _state.Text = L.T("GitHubOffline"); }
            };
        }
        private double[] Values() { return _days == null || _which.SelectedIndex < 0 ? new double[0] : _days.Where(d => d.Rates.ContainsKey(_which.Text)).Select(d => d.Rates[_which.Text]).ToArray(); }

        private void Draw(Graphics g, Size size)
        {
            double[] v = Values();
            if (v.Length < 2) return;
            Modern.Tones p = Modern.Now();
            double low = v.Min(), high = v.Max(), span = Math.Max(high - low, high * .001);
            float left = size.Width * .13f, bottom = size.Height * .86f, top = size.Height * .06f;
            PointF[] line = v.Select((x, i) => new PointF(left + (size.Width - left - 4) * i / (v.Length - 1), bottom - (float)((x - low) / span) * (bottom - top))).ToArray();
            using (var grid = new Pen(Color.FromArgb(50, p.Text))) using (var pen = new Pen(ThemedControls.Current?.Accent ?? p.Text, size.Height * .015f) { LineJoin = LineJoin.Round }) using (var font = new Font("Segoe UI", size.Height * .07f, GraphicsUnit.Pixel)) using (var text = new SolidBrush(p.Text)) using (var right = new StringFormat { Alignment = StringAlignment.Far })
            {
                g.DrawLine(grid, left, top, size.Width, top); g.DrawLine(grid, left, bottom, size.Width, bottom);
                g.DrawString(high.ToString("0.####", L.Culture), font, text, left - 4, top - font.Size * .6f, right); g.DrawString(low.ToString("0.####", L.Culture), font, text, left - 4, bottom - font.Size * .8f, right);
                g.DrawString(_days[0].Day.ToString("d. MMM", L.Culture), font, text, left, bottom + 2); g.DrawString(_days[^1].Day.ToString("d. MMM", L.Culture), font, text, size.Width - 2, bottom + 2, right);
                g.DrawLines(pen, line);
            }
        }
    }

    // ---------------------------------------------------------------------- Regenradar

    /// <summary>Radarbild des Deutschen Wetterdienstes für Deutschland, von vor 30 Minuten bis in 90 Minuten. Geladen wird immer das ganze Land, der eigene Ort geht nicht hinaus.</summary>
    internal sealed class RadarForm : MiniForm
    {
        private const double West = 560000, East = 1760000, South = 5950000, North = 7430000; // Web-Mercator
        private const int W = 480, H = 592;
        private readonly Canvas _map;
        private readonly TrackBar _bar = new TrackBar { Minimum = 0, Maximum = 8, Value = 2, TickStyle = TickStyle.None, AutoSize = false, Width = 360, Height = 30, Enabled = false, AccessibleName = L.T("HubDate") };
        private readonly Label _time = new Label { AutoSize = true, Margin = new Padding(6, 8, 3, 3), Text = "…" };
        private readonly Bitmap[] _frames = new Bitmap[9];
        private readonly DateTime _first;
        private readonly CancellationTokenSource _stop = new CancellationTokenSource();

        public RadarForm() : base(L.T("RainRadar"))
        {
            DateTime now = DateTime.UtcNow.AddMinutes(-6); // so lange braucht ein Bild ungefähr
            _first = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute / 5 * 5, 0, DateTimeKind.Utc).AddMinutes(-30);
            T.Controls.Add(_map = new Canvas(W * 5 / 6, H * 5 / 6, L.T("RainRadar"), Draw));
            T.Controls.Add(Row(_bar, _time)); T.Controls.Add(DisplayTools.Source(L.T("RadarSource")));
            _bar.ValueChanged += (s, e) => { _map.Invalidate(); Tell(); };
            FormClosed += (s, e) => { _stop.Cancel(); foreach (Bitmap b in _frames) b?.Dispose(); };
            Finish();
            Shown += async (s, e) => await LoadFrames();
        }
        private void Tell() { DateTime at = _first.AddMinutes(_bar.Value * 15).ToLocalTime(); _time.Text = at.ToString("t") + (at > DateTime.Now ? "  " + L.T("RadarAhead") : ""); }

        private async Task LoadFrames()
        {
            try
            {
                using (HttpClient http = DisplayTools.Client(25))
                    foreach (int i in new[] { 2, 3, 4, 1, 5, 0, 6, 7, 8 })
                    {
                        string url = "https://maps.dwd.de/geoserver/dwd/wms?service=WMS&version=1.3.0&request=GetMap&layers=dwd:Niederschlagsradar&styles=&crs=EPSG:3857&bbox=" + string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3}", West, South, East, North) + "&width=" + W + "&height=" + H + "&format=image/png&transparent=true&time=" + _first.AddMinutes(i * 15).ToString("yyyy-MM-dd'T'HH:mm:ss'.000Z'", CultureInfo.InvariantCulture);
                        byte[] data = await http.GetByteArrayAsync(url, _stop.Token);
                        if (IsDisposed) return;
                        if (data.Length < 8 || data[0] != 0x89) { Journal.Write("Regenradar ohne Bild: " + Encoding.UTF8.GetString(data, 0, Math.Min(200, data.Length))); continue; } // Fehlermeldung als XML statt eines Bildes
                        using (Image picture = Image.FromStream(new MemoryStream(data))) _frames[i] = new Bitmap(picture);
                        if (i == 2) { _bar.Enabled = true; Tell(); }
                        _map.Invalidate();
                    }
                if (_frames.All(f => f == null)) _time.Text = L.T("GitHubOffline");
            }
            catch (Exception ex) when (DisplayTools.Offline(ex)) { if (!IsDisposed && _frames.All(f => f == null)) _time.Text = L.T("GitHubOffline"); }
        }

        private static PointF At(double lat, double lon, Size size)
        {
            double x = lon * 20037508.34 / 180, y = Math.Log(Math.Tan((90 + lat) * Math.PI / 360)) / Math.PI * 20037508.34;
            return new PointF((float)((x - West) / (East - West) * size.Width), (float)((North - y) / (North - South) * size.Height));
        }

        private void Draw(Graphics g, Size size)
        {
            g.Clear(Color.FromArgb(0x9A, 0x9E, 0xA3));
            if (_frames[_bar.Value] is Bitmap frame) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(frame, 0, 0, size.Width, size.Height); }
            using (var font = new Font("Segoe UI", size.Height * .023f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var halo = new Pen(Color.FromArgb(200, 255, 255, 255), size.Height * .008f) { LineJoin = LineJoin.Round })
            {
                void Mark(string name, double lat, double lon, Brush ink, float d)
                {
                    PointF p = At(lat, lon, size);
                    if (p.X < 0 || p.Y < 0 || p.X > size.Width || p.Y > size.Height) return;
                    g.FillEllipse(ink, p.X - d, p.Y - d, d * 2, d * 2);
                    using (var path = new GraphicsPath()) { path.AddString(name, font.FontFamily, (int)font.Style, font.Size, new PointF(p.X + d + 1, p.Y - font.Size * .7f), StringFormat.GenericTypographic); g.DrawPath(halo, path); g.FillPath(ink, path); }
                }
                foreach ((string n, double a, double o) in new[] { ("Hamburg", 53.55, 9.99), ("Berlin", 52.52, 13.40), ("Köln", 50.94, 6.96), ("Frankfurt", 50.11, 8.68), ("München", 48.14, 11.58), ("Stuttgart", 48.78, 9.18), ("Leipzig", 51.34, 12.37), ("Hannover", 52.37, 9.73), ("Rostock", 54.09, 12.10), ("Nürnberg", 49.45, 11.08) }) Mark(n, a, o, Brushes.Black, size.Height * .005f);
                if (LocalState.Current.Place is WeatherPlace here) using (var red = new SolidBrush(Color.FromArgb(0xD0, 0x20, 0x20))) Mark("", here.Lat, here.Lon, red, size.Height * .011f);
            }
        }
    }

    // ---------------------------------------------------------------------- Wetter anderer Orte

    internal static class PlaceWeather
    {
        private static readonly Dictionary<string, (DateTime At, string Text)> Known = new Dictionary<string, (DateTime, string)>();

        public static List<DockItem> Read()
        {
            var list = new List<DockItem>();
            using (HttpClient http = DisplayTools.Client(15))
                foreach (string line in ToolBox.Lines(DisplayTools.Places).Take(12))
                {
                    if (!(CityList.Find(line).FirstOrDefault() is WeatherPlace place)) continue;
                    string key = place.Lat.ToString(CultureInfo.InvariantCulture) + "/" + place.Lon.ToString(CultureInfo.InvariantCulture), text;
                    lock (Known) text = Known.TryGetValue(key, out var old) && DateTime.UtcNow - old.At < TimeSpan.FromHours(1) ? old.Text : null;
                    if (text == null)
                        try
                        {
                            string json = http.GetStringAsync(string.Format(CultureInfo.InvariantCulture, "https://api.met.no/weatherapi/locationforecast/2.0/compact?lat={0:0.00}&lon={1:0.00}", place.Lat, place.Lon)).GetAwaiter().GetResult();
                            using (JsonDocument d = JsonDocument.Parse(json))
                            {
                                JsonElement now = d.RootElement.GetProperty("properties").GetProperty("timeseries")[0].GetProperty("data");
                                string symbol = now.TryGetProperty("next_1_hours", out JsonElement next) || now.TryGetProperty("next_6_hours", out next) ? next.GetProperty("summary").GetProperty("symbol_code").GetString() : "";
                                text = Weather.Degrees(now.GetProperty("instant").GetProperty("details").GetProperty("air_temperature").GetDouble()) + "  " + Weather.Name(symbol);
                            }
                            lock (Known) Known[key] = (DateTime.UtcNow, text);
                        }
                        catch (Exception ex) when (DisplayTools.Offline(ex)) { text = L.T("GitHubOffline"); }
                    list.Add(Entry(place.Name.Split(',')[0] + "\n" + text, DisplayTools.Places, _ => null));
                }
            return list;
        }
    }
}
