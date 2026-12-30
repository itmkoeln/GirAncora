using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace GirAncora
{
    /// <summary>Ein Treffer der Suche, der etwas tut: Befehl, Einstellungsseite, Webadresse, Kontakt oder Emoji.</summary>
    internal sealed class SearchAction
    {
        public string Glyph, Emoji;
        /// <summary>Liefert den Hinweis für das Dock oder null.</summary>
        public Func<DockForm, string> Run;
        /// <summary>In einem Ring: danach neu füllen und stehen bleiben.</summary>
        public bool Again;
        public static DockItem Item(string name, string glyph, Func<DockForm, string> run) { return new DockItem { Kind = ItemKind.Answer, Name = name, Data = new SearchAction { Glyph = glyph, Run = run } }; }
    }

    /// <summary>Befehle in der Suche: "timer 10", "aufgabe Milch morgen", "nicht stören 1h", "notiz …", dazu die Seiten der Einstellungen.</summary>
    internal static class Commands
    {
        public static IEnumerable<DockItem> For(string search, Settings s)
        {
            string text = search.Trim();
            if (text.Length < 2) yield break;
            if (s.SearchCommands)
            {
                DockItem found = Command(text);
                if (found != null) yield return found;
                if (text.Length > 2 && SearchRank.Of(L.T("WhatTitle"), null, text) is int fits && fits >= 0 && fits <= 2) yield return SearchAction.Item(L.T("WhatTitle"), "App:Settings", dock => { WhatForm.Open(dock); return null; });
                if (text.Length > 2)
                    foreach (string page in SettingsForm.PageNames())
                        if (SearchRank.Of(page, null, text) is int rank && rank >= 0 && rank <= 1)
                        {
                            string to = page;
                            yield return SearchAction.Item(L.T("SettingsMenu").TrimEnd('…') + ": " + page, "App:Settings", dock => { dock.OpenSettingsPage(to); return null; });
                        }
            }
            if (s.SearchWeb && WebSearch.For(text, s.WebShortcuts) is DockItem web) yield return web;
            if (!Presenting.On) foreach (Note n in NoteStore.Find(text)) { Note one = n; yield return SearchAction.Item(one.Text.Trim().Split('\n')[0] is string first && first.Length > 40 ? first.Substring(0, 39) + "…" : one.Text.Trim().Split('\n')[0], Helpers.Notes, _ => { NoteStore.Reveal(one); return null; }); }
            if (s.SearchContacts) foreach (DockItem i in Contacts.Find(text)) yield return i;
            if (s.SearchEmoji && text[0] == ':') foreach (DockItem i in Emojis.Find(text.Substring(1))) yield return i;
        }

        private static DockItem Command(string text)
        {
            // Die englischen Wörter gelten in jeder Sprache.
            if (Features.On(Features.Helpers) && After(text, L.T("WordsTimer") + ",timer,alarm") is string t)
            {
                if (Clock(t, out TimeSpan at, out string about)) return SearchAction.Item(L.T("CommandAlarm", (DateTime.Today + at).ToString("t", L.Culture)) + Tail(about), Helpers.Timer, _ => { Alarms.Add(new Alarm { Clock = true, Due = Alarm.Next(DateTime.Today + at, DateTime.Now), Text = about }); return L.T("CommandDone"); });
                if (Duration(t, true, out TimeSpan time, out about)) return SearchAction.Item(L.T("CommandTimer", Alarms.Format(time)) + Tail(about), Helpers.Timer, _ => { Alarms.Add(new Alarm { Due = DateTime.UtcNow + time, Text = about }); return L.T("CommandDone"); });
            }
            if (TaskStore.Allowed && After(text, L.T("WordsTask") + ",task,todo") is string job)
            {
                QuickTask q = TaskStore.Quick(job);
                if (!string.IsNullOrEmpty(q.Title)) return new DockItem { Kind = ItemKind.Answer, Data = q, Name = q.Title + (q.Due == null ? "" : ", " + TaskStore.When(new TaskItem { Due = q.Due, HasTime = q.HasTime })) };
            }
            if (Features.On(Features.Helpers) && After(text, L.T("WordsNote") + ",note") is string note && note.Length > 0) return SearchAction.Item(L.T("CommandNote", note), Helpers.Notes, _ => { NoteStore.Add(null, note); return null; });
            // schon "nicht" genügt, damit der Befehl auftaucht
            if (Quiet.Offered && (After(text, L.T("WordsQuiet") + ",quiet") ?? (text.Length > 3 && L.T("WordsQuiet").Split(',').Any(w => w.Trim().StartsWith(text, StringComparison.CurrentCultureIgnoreCase)) ? "" : null)) is string rest)
            {
                if (Quiet.Active && (rest.Length == 0 || L.T("WordsOff").Split(',').Append("off").Any(w => w.Trim().Equals(rest, StringComparison.CurrentCultureIgnoreCase)))) return SearchAction.Item(L.T("CommandQuietOff"), Quiet.Action, _ => { Quiet.Off(); return L.T("CommandDone"); });
                if (rest.Length == 0) rest = "1h";
                if (Duration(rest, false, out TimeSpan still, out string _)) return SearchAction.Item(L.T("CommandQuiet", Alarms.Format(still)), Quiet.Action, _ => { Quiet.For(still); return L.T("CommandDone"); });
            }
            return null;
        }

        private static string Tail(string about) { return about.Length == 0 ? "" : ": " + about; }

        /// <summary>Was hinter einem der Wörter steht; null = der Text beginnt mit keinem davon.</summary>
        internal static string After(string text, string words)
        {
            foreach (string w in words.Split(',').Select(w => w.Trim()).Where(w => w.Length > 0).OrderByDescending(w => w.Length))
                if (text.StartsWith(w, StringComparison.CurrentCultureIgnoreCase) && (text.Length == w.Length || text[w.Length] == ' ' || text[w.Length] == ':')) return text.Substring(w.Length).Trim(' ', ':');
            return null;
        }

        private static bool Clock(string text, out TimeSpan at, out string about)
        {
            at = default; about = "";
            Match m = Regex.Match(text, @"^(\d{1,2}):(\d{2})(?:\s+(.*))?$");
            if (!m.Success || int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) > 23 || int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) > 59) return false;
            at = new TimeSpan(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture), 0);
            about = m.Groups[3].Value.Trim();
            return true;
        }

        /// <summary>"10", "90 s", "1h", "1h30", "1,5 Std Nudeln". Eine Zahl allein sind Minuten.</summary>
        internal static bool Duration(string text, bool withText, out TimeSpan time, out string about)
        {
            time = default; about = "";
            Match m = Regex.Match(text, @"^(\d{1,3})(?:[.,](\d))?\s*(s|sec|сек|с|sekunden|seconden?|sekunder|sekund|sekundy|sek|sekunden?|seconds?|segundos?|secondi|secondes?|saniye|sn|m|min|minuten?|minutes?|minuter|minutter|minutt|minutte|minuut|minuty|minut|хвилин|хв|minutos?|minuti|dakika|dk|h|std|stund|uur|u|timmar|timme|timer|time|tim|t|godziny|godzina|godzin|godz|година|годин|год|stunden?|hours?|horas?|ore|ora|heures?|saat|sa)?(?:\s*(\d{1,2})\s*(?:m|min|dk)?)?(?:\s+(.*))?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (!m.Success) return false;
            string unit = m.Groups[3].Value.ToLowerInvariant();
            bool hours = unit.Length > 0 && (unit[0] == 'h' || unit.StartsWith("st", StringComparison.Ordinal) || unit.StartsWith("or", StringComparison.Ordinal) || unit == "saat" || unit == "sa" || unit[0] == 'u' || unit[0] == 't' || unit[0] == 'g' || unit[0] == 'г'), seconds = !hours && unit.Length > 0 && (unit[0] == 's' || unit[0] == 'с');
            if (m.Groups[4].Success && !hours) return false;
            double value = double.Parse(m.Groups[1].Value + "." + (m.Groups[2].Success ? m.Groups[2].Value : "0"), CultureInfo.InvariantCulture);
            time = seconds ? TimeSpan.FromSeconds(value) : hours ? TimeSpan.FromHours(value) + TimeSpan.FromMinutes(m.Groups[4].Success ? int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture) : 0) : TimeSpan.FromMinutes(value);
            about = m.Groups[5].Value.Trim();
            return (withText || about.Length == 0) && time > TimeSpan.Zero && time < TimeSpan.FromDays(1);
        }
    }

    /// <summary>Websuche mit Kürzeln, je Zeile "g = https://…{0}". Der Text geht erst beim Öffnen an den Browser.</summary>
    internal static class WebSearch
    {
        public const string Defaults = "g = https://www.google.com/search?q={0}\r\nd = https://duckduckgo.com/?q={0}\r\nk = https://www.openstreetmap.org/search?query={0}";

        internal static IEnumerable<(string Key, string Address)> Read(string lines)
        {
            foreach (string line in (lines ?? Defaults).Split('\n'))
            {
                int at = line.IndexOf('=');
                if (at < 1) continue;
                string key = line.Substring(0, at).Trim(), address = line.Substring(at + 1).Trim();
                if (key.Length == 0 || key.Contains(' ') || !address.Contains("{0}") || !Uri.TryCreate(address.Replace("{0}", "x"), UriKind.Absolute, out Uri u) || u.Scheme != Uri.UriSchemeHttps && u.Scheme != Uri.UriSchemeHttp) continue;
                yield return (key, address);
            }
        }

        public static DockItem For(string text, string lines)
        {
            int space = text.IndexOf(' ');
            if (space < 1 || space == text.Length - 1) return null;
            string key = text.Substring(0, space), what = text.Substring(space + 1).Trim();
            foreach ((string k, string address) in Read(lines))
                if (k.Equals(key, StringComparison.OrdinalIgnoreCase))
                {
                    string url = address.Replace("{0}", Uri.EscapeDataString(what)), host = new Uri(address.Replace("{0}", "x")).Host;
                    return SearchAction.Item((host.StartsWith("www.", StringComparison.Ordinal) ? host.Substring(4) : host) + ": " + what, "App:Browser", _ => Shell(url));
                }
            return null;
        }

        /// <summary>Öffnet eine selbst gebaute Adresse; Fehler als Hinweis.</summary>
        internal static string Shell(string address)
        {
            try { using (System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(address) { UseShellExecute = true })) { } return null; }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException) { return ex.Message; }
        }
    }

    /// <summary>Kontakte aus vCard-Dateien auf diesem PC. Gelesen wird im Hintergrund, gespeichert wird nichts.</summary>
    internal static class Contacts
    {
        internal sealed class Person { public string Name = ""; public readonly List<string> Mails = new List<string>(), Phones = new List<string>(); }

        private const long Most = 20 << 20;
        private static List<Person> _all = new List<Person>();
        private static string _stamp;
        private static DateTime _checked;
        private static bool _busy;

        public static IEnumerable<DockItem> Find(string text)
        {
            Look();
            if (text.Length < 3) yield break;
            int n = 0;
            foreach (Person p in _all.Select(p => (Person: p, Rank: SearchRank.Of(p.Name, null, text))).Where(x => x.Rank >= 0 && x.Rank <= 2).OrderBy(x => x.Rank).ThenBy(x => x.Person.Name.Length).Select(x => x.Person))
            {
                foreach (string mail in p.Mails.Take(2)) { string to = mail; yield return SearchAction.Item(p.Name + "\n" + to, "App:Mail", _ => WebSearch.Shell("mailto:" + Uri.EscapeDataString(to).Replace("%40", "@"))); }
                foreach (string phone in p.Phones.Take(2)) { string to = phone; yield return SearchAction.Item(p.Name + "\n" + to, "App:Chat", _ => WebSearch.Shell("tel:" + Regex.Replace(to, @"[^\d+*#]", ""))); }
                if (++n == 3) yield break;
            }
        }

        /// <summary>Höchstens alle 30 Sekunden nach Änderungen sehen.</summary>
        private static void Look()
        {
            string path = LocalState.Current.ContactsPath;
            if (_busy || string.IsNullOrWhiteSpace(path) || DateTime.UtcNow - _checked < TimeSpan.FromSeconds(30) && _stamp != null) return;
            _busy = true; _checked = DateTime.UtcNow;
            Task.Run(() =>
            {
                try
                {
                    path = Environment.ExpandEnvironmentVariables(path);
                    List<FileInfo> files = (Directory.Exists(path) ? Directory.EnumerateFiles(path, "*.vcf").Take(2000).Select(f => new FileInfo(f)) : new[] { new FileInfo(path) }.Where(f => f.Exists)).ToList();
                    string stamp = path + "|" + string.Join("|", files.Select(f => f.Name + f.Length + f.LastWriteTimeUtc.Ticks));
                    if (stamp == _stamp) return;
                    var all = new List<Person>();
                    long read = 0;
                    foreach (FileInfo f in files) { if ((read += f.Length) > Most) break; all.AddRange(Parse(File.ReadAllText(f.FullName))); }
                    _all = all; _stamp = stamp;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException || ex is System.Security.SecurityException) { _stamp = ""; }
                finally { _busy = false; }
            });
        }

        internal static List<Person> Parse(string text)
        {
            var all = new List<Person>();
            Person now = null;
            // Fortgesetzte Zeilen beginnen mit einem Leerzeichen, alte Dateien brechen mit "=" am Ende um.
            text = Regex.Replace(text.Replace("\r\n", "\n").Replace('\r', '\n'), @"\n[ \t]", "");
            text = Regex.Replace(text, @"(?m)^([^\n:]*QUOTED-PRINTABLE[^\n]*)=\n", "$1", RegexOptions.IgnoreCase);
            foreach (string line in text.Split('\n'))
            {
                int colon = line.IndexOf(':');
                if (colon < 1) continue;
                string head = line.Substring(0, colon).ToUpperInvariant(), value = line.Substring(colon + 1).Trim(), key = head.Split(';')[0];
                key = key.Substring(key.LastIndexOf('.') + 1);
                if (key == "BEGIN" && value.Equals("VCARD", StringComparison.OrdinalIgnoreCase)) { now = new Person(); continue; }
                if (now == null) continue;
                if (key == "END") { if (now.Name.Length > 0 && now.Mails.Count + now.Phones.Count > 0) all.Add(now); now = null; continue; }
                if (head.Contains("QUOTED-PRINTABLE")) value = Decode(value);
                value = value.Replace("\\,", ",").Replace("\\;", ";").Replace("\\n", " ").Replace("\\N", " ");
                if (value.Length == 0 || value.Length > 300) continue;
                if (key == "FN") now.Name = value;
                else if (key == "N" && now.Name.Length == 0) { string[] p = value.Split(';'); now.Name = ((p.Length > 1 ? p[1] + " " : "") + p[0]).Trim(); }
                else if (key == "EMAIL" && value.Contains('@') && !value.Any(char.IsWhiteSpace)) now.Mails.Add(value);
                else if (key == "TEL") now.Phones.Add(value.StartsWith("tel:", StringComparison.OrdinalIgnoreCase) ? value.Substring(4) : value);
            }
            return all;
        }

        private static string Decode(string value)
        {
            var bytes = new List<byte>();
            for (int i = 0; i < value.Length; i++)
                if (value[i] == '=' && i + 2 < value.Length && byte.TryParse(value.AsSpan(i + 1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b)) { bytes.Add(b); i += 2; }
                else bytes.AddRange(Encoding.UTF8.GetBytes(value[i].ToString()));
            return Encoding.UTF8.GetString(bytes.ToArray());
        }
    }

    /// <summary>Emojis mit Namen und Stichwörtern aus Unicode CLDR; ein Klick kopiert.</summary>
    internal static class Emojis
    {
        private sealed class Entry { public string Sign, Name; public string[] Words; }
        private static readonly WeakReference<List<Entry>> Cached = new WeakReference<List<Entry>>(null);
        private static string _language;

        private static List<Entry> All
        {
            get
            {
                string language = L.Culture.TwoLetterISOLanguageName;
                if (_language == language && Cached.TryGetTarget(out List<Entry> known)) return known;
                int column = Array.IndexOf(new[] { "de", "en", "es", "fr", "it", "pt", "tr" }, language);
                if (column < 0) column = language == "ksh" ? 0 : 1;
                var list = new List<Entry>(1600);
                using (Stream s = typeof(Emojis).Assembly.GetManifestResourceStream("Emojis.txt.gz")) using (var r = new StreamReader(new GZipStream(s, CompressionMode.Decompress), Encoding.UTF8))
                    for (string line = r.ReadLine(); line != null; line = r.ReadLine())
                    {
                        string[] p = line.Split('\t');
                        if (p.Length < 8) continue;
                        string[] name = p[column + 1].Split('|');
                        list.Add(new Entry { Sign = p[0], Name = name[0], Words = name.Length > 1 ? name[1].Split(',') : Array.Empty<string>() });
                    }
                _language = language; Cached.SetTarget(list);
                return list;
            }
        }

        public static IEnumerable<DockItem> Find(string text)
        {
            text = text.Trim();
            if (text.Length < 2) return Enumerable.Empty<DockItem>();
            int Rank(Entry e) { int r = SearchRank.Of(e.Name, null, text); if (r == 0) return 0; int w = e.Words.Select(x => SearchRank.Of(x, null, text)).Where(x => x >= 0 && x <= 1).DefaultIfEmpty(9).Min(); return Math.Min(r < 0 || r > 2 ? 9 : r + 1, w + 1); }
            return All.Select((e, i) => (Entry: e, Rank: Rank(e), At: i)).Where(x => x.Rank < 9).OrderBy(x => x.Rank).ThenBy(x => x.At).Take(12).Select(x => new DockItem
            {
                Kind = ItemKind.Answer, Name = x.Entry.Name,
                Data = new SearchAction { Emoji = x.Entry.Sign, Run = _ => { try { System.Windows.Forms.Clipboard.SetText(x.Entry.Sign); return L.T("Copied"); } catch (System.Runtime.InteropServices.ExternalException) { return null; } } }
            }).ToList();
        }
    }
}
