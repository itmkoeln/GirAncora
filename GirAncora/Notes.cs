using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Wo ein Zettel liegt: nur hier, im Datenordner für alle PCs oder in der App Notizen auf dem eigenen Nextcloud.</summary>
    public enum NotePlace { Local, Shared, Cloud }

    public class Note
    {
        public string Text { get; set; } = "";
        /// <summary>Bild unter dem Text (Dateiname im Ordner Zettelbilder) und Programm, zu dem der Zettel gehört; beides bleibt auf diesem PC.</summary>
        [XmlAttribute] public string Picture { get; set; }
        [XmlAttribute] public string Program { get; set; }
        /// <summary>Zeichnung; bleibt auf diesem PC.</summary>
        public string Ink { get; set; }
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool InkOpen { get; set; }
        [XmlAttribute] public int X { get; set; }
        [XmlAttribute] public int Y { get; set; }
        [XmlAttribute] public int Width { get; set; }
        [XmlAttribute] public int Height { get; set; }
        [XmlAttribute] public int Color { get; set; }
        [XmlAttribute] public string Id { get; set; }
        [XmlAttribute, System.ComponentModel.DefaultValue(NotePlace.Local)] public NotePlace Place { get; set; }

        /// <summary>Stand beim letzten Abgleich; null = noch nie abgeglichen. Weicht Text davon ab, wurde hier geändert.</summary>
        public string Base { get; set; }
        [XmlAttribute, System.ComponentModel.DefaultValue(0)] public int BaseColor { get; set; }
        /// <summary>Datenordner: Kennung des übernommenen Stands und seiner Vorgänger. Daran zeigt sich, ob der Stand im Ordner neuer oder älter ist oder daneben entstand.</summary>
        [XmlAttribute] public string Rev { get; set; }
        [XmlAttribute] public string Past { get; set; }
        [XmlAttribute, System.ComponentModel.DefaultValue(0L)] public long Remote { get; set; }
        [XmlAttribute] public string ETag { get; set; }
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool ReadOnly { get; set; }

        internal bool Dirty => Place != NotePlace.Local && (Base == null ? Text.Trim().Length > 0 : Text != Base || Place == NotePlace.Shared && Color != BaseColor);
        internal static string Lines(string text) { return (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n'); }
    }

    public class NoteFile
    {
        [XmlAttribute] public bool Visible { get; set; } = true;
        [XmlElement("Note")] public List<Note> Notes { get; set; } = new List<Note>();
        /// <summary>Hier gelöscht, aber im Datenordner oder auf dem Server noch nicht.</summary>
        [XmlElement("Gone")] public List<Note> Gone { get; set; } = new List<Note>();
    }

    public class SharedNote
    {
        [XmlAttribute] public string Id { get; set; } = "";
        [XmlAttribute] public int Color { get; set; }
        [XmlAttribute] public DateTime Changed { get; set; }
        [XmlAttribute] public string Rev { get; set; }
        [XmlAttribute] public string Past { get; set; }
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool Deleted { get; set; }
        public string Text { get; set; } = "";
    }

    [XmlRoot("SharedNotes")]
    public class SharedNotes
    {
        [XmlElement("Note")] public List<SharedNote> Notes { get; set; } = new List<SharedNote>();

        /// <summary>Gibt es keine lesbare Datei, kommt ein leerer Stand zurück; die Zettel dieses PCs tragen sich dann neu ein.</summary>
        internal static SharedNotes Read(string path)
        {
            foreach (string file in new[] { path, path + ".bak" })
                try { if (File.Exists(file)) using (var r = new StreamReader(file, Encoding.UTF8)) return (SharedNotes)new XmlSerializer(typeof(SharedNotes)).Deserialize(r); }
                catch (InvalidOperationException) { } // beschädigt: Sicherung nehmen
            return new SharedNotes();
        }

        internal void Write(string path)
        {
            string temp = path + "." + Environment.MachineName + ".tmp";
            using (var w = new StreamWriter(temp, false, new UTF8Encoding(false))) new XmlSerializer(typeof(SharedNotes)).Serialize(w, this);
            if (File.Exists(path)) File.Copy(path, path + ".bak", true);
            File.Copy(temp, path, true); // Kopieren erhält Rechte und OneDrive-Zuordnung
            File.Delete(temp);
        }
    }

    /// <summary>Das eigentliche Abgleichen, ohne Fenster und Dateien. Überschrieben wird nie: Bei zwei Fassungen bleibt die eigene als Extra-Zettel.</summary>
    internal static class NoteSync
    {
        public const string Category = "GirAncora";

        /// <summary>Rückgabe: Hat sich der Stand im Ordner geändert, muss also geschrieben werden?</summary>
        public static bool Merge(NoteFile mine, SharedNotes folder, DateTime now, Action<Note> copy)
        {
            bool write = false;
            foreach (Note gone in mine.Gone.Where(g => g.Place == NotePlace.Shared).ToList())
            {
                SharedNote s = folder.Notes.Find(x => x.Id == gone.Id);
                if (s != null && !s.Deleted && (s.Rev == gone.Rev || Knows(gone.Past, s.Rev)))
                {
                    s.Text = "";
                    Mark(gone, s, now, true); write = true;
                }
                mine.Gone.Remove(gone); // inzwischen woanders geändert: dann bleibt er und taucht wieder auf
            }
            foreach (Note n in mine.Notes.Where(x => x.Place == NotePlace.Shared).ToList())
            {
                SharedNote s = folder.Notes.Find(x => x.Id == n.Id);
                if (s == null)
                {
                    if (n.Base == null && n.Text.Trim().Length == 0) continue; // leere neue Zettel bleiben erst einmal hier
                    folder.Notes.Add(s = new SharedNote { Id = n.Id });
                    Put(n, s, now); write = true; continue;
                }
                bool same = s.Rev == n.Rev, older = !same && Knows(n.Past, s.Rev); // älter: Ein anderer PC hat im selben Moment gespeichert und unseren Stand verdrängt
                if (older || same && n.Dirty) { Put(n, s, now); write = true; continue; }
                if (same) continue;
                bool newer = Knows(s.Past, n.Rev) || Past(s.Past).Length >= Keep; // Vorgeschichte gekürzt: war lange nicht dabei
                string text = Note.Lines(s.Text);
                bool own = n.Text != text && (newer ? n.Text != n.Base : true);
                if (s.Deleted)
                {
                    if (own && n.Text.Trim().Length > 0) copy(n);
                    mine.Notes.Remove(n); continue;
                }
                if (own && newer && text == n.Base) { Put(n, s, now); write = true; continue; } // dort nur die Farbe geändert
                if (own) copy(n);
                Take(n, s, text);
            }
            foreach (SharedNote s in folder.Notes.Where(s => !s.Deleted && mine.Notes.All(n => n.Id != s.Id)).ToList())
            {
                var n = new Note { Id = s.Id, Place = NotePlace.Shared };
                Take(n, s, Note.Lines(s.Text));
                mine.Notes.Add(n);
            }
            if (write) folder.Notes.RemoveAll(s => s.Deleted && s.Changed < now.AddYears(-1));
            return write;
        }

        private const int Keep = 60;
        private static string[] Past(string past) { return (past ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); }
        private static bool Knows(string past, string rev) { return rev != null && Array.IndexOf(Past(past), rev) >= 0; }

        private static void Mark(Note n, SharedNote s, DateTime now, bool deleted)
        {
            List<string> past = Past(s.Past).Concat(Past(n.Past)).Concat(new[] { s.Rev, n.Rev }).Where(r => !string.IsNullOrEmpty(r)).Reverse().Distinct().Take(Keep).Reverse().ToList();
            s.Past = n.Past = string.Join(" ", past);
            s.Rev = n.Rev = Guid.NewGuid().ToString("N").Substring(0, 8);
            s.Changed = now; s.Deleted = deleted;
        }

        private static void Put(Note n, SharedNote s, DateTime now)
        {
            Mark(n, s, now, false);
            s.Text = n.Base = n.Text; s.Color = n.BaseColor = n.Color;
        }

        private static void Take(Note n, SharedNote s, string text) { n.Text = n.Base = text; n.Color = n.BaseColor = s.Color; n.Rev = s.Rev; n.Past = s.Past; }

        /// <summary>Erste Zeile ohne Aufzählungszeichen; daraus macht Nextcloud den Dateinamen.</summary>
        public static string Title(string text)
        {
            string line = (text ?? "").Split('\n').Select(l => l.Trim().TrimStart('#', '-', '*', '>', ' ')).FirstOrDefault(l => l.Length > 0) ?? "";
            return line.Length > 80 ? line.Substring(0, 80).Trim() : line;
        }

        public static async Task Cloud(NoteFile mine, NoteServer server, Action<Note> copy, Func<bool> stop)
        {
            foreach (Note gone in mine.Gone.Where(g => g.Place == NotePlace.Cloud).ToList())
            {
                if (gone.Remote != 0)
                {
                    CloudNote r = await server.Get(gone.Remote);
                    if (r != null && r.ETag == gone.ETag && !r.ReadOnly) await server.Delete(gone.Remote);
                }
                mine.Gone.Remove(gone);
            }
            List<CloudNote> all = await server.List();
            if (stop()) return;
            DavException refused = null;
            foreach (Note n in mine.Notes.Where(x => x.Place == NotePlace.Cloud).ToList())
            {
                try { await One(mine, n, all, server, copy); }
                catch (DavException ex) when (ex.Changed) { refused = refused ?? ex; } // die übrigen Zettel trotzdem abgleichen
                if (stop()) return;
            }
            foreach (CloudNote r in all.Where(r => r.Category == Category && mine.Notes.All(n => n.Remote != r.Id) && mine.Gone.All(g => g.Remote != r.Id)).ToList())
            {
                var n = new Note { Id = Guid.NewGuid().ToString("N"), Place = NotePlace.Cloud, Remote = r.Id, Text = r.Text };
                Took(n, r, r.Text);
                mine.Notes.Add(n);
            }
            if (refused != null) throw refused;
        }

        private static async Task One(NoteFile mine, Note n, List<CloudNote> all, NoteServer server, Action<Note> copy)
        {
            string id = n.Id; // ändert sich, wenn der Zettel inzwischen woanders hingelegt wird
            if (!Here(mine, n, id)) return;
            CloudNote r = n.Remote == 0 ? null : all.Find(x => x.Id == n.Remote);
            if (n.Remote != 0 && r == null)
            {
                r = await server.Get(n.Remote); // die Liste allein genügt nicht, um einen Zettel verschwinden zu lassen
                if (!Here(mine, n, id)) return;
                if (r != null && r.Category == Category) { all.Add(r); }
                else
                {
                    if (n.Dirty) copy(n);
                    mine.Notes.Remove(n); return;
                }
            }
            if (r == null)
            {
                if (n.Text.Trim().Length == 0) return;
                // Kam beim letzten Mal die Antwort nicht an, liegt der Zettel schon dort.
                r = all.Find(x => x.Text == n.Text && mine.Notes.All(o => o.Remote != x.Id));
                string sent = n.Text;
                if (r == null) all.Add(r = await server.Create(Title(sent), sent));
                if (!Here(mine, n, id)) { mine.Gone.Add(new Note { Place = NotePlace.Cloud, Remote = r.Id, ETag = r.ETag }); return; }
                n.Remote = r.Id;
                Took(n, r, sent);
            }
            else if (r.ETag != n.ETag && r.Text != n.Base)
            {
                if (n.Dirty && n.Text != r.Text) copy(n);
                n.Text = r.Text; Took(n, r, r.Text);
            }
            else if (n.Dirty && !r.ReadOnly)
            {
                string sent = n.Text;
                CloudNote saved = await server.Update(r.Id, r.ETag, Title(sent) == Title(n.Base) ? null : Title(sent), sent);
                if (saved != null && !Here(mine, n, id)) { foreach (Note g in mine.Gone.Where(g => g.Remote == saved.Id)) g.ETag = saved.ETag; return; }
                if (saved != null) Took(n, saved, sent); // null = im selben Moment woanders geändert: beim nächsten Abgleich klären
            }
            else { n.ETag = r.ETag; n.ReadOnly = r.ReadOnly; }
        }

        /// <summary>Während auf den Server gewartet wurde, kann der Zettel gelöscht oder verschoben worden sein.</summary>
        private static bool Here(NoteFile mine, Note n, string id) { return n.Id == id && n.Place == NotePlace.Cloud && mine.Notes.Contains(n); }

        /// <summary>Während der Antwort kann weitergetippt worden sein: Dann bleibt der Text und gilt als geändert.</summary>
        private static void Took(Note n, CloudNote r, string sent)
        {
            if (n.Text == sent) n.Text = r.Text;
            n.Base = r.Text; n.ETag = r.ETag; n.ReadOnly = r.ReadOnly;
        }
    }

    internal sealed class CloudNote { public long Id; public string ETag, Text = "", Category = ""; public bool ReadOnly; }

    /// <summary>App "Notizen" auf einem Nextcloud (API v1). Angefasst wird nur die Kategorie GirAncora.</summary>
    internal sealed class NoteServer : IDisposable
    {
        private readonly DavClient _client;
        private readonly string _root;

        public NoteServer(string address, string user, string password, string trusted)
        {
            string root = Root(address);
            _client = new DavClient(root, user, password, trusted);
            _client.WantJson();
            _root = root + "/index.php/apps/notes/api/v1/notes";
        }

        public void Dispose() { _client.Dispose(); }

        /// <summary>Nimmt auch die kopierte CalDAV-Adresse oder die einer geöffneten Seite.</summary>
        public static string Root(string address)
        {
            string a = DavClient.Check(address).GetLeftPart(UriPartial.Path);
            foreach (string part in new[] { "/remote.php", "/index.php", "/apps/", "/login" }) { int i = a.IndexOf(part, StringComparison.OrdinalIgnoreCase); if (i > 8) a = a.Substring(0, i); }
            return a.TrimEnd('/');
        }

        private static CloudNote Read(JsonElement e)
        {
            string Text(string name) { return e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() : ""; }
            return new CloudNote { Id = e.GetProperty("id").GetInt64(), ETag = Text("etag"), Text = Note.Lines(Text("content")), Category = Text("category"), ReadOnly = e.TryGetProperty("readonly", out JsonElement r) && r.ValueKind == JsonValueKind.True };
        }

        private async Task<T> Call<T>(string method, string path, object body, string etag, Func<JsonElement, T> read) where T : class
        {
            (HttpStatusCode status, string text) = await _client.Json(method, new Uri(_root + path), body == null ? null : JsonSerializer.Serialize(body), etag == null ? null : "\"" + etag + "\"");
            if (status == HttpStatusCode.NotFound && path.StartsWith("/", StringComparison.Ordinal) || status == HttpStatusCode.PreconditionFailed) return null;
            if (method == "DELETE" && (int)status < 300) return null;
            if (status == HttpStatusCode.NotFound || (int)status < 400 && !Json(text)) throw new DavException(L.T("NoteNoApp"));
            if (status == HttpStatusCode.Forbidden) throw new DavException(L.T("NoteReadOnly"), changed: true);
            if ((int)status >= 300) throw new DavException(L.T("CalendarUnreachable") + " (" + (int)status + ")", changed: (int)status < 500 || (int)status == 507); // nur dieser Zettel wurde abgelehnt
            try { using (JsonDocument doc = JsonDocument.Parse(text)) return read(doc.RootElement); }
            catch (Exception ex) when (ex is JsonException || ex is InvalidOperationException || ex is KeyNotFoundException || ex is FormatException) { throw new DavException(L.T("NoteNoApp")); }
        }

        private static bool Json(string text) { string t = (text ?? "").TrimStart(); return t.StartsWith("[", StringComparison.Ordinal) || t.StartsWith("{", StringComparison.Ordinal); }

        public async Task<List<CloudNote>> List()
        {
            List<CloudNote> all = await Call("GET", "?category=" + NoteSync.Category, null, null, a => a.EnumerateArray().Select(Read).ToList());
            return all.Where(n => n.Category == NoteSync.Category).ToList(); // ältere Versionen filtern nicht
        }

        public Task<CloudNote> Get(long id) { return Call("GET", "/" + id, null, null, Read); }
        public Task<CloudNote> Create(string title, string text) { return Call("POST", "", new { title, content = text, category = NoteSync.Category }, null, Read); }
        public Task<CloudNote> Update(long id, string etag, string title, string text) { return title == null ? Call("PUT", "/" + id, new { content = text }, etag, Read) : Call("PUT", "/" + id, new { title, content = text }, etag, Read); }
        public Task Delete(long id) { return Call<object>("DELETE", "/" + id, null, null, e => null); }
    }
}
