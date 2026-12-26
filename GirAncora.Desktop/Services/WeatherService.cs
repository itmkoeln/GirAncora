using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using GirAncora.Desktop.Models;

namespace GirAncora.Desktop.Services
{
    public sealed class WeatherSnapshot
    {
        public string PlaceName { get; set; } = "";
        public double Temperature { get; set; }
        public double WindSpeed { get; set; }
        public double Humidity { get; set; }
        public string Symbol { get; set; } = "";
        public DateTime UpdatedAt { get; set; }
        public List<WeatherDay> Days { get; } = new List<WeatherDay>();
    }

    public sealed class WeatherDay
    {
        public DateTime Date { get; set; }
        public double MinTemp { get; set; }
        public double MaxTemp { get; set; }
        public string Symbol { get; set; } = "";
        public double RainMm { get; set; }
    }

    /// <summary>Wetterdienst über MET Norway (Locationforecast 2.0) + eingebetteter Ortsindex Orte.txt.gz.</summary>
    public static class WeatherService
    {
        private static List<WeatherPlace> _places;
        public static WeatherSnapshot Current { get; private set; }

        public static IReadOnlyList<WeatherPlace> SearchPlaces(string query, int limit = 25)
        {
            if (string.IsNullOrWhiteSpace(query)) return Array.Empty<WeatherPlace>();
            EnsurePlacesLoaded();
            string q = query.Trim();
            return _places
                .Where(p => p.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || p.Country.Contains(q, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(p => p.Name.StartsWith(q, StringComparison.OrdinalIgnoreCase))
                .Take(limit)
                .ToList();
        }

        private static void EnsurePlacesLoaded()
        {
            if (_places != null) return;
            _places = new List<WeatherPlace>();
            try
            {
                using Stream stream = typeof(WeatherService).Assembly.GetManifestResourceStream("Orte.txt.gz");
                if (stream == null) return;
                using var gz = new GZipStream(stream, CompressionMode.Decompress);
                using var reader = new StreamReader(gz);
                while (!reader.EndOfStream)
                {
                    string line = reader.ReadLine();
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string[] p = line.Split('\t');
                    if (p.Length >= 4
                        && double.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out double lat)
                        && double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out double lon))
                    {
                        _places.Add(new WeatherPlace { Name = p[0], Country = p[1], Lat = lat, Lon = lon });
                    }
                }
            }
            catch { }
        }

        public static async Task<WeatherSnapshot> RefreshAsync(bool force = false)
        {
            LocalState local = LocalState.Current;
            if (local.WeatherOn != true || local.Place == null) return Current;
            if (!force && Current != null && DateTime.UtcNow < local.WeatherNext) return Current;

            try
            {
                double lat = Math.Round(local.Place.Lat, 2);
                double lon = Math.Round(local.Place.Lon, 2);
                string url = $"https://api.met.no/weatherapi/locationforecast/2.0/compact?lat={lat.ToString(CultureInfo.InvariantCulture)}&lon={lon.ToString(CultureInfo.InvariantCulture)}";
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd($"GirAncora/{AppInfo.Version} github.com/itmkoeln/GirAncora");
                string json = await http.GetStringAsync(url);
                Current = ParseMetNo(json, local.Place.Name);
                local.WeatherNext = DateTime.UtcNow.AddMinutes(30);
                local.Save();
            }
            catch { }
            return Current;
        }

        private static WeatherSnapshot ParseMetNo(string json, string placeName)
        {
            using var doc = JsonDocument.Parse(json);
            var series = doc.RootElement.GetProperty("properties").GetProperty("timeseries");
            var snap = new WeatherSnapshot { PlaceName = placeName, UpdatedAt = DateTime.Now };
            var byDay = new Dictionary<DateTime, (double min, double max, double rain, string sym)>();

            bool first = true;
            foreach (var item in series.EnumerateArray())
            {
                DateTime time = DateTime.Parse(item.GetProperty("time").GetString()!, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal).ToLocalTime();
                var data = item.GetProperty("data");
                var details = data.GetProperty("instant").GetProperty("details");
                double temp = details.GetProperty("air_temperature").GetDouble();
                double wind = details.TryGetProperty("wind_speed", out var ws) ? ws.GetDouble() : 0;
                double hum = details.TryGetProperty("relative_humidity", out var rh) ? rh.GetDouble() : 0;
                string sym = "";
                double rain = 0;
                if (data.TryGetProperty("next_1_hours", out var n1) || data.TryGetProperty("next_6_hours", out n1))
                {
                    if (n1.TryGetProperty("summary", out var sum) && sum.TryGetProperty("symbol_code", out var sc))
                        sym = sc.GetString() ?? "";
                    if (n1.TryGetProperty("details", out var nd) && nd.TryGetProperty("precipitation_amount", out var pa))
                        rain = pa.GetDouble();
                }

                if (first)
                {
                    snap.Temperature = temp;
                    snap.WindSpeed = wind;
                    snap.Humidity = hum;
                    snap.Symbol = sym;
                    first = false;
                }

                DateTime day = time.Date;
                if (!byDay.TryGetValue(day, out var agg))
                    byDay[day] = (temp, temp, rain, sym);
                else
                    byDay[day] = (Math.Min(agg.min, temp), Math.Max(agg.max, temp), agg.rain + rain, string.IsNullOrEmpty(agg.sym) ? sym : agg.sym);
            }

            foreach (var kv in byDay.OrderBy(k => k.Key).Take(7))
                snap.Days.Add(new WeatherDay { Date = kv.Key, MinTemp = kv.Value.min, MaxTemp = kv.Value.max, RainMm = kv.Value.rain, Symbol = kv.Value.sym });

            return snap;
        }
    }
}
