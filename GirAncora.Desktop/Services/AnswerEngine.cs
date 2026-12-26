using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using GirAncora.Desktop.Models;

namespace GirAncora.Desktop.Services
{
    /// <summary>Rechner (12*7, 200+10%), Einheiten-Umrechner (5 km in mi) und EZB-Währungsrechner (20 usd in eur).</summary>
    public static class AnswerEngine
    {
        private const string EcbUrl = "https://www.ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml";
        private static readonly Dictionary<string, double> Rates = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase) { ["EUR"] = 1.0 };

        private static readonly Dictionary<string, (string Group, double Factor)> Units = new Dictionary<string, (string, double)>(StringComparer.OrdinalIgnoreCase)
        {
            ["mm"] = ("len", 0.001), ["cm"] = ("len", 0.01), ["m"] = ("len", 1.0), ["km"] = ("len", 1000.0),
            ["in"] = ("len", 0.0254), ["inch"] = ("len", 0.0254), ["ft"] = ("len", 0.3048), ["yd"] = ("len", 0.9144), ["mi"] = ("len", 1609.344),
            ["mg"] = ("mass", 0.000001), ["g"] = ("mass", 0.001), ["kg"] = ("mass", 1.0), ["t"] = ("mass", 1000.0),
            ["oz"] = ("mass", 0.0283495231), ["lb"] = ("mass", 0.45359237), ["lbs"] = ("mass", 0.45359237),
            ["ml"] = ("vol", 0.001), ["l"] = ("vol", 1.0), ["gal"] = ("vol", 3.785411784), ["floz"] = ("vol", 0.0295735296),
            ["km/h"] = ("spd", 1.0 / 3.6), ["kmh"] = ("spd", 1.0 / 3.6), ["m/s"] = ("spd", 1.0), ["mph"] = ("spd", 0.44704), ["kn"] = ("spd", 0.514444),
            ["b"] = ("data", 1), ["kb"] = ("data", 1024), ["mb"] = ("data", 1048576), ["gb"] = ("data", 1073741824), ["tb"] = ("data", 1099511627776)
        };

        public static string Evaluate(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return null;
            string q = query.Trim();

            // 1. Unit or currency conversion: "<number> <from> in|to|nach <to>"
            Match conv = Regex.Match(q, @"^(-?\d+(?:[.,]\d+)?)\s*([a-zA-Z°/€$£¥]+)\s+(?:in|to|nach|->)\s+([a-zA-Z°/€$£¥]+)$", RegexOptions.IgnoreCase);
            if (conv.Success && double.TryParse(conv.Groups[1].Value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double amount))
            {
                string from = NormalizeUnit(conv.Groups[2].Value);
                string to = NormalizeUnit(conv.Groups[3].Value);
                string converted = TryConvert(amount, from, to);
                if (converted != null) return converted;
            }

            // 2. Arithmetic expression (supports +, -, *, /, ^, %, parentheses, German decimal comma)
            if (Regex.IsMatch(q, @"^[\d\s.,+\-*/^()%×÷]+$") && Regex.IsMatch(q, @"[+\-*/^%×÷]"))
            {
                try
                {
                    string normalized = q.Replace('×', '*').Replace('÷', '/').Replace(',', '.');
                    // Handle "200 + 10%" -> "200 + (200 * 0.10)"
                    normalized = Regex.Replace(normalized, @"(\d+(?:\.\d+)?)\s*([+-])\s*(\d+(?:\.\d+)?)%", "$1 $2 ($1 * $3 / 100.0)");
                    normalized = Regex.Replace(normalized, @"(\d+(?:\.\d+)?)%", "($1 / 100.0)");
                    double val = ParseExpr(normalized);
                    if (!double.IsNaN(val) && !double.IsInfinity(val))
                        return FormatNumber(val);
                }
                catch { }
            }
            return null;
        }

        private static string NormalizeUnit(string u) => u.Trim().ToLowerInvariant() switch
        {
            "€" => "eur", "$" => "usd", "£" => "gbp", "¥" => "jpy",
            "°c" or "c" or "celsius" => "c",
            "°f" or "f" or "fahrenheit" => "f",
            "k" or "kelvin" => "k",
            var s => s
        };

