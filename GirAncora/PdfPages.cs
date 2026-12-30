using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace GirAncora
{
    /// <summary>Schreibt gescannte Seiten als PDF: das Bild und, wenn gewünscht, unsichtbar darüber der erkannte Text, damit man ihn suchen und kopieren kann.</summary>
    internal sealed class PdfPages
    {
        public sealed class Word { public string Text; public float X, Y, Width, Height; }
        private sealed class Page { public byte[] Jpeg; public int Width, Height; public bool Gray; public float Dpi; public List<Word> Words; }
        private readonly List<Page> _pages = new List<Page>();
        private static readonly Encoding Raw = Encoding.Latin1;

        /// <summary>Maße in Bildpunkten; words in denselben Bildpunkten, Ursprung oben links.</summary>
        public void Add(byte[] jpeg, int width, int height, bool gray, float dpi, List<Word> words) { _pages.Add(new Page { Jpeg = jpeg, Width = width, Height = height, Gray = gray, Dpi = dpi, Words = words ?? new List<Word>() }); }

        internal static string N(double v) { return Math.Round(v, 3).ToString("0.###", CultureInfo.InvariantCulture); }
        internal static byte[] Deflate(byte[] data) { using (var m = new MemoryStream()) { using (var z = new ZLibStream(m, CompressionLevel.Optimal, true)) z.Write(data); return m.ToArray(); } }

        public byte[] Write(string title)
        {
            using (var output = new MemoryStream())
            {
                var places = new List<long> { 0 };
                void Put(string s) => output.Write(Raw.GetBytes(s));
                int Object(string head, byte[] stream = null, int number = 0)
                {
                    if (number == 0) { places.Add(output.Position); number = places.Count - 1; } else places[number] = output.Position;
                    Put(number + " 0 obj\n" + (stream == null ? head : head.Substring(0, head.LastIndexOf(">>", StringComparison.Ordinal)) + "/Length " + stream.Length + " >>"));
                    if (stream != null) { Put("\nstream\n"); output.Write(stream); Put("\nendstream"); }
                    Put("\nendobj\n");
                    return number;
                }
                Put("%PDF-1.7\n%\u00e2\u00e3\u00cf\u00d3\n");
                places.Add(0); places.Add(0); // 1 Katalog, 2 Seitenbaum
                var kids = new List<int>();
                // Jede Schrift kennt 224 Zeichen; was sie bedeuten, steht in einer eigenen Tabelle. So geht jede Sprache ohne eingebettete Schrift.
                var codes = new Dictionary<string, (int Font, int Code)>(); var fonts = new List<List<string>>();
                (int Font, int Code) CodeOf(string c)
                {
                    if (codes.TryGetValue(c, out var k)) return k;
                    if (fonts.Count == 0 || fonts[^1].Count >= 224) fonts.Add(new List<string>());
                    fonts[^1].Add(c);
                    return codes[c] = (fonts.Count - 1, 31 + fonts[^1].Count);
                }
                var contents = new List<string>();
                foreach (Page p in _pages)
                {
                    float k = 72 / p.Dpi, w = p.Width * k, h = p.Height * k;
                    var s = new StringBuilder("q " + N(w) + " 0 0 " + N(h) + " 0 0 cm /Im0 Do Q\n");
                    if (p.Words.Count > 0)
                    {
                        s.Append("BT 3 Tr\n");
                        foreach (Word word in p.Words.Where(x => !string.IsNullOrWhiteSpace(x.Text) && x.Width > 0 && x.Height > 0))
                        {
                            float size = Math.Max(1, word.Height * k), x = word.X * k, y = h - (word.Y + word.Height * 0.86f) * k;
                            List<string> all = Elements(word.Text + " ");
                            double stretch = word.Width * k / (Math.Max(1, all.Count - 1) * size * 0.5) * 100;
                            int font = -1; var part = new StringBuilder(); bool open = false;
                            s.Append(N(stretch) + " Tz 1 0 0 1 " + N(x) + " " + N(y) + " Tm\n");
                            void Close() { if (open) { s.Append('<').Append(part).Append("> Tj\n"); part.Clear(); open = false; } }
                            foreach (string c in all)
                            {
                                (int f, int code) = CodeOf(c);
                                if (f != font) { Close(); font = f; s.Append("/F" + f + " " + N(size) + " Tf\n"); }
                                part.Append(code.ToString("X2")); open = true;
                            }
                            Close();
                        }
                        s.Append("ET\n");
                    }
                    contents.Add(s.ToString());
                }
                var fontIds = new List<int>();
                foreach (List<string> f in fonts)
                {
                    var map = new StringBuilder("/CIDInit /ProcSet findresource begin\n12 dict begin\nbegincmap\n/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def\n/CMapName /Adobe-Identity-UCS def\n/CMapType 2 def\n1 begincodespacerange\n<00> <FF>\nendcodespacerange\n");
                    for (int i = 0; i < f.Count; i += 100) { map.Append(Math.Min(100, f.Count - i) + " beginbfchar\n"); for (int j = i; j < Math.Min(f.Count, i + 100); j++) map.Append("<" + (32 + j).ToString("X2") + "> <" + string.Concat(f[j].Select(c => ((int)c).ToString("X4"))) + ">\n"); map.Append("endbfchar\n"); }
                    map.Append("endcmap\nCMapName currentdict /CMap defineresource pop\nend\nend\n");
                    int to = Object("<< /Filter /FlateDecode >>", Deflate(Raw.GetBytes(map.ToString())));
                    fontIds.Add(Object("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding /FirstChar 32 /LastChar 255 /Widths [" + string.Join(" ", Enumerable.Repeat("500", 224)) + "] /ToUnicode " + to + " 0 R >>"));
                }
                for (int i = 0; i < _pages.Count; i++)
                {
                    Page p = _pages[i];
                    int image = Object("<< /Type /XObject /Subtype /Image /Width " + p.Width + " /Height " + p.Height + " /ColorSpace /Device" + (p.Gray ? "Gray" : "RGB") + " /BitsPerComponent 8 /Filter /DCTDecode >>", p.Jpeg);
                    int body = Object("<< /Filter /FlateDecode >>", Deflate(Raw.GetBytes(contents[i])));
                    kids.Add(Object("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + N(p.Width * 72 / p.Dpi) + " " + N(p.Height * 72 / p.Dpi) + "] /Resources << /XObject << /Im0 " + image + " 0 R >> /Font << " + string.Concat(fontIds.Select((f, n) => "/F" + n + " " + f + " 0 R ")) + ">> >> /Contents " + body + " 0 R >>"));
                }
                int info = Object("<< /Title <FEFF" + string.Concat((title ?? "").Select(c => ((int)c).ToString("X4"))) + "> /Producer (GirAncora) >>");
                Object("<< /Type /Catalog /Pages 2 0 R >>", null, 1);
                Object("<< /Type /Pages /Count " + kids.Count + " /Kids [" + string.Join(" ", kids.Select(k => k + " 0 R")) + "] >>", null, 2);
                long table = output.Position;
                Put("xref\n0 " + places.Count + "\n0000000000 65535 f \n");
                foreach (long at in places.Skip(1)) Put(at.ToString("0000000000", CultureInfo.InvariantCulture) + " 00000 n \n");
                Put("trailer\n<< /Size " + places.Count + " /Root 1 0 R /Info " + info + " 0 R >>\nstartxref\n" + table + "\n%%EOF\n");
                return output.ToArray();
            }
        }

        /// <summary>Zeichen samt Akzenten und Paaren.</summary>
        private static List<string> Elements(string text)
        {
            var all = new List<string>(); TextElementEnumerator e = StringInfo.GetTextElementEnumerator(text);
            while (e.MoveNext()) all.Add((string)e.Current);
            return all;
        }
    }

    /// <summary>Zusätzliches auf einer Seite: Zeichenbefehle in Punkt, Ursprung unten links der gezeigten Seite, dazu Bilder.</summary>
    internal sealed class PdfOverlay
    {
        public sealed class Picture { public int Width, Height; public byte[] Rgb, Alpha; }
        public readonly StringBuilder Commands = new StringBuilder();
        public readonly List<Picture> Pictures = new List<Picture>();
        /// <summary>Platz in Punkt; liefert nichts, zeichnet das Bild dorthin.</summary>
        public void Draw(Picture p, double x, double y, double w, double h) { Pictures.Add(p); Commands.Append("q " + PdfPages.N(w) + " 0 0 " + PdfPages.N(h) + " " + PdfPages.N(x) + " " + PdfPages.N(y) + " cm /GirIm" + (Pictures.Count - 1) + " Do Q\n"); }
    }
}
