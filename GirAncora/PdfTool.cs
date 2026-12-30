using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace GirAncora
{
    /// <summary>
    /// Eigener kleiner Umgang mit PDF-Dateien: zusammenfügen und Seiten herausnehmen, ohne den Inhalt anzufassen.
    /// Verschlüsselte Dateien lehnt er ab. Gerechnet wird mit Latin-1, damit jedes Byte ein Zeichen bleibt.
    /// </summary>
    internal sealed class PdfTool
    {
        private static readonly Encoding Raw = Encoding.Latin1;
        private readonly byte[] _data;
        private readonly string _text;
        /// <summary>Nummer des Objekts, dazu Kopf (alles vor "stream") und Datenstrom.</summary>
        private readonly Dictionary<int, (string Head, byte[] Stream)> _objects = new Dictionary<int, (string, byte[])>();
        private int _root;
        private readonly Dictionary<int, int> _at = new Dictionary<int, int>(); // Stelle in der Datei: die spätere Fassung gilt

        public static byte[] Merge(IEnumerable<byte[]> files) { return Build(files.Select(f => { var p = new PdfTool(f); return (p, p.Pages()); }).ToList()); }
        /// <summary>pages: Nummern ab 1.</summary>
        public static byte[] Take(byte[] file, IEnumerable<int> pages) { var p = new PdfTool(file); List<int> all = p.Pages(); return Build(new List<(PdfTool, List<int>)> { (p, pages.Where(n => n >= 1 && n <= all.Count).Select(n => all[n - 1]).ToList()) }); }
        /// <summary>Legt Ausgefülltes fest über die Seiten; marks: Seite ab 1. Verschlüsselte Dateien wie sonst nicht.</summary>
        public static byte[] Stamp(byte[] file, Dictionary<int, PdfOverlay> marks)
        {
            var p = new PdfTool(file); List<int> all = p.Pages();
            foreach (KeyValuePair<int, PdfOverlay> m in marks) if (m.Key >= 1 && m.Key <= all.Count && m.Value.Commands.Length > 0) p.Cover(all[m.Key - 1], m.Value);
            return Build(new List<(PdfTool, List<int>)> { (p, all) });
        }

        /// <summary>Maße einer Seite, wie sie zu sehen ist, in Punkt.</summary>
        public static List<(double Width, double Height)> Sizes(byte[] file)
        {
            var p = new PdfTool(file);
            return p.Pages().Select(n => { (double[] b, int r) = p.Shape(n); double w = b[2] - b[0], h = b[3] - b[1]; return r % 180 == 0 ? (w, h) : (h, w); }).ToList();
        }

        private string Follow(string value) { for (int i = 0; i < 8 && Ref(value) is int n && n > 0; i++) value = _objects.TryGetValue(n, out var o) ? o.Head.Trim() : null; return value; }
        /// <summary>Eigener oder geerbter Eintrag einer Seite.</summary>
        private string Of(int page, string key) { return Follow(Value(_objects[page].Head, key) ?? (_extra.TryGetValue(page, out string more) ? Value("<<" + more + ">>", key) : null)); }

        private (double[] Box, int Turn) Shape(int page)
        {
            double[] Box(string key)
            {
                string v = Of(page, key); if (v == null) return null;
                var all = new List<double>(); for (int i = v.IndexOf('[') + 1; i > 0 && i < v.Length && v[i] != ']';) { if (White(v[i])) { i++; continue; } int e = Whole(v, i); string one = Follow(v.Substring(i, e - i)); all.Add(double.Parse(one, NumberStyles.Float, CultureInfo.InvariantCulture)); i = e; }
                return all.Count < 4 ? null : new[] { Math.Min(all[0], all[2]), Math.Min(all[1], all[3]), Math.Max(all[0], all[2]), Math.Max(all[1], all[3]) };
            }
            double[] media = Box("MediaBox") ?? new double[] { 0, 0, 612, 792 }, crop = Box("CropBox");
            if (crop != null) { crop = new[] { Math.Max(media[0], crop[0]), Math.Max(media[1], crop[1]), Math.Min(media[2], crop[2]), Math.Min(media[3], crop[3]) }; if (crop[2] - crop[0] > 1 && crop[3] - crop[1] > 1) media = crop; }
            int.TryParse(Of(page, "Rotate"), out int turn);
            return (media, (turn % 360 + 360) % 360 / 90 * 90);
        }

        private int Store(string head, byte[] stream) { int n = _objects.Keys.Max() + 1; _objects[n] = (head, stream); return n; }

        private void Cover(int page, PdfOverlay over)
        {
            (double[] b, int turn) = Shape(page);
            string N(double v) => PdfPages.N(v);
            string matrix = turn == 90 ? "0 1 -1 0 " + N(b[2]) + " " + N(b[1]) : turn == 180 ? "-1 0 0 -1 " + N(b[2]) + " " + N(b[3]) : turn == 270 ? "0 -1 1 0 " + N(b[0]) + " " + N(b[3]) : "1 0 0 1 " + N(b[0]) + " " + N(b[1]);
            int before = Store(" << >> ", Raw.GetBytes("q\n")), after = Store(" << /Filter /FlateDecode >> ", PdfPages.Deflate(Raw.GetBytes("\nQ\nq " + matrix + " cm\n" + over.Commands + "Q\n")));
            string head = _objects[page].Head, old = Value(head, "Contents");
            if (old != null && Ref(old) is int far && far > 0 && _objects.TryGetValue(far, out var list) && list.Stream == null) old = list.Head.Trim(); // Verweis auf eine Liste
            string middle = old == null ? "" : old.StartsWith('[') ? old.Trim('[', ']', ' ') : old;
            string resources = Of(page, "Resources") ?? "<< >>", pictures = Follow(Value(resources, "XObject")) ?? "<< >>";
            var add = new StringBuilder();
            for (int i = 0; i < over.Pictures.Count; i++)
            {
                PdfOverlay.Picture p = over.Pictures[i];
                string size = "/Type /XObject /Subtype /Image /Width " + p.Width + " /Height " + p.Height + " /BitsPerComponent 8 /Filter /FlateDecode ";
                int mask = p.Alpha == null ? 0 : Store(" << " + size + "/ColorSpace /DeviceGray >> ", PdfPages.Deflate(p.Alpha));
                add.Append(" /GirIm" + i + " " + Store(" << " + size + "/ColorSpace /DeviceRGB " + (mask > 0 ? "/SMask " + mask + " 0 R " : "") + ">> ", PdfPages.Deflate(p.Rgb)) + " 0 R");
            }
            pictures = pictures.Substring(0, pictures.LastIndexOf(">>", StringComparison.Ordinal)) + add + " >>";
            resources = Without(" " + resources + " ", "XObject"); resources = resources.Substring(0, resources.LastIndexOf(">>", StringComparison.Ordinal)) + " /XObject " + pictures + " >>";
            head = Without(head, "Contents", "Resources");
            _objects[page] = (head.Substring(0, head.LastIndexOf(">>", StringComparison.Ordinal)) + " /Contents [" + before + " 0 R " + middle + " " + after + " 0 R] /Resources " + resources + " >>", null);
            if (_extra.TryGetValue(page, out string more)) _extra[page] = Without("<<" + more + ">>", "Resources").Trim().Trim('<', '>'); // sonst stünde es doppelt da
        }

        public static int Count(byte[] file) { return new PdfTool(file).Pages().Count; }

        private PdfTool(byte[] data)
        {
            _data = data; _text = Raw.GetString(data);
            if (_text.IndexOf("%PDF-", 0, Math.Min(1024, _text.Length), StringComparison.Ordinal) < 0) throw new FormatException("PDF");
            Scan();
            if (_root == 0) throw new FormatException("PDF: Root");
        }

        // ------------------------------------------------------------------ Lesen

        private static bool White(char c) { return c == ' ' || c == '\n' || c == '\r' || c == '\t' || c == '\f' || c == '\0'; }
        private static bool Break(char c) { return White(c) || "()<>[]{}/%".IndexOf(c) >= 0; }

        /// <summary>Statt der Querverweistabelle, die oft beschädigt ist, alle Objekte der Reihe nach; spätere Fassungen ersetzen frühere.</summary>
        private void Scan()
        {
            var packed = new List<int>();
            int at = 0;
            while (true)
            {
                int obj = _text.IndexOf("obj", at, StringComparison.Ordinal);
                if (obj < 0) break;
                at = obj + 3;
                int i = obj - 1; while (i >= 0 && White(_text[i])) i--;
                int genEnd = i; while (i >= 0 && char.IsAsciiDigit(_text[i])) i--;
                if (i == genEnd || i < 0 || !White(_text[i])) continue;
                while (i >= 0 && White(_text[i])) i--;
                int numEnd = i; while (i >= 0 && char.IsAsciiDigit(_text[i])) i--;
                if (i == numEnd || numEnd - i > 9 || !int.TryParse(_text.AsSpan(i + 1, numEnd - i), out int number)) continue;
                int end = End(obj + 3, out int stream);
                string head = _text.Substring(obj + 3, (stream >= 0 ? stream : end) - obj - 3);
                byte[] body = null;
                if (stream >= 0)
                {
                    int from = stream + 6; if (from < _text.Length && _text[from] == '\r') from++; if (from < _text.Length && _text[from] == '\n') from++;
                    int length = -1;
                    string l = Value(head, "Length");
                    if (l != null && int.TryParse(l, out int direct)) length = direct;
                    // Länge prüfen; steht sie in einem anderen Objekt oder stimmt nicht, bis "endstream" suchen
                    if (length < 0 || from + length > _text.Length || _text.IndexOf("endstream", from + length, Math.Min(_text.Length - from - length, 24), StringComparison.Ordinal) < 0)
                    {
                        int stop = _text.IndexOf("endstream", from, StringComparison.Ordinal); if (stop < 0) stop = _text.Length;
                        if (l != null && l.EndsWith('R') && int.TryParse(l.Split(' ')[0], out int other) && Direct(other) is int far && from + far <= stop + 2) length = far;
                        else { length = stop - from; if (length > 0 && _text[from + length - 1] == '\n') length--; if (length > 0 && _text[from + length - 1] == '\r') length--; }
                    }
                    body = _data.AsSpan(from, Math.Min(length, _data.Length - from)).ToArray();
                    end = from + length;
                }
                _objects[number] = (head, body); _at[number] = obj;
                string type = Value(head, "Type");
                if (type == "/ObjStm") packed.Add(number);
                if (type == "/XRef") Trailer(head);
                if (type == "/Catalog" && _root == 0) _root = -number; // Notnagel, falls kein Trailer da ist
                at = Math.Max(at, end);
            }
            for (int t = _text.IndexOf("trailer", StringComparison.Ordinal); t >= 0; t = _text.IndexOf("trailer", t + 7, StringComparison.Ordinal)) { int e = End(t + 7, out _); Trailer(_text.Substring(t + 7, e - t - 7)); }
            foreach (int number in packed) Unpack(number);
            if (_root < 0) _root = -_root;
            if (_root == 0) _root = _objects.Where(o => Value(o.Value.Head, "Type") == "/Catalog").Select(o => o.Key).FirstOrDefault();
        }

        private int? Direct(int number)
        {
            if (_objects.TryGetValue(number, out var o)) return int.TryParse(o.Head.Trim(), out int v) ? v : (int?)null;
            foreach (string start in new[] { "\n", "\r" })
            {
                int at = _text.IndexOf(start + number + " 0 obj", StringComparison.Ordinal);
                if (at < 0) continue;
                int from = at + (start + number + " 0 obj").Length, e = _text.IndexOf("endobj", from, StringComparison.Ordinal);
                if (e > 0 && int.TryParse(_text.AsSpan(from, e - from).Trim(), out int v)) return v;
            }
            return null;
        }

        private void Trailer(string head)
        {
            if (Value(head, "Encrypt") != null) throw new NotSupportedException("Encrypt");
            string root = Value(head, "Root");
            if (root != null && root.EndsWith('R') && int.TryParse(root.Split(' ')[0], out int r)) _root = r;
        }

        /// <summary>Ende des Objekts ab from; stream: Stelle des Schlüsselworts oder -1. Klammern und Zeichenketten zählen mit.</summary>
        private int End(int from, out int stream)
        {
            stream = -1;
            int i = from;
            while (i < _text.Length)
            {
                char c = _text[i];
                if (c == '(') { i = Skip(_text, i); continue; }
                if (c == '%') { while (i < _text.Length && _text[i] != '\n' && _text[i] != '\r') i++; continue; }
                if (c == 's' && string.CompareOrdinal(_text, i, "stream", 0, 6) == 0) { stream = i; return i; }
                if (c == 'e' && string.CompareOrdinal(_text, i, "endobj", 0, 6) == 0 || c == 's' && string.CompareOrdinal(_text, i, "startxref", 0, 9) == 0) return i;
                i++;
            }
            return i;
        }

        /// <summary>Hinter die Zeichenkette in runden Klammern.</summary>
        private static int Skip(string s, int i)
        {
            int depth = 0;
            for (; i < s.Length; i++) { char c = s[i]; if (c == '\\') i++; else if (c == '(') depth++; else if (c == ')' && --depth == 0) return i + 1; }
            return i;
        }

        private void Unpack(int number)
        {
            (string head, byte[] stream) = _objects[number];
            if (Value(head, "Filter") is string filter && filter.Trim('[', ']', ' ') != "/FlateDecode") return;
            byte[] plain;
            if (Value(head, "Filter") == null) plain = stream;
            else using (var z = new ZLibStream(new MemoryStream(stream), CompressionMode.Decompress)) using (var m = new MemoryStream()) { z.CopyTo(m); plain = m.ToArray(); }
            string text = Raw.GetString(plain);
            int count = int.Parse(Value(head, "N"), CultureInfo.InvariantCulture), first = int.Parse(Value(head, "First"), CultureInfo.InvariantCulture);
            string[] index = text.Substring(0, first).Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < count && i * 2 + 1 < index.Length; i++)
            {
                int id = int.Parse(index[i * 2], CultureInfo.InvariantCulture), from = first + int.Parse(index[i * 2 + 1], CultureInfo.InvariantCulture), to = i * 2 + 3 < index.Length ? first + int.Parse(index[i * 2 + 3], CultureInfo.InvariantCulture) : text.Length;
                if (from <= to && to <= text.Length && (!_at.TryGetValue(id, out int newer) || newer <= _at[number])) { _at[id] = _at[number]; _objects[id] = (" " + text.Substring(from, to - from) + " ", null); }
            }
        }

        /// <summary>Wert eines Schlüssels auf der obersten Ebene eines Wörterbuchs.</summary>
        internal static string Value(string head, string key)
        {
            int depth = 0;
            for (int i = 0; i < head.Length;)
            {
                char c = head[i];
                if (c == '(') { i = Skip(head, i); continue; }
                if (c == '<' && i + 1 < head.Length && head[i + 1] == '<') { depth++; i += 2; continue; }
                if (c == '>' && i + 1 < head.Length && head[i + 1] == '>') { depth--; i += 2; continue; }
                if (c == '<') { while (i < head.Length && head[i] != '>') i++; i++; continue; }
                if (c == '[') { depth++; i++; continue; }
                if (c == ']') { depth--; i++; continue; }
                if (c != '/') { i++; continue; }
                int e = i + 1; while (e < head.Length && !Break(head[e])) e++;
                if (depth == 1 && e - i - 1 == key.Length && string.CompareOrdinal(head, i + 1, key, 0, key.Length) == 0) { while (e < head.Length && White(head[e])) e++; int stop = Whole(head, e); return head.Substring(e, stop - e).Trim(); }
                // Wert überspringen, damit ein Name als Wert nicht für einen Schlüssel gehalten wird
                while (e < head.Length && White(head[e])) e++;
                i = depth == 1 ? Math.Max(Whole(head, e), i + 1) : e;
            }
            return null;
        }

        /// <summary>Hinter den ganzen Wert ab Stelle i: Name, Zahl, Verweis, Zeichenkette, Liste oder Wörterbuch.</summary>
        private static int Whole(string s, int i)
        {
            if (i >= s.Length) return i;
            if (s[i] == '(') return Skip(s, i);
            if (s[i] == '[' || s[i] == '<')
            {
                if (s[i] == '<' && (i + 1 >= s.Length || s[i + 1] != '<')) { int e = s.IndexOf('>', i); return e < 0 ? s.Length : e + 1; }
                int depth = 0;
                while (i < s.Length)
                {
                    if (s[i] == '(') { i = Skip(s, i); continue; }
                    if (s[i] == '[') { depth++; i++; }
                    else if (s[i] == ']') { depth--; i++; }
                    else if (s[i] == '<' && i + 1 < s.Length && s[i + 1] == '<') { depth++; i += 2; }
                    else if (s[i] == '>' && i + 1 < s.Length && s[i + 1] == '>') { depth--; i += 2; }
                    else if (s[i] == '<') { int e = s.IndexOf('>', i); i = e < 0 ? s.Length : e + 1; }
                    else { i++; continue; }
                    if (depth <= 0) return i;
                }
                return i;
            }
            int end = i + 1; while (end < s.Length && !Break(s[end])) end++;
            // "12 0 R"
            if (char.IsAsciiDigit(s[i])) { int j = end; while (j < s.Length && White(s[j])) j++; int g = j; while (j < s.Length && char.IsAsciiDigit(s[j])) j++; if (j > g) { while (j < s.Length && White(s[j])) j++; if (j < s.Length && s[j] == 'R' && (j + 1 == s.Length || Break(s[j + 1]))) return j + 1; } }
            return end;
        }

        private static int Ref(string value) { return value != null && value.EndsWith('R') && int.TryParse(value.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries)[0], out int n) ? n : 0; }
        private static readonly string[] Inherited = { "Resources", "MediaBox", "CropBox", "Rotate" };
        private readonly Dictionary<int, string> _extra = new Dictionary<int, string>();

        /// <summary>Seitenobjekte in Reihenfolge; was sie von den Knoten darüber erben, wird gemerkt.</summary>
        private List<int> Pages()
        {
            var pages = new List<int>(); var seen = new HashSet<int>();
            void Walk(int node, Dictionary<string, string> from)
            {
                if (node == 0 || !seen.Add(node) || !_objects.TryGetValue(node, out var o)) return;
                var here = new Dictionary<string, string>(from);
                string kids = Value(o.Head, "Kids");
                foreach (string k in Inherited) if (Value(o.Head, k) is string v) { if (kids != null) here[k] = v; else here.Remove(k); }
                if (kids == null) { pages.Add(node); _extra[node] = string.Concat(here.Select(h => "/" + h.Key + " " + h.Value + " ")); return; }
                if (Ref(kids) is int far && far > 0 && _objects.TryGetValue(far, out var list)) kids = list.Head;
                foreach (int kid in Refs(kids)) Walk(kid, here);
            }
            if (!_objects.TryGetValue(_root, out var root)) throw new FormatException("PDF: Root");
            Walk(Ref(Value(root.Head, "Pages")), new Dictionary<string, string>());
            if (pages.Count == 0) throw new FormatException("PDF: Pages");
            return pages;
        }

        private static List<int> Refs(string text) { var found = new List<int>(); Rewrite(text, n => { found.Add(n); return n; }); return found; }

        /// <summary>Ersetzt jede Objektnummer in Verweisen; Zeichenketten bleiben unberührt.</summary>
        private static string Rewrite(string s, Func<int, int> map)
        {
            var b = new StringBuilder(s.Length + 32);
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (c == '(') { int e = Skip(s, i); b.Append(s, i, e - i); i = e; continue; }
                if (c == '<' && (i + 1 >= s.Length || s[i + 1] != '<')) { int e = s.IndexOf('>', i); e = e < 0 ? s.Length : e + 1; b.Append(s, i, e - i); i = e; continue; }
                if (c == '<' || c == '>') { b.Append(c); i++; if (i < s.Length && s[i] == c) { b.Append(c); i++; } continue; }
                if (c == '%') { while (i < s.Length && s[i] != '\n' && s[i] != '\r') i++; continue; }
                if (Break(c) && c != '/') { b.Append(c); i++; continue; }
                int stop = Whole(s, i);
                if (char.IsAsciiDigit(c) && stop <= s.Length && s[stop - 1] == 'R') { int n = Ref(s.Substring(i, stop - i)); if (n > 0) { b.Append(map(n)).Append(" 0 R"); i = stop; continue; } }
                b.Append(s, i, stop - i); i = stop;
            }
            return b.ToString();
        }

        /// <summary>Wörterbuch ohne die genannten Schlüssel.</summary>
        private static string Without(string head, params string[] keys)
        {
            foreach (string key in keys)
            {
                string value = Value(head, key);
                if (value == null) continue;
                int depth = 0;
                for (int i = 0; i < head.Length;)
                {
                    char c = head[i];
                    if (c == '(') { i = Skip(head, i); continue; }
                    if (c == '<' && i + 1 < head.Length && head[i + 1] == '<') { depth++; i += 2; continue; }
                    if (c == '>' && i + 1 < head.Length && head[i + 1] == '>') { depth--; i += 2; continue; }
                    if (c != '/') { i++; continue; }
                    int e = i + 1; while (e < head.Length && !Break(head[e])) e++;
                    int v = e; while (v < head.Length && White(head[v])) v++;
                    int stop = Whole(head, v);
                    if (depth == 1 && e - i - 1 == key.Length && string.CompareOrdinal(head, i + 1, key, 0, key.Length) == 0) { head = head.Substring(0, i) + " " + head.Substring(stop); break; }
                    i = depth == 1 ? Math.Max(stop, i + 1) : e;
                }
            }
            return head;
        }

        // ------------------------------------------------------------------ Schreiben

        private static byte[] Build(List<(PdfTool File, List<int> Pages)> parts)
        {
            if (parts.Sum(p => p.Pages.Count) == 0) throw new FormatException("PDF: Pages");
            using (var output = new MemoryStream())
            {
                void Put(string s) { output.Write(Raw.GetBytes(s)); }
                var places = new SortedDictionary<int, long>();
                int next = 3; // 1 = Katalog, 2 = Seitenbaum
                var kids = new List<int>();
                Put("%PDF-1.7\n%\u00e2\u00e3\u00cf\u00d3\n");
                foreach ((PdfTool file, List<int> pages) in parts)
                {
                    var numbers = new Dictionary<int, int>(); var todo = new Queue<int>(); var chosen = new HashSet<int>(pages); var every = new HashSet<int>(file._extra.Keys);
                    int Map(int old)
                    {
                        // Verweise auf nicht gewählte Seiten zeigen ins Leere, sonst käme über sie das ganze Dokument mit
                        if (every.Contains(old) && !chosen.Contains(old) || !file._objects.ContainsKey(old)) return 0;
                        if (numbers.TryGetValue(old, out int n)) return n;
                        numbers[old] = n = next++; todo.Enqueue(old); return n;
                    }
                    foreach (int page in pages) kids.Add(Map(page));
                    while (todo.Count > 0)
                    {
                        int old = todo.Dequeue();
                        (string head, byte[] stream) = file._objects[old];
                        if (chosen.Contains(old))
                        {
                            head = Without(head, "Parent", "StructParents", "B");
                            int close = head.LastIndexOf(">>", StringComparison.Ordinal);
                            head = head.Substring(0, close) + " " + file._extra[old] + ">>";
                        }
                        else if (Value(head, "Type") == "/Pages" || Value(head, "Type") == "/Catalog") { head = " null "; stream = null; } // alter Baum, etwa über Sprungziele erreicht
                        if (stream != null) { head = Without(head, "Length"); int close = head.LastIndexOf(">>", StringComparison.Ordinal); head = head.Substring(0, close) + "/Length " + stream.Length + " >>"; }
                        head = Rewrite(head, Map);
                        if (chosen.Contains(old)) { int close = head.LastIndexOf(">>", StringComparison.Ordinal); head = head.Substring(0, close) + "/Parent 2 0 R >>"; }
                        places[numbers[old]] = output.Position;
                        Put(numbers[old] + " 0 obj\n" + head.Trim());
                        if (stream != null) { Put("\nstream\n"); output.Write(stream); Put("\nendstream"); }
                        Put("\nendobj\n");
                    }
                }
                places[1] = output.Position; Put("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
                places[2] = output.Position; Put("2 0 obj\n<< /Type /Pages /Count " + kids.Count + " /Kids [" + string.Join(" ", kids.Select(k => k + " 0 R")) + "] >>\nendobj\n");
                long table = output.Position;
                Put("xref\n0 " + next + "\n0000000000 65535 f \n");
                for (int i = 1; i < next; i++) Put(places[i].ToString("0000000000", CultureInfo.InvariantCulture) + " 00000 n \n");
                Put("trailer\n<< /Size " + next + " /Root 1 0 R >>\nstartxref\n" + table + "\n%%EOF\n");
                return output.ToArray();
            }
        }
    }
}
