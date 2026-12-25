using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace GirAncora
{
    public class WeatherPlace
    {
        [XmlAttribute] public string Name { get; set; } = "";
        [XmlAttribute] public double Lat { get; set; }
        [XmlAttribute] public double Lon { get; set; }
    }

    internal sealed class WeatherHour { public DateTime Time; public double Temp, Rain, Wind, Direction, Humidity, Uv; public string Symbol = ""; public int Hours = 1; }
    internal sealed class WeatherDay { public DateTime Date; public double Min, Max, Rain, Wind, Uv; public string Symbol = ""; public bool HasUv; }

    /// <summary>
    /// Vorhersage des norwegischen Wetterdienstes MET Norway (weltweit, CC BY 4.0). Nur nach Zustimmung;
    /// gesendet wird allein der auf etwa einen Kilometer gerundete Ort. Nutzungsregeln: eigene Kennung, Zwischenspeichern,
    /// außerhalb Nordeuropas höchstens alle drei Stunden neu.
    /// </summary>
    internal static class Weather
    {
        private const string Source = "https://api.met.no/weatherapi/locationforecast/2.0/complete";
        private static string FilePath => Path.Combine(LocalState.Folder, "Wetter.json");
        private static bool _busy, _loaded;
        private static DateTime _next = DateTime.MinValue;

        public static List<WeatherHour> Hours { get; private set; } = new List<WeatherHour>();
        public static List<WeatherDay> Days { get; private set; } = new List<WeatherDay>();
        public static event Action Changed;

        public static bool Allowed => !Policy.Current.IsOff(Policy.Weather);
        public static bool On => Allowed && LocalState.Current.WeatherOn == true && LocalState.Current.Place != null;

        /// <summary>Stunde, die gerade gilt; null = keine oder zu alte Daten.</summary>
        public static WeatherHour Now
        {
            get
            {
                if (!On) return null;
                DateTime now = DateTime.Now;
                WeatherHour h = Hours.LastOrDefault(x => x.Time <= now);
                return h != null && now - h.Time < TimeSpan.FromHours(Math.Max(2, h.Hours + 1)) ? h : null;
            }
        }

        public static IEnumerable<WeatherDay> Upcoming() { return On ? Days.Where(d => d.Date >= DateTime.Today).Take(7) : Enumerable.Empty<WeatherDay>(); }

        /// <summary>Neuer Ort: alte Werte sofort verwerfen.</summary>
        public static void Reset()
        {
            Hours = new List<WeatherHour>(); Days = new List<WeatherDay>();
            _next = DateTime.MinValue; _loaded = true;
            try { File.Delete(FilePath); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
            Changed?.Invoke();
        }

        /// <summary>Darf oft aufgerufen werden; fragt nur, wenn die Vorhersage abgelaufen ist.</summary>
        public static async Task Refresh()
        {
            LocalState local = LocalState.Current;
            if (!Allowed || local.WeatherOn != true || _busy) return;
            _busy = true;
            try
            {
                if (!_loaded)
                {
                    _loaded = true;
                    try { if (File.Exists(FilePath)) { Take(File.ReadAllText(FilePath)); _next = local.WeatherNext; Changed?.Invoke(); } }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is KeyNotFoundException || ex is InvalidOperationException || ex is FormatException) { }
                }
                if (DateTime.UtcNow < _next) return;
                _next = DateTime.UtcNow.AddMinutes(30); // gilt, falls es jetzt nicht klappt
                if (local.WeatherAuto)
                {
                    WeatherPlace here = await WindowsLocation.Read();
                    if (here != null && (local.Place == null || Math.Abs(here.Lat - local.Place.Lat) > 0.02 || Math.Abs(here.Lon - local.Place.Lon) > 0.02)) { local.Place = here; local.WeatherModified = null; local.Save(); }
                }
                WeatherPlace place = local.Place;
                if (place == null) return;
                using (var client = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip }) { Timeout = TimeSpan.FromSeconds(20) })
                using (var request = new HttpRequestMessage(HttpMethod.Get, string.Format(CultureInfo.InvariantCulture, "{0}?lat={1:0.00}&lon={2:0.00}", Source, place.Lat, place.Lon)))
                {
                    request.Headers.UserAgent.ParseAdd("GirAncora/" + Updates.Installed + " (+https://github.com/itmkoeln/GirAncora)");
                    if (Hours.Count > 0 && DateTimeOffset.TryParse(local.WeatherModified, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset since)) request.Headers.IfModifiedSince = since;
                    using (HttpResponseMessage answer = await client.SendAsync(request))
                    {
                        if (answer.StatusCode != HttpStatusCode.NotModified)
                        {
                            answer.EnsureSuccessStatusCode();
                            string json = await answer.Content.ReadAsStringAsync();
                            if (local.Place != place) { _next = DateTime.MinValue; return; } // inzwischen anderer Ort
                            Take(json);
                            File.WriteAllText(FilePath, json);
                            local.WeatherModified = answer.Content.Headers.LastModified?.ToString("r", CultureInfo.InvariantCulture);
                        }
                        bool nordic = place.Lat > 54 && place.Lat < 72 && place.Lon > -25 && place.Lon < 33;
                        DateTime wait = DateTime.UtcNow.AddMinutes((nordic ? 60 : 180) + Random.Shared.Next(1, 15)); // versetzt, damit nicht alle PCs gleichzeitig fragen
                        DateTime expires = answer.Content.Headers.Expires?.UtcDateTime ?? wait;
                        local.WeatherNext = _next = expires > wait && expires < wait.AddHours(6) ? expires : wait;
                        local.Save();
                    }
                }
                Changed?.Invoke();
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is KeyNotFoundException || ex is InvalidOperationException || ex is FormatException) { System.Diagnostics.Debug.WriteLine("Wetter: " + ex.Message); }
            finally { _busy = false; }
        }

        internal static void Take(string json)
        {
            var hours = new List<WeatherHour>();
            var days = new SortedDictionary<DateTime, WeatherDay>();
            var noon = new Dictionary<DateTime, double>();
            DateTime coveredTo = DateTime.MinValue;
            using (JsonDocument doc = JsonDocument.Parse(json))
                foreach (JsonElement e in doc.RootElement.GetProperty("properties").GetProperty("timeseries").EnumerateArray())
                {
                    DateTime time = e.GetProperty("time").GetDateTime().ToLocalTime();
                    JsonElement data = e.GetProperty("data"), now = data.GetProperty("instant").GetProperty("details");
                    double Value(JsonElement from, string name, double other) => from.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : other;
                    var h = new WeatherHour { Time = time, Temp = Value(now, "air_temperature", 0), Wind = Value(now, "wind_speed", 0), Direction = Value(now, "wind_from_direction", 0), Humidity = Value(now, "relative_humidity", 0), Uv = Value(now, "ultraviolet_index_clear_sky", -1) };
                    if (data.TryGetProperty("next_1_hours", out JsonElement next)) h.Hours = 1;
                    else if (data.TryGetProperty("next_6_hours", out next)) h.Hours = 6;
                    else if (data.TryGetProperty("next_12_hours", out next)) h.Hours = 12;
                    else next = default(JsonElement);
                    double rain = 0;
                    if (next.ValueKind == JsonValueKind.Object)
                    {
                        if (next.TryGetProperty("summary", out JsonElement s) && s.TryGetProperty("symbol_code", out JsonElement code)) h.Symbol = code.GetString() ?? "";
                        if (next.TryGetProperty("details", out JsonElement d)) rain = Value(d, "precipitation_amount", 0);
                    }
                    h.Rain = rain / h.Hours;
                    hours.Add(h);

                    if (!days.TryGetValue(time.Date, out WeatherDay day)) days[time.Date] = day = new WeatherDay { Date = time.Date, Min = h.Temp, Max = h.Temp };
                    day.Min = Math.Min(day.Min, h.Temp); day.Max = Math.Max(day.Max, h.Temp);
                    day.Wind = Math.Max(day.Wind, h.Wind);
                    if (h.Uv >= 0) { day.HasUv = true; day.Uv = Math.Max(day.Uv, h.Uv); }
                    if (time >= coveredTo) { day.Rain += rain; coveredTo = time.AddHours(h.Hours); } // Zeiträume nicht doppelt zählen
                    if (data.TryGetProperty("next_6_hours", out JsonElement six) && six.TryGetProperty("details", out JsonElement span))
                    { day.Min = Math.Min(day.Min, time.Hour <= 18 ? Value(span, "air_temperature_min", day.Min) : day.Min); day.Max = Math.Max(day.Max, time.Hour <= 18 ? Value(span, "air_temperature_max", day.Max) : day.Max); }
                    // Das Zeichen des Tages ist das vom Mittag.
                    double off = Math.Abs(time.Hour + (six.ValueKind == JsonValueKind.Object ? 3 : 0) - 14);
                    string symbol = six.ValueKind == JsonValueKind.Object && six.TryGetProperty("summary", out JsonElement sum) && sum.TryGetProperty("symbol_code", out JsonElement c6) ? c6.GetString() : h.Symbol;
                    if (!string.IsNullOrEmpty(symbol) && (!noon.TryGetValue(time.Date, out double best) || off < best)) { noon[time.Date] = off; day.Symbol = symbol.Replace("_night", "_day"); }
                }
            if (hours.Count == 0) throw new FormatException();
            Hours = hours;
            Days = days.Values.ToList();
        }

        // ------------------------------------------------------------------ Texte

        public static bool Metric => RegionInfo.CurrentRegion.IsMetric;
        public static string Degrees(double c) { return Math.Round(Metric ? c : c * 9 / 5 + 32).ToString("0", L.Culture) + "°"; }
        public static string Speed(double ms) { return Metric ? Math.Round(ms * 3.6) + " km/h" : Math.Round(ms * 2.23694) + " mph"; }
        public static string Rain(double mm) { return Metric ? mm.ToString(mm < 10 ? "0.#" : "0", L.Culture) + " mm" : (mm / 25.4).ToString("0.##", L.Culture) + " in"; }

        public static string Name(string symbol)
        {
            string[] n = L.T("WeatherNames").Split(';');
            string s = symbol ?? "";
            int i = s.Contains("thunder") ? 9 : s.Contains("snow") ? 8 : s.Contains("sleet") ? 7 : s.Contains("showers") ? 6 : s.StartsWith("lightrain") ? 10 : s.StartsWith("heavyrain") ? 11 : s.Contains("rain") ? 5
                : s.StartsWith("clearsky") ? 0 : s.StartsWith("fair") ? 1 : s.StartsWith("partly") ? 2 : s.StartsWith("fog") ? 4 : 3;
            return i < n.Length ? n[i].Trim() : "";
        }

        /// <summary>Auf- und Untergang der Sonne in Ortszeit; null bei Mitternachtssonne oder Polarnacht.</summary>
        public static (DateTime Rise, DateTime Set)? Sun(DateTime day, double lat, double lon)
        {
            double Rad(double d) => d * Math.PI / 180;
            double n = Math.Round((day.Date - new DateTime(2000, 1, 1)).TotalDays) + 0.0008 - lon / 360;
            double m = (357.5291 + 0.98560028 * n) % 360, c = 1.9148 * Math.Sin(Rad(m)) + 0.02 * Math.Sin(Rad(2 * m)) + 0.0003 * Math.Sin(Rad(3 * m));
            double l = (m + c + 180 + 102.9372) % 360, transit = 2451545.0 + n + 0.0053 * Math.Sin(Rad(m)) - 0.0069 * Math.Sin(Rad(2 * l));
            double sin = Math.Sin(Rad(l)) * Math.Sin(Rad(23.4397)), cos = Math.Cos(Math.Asin(sin));
            double w = (Math.Sin(Rad(-0.833)) - Math.Sin(Rad(lat)) * sin) / (Math.Cos(Rad(lat)) * cos);
            if (w < -1 || w > 1) return null;
            double half = Math.Acos(w) / Math.PI / 2;
            DateTime At(double julian) => DateTime.SpecifyKind(new DateTime(2000, 1, 1, 12, 0, 0).AddDays(julian - 2451545.0), DateTimeKind.Utc).ToLocalTime();
            return (At(transit - half), At(transit + half));
        }
    }

    /// <summary>Standort von Windows; Windows fragt oder verbietet nach den Einstellungen unter Datenschutz.</summary>
    internal static class WindowsLocation
    {
        public static Task<WeatherPlace> Read()
        {
            return Task.Run(() => // Threadpool = MTA
            {
                IntPtr factory = IntPtr.Zero, locator = IntPtr.Zero, typed = IntPtr.Zero, position = IntPtr.Zero, point = IntPtr.Zero;
                try
                {
                    factory = WinRt.Factory("Windows.Devices.Geolocation.Geolocator", new Guid("00000035-0000-0000-C000-000000000046")); // IActivationFactory
                    locator = WinRt.Call(factory, 6); // ActivateInstance
                    var iid = new Guid("a9c3bf62-4524-4989-8aa9-de019d2e551f"); // IGeolocator
                    WinRt.Check(Marshal.QueryInterface(locator, in iid, out typed));
                    position = WinRt.Await(WinRt.Call(typed, 13), 15000); // GetGeopositionAsync
                    point = WinRt.Call(position, 6); // Coordinate
                    double lat = Math.Round(WinRt.Number(point, 6), 2), lon = Math.Round(WinRt.Number(point, 7), 2);
                    return new WeatherPlace { Lat = lat, Lon = lon, Name = CityList.Nearest(lat, lon) };
                }
                catch (Exception ex) when (ex is COMException || ex is InvalidOperationException || ex is TimeoutException || ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is UnauthorizedAccessException) { System.Diagnostics.Debug.WriteLine("Standort: " + ex.Message); return null; }
                finally { WinRt.Release(ref point); WinRt.Release(ref position); WinRt.Release(ref typed); WinRt.Release(ref locator); WinRt.Release(ref factory); }
            });
        }
    }

    /// <summary>Orte ab 5000 Einwohnern aus GeoNames (CC BY 4.0), im Programm enthalten: Die Ortssuche verlässt den PC nicht.</summary>
    internal static class CityList
    {
        private sealed class Entry { public string Name, Country; public double Lat, Lon; public string[] Other; }
        private static readonly WeakReference<List<Entry>> Cached = new WeakReference<List<Entry>>(null); // braucht gut 20 MB, deshalb nicht dauerhaft halten

        private static List<Entry> All
        {
            get
            {
                if (Cached.TryGetTarget(out List<Entry> known)) return known;
                var list = new List<Entry>(70000);
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Orte.txt.gz"))
                using (var r = new StreamReader(new GZipStream(s, CompressionMode.Decompress), Encoding.UTF8))
                    for (string line = r.ReadLine(); line != null; line = r.ReadLine())
                    {
                        string[] p = line.Split('\t');
                        if (p.Length < 4) continue;
                        list.Add(new Entry { Name = p[0], Country = p[1], Lat = double.Parse(p[2], CultureInfo.InvariantCulture), Lon = double.Parse(p[3], CultureInfo.InvariantCulture), Other = p.Length > 4 ? p[4].Split(';') : Array.Empty<string>() });
                    }
                Cached.SetTarget(list);
                return list;
            }
        }

        private static string Plain(string text)
        {
            var b = new StringBuilder();
            foreach (char c in text.Normalize(NormalizationForm.FormD))
                if (char.IsLetterOrDigit(c)) b.Append(c == 'ı' || c == 'İ' ? 'i' : c == 'ß' ? 's' : c == 'ł' || c == 'Ł' ? 'l' : c == 'ø' || c == 'Ø' ? 'o' : char.ToLowerInvariant(c));
            return b.ToString().Replace("ss", "s"); // Gießen, Giessen
        }

        /// <summary>Treffer am Wortanfang, große Orte zuerst. Auch "50,94 6,96" oder "50.94, 6.96" geht.</summary>
        public static List<WeatherPlace> Find(string text)
        {
            text = (text ?? "").Trim();
            string[] n = System.Text.RegularExpressions.Regex.Matches(text, @"-?\d{1,3}[.,]\d+").Select(m => m.Value.Replace(',', '.')).ToArray();
            if (n.Length == 2 && double.TryParse(n[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double lat) && double.TryParse(n[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double lon) && Math.Abs(lat) <= 90 && Math.Abs(lon) <= 180)
                return new List<WeatherPlace> { new WeatherPlace { Lat = Math.Round(lat, 2), Lon = Math.Round(lon, 2), Name = Nearest(lat, lon) } };
            string wanted = Plain(text);
            var result = new List<WeatherPlace>();
            if (wanted.Length < 2) return result;
            foreach (bool exact in new[] { true, false })
                foreach (Entry e in All)
                {
                    bool Hit(string name) { string p = Plain(name); return exact ? p == wanted : p.Length > wanted.Length && p.StartsWith(wanted, StringComparison.Ordinal); }
                    string hit = Hit(e.Name) ? e.Name : e.Other.FirstOrDefault(Hit);
                    if (hit == null) continue;
                    result.Add(new WeatherPlace { Name = hit + ", " + Country(e.Country), Lat = e.Lat, Lon = e.Lon });
                    if (result.Count >= 30) return result;
                }
            return result;
        }

        public static string Nearest(double lat, double lon)
        {
            double best = double.MaxValue; string name = "";
            double k = Math.Cos(lat * Math.PI / 180);
            foreach (Entry e in All)
            {
                double y = e.Lat - lat, x = (e.Lon - lon) * k, d = x * x + y * y;
                if (d < best) { best = d; name = e.Name; }
            }
            return best < 0.25 ? name : string.Format(CultureInfo.InvariantCulture, "{0:0.00}, {1:0.00}", lat, lon); // weiter als rund 50 km: nur Koordinaten
        }

        private static string Country(string code) { try { return new RegionInfo(code).NativeName; } catch (ArgumentException) { return code; } }
    }

    /// <summary>Selbst gezeichnete Wetterzeichen für die Kürzel von MET Norway.</summary>
    internal static class WeatherArt
    {
        public static void Draw(Graphics g, string symbol, RectangleF box, bool dark, float opacity = 1)
        {
            string s = symbol ?? "";
            bool night = s.EndsWith("_night", StringComparison.Ordinal), thunder = s.Contains("thunder"), snow = s.Contains("snow"), sleet = s.Contains("sleet"), rain = s.Contains("rain") || sleet;
            int cover = s.StartsWith("clearsky") ? 0 : s.StartsWith("fair") ? 1 : s.StartsWith("partly") || s.Contains("showers") ? 2 : 3;
            int drops = !rain && !snow && !sleet ? 0 : s.StartsWith("light") ? 2 : s.StartsWith("heavy") ? 4 : 3;
            GraphicsState state = g.Save();
            g.TranslateTransform(box.X, box.Y); g.ScaleTransform(box.Width / 100, box.Height / 100);
            Color A(Color c) => Color.FromArgb((int)(255 * opacity), c);
            Color sun = A(Color.FromArgb(0xF5, 0xA6, 0x0A)), moon = A(dark ? Color.FromArgb(0xE8, 0xE2, 0xB8) : Color.FromArgb(0x8A, 0x7A, 0x2E));
            Color cloud = A(dark ? cover == 3 ? Color.FromArgb(0xB4, 0xBC, 0xC6) : Color.FromArgb(0xD5, 0xDB, 0xE3) : cover == 3 ? Color.FromArgb(0x7E, 0x88, 0x94) : Color.FromArgb(0x98, 0xA3, 0xB0)), water = A(Color.FromArgb(0x2F, 0x8F, 0xE0)), ice = A(dark ? Color.White : Color.FromArgb(0x5B, 0x8F, 0xB8));
            if (s.StartsWith("fog"))
            {
                using (var pen = new Pen(cloud, 8) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    for (int i = 0; i < 4; i++) g.DrawLine(pen, i % 2 == 0 ? 14 : 24, 26 + i * 16, i % 2 == 0 ? 78 : 88, 26 + i * 16);
                g.Restore(state); return;
            }
            if (cover < 3)
            {
                float x = cover == 0 ? 50 : 66, y = cover == 0 ? 50 : 34, r = cover == 0 ? 23 : 16;
                if (night)
                    using (var path = new GraphicsPath(FillMode.Alternate))
                    using (var b = new SolidBrush(moon))
                    {
                        r *= 1.25f;
                        path.AddArc(x - r, y - r, r * 2, r * 2, 300, -270);
                        path.AddArc(x - r * 0.42f, y - r * 1.12f, r * 1.62f, r * 1.62f, 60, 236);
                        path.CloseFigure();
                        g.FillPath(b, path);
                    }
                else
                {
                    using (var b = new SolidBrush(sun)) g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
                    using (var pen = new Pen(sun, r * 0.28f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        for (int i = 0; i < 8; i++) { double w = Math.PI / 4 * i; g.DrawLine(pen, x + (float)Math.Cos(w) * r * 1.38f, y + (float)Math.Sin(w) * r * 1.38f, x + (float)Math.Cos(w) * r * 1.8f, y + (float)Math.Sin(w) * r * 1.8f); }
                }
            }
            if (cover > 0)
            {
                float lift = drops > 0 || thunder ? -10 : 0, k = cover == 1 ? 0.66f : 1;
                g.TranslateTransform(cover == 1 ? 12 : 8, (cover == 1 ? 50 : 30) + lift); g.ScaleTransform(k, k);
                using (var path = new GraphicsPath(FillMode.Winding))
                using (var b = new SolidBrush(cloud))
                {
                    path.AddEllipse(0, 22, 34, 34); path.AddEllipse(16, 2, 42, 42); path.AddEllipse(46, 16, 38, 38); path.AddRectangle(new RectangleF(17, 30, 48, 26)); path.AddEllipse(44, 18, 38, 38);
                    g.FillPath(b, path);
                }
                g.ScaleTransform(1 / k, 1 / k); g.TranslateTransform(-(cover == 1 ? 12 : 8), -((cover == 1 ? 50 : 30) + lift));
            }
            using (var pen = new Pen(water, 5.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var flake = new SolidBrush(ice))
                for (int i = 0; i < drops; i++)
                {
                    float x = 50 + (i - (drops - 1) / 2f) * 16;
                    if (snow || sleet && i % 2 == 1) g.FillEllipse(flake, x - 4.5f, i % 2 == 0 ? 82 : 90, 9, 9);
                    else g.DrawLine(pen, x + 3, i % 2 == 0 ? 82 : 86, x - 2, i % 2 == 0 ? 93 : 97);
                }
            if (thunder) using (var b = new SolidBrush(sun)) g.FillPolygon(b, new[] { new PointF(54, 62), new PointF(38, 84), new PointF(49, 84), new PointF(43, 100), new PointF(64, 77), new PointF(52, 77) });
            g.Restore(state);
        }
    }
}
