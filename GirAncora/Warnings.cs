using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GirAncora
{
    internal sealed class StormWarning { public string Key = "", Title = "", Text = "", Advice = ""; public int Level; public DateTime From, To; }

    /// <summary>Amtliche Warnungen des Deutschen Wetterdienstes für den Wetter-Ort. Nur mit Zustimmung, nur in Deutschland.</summary>
    internal static class Storms
    {
        private const string Source = "https://maps.dwd.de/geoserver/dwd/ows?service=WFS&version=2.0.0&request=GetFeature&typeName=dwd:Warnungen_Gemeinden&outputFormat=application/json&count=60&CQL_FILTER=";
        /// <summary>Gemeldete Warnungen und ihr Ende. Der Wetterdienst schickt laufende Warnungen alle paar Minuten unter neuer Nummer; gemeldet wird erst wieder, wenn die Stufe steigt oder die alte vorbei ist.</summary>
        private static readonly Dictionary<string, StormWarning> Told = new Dictionary<string, StormWarning>();
        internal static bool IsNews(StormWarning w)
        {
            string kind = w.Title.Replace("Amtliche ", "").Replace("Schweres ", "").Replace("Extremes ", "");
            bool news = !Told.TryGetValue(kind, out StormWarning old) || w.Level > old.Level || w.From > old.To;
            if (news || w.To > old.To) Told[kind] = news ? w : new StormWarning { Title = old.Title, Level = old.Level, From = old.From, To = w.To };
            return news;
        }
        private static List<StormWarning> _all = new List<StormWarning>();
        private static DateTime _next;
        private static bool _busy;
        private static LocalState Local => LocalState.Current;

        public static event Action Changed;
        public static bool Possible => Weather.Allowed && Local.Place is WeatherPlace p && p.Lat > 47.2 && p.Lat < 55.1 && p.Lon > 5.8 && p.Lon < 15.1;
        public static bool On => Local.StormsOn && Possible;

        /// <summary>Was gilt oder bald gilt, ab der eingestellten Stufe, das Schlimmste zuerst.</summary>
        public static List<StormWarning> Now => !On ? new List<StormWarning>() : _all.Where(w => w.Level >= Features.Settings().StormLevel && w.To > DateTime.Now).OrderByDescending(w => w.Level).ThenBy(w => w.From).ToList();

        public static void Reset() { Told.Clear(); _next = DateTime.MinValue; _all = new List<StormWarning>(); Changed?.Invoke(); }

        public static async Task Refresh()
        {
            if (!On || _busy || DateTime.UtcNow < _next) return;
            _busy = true;
            _next = DateTime.UtcNow.AddMinutes(10);
            WeatherPlace place = Local.Place;
            try
            {
                using (var client = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip }) { Timeout = TimeSpan.FromSeconds(20) })
                {
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("GirAncora/" + Updates.Installed + " (+https://github.com/itmkoeln/GirAncora)");
                    string filter = string.Format(CultureInfo.InvariantCulture, "INTERSECTS(THE_GEOM, POINT({0:0.00} {1:0.00}))", place.Lon, place.Lat);
                    List<StormWarning> all = Parse(await client.GetStringAsync(Source + Uri.EscapeDataString(filter)));
                    if (Local.Place != place) { _next = DateTime.MinValue; return; }
                    _all = all;
                }
                Changed?.Invoke();
                foreach (StormWarning w in Now.Where(IsNews))
                    Quiet.Notice(LevelName(w.Level) + ": " + w.Title, Span(w) + (w.Text.Length > 0 ? "\n" + w.Text : ""), () => WeatherForm.Open(), w.Level >= 4 && Features.Settings().QuietStorm);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is JsonException || ex is InvalidOperationException) { System.Diagnostics.Debug.WriteLine(ex.Message); }
            finally { _busy = false; }
        }

        internal static List<StormWarning> Parse(string json)
        {
            var all = new List<StormWarning>();
            using (JsonDocument doc = JsonDocument.Parse(json))
            {
                if (!doc.RootElement.TryGetProperty("features", out JsonElement features)) return all;
                foreach (JsonElement f in features.EnumerateArray())
                {
                    if (!f.TryGetProperty("properties", out JsonElement p)) continue;
                    string Text(string name) => p.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString().Trim() : "";
                    DateTime Time(string name, DateTime other) => DateTimeOffset.TryParse(Text(name), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset t) ? t.LocalDateTime : other;
                    int level = Array.IndexOf(new[] { "", "MINOR", "MODERATE", "SEVERE", "EXTREME" }, Text("SEVERITY").ToUpperInvariant());
                    if (level < 1) continue;
                    string title = Text("EVENT");
                    var w = new StormWarning { Level = level, Title = title.Length < 2 ? Text("HEADLINE") : new CultureInfo("de").TextInfo.ToTitleCase(title.ToLower(new CultureInfo("de"))).Replace(" Mit ", " mit ").Replace(" Und ", " und ").Replace(" Vor ", " vor "), Text = Text("DESCRIPTION"), Advice = Text("INSTRUCTION"), From = Time("ONSET", DateTime.Now), To = Time("EXPIRES", DateTime.Now.AddHours(6)) };
                    w.Key = Text("IDENTIFIER"); if (w.Key.Length == 0) w.Key = w.Title + w.From.Ticks;
                    if (!all.Any(o => o.Title == w.Title && o.From == w.From && o.Level == w.Level)) all.Add(w);
                }
            }
            return all;
        }

        public static string LevelName(int level) { return level >= 4 ? L.T("Storm4") : level == 3 ? L.T("Storm3") : level == 2 ? L.T("Storm2") : L.T("Storm1"); }
        public static Color ColorOf(int level) { return level >= 4 ? Color.FromArgb(0x88, 0x0E, 0x4F) : level == 3 ? Color.FromArgb(0xE5, 0x39, 0x35) : level == 2 ? Color.FromArgb(0xFB, 0x8C, 0x00) : Color.FromArgb(0xE6, 0xC2, 0x00); }
        public static string Span(StormWarning w)
        {
            string At(DateTime t) => t.Date == DateTime.Today ? t.ToString("t", L.Culture) : t.ToString("ddd", L.Culture) + " " + t.ToString("t", L.Culture);
            return At(w.From) + " – " + At(w.To);
        }
    }

    /// <summary>Hinweise einmal am Tag: Datensicherung überfällig, Neustart für Updates fällig.</summary>
    internal static class DailyChecks
    {
        public static void Run()
        {
            LocalState local = LocalState.Current;
            Settings s = Features.Settings();
            if (Features.On(Features.Drives))
            {
                bool learned = false;
                foreach (DriveRule r in s.DriveRules.Where(r => r.BackupDays > 0))
                {
                    DriveSeen seen = local.DrivesSeen.Find(d => d.Id == r.Id);
                    if (seen == null) { local.DrivesSeen.Add(seen = new DriveSeen { Id = r.Id, Last = DateTime.UtcNow }); learned = true; }
                    if (DriveWatch.Find(r.Id)?.Ready == true) { if (DateTime.UtcNow - seen.Last > TimeSpan.FromHours(1)) { seen.Last = DateTime.UtcNow; learned = true; } continue; }
                    int days = (int)(DateTime.UtcNow - seen.Last).TotalDays;
                    if (!DriveWatch.Ready || days < r.BackupDays || seen.Told == DateTime.Today || DateTime.Now.Hour < 8) continue;
                    seen.Told = DateTime.Today; learned = true;
                    Quiet.Notice(L.T("BackupDue"), L.T("BackupDueText", r.Name ?? r.Seen ?? L.T("DriveUsb"), days));
                }
                if (learned) local.Save();
            }
            if (s.RestartNotice && local.RestartTold != DateTime.Today && RestartDue())
            {
                local.RestartTold = DateTime.Today; local.Save();
                Quiet.Notice(L.T("RestartDue"), L.T("RestartDueText"), () => SystemActions.Run(WindowsSettings.Prefix + "windowsupdate", null));
            }
        }

        internal static bool RestartDue()
        {
            try
            {
                using (RegistryKey machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                    foreach (string path in new[] { @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending" })
                        using (RegistryKey key = machine.OpenSubKey(path)) if (key != null) return true;
            }
            catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is System.IO.IOException) { }
            return false;
        }
    }

    public class DriveSeen { [System.Xml.Serialization.XmlAttribute] public string Id { get; set; } = ""; [System.Xml.Serialization.XmlAttribute] public DateTime Last { get; set; } [System.Xml.Serialization.XmlAttribute] public DateTime Told { get; set; } }

    /// <summary>Tage bis zu einem Datum. Der Tag steht im Eintrag: "Countdown:2027-07-01" einmalig, "Countdown:*-12-24" jedes Jahr.</summary>
    internal static class Countdown
    {
        public const string Empty = "Countdown", Prefix = "Countdown:";
        public static bool Is(string target) { return target == Empty || target != null && target.StartsWith(Prefix, StringComparison.Ordinal); }

        public static DateTime? DayOf(string target) { return DayOf(target, DateTime.Today); }
        internal static DateTime? DayOf(string target, DateTime today)
        {
            if (target == null || !target.StartsWith(Prefix, StringComparison.Ordinal)) return null;
            string text = target.Substring(Prefix.Length);
            if (!text.StartsWith("*-", StringComparison.Ordinal)) return DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime day) ? day : (DateTime?)null;
            string[] p = text.Split('-');
            if (p.Length != 3 || !int.TryParse(p[1], out int month) || !int.TryParse(p[2], out int d) || month < 1 || month > 12 || d < 1 || d > 31) return null;
            var b = new Birthday { Name = "x", Month = month, Day = d };
            return b.Next(today);
        }

        public static string Text(string target)
        {
            if (!(DayOf(target) is DateTime day)) return L.T("CountdownUnset");
            int days = (day - DateTime.Today).Days;
            string when = day.ToString("d", L.Culture);
            return days == 0 ? L.T("Today") : days > 0 ? L.T("CountdownDays", days) + "  ·  " + when : L.T("CountdownPast", -days) + "  ·  " + when;
        }
    }

    internal sealed class CountdownForm : Form
    {
        private readonly TextBox _name = new TextBox { Width = 260, MaxLength = 80 };
        private readonly DateTimePicker _day = new DateTimePicker { Width = 260, Format = DateTimePickerFormat.Long };
        private readonly CheckBox _yearly = new CheckBox { Text = L.T("CountdownYearly"), AutoSize = true };

        public string ItemName => _name.Text.Trim().Length > 0 ? _name.Text.Trim() : L.T("Countdown");
        public string Target => Countdown.Prefix + (_yearly.Checked ? "*-" + _day.Value.ToString("MM-dd", CultureInfo.InvariantCulture) : _day.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        public CountdownForm(DockItem item)
        {
            Dialogs.Setup(this, L.T("Countdown"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(2);
            _name.Text = item.Target == Countdown.Empty ? "" : item.Name;
            _day.Value = Countdown.DayOf(item.Target) ?? DateTime.Today.AddDays(30);
            _yearly.Checked = item.Target.Contains(":*-");
            t.Controls.Add(Dialogs.Caption(L.T("Name")), 0, 0); t.Controls.Add(_name, 1, 0);
            t.Controls.Add(Dialogs.Caption(L.T("CountdownDay")), 0, 1); t.Controls.Add(_day, 1, 1);
            t.Controls.Add(_yearly, 1, 2);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            Shown += (s, e) => _name.Select();
        }
    }
}