        private static string TryConvert(double val, string from, string to)
        {
            // Temperature
            if ((from is "c" or "f" or "k") && (to is "c" or "f" or "k"))
            {
                double celsius = from == "c" ? val : from == "f" ? (val - 32) * 5 / 9 : val - 273.15;
                double res = to == "c" ? celsius : to == "f" ? celsius * 9 / 5 + 32 : celsius + 273.15;
                string suffix = to == "k" ? "K" : "°" + to.ToUpperInvariant();
                return $"{FormatNumber(res)} {suffix}";
            }

            // Physical units
            if (Units.TryGetValue(from, out var u1) && Units.TryGetValue(to, out var u2) && u1.Group == u2.Group)
            {
                double res = val * u1.Factor / u2.Factor;
                return $"{FormatNumber(res)} {to}";
            }

            // Currency (ECB)
            if (Rates.TryGetValue(from, out double r1) && Rates.TryGetValue(to, out double r2))
            {
                double eur = val / r1;
                double res = eur * r2;
                return $"{res:N2} {to.ToUpperInvariant()}";
            }

            return null;
        }

        public static async Task RefreshRatesIfAllowedAsync()
        {
            LocalState local = LocalState.Current;
            string cachePath = Path.Combine(LocalState.Folder, "ecb-rates.xml");
            if (File.Exists(cachePath)) TryParseEcb(File.ReadAllText(cachePath));
            if (local.CurrencyRates != true || DateTime.UtcNow - local.LastRates < TimeSpan.FromDays(1)) return;
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd("GirAncora/" + AppInfo.Version);
                string xml = await http.GetStringAsync(EcbUrl);
                Directory.CreateDirectory(LocalState.Folder);
                File.WriteAllText(cachePath, xml);
                TryParseEcb(xml);
                local.LastRates = DateTime.UtcNow;
                local.Save();
            }
            catch { }
        }

        private static void TryParseEcb(string xml)
        {
            try
            {
                XDocument doc = XDocument.Parse(xml);
                foreach (XElement cube in doc.Descendants())
                {
                    if (cube.Name.LocalName != "Cube") continue;
                    string cur = (string)cube.Attribute("currency");
                    string rate = (string)cube.Attribute("rate");
                    if (!string.IsNullOrEmpty(cur) && double.TryParse(rate, NumberStyles.Float, CultureInfo.InvariantCulture, out double r))
                        Rates[cur] = r;
                }
            }
            catch { }
        }

        private static string FormatNumber(double v) =>
            Math.Abs(v - Math.Round(v)) < 1e-9 ? Math.Round(v).ToString("N0", CultureInfo.CurrentCulture) : v.ToString("0.####", CultureInfo.CurrentCulture);

        // Simple recursive-descent arithmetic parser
        private static double ParseExpr(string s)
        {
            int pos = 0;
            double v = AddSub(s, ref pos);
            Skip(s, ref pos);
            if (pos != s.Length) throw new FormatException();
            return v;
        }

        private static double AddSub(string s, ref int p)
        {
            double v = MulDiv(s, ref p);
            while (true)
            {
                Skip(s, ref p);
                if (p < s.Length && s[p] == '+') { p++; v += MulDiv(s, ref p); }
                else if (p < s.Length && s[p] == '-') { p++; v -= MulDiv(s, ref p); }
                else return v;
            }
        }

        private static double MulDiv(string s, ref int p)
        {
            double v = Pow(s, ref p);
            while (true)
            {
                Skip(s, ref p);
                if (p < s.Length && s[p] == '*') { p++; v *= Pow(s, ref p); }
                else if (p < s.Length && s[p] == '/') { p++; v /= Pow(s, ref p); }
                else return v;
            }
        }

        private static double Pow(string s, ref int p)
        {
            double v = Unary(s, ref p);
            Skip(s, ref p);
            if (p < s.Length && s[p] == '^') { p++; v = Math.Pow(v, Pow(s, ref p)); }
            return v;
        }

        private static double Unary(string s, ref int p)
        {
            Skip(s, ref p);
            if (p < s.Length && s[p] == '-') { p++; return -Unary(s, ref p); }
            if (p < s.Length && s[p] == '+') { p++; return Unary(s, ref p); }
            if (p < s.Length && s[p] == '(')
            {
                p++;
                double v = AddSub(s, ref p);
                Skip(s, ref p);
                if (p >= s.Length || s[p] != ')') throw new FormatException();
                p++;
                return v;
            }
            int start = p;
            while (p < s.Length && (char.IsDigit(s[p]) || s[p] == '.')) p++;
            return double.Parse(s[start..p], CultureInfo.InvariantCulture);
        }

        private static void Skip(string s, ref int p) { while (p < s.Length && char.IsWhiteSpace(s[p])) p++; }
    }
}
