using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace GirAncora
{
    /// <summary>Antworten direkt in der Suche: rechnen, Einheiten und Währungen umrechnen.</summary>
    internal static class Answers
    {
        /// <summary>Text der Antwort oder null. needsRates: Es fehlen nur die Wechselkurse.</summary>
        public static string For(string query, IReadOnlyDictionary<string, double> rates, out bool needsRates)
        {
            needsRates = false;
            string text = query.Trim().TrimEnd('=').Trim();
            return Convert(text, rates, out needsRates) ?? Calculate(text);
        }

        // ------------------------------------------------------------------ Rechnen

        private static string Calculate(string text)
        {
            if (!Regex.IsMatch(text, @"^[\d\s.,+\-*/^%()x×÷:√]+$") || !Regex.IsMatch(text, @"\d") || !Regex.IsMatch(text.TrimStart('-', '+', ' '), @"[+\-*/^%x×÷:√]")) return null;
            try
            {
                var parser = new Parser(text.Replace('×', '*').Replace('x', '*').Replace('÷', '/').Replace(':', '/'));
                double value = parser.All();
                return double.IsNaN(value) || double.IsInfinity(value) ? null : Show(value);
            }
            catch (FormatException) { return null; } // noch nicht fertig getippt
        }

        /// <summary>Punkt vor Strich, Potenz von rechts, Prozent wie auf dem Taschenrechner (200 + 10 % = 220).</summary>
        private sealed class Parser
        {
            private readonly string _s;
            private int _i;
            public Parser(string s) { _s = s.Replace(" ", ""); }

            public double All() { double v = Sum(); if (_i < _s.Length) throw new FormatException(); return v; }
            private char Now => _i < _s.Length ? _s[_i] : '\0';

            private double Sum()
            {
                double v = Product(out bool _);
                while (Now == '+' || Now == '-')
                {
                    char op = _s[_i++];
                    double r = Product(out bool percent);
                    if (percent) r *= v;
                    v = op == '+' ? v + r : v - r;
                }
                return v;
            }

            private double Product(out bool percent)
            {
                double v = Power(out percent);
                while (Now == '*' || Now == '/')
                {
                    char op = _s[_i++];
                    double r = Power(out bool _);
                    v = op == '*' ? v * r : v / r;
                    percent = false;
                }
                return v;
            }

            private double Power(out bool percent)
            {
                double v = Unary();
                if (Now == '^') { _i++; v = Math.Pow(v, Power(out bool _)); }
                percent = Now == '%';
                if (percent) { _i++; v /= 100; }
                return v;
            }

            private double Unary()
            {
                // -2^2 ist -4, deshalb bindet das Vorzeichen schwächer als die Potenz
                if (Now == '-') { _i++; double v = Unary(); if (Now == '^') { _i++; v = Math.Pow(v, Power(out bool _)); } return -v; }
                if (Now == '+') { _i++; return Unary(); }
                if (Now == '√') { _i++; return Math.Sqrt(Unary()); }
                if (Now == '(') { _i++; double v = Sum(); if (Now != ')') throw new FormatException(); _i++; return v; }
                int start = _i;
                while (char.IsDigit(Now) || Now == '.' || Now == ',') _i++;
                return Number(_s.Substring(start, _i - start));
            }
        }

        /// <summary>Komma und Punkt je nach Lage: 1.234,5 und 1,234.5 sind dasselbe; ein einzelnes Zeichen ist das Dezimalzeichen.</summary>
        internal static double Number(string text)
        {
            int comma = text.LastIndexOf(','), dot = text.LastIndexOf('.');
            if (comma >= 0 && dot >= 0) text = comma > dot ? text.Replace(".", "").Replace(',', '.') : text.Replace(",", "");
            else if (comma >= 0) text = text.IndexOf(',') != comma ? text.Replace(",", "") : text.Replace(',', '.');
            else if (dot >= 0 && text.IndexOf('.') != dot) text = text.Replace(".", "");
            if (!double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double v)) throw new FormatException();
            return v;
        }

        private static string Show(double v)
        {
            double size = Math.Abs(v);
            if (size != 0 && (size >= 1e15 || size < 1e-6)) return v.ToString("0.######e+0", CultureInfo.CurrentCulture);
            return Math.Round(v, 10).ToString(size >= 10000 ? "#,0.##########" : "0.##########", CultureInfo.CurrentCulture);
        }

        // ------------------------------------------------------------------ Umrechnen

        private sealed class Unit { public string Kind, Symbol; public double Factor, Offset; }
        private static readonly Dictionary<string, Unit> Units = Build();

        private static Dictionary<string, Unit> Build()
        {
            var map = new Dictionary<string, Unit>(StringComparer.OrdinalIgnoreCase);
            void Add(string kind, double factor, string names, double offset = 0)
            {
                string[] all = names.Split(' ');
                var unit = new Unit { Kind = kind, Symbol = all[0], Factor = factor, Offset = offset };
                foreach (string n in all) map[n] = unit;
            }
            Add("l", 0.001, "mm millimeter"); Add("l", 0.01, "cm zentimeter centimeter centimetro"); Add("l", 1, "m meter metro metre"); Add("l", 1000, "km kilometer chilometri kilometros quilometros kilometre");
            Add("l", 0.0254, "in zoll inch inches pollici pulgadas polegadas inç"); Add("l", 0.3048, "ft fuß fuss feet foot piedi pies pés"); Add("l", 0.9144, "yd yard yards"); Add("l", 1609.344, "mi meile meilen mile miles miglia millas milhas mil"); Add("l", 1852, "nm seemeile seemeilen");
            Add("g", 0.001, "mg"); Add("g", 1, "g gramm gram grammi gramos gramas"); Add("g", 1000, "kg kilo kilogramm kilogram"); Add("g", 1e6, "t tonne tonnen tonnes ton"); Add("g", 453.59237, "lb lbs pfund pound pounds libbre libras"); Add("g", 28.349523125, "oz unze unzen ounce ounces");
            Add("v", 0.001, "ml milliliter"); Add("v", 0.01, "cl"); Add("v", 1, "l liter litri litros litre"); Add("v", 3.785411784, "gal gallone gallonen gallon gallons"); Add("v", 0.473176473, "pt pint pints"); Add("v", 0.2365882365, "cup cups tasse tassen");
            Add("a", 1, "m² m2 qm"); Add("a", 1e4, "ha hektar hectares"); Add("a", 1e6, "km² km2"); Add("a", 0.09290304, "ft² ft2 sqft"); Add("a", 4046.8564224, "acre acres");
            Add("s", 1 / 3.6, "km/h kmh kph"); Add("s", 1, "m/s"); Add("s", 0.44704, "mph"); Add("s", 1852 / 3600.0, "kn knoten knots");
            Add("d", 1, "B byte bytes"); Add("d", 1e3, "KB"); Add("d", 1e6, "MB"); Add("d", 1e9, "GB"); Add("d", 1e12, "TB"); Add("d", 1024, "KiB"); Add("d", 1048576, "MiB"); Add("d", 1073741824, "GiB"); Add("d", 1099511627776, "TiB");
            Add("z", 1, "s sek sec sekunden seconds"); Add("z", 60, "min minuten minutes"); Add("z", 3600, "h std stunden hours"); Add("z", 86400, "d tage days");
            Add("p", 1, "hPa mbar"); Add("p", 1000, "bar"); Add("p", 68.9475729, "psi");
            Add("e", 1, "kJ"); Add("e", 4.184, "kcal"); Add("e", 3600, "kWh"); Add("w", 1, "kW"); Add("w", 0.73549875, "PS cv hp");
            Add("t", 1, "°C c celsius"); Add("t", 5 / 9.0, "°F f fahrenheit", -32); Add("t", 1, "K kelvin", -273.15);
            return map;
        }

        /// <summary>Gruppen gleichartiger Einheiten für das Umrechner-Fenster.</summary>
        public static List<(string Kind, List<string> Symbols)> Kinds() { return Units.Values.Distinct().GroupBy(u => u.Kind).Select(g => (g.Key, g.Select(u => u.Symbol).ToList())).ToList(); }
        public static string Convert(double value, string from, string to)
        {
            Unit a = Units[from], b = Units[to];
            return Show(double.Parse(((value + a.Offset) * a.Factor / b.Factor - b.Offset).ToString("G7", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture));
        }

        private static readonly Regex Question = new Regex(@"^([\d.,\s]*\d)\s*([^\s\d]\S*)\s+(?:in|to|nach|zu|a|en|em|para|as|->|=)\s+(\S+)$", RegexOptions.IgnoreCase);

        private static string Convert(string text, IReadOnlyDictionary<string, double> rates, out bool needsRates)
        {
            needsRates = false;
            Match m = Question.Match(text.Replace("€", " eur ").Replace("$", " usd ").Replace("£", " gbp ").Trim());
            if (!m.Success) return null;
            double value;
            try { value = Number(m.Groups[1].Value.Replace(" ", "")); }
            catch (FormatException) { return null; }
            string from = m.Groups[2].Value, to = m.Groups[3].Value;
            if (Units.TryGetValue(from, out Unit a) && Units.TryGetValue(to, out Unit b) && a.Kind == b.Kind)
            {
                double result = (value + a.Offset) * a.Factor / b.Factor - b.Offset;
                return Show(double.Parse(result.ToString("G7", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)) + " " + b.Symbol;
            }
            if (!Currency.IsCode(from) || !Currency.IsCode(to)) return null;
            if (rates == null) { needsRates = true; return null; }
            if (!rates.TryGetValue(from.ToUpperInvariant(), out double x) || !rates.TryGetValue(to.ToUpperInvariant(), out double y)) return null;
            return (value / x * y).ToString("#,0.00", CultureInfo.CurrentCulture) + " " + to.ToUpperInvariant();
        }
    }

    /// <summary>
    /// Referenzkurse der Europäischen Zentralbank. Abgefragt wird nur nach Zustimmung, höchstens einmal täglich und
    /// nur, wenn wirklich eine Währung umgerechnet wird. Übertragen wird nichts außer der Anfrage selbst.
    /// </summary>
    internal static class Currency
    {
        private const string Source = "https://www.ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml";
        private static readonly string[] Codes = "EUR USD JPY CZK DKK GBP HUF PLN RON SEK CHF ISK NOK TRY AUD BRL CAD CNY HKD IDR ILS INR KRW MXN MYR NZD PHP SGD THB ZAR BGN".Split(' ');
        private static string FilePath => Path.Combine(LocalState.Folder, "Kurse.xml");
        private static Dictionary<string, double> _rates;
        private static bool _busy;

        /// <summary>Tag der Kurse, zum Anzeigen.</summary>
        public static DateTime Day { get; private set; }
        public static bool IsCode(string text) { return Codes.Contains(text, StringComparer.OrdinalIgnoreCase); }

        /// <summary>Bekannte Kurse; null ohne Zustimmung oder solange keine da sind.</summary>
        public static IReadOnlyDictionary<string, double> Rates
        {
            get
            {
                if (LocalState.Current.CurrencyRates != true) return null;
                if (_rates == null && File.Exists(FilePath))
                    try { Take(File.ReadAllText(FilePath)); }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Xml.XmlException || ex is FormatException) { }
                return _rates;
            }
        }

        /// <summary>Holt die Kurse, wenn heute noch nicht geschehen; true = neue sind da.</summary>
        public static async Task<bool> Refresh()
        {
            LocalState local = LocalState.Current;
            if (_busy || local.CurrencyRates != true || _rates != null && DateTime.UtcNow - local.LastRates < TimeSpan.FromHours(20)) return false;
            _busy = true;
            try
            {
                using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(12) })
                {
                    string xml = await client.GetStringAsync(Source);
                    Take(xml);
                    File.WriteAllText(FilePath, xml);
                }
                local.LastRates = DateTime.UtcNow;
                local.Save();
                return true;
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is IOException || ex is UnauthorizedAccessException || ex is System.Xml.XmlException || ex is FormatException) { return false; }
            finally { _busy = false; }
        }

        private static void Take(string xml)
        {
            var rates = new Dictionary<string, double> { ["EUR"] = 1 };
            foreach (XElement cube in XDocument.Parse(xml).Descendants().Where(e => e.Name.LocalName == "Cube"))
            {
                if (cube.Attribute("time") != null) Day = DateTime.ParseExact(cube.Attribute("time").Value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                if (cube.Attribute("currency") != null) rates[cube.Attribute("currency").Value] = double.Parse(cube.Attribute("rate").Value, CultureInfo.InvariantCulture);
            }
            if (rates.Count < 10) throw new FormatException();
            _rates = rates;
        }
    }

    /// <summary>Seiten der Windows-Einstellungen, in der Suche unter ihrem Namen zu finden.</summary>
    internal static class WindowsSettings
    {
        public const string Prefix = "settings:";
        // Textschlüssel und Seite; die Namen stehen in Texte\Strings*.resx als "Set…"
        private static readonly string[] Pages = { "display", "sound", "notifications", "powersleep", "storagesense", "multitasking", "about", "bluetooth", "printers", "mousetouchpad", "network-wifi", "network-vpn", "personalization-background", "themes", "taskbar", "appsfeatures", "defaultapps", "startupapps", "yourinfo", "dateandtime", "regionlanguage", "easeofaccess-display", "privacy", "windowsupdate" };

        public static IEnumerable<DockItem> All()
        {
            string[] names = L.T("SettingsPages").Split(';');
            for (int i = 0; i < Pages.Length && i < names.Length; i++)
                yield return new DockItem { Kind = ItemKind.System, Name = names[i].Trim(), Target = Prefix + Pages[i] };
        }
    }
}
