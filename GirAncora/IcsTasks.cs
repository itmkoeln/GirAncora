using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace GirAncora
{
    internal static partial class IcsParser
    {
        /// <summary>Aufgabe aus einer CalDAV-Ressource; null, wenn keine darin steht.</summary>
        internal static TaskItem ReadTask(string text)
        {
            Entry e = null; int inner = 0;
            foreach (string raw in Unfold(text))
            {
                Line l = Split(raw);
                if (l == null) continue;
                if (l.Name == "BEGIN" && l.Value == "VTODO" && e == null) e = new Entry();
                else if (e == null) continue;
                else if (l.Name == "END" && l.Value == "VTODO") break;
                else if (l.Name == "BEGIN") inner++;
                else if (l.Name == "END") inner--;
                else if (inner == 0) e.Lines.Add(l);
            }
            if (e == null) return null;
            string status = e.Text("STATUS").ToUpperInvariant();
            var t = new TaskItem { Id = e.Text("UID"), Title = e.Text("SUMMARY").Replace('\n', ' ').Trim(), Done = status == "COMPLETED" || status == "CANCELLED" || e.Get("COMPLETED") != null, Rule = e.Get("RRULE")?.Value, Raw = text };
            t.Notes = e.Get("DESCRIPTION") == null ? null : e.Text("DESCRIPTION").Replace("\r", "");
            t.Priority = int.TryParse(e.Text("PRIORITY"), out int rank) && rank > 0 && rank < 10 ? rank : 0;
            if (Parse(e.Get("DUE"), out Moment due)) { t.Due = due.Local(due.Wall); t.HasTime = !due.DateOnly; }
            if (Parse(e.Get("COMPLETED"), out Moment done)) t.DoneAt = ToUtc(done);
            return t;
        }

        /// <summary>Schreibt nur, was sich an der Aufgabe geändert hat; alles andere (Notizen, Unteraufgaben, Alarme) bleibt stehen.</summary>
        internal static string WriteTask(TaskItem t)
        {
            string now = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'");
            List<string> lines = t.Raw == null
                ? new List<string> { "BEGIN:VCALENDAR", "VERSION:2.0", "PRODID:-//GirAncora//DE", "BEGIN:VTODO", "UID:" + t.Id, "CREATED:" + now, "END:VTODO", "END:VCALENDAR" }
                : Unfold(t.Raw).ToList();
            TaskItem old = t.Raw == null ? new TaskItem() : ReadTask(t.Raw);
            bool moved = old.Due != t.Due || old.HasTime != t.HasTime;
            var drop = new HashSet<string> { "SUMMARY", "STATUS", "COMPLETED", "PERCENT-COMPLETE", "RRULE", "LAST-MODIFIED", "DTSTAMP" };
            bool noted = (old.Notes ?? "") != (t.Notes ?? ""), ranked = old.Priority != t.Priority;
            if (noted) drop.Add("DESCRIPTION");
            if (ranked) drop.Add("PRIORITY");
            if (moved) { drop.Add("DUE"); drop.Add("DTSTART"); drop.Add("DURATION"); }
            var fresh = new List<string> { "DTSTAMP:" + now, "LAST-MODIFIED:" + now, "SUMMARY:" + Escape(t.Title) };
            if (t.Done) { fresh.Add("STATUS:COMPLETED"); fresh.Add("PERCENT-COMPLETE:100"); fresh.Add("COMPLETED:" + (t.DoneAt ?? DateTime.UtcNow).ToString("yyyyMMdd'T'HHmmss'Z'")); }
            else fresh.Add("STATUS:NEEDS-ACTION");
            if (!string.IsNullOrEmpty(t.Rule) && t.Due != null) fresh.Add("RRULE:" + t.Rule);
            if (noted && !string.IsNullOrEmpty(t.Notes)) fresh.Add("DESCRIPTION:" + Escape(t.Notes));
            if (ranked && t.Priority > 0) fresh.Add("PRIORITY:" + t.Priority);
            if (moved && t.Due is DateTime due)
            {
                string value = t.HasTime ? ":" + ToUtc(new Moment { Wall = due }).ToString("yyyyMMdd'T'HHmmss'Z'") : ";VALUE=DATE:" + due.ToString("yyyyMMdd");
                if (!string.IsNullOrEmpty(t.Rule)) fresh.Add("DTSTART" + value); // Serien brauchen einen Anfang
                fresh.Add("DUE" + value);
            }
            var result = new List<string>();
            bool inside = false; int inner = 0;
            foreach (string raw in lines)
            {
                Line l = Split(raw);
                string name = l?.Name ?? "", v = l?.Value ?? "";
                if (name == "BEGIN" && v == "VTODO" && !inside) { inside = true; result.Add(raw); continue; }
                if (inside)
                {
                    if (name == "END" && v == "VTODO") { result.AddRange(fresh); inside = false; }
                    else if (name == "BEGIN") inner++;
                    else if (name == "END") inner--;
                    else if (inner == 0 && drop.Contains(name)) continue;
                }
                result.Add(raw);
            }
            return string.Join("\r\n", result.Select(Fold)) + "\r\n";
        }

        /// <summary>Nächster Termin der Wiederholung nach "after"; null, wenn die Serie zu Ende ist. rule wird bei COUNT heruntergezählt.</summary>
        internal static DateTime? Next(ref string rule, DateTime start, bool hasTime, DateTime after)
        {
            try { return Following(ref rule, start, hasTime, after); }
            catch (Exception ex) when (ex is ArgumentException || ex is OverflowException) { return null; } // unsinnige Regel vom Server: dann gilt die Aufgabe als einmalig
        }

        private static DateTime? Following(ref string rule, DateTime start, bool hasTime, DateTime after)
        {
            var from = new Moment { Wall = start, DateOnly = !hasTime };
            int skipped = 0;
            foreach (DateTime at in Expand(rule, from, start, after.AddYears(9)))
            {
                if (at <= start) continue;
                skipped++;
                if (at <= after) continue;
                rule = Regex.Replace(rule, @"COUNT=(\d+)", m => "COUNT=" + Math.Max(1, int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) - skipped));
                return at;
            }
            return null;
        }

        private static string Escape(string text) { return text.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\r\n", "\\n").Replace("\n", "\\n").Replace("\r", "\\n"); }

        /// <summary>Zeilen über 75 Bytes umbrechen, ohne ein Zeichen zu zerschneiden.</summary>
        private static string Fold(string line)
        {
            if (Encoding.UTF8.GetByteCount(line) <= 75) return line;
            var b = new StringBuilder(); int size = 0;
            for (int i = 0; i < line.Length; i++)
            {
                int n = char.IsHighSurrogate(line[i]) && i + 1 < line.Length ? 2 : 1, bytes = Encoding.UTF8.GetByteCount(line.Substring(i, n));
                if (size + bytes > 73) { b.Append("\r\n "); size = 1; }
                b.Append(line, i, n); size += bytes; i += n - 1;
            }
            return b.ToString();
        }
    }
}
