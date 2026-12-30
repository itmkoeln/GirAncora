using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Linq;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Nachrichten aus eigenen Feeds, Wasserstand und amtliche Warnungen des Bundes. Alles erst nach dem Einrichten; vorher geht nichts ins Netz.</summary>
    internal static class NewsTools
    {
        public const string News = "News", River = "RiverLevel", Nina = "CivilWarnings";
        internal static readonly Gadget[] Gadgets =
        {
            new Gadget { Action = News, Feature = Features.Tools, Name = () => L.T("Headlines"), Rgb = 0xD9772B, Group = 3, Open = () => MiniForm.Open<NewsForm>(), Setup = NewsFeeds.Setup, Badge = () => NewsFeeds.Unread == 0 || Quiet.Active ? null : NewsFeeds.Unread > 99 ? "99+" : NewsFeeds.Unread.ToString(),
                Draw = (g, pen, brush) => { g.FillEllipse(brush, -23, 11, 11, 11); g.DrawArc(pen, -42, -6, 48, 48, -90, 90); g.DrawArc(pen, -58, -24, 82, 82, -90, 90); } },
            new Gadget { Action = River, Feature = Features.Weather, Name = () => L.T("RiverLevel"), Rgb = 0x1F6FA8, Group = 3, Open = () => MiniForm.Open<RiverForm>(), Setup = RiverLevel.Setup, Live = () => RiverLevel.Text, Under = () => RiverLevel.Short,
                Draw = (g, pen, brush) => { g.DrawLine(pen, 12, -28, 12, 8); for (int i = 0; i < 4; i++) g.DrawLine(pen, 12, -26 + i * 9, i % 2 == 0 ? 0 : 5, -26 + i * 9); foreach (int y in new[] { 12, 23 }) g.DrawBezier(pen, -27, y, -12, y - 11, 10, y + 11, 27, y - 2); } },
            new Gadget { Action = Nina, Feature = Features.Weather, Name = () => L.T("CivilWarnings"), Rgb = 0xB5402E, Group = 3, Open = () => MiniForm.Open<NinaForm>(), Badge = () => CivilWarnings.Now.Count > 0 ? "!" : null, Live = () => CivilWarnings.Now.FirstOrDefault()?.Title,
                Draw = (g, pen, brush) => { g.DrawPolygon(pen, new[] { P(0, -26), P(28, 22), P(-28, 22) }); g.DrawLine(pen, 0, -10, 0, 6); g.FillEllipse(brush, -3, 11, 6, 6); } }
        };

        /// <summary>Ein Wert am Symbol hat sich geändert; kommt im UI-Thread.</summary>
        public static event Action Changed;
        internal static void Tell() { Changed?.Invoke(); }

        /// <summary>Jede Minute. placed: Liegt das Symbol in einem Dock? Ohne Symbol ruhen Nachrichten und Wasserstand.</summary>
        public static void Tick(Func<string, bool> placed)
        {
            if (Features.On(Features.Tools) && placed(News)) _ = NewsFeeds.Refresh(false);
            if (Features.On(Features.Weather) && placed(River)) _ = RiverLevel.Refresh(false);
            _ = CivilWarnings.Refresh(false);
        }

        /// <summary>Text einer fremden Seite ohne Auszeichnung.</summary>
        internal static string Plain(string html, int most = 6000)
        {
            string t = Regex.Replace(html ?? "", @"<\s*(br|/p|/li|/div)[^>]{0,200}>", "\n", RegexOptions.IgnoreCase);
            t = WebUtility.HtmlDecode(Regex.Replace(t, "<[^>]{0,2000}>", ""));
            t = Regex.Replace(Regex.Replace(t.Replace("\r", ""), @"[ \t\u00A0]+", " "), @"\n\s*\n\s*(\n\s*)*", "\n\n").Trim();
            return t.Length > most ? t.Substring(0, most) + " …" : t;
        }

        internal static void Browse(string link) { if (Uri.TryCreate(link, UriKind.Absolute, out Uri u) && (u.Scheme == "https" || u.Scheme == "http")) WebSearch.Shell(u.AbsoluteUri); }
    }

    // ---------------------------------------------------------------------- Nachrichten

    internal sealed class NewsItem { public string Title = "", Link = "", Source = "", Key = ""; public DateTime At; public bool Fresh; }

    internal static class NewsFeeds
    {
        private const string SeenKey = "NewsSeen";
        private static readonly Dictionary<string, List<NewsItem>> ByFeed = new Dictionary<string, List<NewsItem>>();
        private static DateTime _next;
        private static bool _busy;
        public static List<string> Problems { get; private set; } = new List<string>();
        public static bool Busy => _busy;
        public static int Unread { get; private set; }
        public static List<NewsItem> All => ByFeed.Values.SelectMany(x => x).GroupBy(n => n.Key).Select(g => g.First()).OrderByDescending(n => n.At).Take(400).ToList();
        public static event Action Loaded;

        public static void Setup()
        {
            string was = ToolBox.Read(NewsTools.News);
            LinesForm.Edit(NewsTools.News, L.T("Headlines"), L.T("NewsHint"));
            if (ToolBox.Read(NewsTools.News) == was) return;
            _next = DateTime.MinValue; ByFeed.Clear(); Count(); _ = Refresh(true);
        }

        public static async Task Refresh(bool now)
        {
            if (_busy || !now && DateTime.UtcNow < _next) return;
            List<Uri> feeds = ToolBox.Lines(NewsTools.News).Select(l => l.Contains("://") ? l : "https://" + l).Select(l => Uri.TryCreate(l, UriKind.Absolute, out Uri u) && (u.Scheme == "https" || u.Scheme == "http") ? u : null).Where(u => u != null).Distinct().Take(30).ToList();
            if (feeds.Count == 0) { ByFeed.Clear(); Count(); Loaded?.Invoke(); return; }
            _busy = true; _next = DateTime.UtcNow.AddMinutes(30);
            var wrong = new List<string>();
            try
            {
                using (HttpClient http = DisplayTools.Client(20))
                {
                    http.MaxResponseContentBufferSize = 8 << 20;
                    foreach ((Uri feed, List<NewsItem> items, string error) in await Task.WhenAll(feeds.Select(f => Task.Run(() => One(http, f)))))
                        if (items != null) { First(feed, items); ByFeed[feed.AbsoluteUri] = items; } else wrong.Add(feed.Host + feed.AbsolutePath.TrimEnd('/') + ": " + error);
                }
                foreach (string old in ByFeed.Keys.Where(k => !feeds.Any(f => f.AbsoluteUri == k)).ToList()) ByFeed.Remove(old);
            }
            finally { _busy = false; }
            Problems = wrong; Count(); Loaded?.Invoke();
        }

        private static async Task<(Uri, List<NewsItem>, string)> One(HttpClient http, Uri feed)
        {
            try
            {
                byte[] raw = await http.GetByteArrayAsync(feed);
                try { return (feed, Parse(raw, feed.Host), null); }
                catch (XmlException)
                {
                    // Adresse einer normalen Webseite: Dort steht meist, wo der Feed liegt
                    string page = System.Text.Encoding.UTF8.GetString(raw);
                    foreach (Match m in Regex.Matches(page, "<link[^>]{0,1000}>", RegexOptions.IgnoreCase))
                        if (Regex.IsMatch(m.Value, @"application/(rss|atom)\+xml", RegexOptions.IgnoreCase) && Regex.Match(m.Value, @"href\s*=\s*[""']([^""']+)", RegexOptions.IgnoreCase) is Match h && h.Success
                            && Uri.TryCreate(feed, WebUtility.HtmlDecode(h.Groups[1].Value), out Uri real) && (real.Scheme == "https" || real.Scheme == "http"))
                            return (feed, Parse(await http.GetByteArrayAsync(real), feed.Host), null);
                    return (feed, null, L.T("NewsNoFeed"));
                }
            }
            catch (XmlException) { return (feed, null, L.T("NewsNoFeed")); }
            catch (Exception ex) when (DisplayTools.Offline(ex) || ex is UriFormatException || ex is NotSupportedException) { return (feed, null, ex is TaskCanceledException ? L.T("GitHubOffline") : ex is HttpRequestException h && h.StatusCode is HttpStatusCode code ? "HTTP " + (int)code : ex.Message); }
        }

        /// <summary>RSS 0.9 bis 2.0 und Atom. Eine Dokumenttyp-Angabe wird überlesen, nie ausgewertet.</summary>
        internal static List<NewsItem> Parse(byte[] raw, string host)
        {
            XDocument doc;
            using (var reader = XmlReader.Create(new MemoryStream(raw), new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, MaxCharactersInDocument = 20_000_000 })) doc = XDocument.Load(reader);
            if (doc.Root == null || !new[] { "rss", "feed", "RDF" }.Contains(doc.Root.Name.LocalName)) throw new XmlException();
            string Of(XElement e, params string[] names) { foreach (string n in names) if (e.Elements().FirstOrDefault(x => x.Name.LocalName == n) is XElement x && x.Value.Trim().Length > 0) return x.Value.Trim(); return ""; }
            XElement channel = doc.Root.Elements().FirstOrDefault(e => e.Name.LocalName == "channel") ?? doc.Root;
            string source = NewsTools.Plain(Of(channel, "title"), 60); if (source.Length == 0) source = host;
            var list = new List<NewsItem>();
            foreach (XElement e in doc.Descendants().Where(e => e.Name.LocalName == "item" || e.Name.LocalName == "entry").Take(150))
            {
                string link = Of(e, "link");
                if (link.Length == 0) link = (e.Elements().Where(x => x.Name.LocalName == "link" && ((string)x.Attribute("rel") ?? "alternate") == "alternate").FirstOrDefault() ?? e.Elements().FirstOrDefault(x => x.Name.LocalName == "link"))?.Attribute("href")?.Value ?? "";
                var n = new NewsItem { Title = Regex.Replace(NewsTools.Plain(Of(e, "title", "description", "summary"), 300), @"\s+", " "), Link = link, Source = source, At = Time(Of(e, "pubDate", "published", "updated", "date")) };
                string key = Of(e, "guid", "id"); if (key.Length == 0) key = link.Length > 0 ? link : n.Title;
                n.Key = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key)), 0, 8);
                if (n.Title.Length > 0) list.Add(n);
            }
            return list;
        }

        private static DateTime Time(string text)
        {
            text = Regex.Replace(text, @"\b(UTC|UT|GMT|Z)$", "+00:00"); text = Regex.Replace(text, @"\b(EST|CDT)$", "-05:00"); text = Regex.Replace(text, @"\bEDT$", "-04:00"); text = Regex.Replace(text, @"\bPST$", "-08:00"); text = Regex.Replace(text, @"\bPDT$", "-07:00"); text = Regex.Replace(text, @"\bCEST$", "+02:00"); text = Regex.Replace(text, @"\bCET$", "+01:00");
            if (!DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset t)) return DateTime.Now;
            return t.LocalDateTime > DateTime.Now ? DateTime.Now : t.LocalDateTime;
        }

        private static List<string> Seen => ToolBox.Lines(SeenKey);
        /// <summary>Beim ersten Mal gilt alles als bekannt, sonst stünde gleich eine große Zahl am Symbol.</summary>
        private static void First(Uri feed, List<NewsItem> items)
        {
            string mark = "@" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(feed.AbsoluteUri)), 0, 8);
            if (!Seen.Contains(mark)) Remember(items.Select(i => i.Key).Append(mark));
        }
        private static void Remember(IEnumerable<string> keys)
        {
            List<string> seen = Seen; var had = new HashSet<string>(seen);
            seen.AddRange(keys.Where(k => had.Add(k)));
            // Marken der Feeds bleiben, von den Meldungen die letzten 6000
            List<string> marks = seen.Where(s => s[0] == '@').ToList(), rest = seen.Where(s => s[0] != '@').ToList();
            ToolBox.Write(SeenKey, string.Join("\n", marks.TakeLast(60).Concat(rest.TakeLast(6000))));
        }

        private static void Count()
        {
            var seen = new HashSet<string>(Seen); List<NewsItem> all = All;
            foreach (NewsItem n in ByFeed.Values.SelectMany(x => x)) n.Fresh = !seen.Contains(n.Key);
            int now = all.Count(n => n.Fresh);
            if (now == Unread) return;
            Unread = now; NewsTools.Tell();
        }
        public static void Read(IEnumerable<NewsItem> items) { Remember(items.Select(i => i.Key).ToList()); Count(); Loaded?.Invoke(); }
    }

    internal sealed class NewsForm : MiniForm
    {
        private readonly ListView _list = new ListView { Width = 640, Height = 380, View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false, ShowItemToolTips = true, AccessibleName = L.T("Headlines") };
        private readonly Label _state = Hint(" ", 640);
        private readonly Font _bold;

        public NewsForm() : base(L.T("Headlines"))
        {
            _bold = new Font(_list.Font, FontStyle.Bold);
            _list.Columns.Add(L.T("NewsTitle"), 420); _list.Columns.Add(L.T("NewsSource"), 120); _list.Columns.Add(L.T("NewsTime"), 75, HorizontalAlignment.Right);
            T.Controls.Add(_list); T.Controls.Add(_state);
            T.Controls.Add(Row(Btn(L.T("Open"), Open), Btn(L.T("NewsAllRead"), () => NewsFeeds.Read(NewsFeeds.All)), Btn(L.T("NewsNow"), () => { _ = NewsFeeds.Refresh(true); Fill(); }), Btn(L.T("NewsFeeds"), NewsFeeds.Setup)));
            Finish();
            _list.DoubleClick += (s, e) => Open();
            _list.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.Handled = e.SuppressKeyPress = true; Open(); } };
            NewsFeeds.Loaded += Fill; FormClosed += (s, e) => { NewsFeeds.Loaded -= Fill; _bold.Dispose(); };
            Shown += (s, e) => { if (ToolBox.Lines(NewsTools.News).Count == 0) BeginInvoke(new Action(NewsFeeds.Setup)); else _ = NewsFeeds.Refresh(NewsFeeds.All.Count == 0); };
            Fill();
        }

        private void Fill()
        {
            if (IsDisposed) return;
            string chosen = _list.SelectedItems.Count > 0 ? ((NewsItem)_list.SelectedItems[0].Tag).Key : null; int top = _list.TopItem?.Index ?? 0;
            List<NewsItem> all = NewsFeeds.All;
            _list.BeginUpdate(); _list.Items.Clear();
            foreach (NewsItem n in all)
            {
                var row = new ListViewItem(new[] { n.Title, n.Source, n.At.ToString(n.At.Date == DateTime.Today ? "t" : "d", L.Culture) }) { Tag = n, ToolTipText = n.Title, Selected = n.Key == chosen };
                if (n.Fresh) row.Font = _bold;
                _list.Items.Add(row);
            }
            if (top > 0 && top < _list.Items.Count) _list.TopItem = _list.Items[top];
            _list.EndUpdate();
            _state.Text = NewsFeeds.Problems.Count > 0 ? string.Join("   ", NewsFeeds.Problems) : NewsFeeds.Busy ? L.T("NewsLoading") : all.Count == 0 ? L.T("NewsEmpty") : L.T("NewsCount", NewsFeeds.Unread);
        }

        private void Open()
        {
            if (_list.SelectedItems.Count == 0) return;
            var n = (NewsItem)_list.SelectedItems[0].Tag;
            NewsTools.Browse(n.Link); NewsFeeds.Read(new[] { n });
        }
    }

    // ---------------------------------------------------------------------- Wasserstand

    /// <summary>Wasserstände der Bundeswasserstraßen von PEGELONLINE. Gespeichert: "uuid|Name|Gewässer|Nummer".</summary>
    internal static class RiverLevel
    {
        private const string Base = "https://www.pegelonline.wsv.de/webservices/rest-api/v2/stations";
        internal sealed class Station { public string Id, Name, Water, Number = ""; public double Lat, Lon; public override string ToString() { return Name + "  (" + Water + ")"; } }
        private static DateTime _next; private static bool _busy;
        public static double? Value { get; private set; }
        public static double? Change { get; private set; }
        public static string State { get; private set; }
        public static string Unit { get; private set; } = "cm";
        public static DateTime At { get; private set; }
        public static bool Failed { get; private set; }
        public static event Action Loaded;

        public static Station Chosen => ToolBox.Read(NewsTools.River)?.Split('|') is string[] p && p.Length == 4 && Guid.TryParse(p[0], out _) ? new Station { Id = p[0], Name = p[1], Water = p[2], Number = p[3] } : null;
        private static bool Current => Value != null && Chosen != null && DateTime.Now - At < TimeSpan.FromHours(6);
        public static string Short => Current ? Value.Value.ToString("0.##", L.Culture) + " " + Unit : null;
        public static string Text => !Current ? null : Chosen.Name + ": " + Short + (Change == null ? "" : "  (" + ChangeText + ")");
        public static string ChangeText => Change == null ? "" : L.T("RiverSince", (Change > 0 ? "+" : Change < 0 ? "−" : "±") + Math.Abs(Change.Value).ToString("0.##", L.Culture));
        public static string StateText => State == "low" ? L.T("RiverLow") : State == "high" ? L.T("RiverHigh") : State == "normal" ? L.T("RiverNormal") : null;

        public static void Setup()
        {
            using (var form = new RiverPickForm())
            {
                if (form.ShowDialog() != DialogResult.OK || form.Chosen == null) return;
                ToolBox.Write(NewsTools.River, form.Chosen.Id + "|" + form.Chosen.Name.Replace('|', ' ') + "|" + form.Chosen.Water.Replace('|', ' ') + "|" + new string(form.Chosen.Number.Where(char.IsAsciiDigit).ToArray()));
                Value = Change = null; State = null; NewsTools.Tell(); Loaded?.Invoke(); _ = Refresh(true);
            }
        }

        public static async Task<List<Station>> Stations()
        {
            using (HttpClient http = DisplayTools.Client(20)) using (JsonDocument doc = JsonDocument.Parse(await http.GetStringAsync(Base + ".json")))
                return doc.RootElement.EnumerateArray().Select(e => new Station { Id = e.GetProperty("uuid").GetString(), Number = e.TryGetProperty("number", out JsonElement z) && z.ValueKind == JsonValueKind.String ? z.GetString() : "", Name = Nice(e.GetProperty("longname").GetString()), Water = Nice(e.GetProperty("water").GetProperty("longname").GetString()),
                    Lat = e.TryGetProperty("latitude", out JsonElement a) ? a.GetDouble() : 0, Lon = e.TryGetProperty("longitude", out JsonElement o) ? o.GetDouble() : 0 }).Where(s => Guid.TryParse(s.Id, out _)).ToList();
        }
        private static string Nice(string t) { return new CultureInfo("de").TextInfo.ToTitleCase((t ?? "").ToLower(new CultureInfo("de"))); }

        public static async Task Refresh(bool now)
        {
            Station s = Chosen;
            if (s == null || _busy || !now && DateTime.UtcNow < _next) return;
            _busy = true; _next = DateTime.UtcNow.AddMinutes(15);
            try
            {
                using (HttpClient http = DisplayTools.Client(20))
                {
                    double value, unitless = double.NaN; DateTime at; string state = null, unit = "cm";
                    using (JsonDocument doc = JsonDocument.Parse(await http.GetStringAsync(Base + "/" + s.Id + "/W.json?includeCurrentMeasurement=true")))
                    {
                        JsonElement e = doc.RootElement, c = e.GetProperty("currentMeasurement");
                        value = c.GetProperty("value").GetDouble(); at = c.GetProperty("timestamp").GetDateTimeOffset().LocalDateTime;
                        if (e.TryGetProperty("unit", out JsonElement u) && u.GetString() is string t && t.Length > 0 && t.Length < 8) unit = t;
                        if (c.TryGetProperty("stateMnwMhw", out JsonElement st)) state = st.GetString();
                    }
                    try
                    {
                        // Vergleich mit gestern um dieselbe Zeit: der erste Wert eines kurzen Fensters
                        string from = Uri.EscapeDataString(new DateTimeOffset(at.AddDays(-1)).ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture)), to = Uri.EscapeDataString(new DateTimeOffset(at.AddDays(-1).AddHours(2)).ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture));
                        using (JsonDocument doc = JsonDocument.Parse(await http.GetStringAsync(Base + "/" + s.Id + "/W/measurements.json?start=" + from + "&end=" + to)))
                            if (doc.RootElement.GetArrayLength() > 0) unitless = doc.RootElement[0].GetProperty("value").GetDouble();
                    }
                    catch (Exception ex) when (DisplayTools.Offline(ex)) { System.Diagnostics.Debug.WriteLine(ex.Message); }
                    if (Chosen?.Id != s.Id) { _next = DateTime.MinValue; return; }
                    Value = value; At = at; State = state; Unit = unit; Change = double.IsNaN(unitless) ? null : value - unitless; Failed = false;
                }
            }
            catch (Exception ex) when (DisplayTools.Offline(ex) || ex is FormatException) { Failed = true; }
            finally { _busy = false; }
            NewsTools.Tell(); Loaded?.Invoke();
        }
    }

    internal sealed class RiverPickForm : Form
    {
        private readonly TextBox _text = new TextBox { Width = 380, AccessibleName = L.T("PlaceTitle") };
        private readonly ListBox _list = new ListBox { Width = 380, Height = 260, IntegralHeight = false, AccessibleName = L.T("RiverLevel") };
        private List<RiverLevel.Station> _all = new List<RiverLevel.Station>();
        public RiverLevel.Station Chosen => _list.SelectedItem as RiverLevel.Station;

        public RiverPickForm()
        {
            Dialogs.Setup(this, L.T("RiverLevel")); SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            var hint = new Label { Text = L.T("RiverPickHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(380, 0), Margin = new Padding(3, 0, 3, 6) };
            t.Controls.Add(hint); t.Controls.Add(_text); t.Controls.Add(_list);
            Controls.Add(t); Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink; ThemedControls.Apply(this); ResumeLayout(true);
            _text.TextChanged += (s, e) => Search();
            _list.DoubleClick += (s, e) => { if (Chosen != null) DialogResult = DialogResult.OK; };
            FormClosing += (s, e) => { if (DialogResult == DialogResult.OK && Chosen == null) { e.Cancel = true; _text.Focus(); } };
            Shown += async (s, e) =>
            {
                try { _all = await RiverLevel.Stations(); } catch (Exception ex) when (DisplayTools.Offline(ex)) { if (!IsDisposed) hint.Text = L.T("GitHubOffline") + " " + ex.Message; return; }
                if (IsDisposed) return;
                // Nähe zum Wetter-Ort, sonst Köln
                double lat = LocalState.Current.Place?.Lat ?? 50.94, lon = LocalState.Current.Place?.Lon ?? 6.96;
                _all = _all.OrderBy(x => Math.Pow(x.Lat - lat, 2) + Math.Pow((x.Lon - lon) * Math.Cos(lat * Math.PI / 180), 2)).ToList();
                Search();
            };
        }

        private void Search()
        {
            string[] words = _text.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            _list.BeginUpdate(); _list.Items.Clear();
            _list.Items.AddRange(_all.Where(s => words.All(w => s.ToString().Contains(w, StringComparison.CurrentCultureIgnoreCase))).Take(200).ToArray<object>());
            if (_list.Items.Count > 0) _list.SelectedIndex = 0;
            _list.EndUpdate();
        }
    }

    internal sealed class RiverForm : MiniForm
    {
        private readonly Label _name = new Label { AutoSize = true, Margin = new Padding(3, 4, 3, 0) }, _value = new Label { AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 26, FontStyle.Bold), Margin = new Padding(3, 2, 3, 2) }, _more = Hint(" ", 340);

        public RiverForm() : base(L.T("RiverLevel"))
        {
            T.Controls.Add(_name); T.Controls.Add(_value); T.Controls.Add(_more);
            T.Controls.Add(Row(Btn(L.T("RiverOther"), RiverLevel.Setup), Btn("PEGELONLINE", () => { if (RiverLevel.Chosen is RiverLevel.Station s) NewsTools.Browse("https://www.pegelonline.wsv.de/gast/stammdaten?pegelnr=" + s.Number); })));
            T.Controls.Add(Hint(L.T("RiverSource"), 340));
            Finish();
            RiverLevel.Loaded += Fill; FormClosed += (s, e) => RiverLevel.Loaded -= Fill;
            Shown += (s, e) => { if (RiverLevel.Chosen == null) BeginInvoke(new Action(RiverLevel.Setup)); else _ = RiverLevel.Refresh(RiverLevel.Value == null); };
            Fill();
        }

        private void Fill()
        {
            if (IsDisposed) return;
            RiverLevel.Station s = RiverLevel.Chosen;
            _name.Text = s?.ToString() ?? L.T("RiverNone"); _value.Text = RiverLevel.Value == null ? "–" : RiverLevel.Value.Value.ToString("0.##", L.Culture) + " " + RiverLevel.Unit;
            _more.Text = RiverLevel.Value == null ? RiverLevel.Failed ? L.T("GitHubOffline") : " " : string.Join("   ·   ", new[] { RiverLevel.ChangeText, RiverLevel.StateText, RiverLevel.At.ToString("g", L.Culture) }.Where(x => !string.IsNullOrEmpty(x)));
        }
    }

    // ---------------------------------------------------------------------- Amtliche Warnungen (NINA)

    internal sealed class CivilWarning { public string Id, Title = "", Text = "", Advice = "", Sender = "", Web = ""; public int Version, Level; public DateTime From; }

    /// <summary>
    /// Warnungen des Bundesamts für Bevölkerungsschutz, wie sie die App NINA zeigt; Wetterwarnungen kommen schon vom Wetterdienst.
    /// Geladen wird die Liste für ganz Deutschland. Ob der eigene Ort betroffen ist, rechnet der PC selbst aus: Der Ort verlässt ihn nicht.
    /// </summary>
    internal static class CivilWarnings
    {
        private const string Base = "https://warnung.bund.de/api31/", OnKey = "NinaOn", LevelKey = "NinaLevel";
        private static readonly string[] Lists = { "mowas", "katwarn", "biwapp", "lhp", "police" };
        private static readonly Dictionary<string, bool> Hits = new Dictionary<string, bool>();
        private static readonly Dictionary<string, CivilWarning> Known = new Dictionary<string, CivilWarning>();
        private static readonly Dictionary<string, (int Level, string Title)> Told = new Dictionary<string, (int, string)>();
        private static List<CivilWarning> _now = new List<CivilWarning>();
        private static WeatherPlace _place; private static DateTime _next; private static bool _busy;
        public static DateTime At { get; private set; }
        public static event Action Loaded;

        public static WeatherPlace Place => LocalState.Current.Place;
        public static bool Possible => Features.On(Features.Weather) && Place is WeatherPlace p && p.Lat > 47.2 && p.Lat < 55.1 && p.Lon > 5.8 && p.Lon < 15.1;
        public static bool On { get => ToolBox.Flag(OnKey); set { ToolBox.Write(OnKey, value ? "1" : null); if (!value) { _now = new List<CivilWarning>(); Told.Clear(); } Again(); } }
        /// <summary>1 Information bis 4 extreme Gefahr; ab dieser Stufe wird gewarnt.</summary>
        public static int Level { get => int.TryParse(ToolBox.Read(LevelKey), out int n) && n >= 1 && n <= 4 ? n : 1; set { ToolBox.Write(LevelKey, value.ToString()); Again(); } }
        public static List<CivilWarning> Now => On && Possible ? _now : new List<CivilWarning>();
        public static string LevelName(int level) { return level >= 4 ? L.T("NinaLevel4") : level == 3 ? L.T("NinaLevel3") : level == 2 ? L.T("NinaLevel2") : L.T("NinaLevel1"); }
        internal static int LevelOf(string severity) { return severity == "Extreme" ? 4 : severity == "Severe" ? 3 : severity == "Moderate" ? 2 : 1; }

        public static void Again() { _next = DateTime.MinValue; NewsTools.Tell(); Loaded?.Invoke(); _ = Refresh(true); }

        public static async Task Refresh(bool now)
        {
            if (!On || !Possible || _busy || !now && DateTime.UtcNow < _next) return;
            _busy = true; _next = DateTime.UtcNow.AddMinutes(5);
            WeatherPlace place = Place; int from = Level; bool complete = true;
            try
            {
                if (_place != place) { Hits.Clear(); _place = place; Told.Clear(); }
                var found = new List<CivilWarning>(); var seen = new HashSet<string>();
                using (HttpClient http = DisplayTools.Client(20))
                {
                    http.MaxResponseContentBufferSize = 16 << 20;
                    foreach (string list in Lists)
                    {
                        List<CivilWarning> all;
                        try { all = ParseList(await http.GetStringAsync(Base + list + "/mapData.json")); }
                        catch (Exception ex) when (DisplayTools.Offline(ex)) { complete = false; continue; }
                        foreach (CivilWarning w in all.Where(w => w.Level >= from).Take(400))
                        {
                            string key = w.Id + "#" + w.Version; if (!seen.Add(key)) continue;
                            try
                            {
                                if (!Hits.TryGetValue(key, out bool here)) Hits[key] = here = Contains(await http.GetStringAsync(Base + "warnings/" + Uri.EscapeDataString(w.Id) + ".geojson"), place.Lat, place.Lon);
                                if (!here) continue;
                                if (!Known.TryGetValue(key, out CivilWarning full)) { full = w; Details(await http.GetStringAsync(Base + "warnings/" + Uri.EscapeDataString(w.Id) + ".json"), full); Known[key] = full; }
                                found.Add(full);
                            }
                            catch (Exception ex) when (DisplayTools.Offline(ex)) { complete = false; }
                        }
                    }
                }
                if (complete) { foreach (string old in Hits.Keys.Where(k => !seen.Contains(k)).ToList()) Hits.Remove(old); foreach (string old in Known.Keys.Where(k => !seen.Contains(k)).ToList()) Known.Remove(old); At = DateTime.Now; }
                if (Place != place || Level != from || !On) { _next = DateTime.MinValue; return; }
                // Fehlt eine Liste, bleiben die Warnungen stehen, die sie zuletzt enthielt
                if (!complete) found.AddRange(_now.Where(o => found.All(f => f.Id != o.Id)));
                _now = found.OrderByDescending(w => w.Level).ThenByDescending(w => w.From).ToList();
                foreach (CivilWarning w in _now)
                {
                    if (Told.TryGetValue(w.Id, out var old) && w.Level <= old.Level) continue;
                    Told[w.Id] = (w.Level, w.Title);
                    Quiet.Notice(LevelName(w.Level) + ": " + w.Title, w.Text.Length > 220 ? w.Text.Substring(0, 220) + " …" : w.Text, () => MiniForm.Open<NinaForm>());
                }
                if (complete) foreach (string gone in Told.Keys.Where(id => _now.All(w => w.Id != id)).ToList()) { Quiet.Notice(L.T("NinaOver"), Told[gone].Title); Told.Remove(gone); }
            }
            finally { _busy = false; }
            NewsTools.Tell(); Loaded?.Invoke();
        }

        internal static List<CivilWarning> ParseList(string json)
        {
            var all = new List<CivilWarning>();
            using (JsonDocument doc = JsonDocument.Parse(json))
                foreach (JsonElement e in doc.RootElement.EnumerateArray())
                {
                    string Text(string name) { return e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() : ""; }
                    if (Text("id").Length == 0 || Text("type") == "Cancel") continue;
                    string title = e.TryGetProperty("i18nTitle", out JsonElement t) && t.ValueKind == JsonValueKind.Object && t.TryGetProperty("de", out JsonElement de) && de.ValueKind == JsonValueKind.String ? de.GetString() : "";
                    all.Add(new CivilWarning { Id = Text("id"), Version = e.TryGetProperty("version", out JsonElement v) && v.TryGetInt32(out int n) ? n : 0, Level = LevelOf(Text("severity")), Title = NewsTools.Plain(title, 200), From = DateTimeOffset.TryParse(Text("startDate"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset at) ? at.LocalDateTime : DateTime.Now });
                }
            return all;
        }

        internal static void Details(string json, CivilWarning w)
        {
            using (JsonDocument doc = JsonDocument.Parse(json))
            {
                if (!doc.RootElement.TryGetProperty("info", out JsonElement infos) || infos.ValueKind != JsonValueKind.Array || infos.GetArrayLength() == 0) return;
                JsonElement info = infos.EnumerateArray().FirstOrDefault(i => i.TryGetProperty("language", out JsonElement l) && l.ValueKind == JsonValueKind.String && l.GetString().StartsWith("de", StringComparison.OrdinalIgnoreCase));
                if (info.ValueKind != JsonValueKind.Object) info = infos[0];
                string Text(string name, int most) { return info.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.String ? NewsTools.Plain(v.GetString(), most) : ""; }
                string head = Text("headline", 200); if (head.Length > 0) w.Title = head;
                w.Text = Text("description", 6000); w.Advice = Text("instruction", 6000); w.Sender = Text("senderName", 200); w.Web = Text("web", 500);
            }
        }

        /// <summary>Liegt der Punkt in einer der Flächen? Löcher zählen nicht dazu.</summary>
        internal static bool Contains(string json, double lat, double lon)
        {
            using (JsonDocument doc = JsonDocument.Parse(json)) return In(doc.RootElement, 0);

            bool In(JsonElement e, int depth)
            {
                if (depth > 6 || e.ValueKind != JsonValueKind.Object) return false;
                string type = e.TryGetProperty("type", out JsonElement t) ? t.GetString() : "";
                switch (type)
                {
                    case "FeatureCollection": return e.GetProperty("features").EnumerateArray().Any(f => In(f, depth + 1));
                    case "Feature": return e.TryGetProperty("geometry", out JsonElement g) && In(g, depth + 1);
                    case "GeometryCollection": return e.GetProperty("geometries").EnumerateArray().Any(f => In(f, depth + 1));
                    case "Polygon": return Area(e.GetProperty("coordinates"));
                    case "MultiPolygon": return e.GetProperty("coordinates").EnumerateArray().Any(Area);
                }
                return false;
            }
            // Je Ring gerade oder ungerade: Außenrand rein, Loch wieder raus
            bool Area(JsonElement rings) { bool inside = false; foreach (JsonElement ring in rings.EnumerateArray()) if (Ring(ring)) inside = !inside; return inside; }
            bool Ring(JsonElement ring)
            {
                bool inside = false; double px = 0, py = 0; bool first = true; double sx = 0, sy = 0;
                void Edge(double x, double y) { if (y > lat != py > lat && lon < (px - x) * (lat - y) / (py - y) + x) inside = !inside; }
                foreach (JsonElement p in ring.EnumerateArray())
                {
                    if (p.ValueKind != JsonValueKind.Array || p.GetArrayLength() < 2) continue;
                    double x = p[0].GetDouble(), y = p[1].GetDouble();
                    if (first) { sx = x; sy = y; first = false; } else Edge(x, y);
                    px = x; py = y;
                }
                if (!first) Edge(sx, sy);
                return inside;
            }
        }
    }

    internal sealed class NinaForm : MiniForm
    {
        private readonly Toggle _on; private readonly Label _place = new Label { AutoSize = true, Margin = new Padding(3, 8, 3, 3) }, _state = Hint(" ", 520);
        private readonly ComboBox _level;
        private readonly TextBox _text = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Width = 520, Height = 260, AccessibleName = L.T("CivilWarnings") };

        public NinaForm() : base(L.T("CivilWarnings"))
        {
            _on = Check(L.T("NinaOn"), CivilWarnings.On, () => { CivilWarnings.On = _on.Checked; if (_on.Checked && CivilWarnings.Place == null) Pick(); });
            _level = Combo(230, CivilWarnings.Level - 1, Enumerable.Range(1, 4).Select(CivilWarnings.LevelName).ToArray());
            _level.SelectedIndexChanged += (s, e) => CivilWarnings.Level = _level.SelectedIndex + 1;
            T.Controls.Add(_on);
            T.Controls.Add(Row(_place, Btn(L.T("NinaPlace"), Pick)));
            T.Controls.Add(Row(new Label { Text = L.T("NinaFrom"), AutoSize = true, Margin = new Padding(3, 8, 3, 3) }, _level));
            T.Controls.Add(_text); T.Controls.Add(_state); T.Controls.Add(Hint(L.T("NinaHint"), 520));
            Finish();
            CivilWarnings.Loaded += Fill; FormClosed += (s, e) => CivilWarnings.Loaded -= Fill;
            Fill(); _ = CivilWarnings.Refresh(false);
        }

        private void Pick()
        {
            using (var form = new PlaceForm())
            {
                if (form.ShowDialog(this) != DialogResult.OK || form.Chosen == null) return;
                LocalState.Current.Place = form.Chosen; LocalState.Current.Save();
                Storms.Reset(); CivilWarnings.Again();
            }
        }

        private void Fill()
        {
            if (IsDisposed) return;
            _place.Text = CivilWarnings.Place?.Name ?? L.T("NinaNoPlace");
            List<CivilWarning> all = CivilWarnings.Now;
            _text.Text = all.Count == 0 ? "" : string.Join("\r\n\r\n──────────\r\n\r\n", all.Select(w => (CivilWarnings.LevelName(w.Level) + ": " + w.Title + "\n" + string.Join("  ·  ", new[] { w.Sender, w.From.ToString("g", L.Culture) }.Where(x => x.Length > 0)) + "\n\n" + w.Text + (w.Advice.Length > 0 ? "\n\n" + w.Advice : "") + (w.Web.Length > 0 ? "\n\n" + w.Web : "")).Replace("\n", "\r\n")));
            _state.Text = !CivilWarnings.On ? L.T("NinaOff") : CivilWarnings.Place == null ? L.T("NinaNoPlace") : !CivilWarnings.Possible ? L.T("NinaGermany") : CivilWarnings.At == default ? L.T("NewsLoading") : all.Count == 0 ? L.T("NinaNone", CivilWarnings.At.ToString("t", L.Culture)) : L.T("DiskWhen", CivilWarnings.At.ToString("g", L.Culture));
        }
    }
}
