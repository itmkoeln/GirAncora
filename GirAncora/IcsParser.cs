using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace GirAncora
{
    /// <summary>Ein Termin in Ortszeit; bei ganztägigen ist End der Tag danach.</summary>
    internal sealed class CalendarEvent
    {
        public DateTime Start, End;
        public bool AllDay;
        public string Title = "", Location = "", Join, Key = "";
        public int Color;
    }

    /// <summary>Kalender im iCalendar-Format (RFC 5545) samt Serien, Ausnahmen und Zeitzonen.</summary>
    internal static partial class IcsParser
    {
        private sealed class Line { public string Name, Value; public Dictionary<string, string> Args = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); }
        private sealed class Entry
        {
            public readonly List<Line> Lines = new List<Line>();
            public Line Get(string name) { return Lines.FirstOrDefault(l => l.Name == name); }
            public string Text(string name) { Line l = Get(name); return l == null ? "" : Unescape(l.Value); }
        }

        /// <summary>Zeitpunkt in der Zone des Termins; Serien rechnen in dieser Zone, damit 9 Uhr auch nach der Zeitumstellung 9 Uhr bleibt.</summary>
        private struct Moment
        {
            public DateTime Wall; public TimeZoneInfo Zone; public bool DateOnly;
            public DateTime Local(DateTime wall) { return DateOnly ? wall : ToLocal(wall, Zone); }
        }

        public static List<CalendarEvent> Read(string text, DateTime from, DateTime to)
        {
            var entries = new List<Entry>();
            Entry current = null;
            int inner = 0;
            foreach (string raw in Unfold(text))
            {
                Line l = Split(raw);
                if (l == null) continue;
                if (l.Name == "BEGIN" && l.Value == "VEVENT") { current = new Entry(); inner = 0; }
                else if (current == null) continue;
                else if (l.Name == "END" && l.Value == "VEVENT") { entries.Add(current); current = null; }
                else if (l.Name == "BEGIN") inner++; // VALARM
                else if (l.Name == "END") inner--;
                else if (inner == 0) current.Lines.Add(l);
            }

            var result = new List<CalendarEvent>();
            foreach (IGrouping<string, Entry> group in entries.GroupBy(e => e.Text("UID").Length > 0 ? e.Text("UID") : Guid.NewGuid().ToString()))
            {
                // Einzeln geänderte Termine einer Serie ersetzen den ursprünglichen.
                List<Entry> changed = group.Where(e => e.Get("RECURRENCE-ID") != null).ToList();
                var replaced = new HashSet<DateTime>();
                foreach (Entry e in changed) if (Parse(e.Get("RECURRENCE-ID"), out Moment id)) replaced.Add(id.Local(id.Wall));
                // Ein einzelner unsinniger Termin soll nicht den ganzen Kalender kosten.
                foreach (Entry e in group)
                    try { Add(result, e, changed.Contains(e) ? null : replaced, from, to); }
                    catch (Exception ex) when (ex is ArgumentException || ex is OverflowException || ex is FormatException) { System.Diagnostics.Debug.WriteLine(ex.Message); }
            }
            return result.OrderBy(e => e.Start).ThenBy(e => e.Title, StringComparer.CurrentCulture).ToList();
        }

        private static void Add(List<CalendarEvent> result, Entry e, HashSet<DateTime> replaced, DateTime from, DateTime to)
        {
            if (e.Text("STATUS").Equals("CANCELLED", StringComparison.OrdinalIgnoreCase) || !Parse(e.Get("DTSTART"), out Moment start)) return;
            TimeSpan length = start.DateOnly ? TimeSpan.FromDays(1) : TimeSpan.Zero;
            if (Parse(e.Get("DTEND"), out Moment end)) length = start.DateOnly ? end.Wall - start.Wall : ToUtc(end) - ToUtc(start);
            else if (e.Get("DURATION") != null) length = Duration(e.Get("DURATION").Value);
            if (length < TimeSpan.Zero) length = TimeSpan.Zero;

            var skip = new HashSet<DateTime>();
            foreach (Line l in e.Lines.Where(l => l.Name == "EXDATE"))
                foreach (string v in l.Value.Split(',')) if (Parse(l, v, out Moment x)) skip.Add(x.Local(x.Wall));
            var walls = new List<DateTime> { start.Wall };
            Line rule = e.Get("RRULE");
            // Einen Tag Rand lassen, weil hier noch in der Zone des Termins gerechnet wird.
            if (rule != null) walls.AddRange(Expand(rule.Value, start, from - length - TimeSpan.FromDays(1), to.AddDays(1)));
            foreach (Line l in e.Lines.Where(l => l.Name == "RDATE"))
                foreach (string v in l.Value.Split(',')) if (Parse(l, v.Split('/')[0], out Moment x)) walls.Add(x.Wall);

            string join = JoinLink(e);
            foreach (DateTime wall in walls.Distinct())
            {
                DateTime at = start.Local(wall);
                if (skip.Contains(at) || replaced != null && replaced.Contains(at)) continue;
                DateTime until = start.DateOnly ? at + length : ToLocalFromUtc(ToUtc(new Moment { Wall = wall, Zone = start.Zone }) + length);
                if (at >= to || until <= from && !(until == at && at >= from)) continue;
                result.Add(new CalendarEvent { Start = at, End = until, AllDay = start.DateOnly, Title = e.Text("SUMMARY").Trim(), Location = e.Text("LOCATION").Trim(), Join = join, Key = e.Text("UID") + "|" + at.Ticks });
            }
        }

        // ------------------------------------------------------------------ Serien

        private static readonly string[] DayNames = { "SU", "MO", "TU", "WE", "TH", "FR", "SA" };

        private static IEnumerable<DateTime> Expand(string rule, Moment start, DateTime from, DateTime to)
        {
            Dictionary<string, string> r = rule.Split(';').Select(p => p.Split('=')).Where(p => p.Length == 2).GroupBy(p => p[0].Trim().ToUpperInvariant()).ToDictionary(g => g.Key, g => g.First()[1].Trim().ToUpperInvariant());
            string freq = r.TryGetValue("FREQ", out string f) ? f : "";
            if (Array.IndexOf(new[] { "DAILY", "WEEKLY", "MONTHLY", "YEARLY" }, freq) < 0) yield break; // stündliche Serien gibt es in Kalendern praktisch nicht
            int Number(string name, int other) => r.TryGetValue(name, out string t) && int.TryParse(t, out int v) ? v : other;
            List<int> Numbers(string name) => r.TryGetValue(name, out string t) ? t.Split(',').Select(x => int.TryParse(x, out int v) ? v : 0).Where(v => v != 0).ToList() : new List<int>();
            int interval = Math.Max(1, Number("INTERVAL", 1)), count = Number("COUNT", int.MaxValue);
            DateTime last = DateTime.MaxValue;
            if (r.TryGetValue("UNTIL", out string until) && Parse(new Line { Name = "UNTIL" }, until, out Moment u))
                last = u.DateOnly || start.DateOnly ? u.Wall.Date.AddDays(1).AddTicks(-1) : u.Zone == null ? u.Wall : TimeZoneInfo.ConvertTimeFromUtc(ToUtc(u), start.Zone ?? TimeZoneInfo.Local);
            var days = new List<(int Nth, DayOfWeek Day)>();
            if (r.TryGetValue("BYDAY", out string by))
                foreach (Match m in Regex.Matches(by, @"([+-]?\d+)?(SU|MO|TU|WE|TH|FR|SA)")) days.Add((m.Groups[1].Success ? int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : 0, (DayOfWeek)Array.IndexOf(DayNames, m.Groups[2].Value)));
            List<int> monthDays = Numbers("BYMONTHDAY"), months = Numbers("BYMONTH"), positions = Numbers("BYSETPOS");
            DayOfWeek first = r.TryGetValue("WKST", out string wk) && Array.IndexOf(DayNames, wk) >= 0 ? (DayOfWeek)Array.IndexOf(DayNames, wk) : DayOfWeek.Monday;
            TimeSpan time = start.Wall.TimeOfDay;
            DateTime day = start.Wall.Date;

            // Ohne COUNT dürfen alte Zeiträume übersprungen werden.
            long step = 0;
            if (count == int.MaxValue && from > start.Wall)
            {
                double ago = (from - start.Wall).TotalDays;
                step = Math.Max(0, (long)(ago / (freq == "DAILY" ? 1 : freq == "WEEKLY" ? 7 : freq == "MONTHLY" ? 31 : 366) / interval) - 2);
            }
            int found = 0;
            for (long guard = 0; guard < 20000; guard++, step++)
            {
                var set = new List<DateTime>();
                DateTime period;
                switch (freq)
                {
                    case "DAILY":
                        period = day.AddDays(step * interval);
                        if ((days.Count == 0 || days.Any(d => d.Day == period.DayOfWeek)) && (monthDays.Count == 0 || InMonth(period, monthDays))) set.Add(period);
                        break;
                    case "WEEKLY":
                        period = day.AddDays(-(((int)day.DayOfWeek - (int)first + 7) % 7)).AddDays(step * interval * 7);
                        for (int i = 0; i < 7; i++) { DateTime d = period.AddDays(i); if (days.Count == 0 ? d.DayOfWeek == day.DayOfWeek : days.Any(x => x.Day == d.DayOfWeek)) set.Add(d); }
                        break;
                    case "MONTHLY":
                        period = new DateTime(day.Year, day.Month, 1).AddMonths((int)(step * interval));
                        set.AddRange(MonthDays(period, days, monthDays, day.Day));
                        break;
                    default:
                        if (day.Year + step * interval > 9000) yield break;
                        period = new DateTime(day.Year + (int)(step * interval), 1, 1);
                        if (months.Count > 0) foreach (int m in months.Where(m => m >= 1 && m <= 12)) set.AddRange(MonthDays(new DateTime(period.Year, m, 1), days, monthDays, day.Day));
                        else if (monthDays.Count > 0) for (int m = 1; m <= 12; m++) set.AddRange(MonthDays(new DateTime(period.Year, m, 1), days, monthDays, day.Day));
                        else if (days.Count > 0) set.AddRange(Weekdays(period, period.AddYears(1), days));
                        else if (day.Day <= DateTime.DaysInMonth(period.Year, day.Month)) set.Add(new DateTime(period.Year, day.Month, day.Day));
                        break;
                }
                if (months.Count > 0) set.RemoveAll(d => !months.Contains(d.Month));
                set = set.Distinct().OrderBy(d => d).ToList();
                if (positions.Count > 0) set = positions.Select(p => p > 0 ? p - 1 : set.Count + p).Where(i => i >= 0 && i < set.Count).Distinct().OrderBy(i => i).Select(i => set[i]).ToList();
                foreach (DateTime d in set)
                {
                    DateTime at = d + time;
                    if (at < start.Wall) continue;
                    if (at > last || ++found > count) yield break;
                    if (at >= to) yield break;
                    if (at >= from) yield return at;
                }
                if (period > to) yield break;
            }
        }

        private static bool InMonth(DateTime d, List<int> monthDays) { int n = DateTime.DaysInMonth(d.Year, d.Month); return monthDays.Any(m => (m > 0 ? m : n + m + 1) == d.Day); }

        private static IEnumerable<DateTime> MonthDays(DateTime month, List<(int Nth, DayOfWeek Day)> days, List<int> monthDays, int startDay)
        {
            int n = DateTime.DaysInMonth(month.Year, month.Month);
            if (days.Count > 0)
            {
                IEnumerable<DateTime> hits = Weekdays(month, month.AddMonths(1), days);
                return monthDays.Count == 0 ? hits : hits.Where(d => InMonth(d, monthDays));
            }
            if (monthDays.Count > 0) return monthDays.Select(m => m > 0 ? m : n + m + 1).Where(m => m >= 1 && m <= n).Select(m => month.AddDays(m - 1));
            return startDay <= n ? new[] { month.AddDays(startDay - 1) } : new DateTime[0]; // 31. gibt es nicht in jedem Monat
        }

        private static IEnumerable<DateTime> Weekdays(DateTime from, DateTime to, List<(int Nth, DayOfWeek Day)> days)
        {
            foreach ((int nth, DayOfWeek day) in days)
            {
                var all = new List<DateTime>();
                for (DateTime d = from.AddDays(((int)day - (int)from.DayOfWeek + 7) % 7); d < to; d = d.AddDays(7)) all.Add(d);
                if (nth == 0) foreach (DateTime d in all) yield return d;
                else { int i = nth > 0 ? nth - 1 : all.Count + nth; if (i >= 0 && i < all.Count) yield return all[i]; }
            }
        }

        // ------------------------------------------------------------------ Zeiten

        private static bool Parse(Line line, out Moment m) { m = default(Moment); return line != null && Parse(line, line.Value, out m); }

        private static bool Parse(Line line, string text, out Moment m)
        {
            m = default(Moment);
            text = text.Trim();
            if (DateTime.TryParseExact(text, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d)) { m = new Moment { Wall = d, DateOnly = true }; return true; }
            bool utc = text.EndsWith("Z", StringComparison.OrdinalIgnoreCase);
            if (!DateTime.TryParseExact(text.TrimEnd('Z', 'z'), new[] { "yyyyMMdd'T'HHmmss", "yyyyMMdd'T'HHmm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return false;
            m = new Moment { Wall = d, Zone = utc ? TimeZoneInfo.Utc : line.Args.TryGetValue("TZID", out string id) ? Zone(id) : null };
            return true;
        }

        private static readonly Dictionary<string, TimeZoneInfo> Zones = new Dictionary<string, TimeZoneInfo>(StringComparer.OrdinalIgnoreCase);

        /// <summary>null = Ortszeit. Kennt Namen wie Europe/Berlin und "W. Europe Standard Time".</summary>
        private static TimeZoneInfo Zone(string id)
        {
            id = id.Trim('"', ' ');
            lock (Zones)
            {
                if (Zones.TryGetValue(id, out TimeZoneInfo zone)) return zone;
                Match path = Regex.Match(id, @"([A-Za-z_]+/[A-Za-z_]+(?:/[A-Za-z_]+)?)$"); // /freeassociation.sourceforge.net/Europe/Berlin
                foreach (string name in new[] { id, path.Success ? path.Value : id })
                    try { return Zones[id] = TimeZoneInfo.FindSystemTimeZoneById(name); }
                    catch (Exception ex) when (ex is TimeZoneNotFoundException || ex is InvalidTimeZoneException || ex is System.Security.SecurityException) { }
                return Zones[id] = null;
            }
        }

        private static DateTime ToUtc(Moment m)
        {
            TimeZoneInfo zone = m.Zone ?? TimeZoneInfo.Local;
            DateTime wall = DateTime.SpecifyKind(m.Wall, DateTimeKind.Unspecified);
            while (zone.IsInvalidTime(wall)) wall = wall.AddMinutes(30); // übersprungene Stunde im Frühjahr
            return TimeZoneInfo.ConvertTimeToUtc(wall, zone);
        }
        private static DateTime ToLocal(DateTime wall, TimeZoneInfo zone) { return ToLocalFromUtc(ToUtc(new Moment { Wall = wall, Zone = zone })); }
        private static DateTime ToLocalFromUtc(DateTime utc) { return DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZoneInfo.Local), DateTimeKind.Unspecified); }

        private static TimeSpan Duration(string text)
        {
            Match m = Regex.Match(text, @"^([+-])?P(?:(\d+)W)?(?:(\d+)D)?(?:T(?:(\d+)H)?(?:(\d+)M)?(?:(\d+)S)?)?$");
            if (!m.Success) return TimeSpan.Zero;
            int N(int i) => m.Groups[i].Success && int.TryParse(m.Groups[i].Value, out int v) ? v : 0;
            var t = new TimeSpan(N(2) * 7 + N(3), N(4), N(5), N(6));
            return m.Groups[1].Value == "-" ? -t : t;
        }

        // ------------------------------------------------------------------ Text

        private static IEnumerable<string> Unfold(string text)
        {
            System.Text.StringBuilder line = null; // eingebettete Bilder haben Zehntausende Folgezeilen
            foreach (string raw in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                if (raw.Length > 0 && (raw[0] == ' ' || raw[0] == '\t') && line != null) { line.Append(raw, 1, raw.Length - 1); continue; }
                if (line != null && line.Length > 0) yield return line.ToString();
                line = new System.Text.StringBuilder(raw);
            }
            if (line != null && line.Length > 0) yield return line.ToString();
        }

        private static Line Split(string raw)
        {
            bool quoted = false;
            int colon = -1;
            var parts = new List<string>();
            int from = 0;
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c == '"') quoted = !quoted;
                else if (!quoted && (c == ';' || c == ':')) { parts.Add(raw.Substring(from, i - from)); from = i + 1; if (c == ':') { colon = i; break; } }
            }
            if (colon < 0) return null;
            var l = new Line { Name = parts[0].Trim().ToUpperInvariant(), Value = raw.Substring(colon + 1) };
            foreach (string p in parts.Skip(1)) { int eq = p.IndexOf('='); if (eq > 0) l.Args[p.Substring(0, eq)] = p.Substring(eq + 1).Trim('"'); }
            return l;
        }

        private static string Unescape(string text) { return Regex.Replace(text, @"\\([nN\\;,])", m => m.Groups[1].Value == "n" || m.Groups[1].Value == "N" ? "\n" : m.Groups[1].Value); }

        // ------------------------------------------------------------------ Beitreten

        private static string JoinLink(Entry e)
        {
            foreach (string name in new[] { "X-MICROSOFT-SKYPETEAMSMEETINGURL", "X-GOOGLE-CONFERENCE", "CONFERENCE", "LOCATION", "URL", "DESCRIPTION" })
                if (FindJoin(e.Text(name)) is string link) return link;
            return null;
        }

        /// <summary>Nur Adressen bekannter Besprechungsdienste und nur https; null = kein Link.</summary>
        internal static string FindJoin(string text)
        {
            foreach (Match m in Regex.Matches(text ?? "", @"https://[^\s<>""'\\)\]]+", RegexOptions.IgnoreCase))
            {
                if (!Uri.TryCreate(m.Value.TrimEnd('.', ',', ';'), UriKind.Absolute, out Uri uri) || uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length > 0) continue;
                string host = uri.IdnHost.ToLowerInvariant(), path = uri.AbsolutePath;
                bool Is(string domain) => host == domain || host.EndsWith("." + domain, StringComparison.Ordinal);
                if ((Is("teams.microsoft.com") || Is("teams.live.com") || Is("teams.cloud.microsoft")) && path.Contains("/meet") || Is("zoom.us") && Regex.IsMatch(path, "^/(j|w|my|s)/") || Is("meet.google.com") && path.Length > 3
                    || Is("webex.com") && path.Length > 3 || Is("meet.jit.si") && path.Length > 1 || Is("whereby.com") && path.Length > 1 || Is("gotomeeting.com") || Is("gotomeet.me")) return uri.AbsoluteUri;
            }
            return null;
        }
    }
}
