using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace GirAncora
{
    /// <summary>
    /// Eigener Leser für QR-Codes in Bildern vom Bildschirm, auch gedreht, hell auf dunkel und mit überdecktem Logo. Rechnet nur, sieht nichts anderes an.
    /// Gegen stark verzerrte Fotos hilft er nicht: Die Lage wird aus den drei Ecken als Parallelogramm bestimmt.
    /// </summary>
    internal static class QrRead
    {
        private static readonly int[][] Ecc =
        {
            new[] { 7, 10, 15, 20, 26, 18, 20, 24, 30, 18, 20, 24, 26, 30, 22, 24, 28, 30, 28, 28, 28, 28, 30, 30, 26, 28, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30 },
            new[] { 10, 16, 26, 18, 24, 16, 18, 22, 22, 26, 30, 22, 22, 24, 24, 28, 28, 26, 26, 26, 26, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28 },
            new[] { 13, 22, 18, 26, 18, 24, 18, 22, 20, 24, 28, 26, 24, 20, 30, 24, 28, 28, 26, 30, 28, 30, 30, 30, 30, 28, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30 },
            new[] { 17, 28, 22, 16, 22, 28, 26, 26, 24, 28, 24, 28, 22, 24, 24, 30, 28, 28, 26, 28, 30, 24, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30 }
        };
        private static readonly int[][] Blocks =
        {
            new[] { 1, 1, 1, 1, 1, 2, 2, 2, 2, 4, 4, 4, 4, 4, 6, 6, 6, 6, 7, 8, 8, 9, 9, 10, 12, 12, 12, 13, 14, 15, 16, 17, 18, 19, 19, 20, 21, 22, 24, 25 },
            new[] { 1, 1, 1, 2, 2, 4, 4, 4, 5, 5, 5, 8, 9, 9, 10, 10, 11, 13, 14, 16, 17, 17, 18, 20, 21, 23, 25, 26, 28, 29, 31, 33, 35, 37, 38, 40, 43, 45, 47, 49 },
            new[] { 1, 1, 2, 2, 4, 4, 6, 6, 8, 8, 8, 10, 12, 16, 12, 17, 16, 18, 21, 20, 23, 23, 25, 27, 29, 34, 34, 35, 38, 40, 43, 45, 48, 51, 53, 56, 59, 62, 65, 68 },
            new[] { 1, 1, 2, 4, 4, 4, 5, 6, 8, 8, 11, 11, 16, 16, 18, 16, 19, 21, 25, 25, 25, 34, 30, 32, 35, 37, 40, 42, 45, 48, 51, 54, 57, 60, 63, 66, 70, 74, 77, 81 }
        };
        private struct Mark { public double X, Y, Unit; public int Hits; }

        /// <summary>gray: Helligkeit je Bildpunkt, zeilenweise. Liefert jeden gefundenen Text einmal.</summary>
        public static List<string> All(byte[] gray, int w, int h)
        {
            var found = new List<string>();
            foreach (bool light in new[] { false, true })
            {
                foreach (bool local in new[] { false, true })
                {
                    bool[] dark = local ? Local(gray, w, h, light) : Global(gray, light);
                    foreach (string text in Read(dark, w, h)) if (!found.Contains(text)) found.Add(text);
                    if (found.Count > 0) return found;
                }
            }
            return found;
        }

        private static bool[] Global(byte[] gray, bool light)
        {
            var count = new long[256]; foreach (byte b in gray) count[b]++;
            double sum = 0, all = gray.Length, left = 0, sumLeft = 0, best = -1; int cut = 127;
            for (int i = 0; i < 256; i++) sum += i * (double)count[i];
            for (int i = 0; i < 256; i++)
            {
                left += count[i]; if (left == 0 || left == all) continue;
                sumLeft += i * (double)count[i];
                double d = sumLeft / left - (sum - sumLeft) / (all - left), v = left * (all - left) * d * d;
                if (v > best) { best = v; cut = i; }
            }
            return gray.Select(b => b <= cut != light).ToArray();
        }

        /// <summary>Schwelle aus der Umgebung, wenn das Umfeld viel heller oder dunkler ist als der Code.</summary>
        private static bool[] Local(byte[] gray, int w, int h, bool light)
        {
            var sum = new long[(w + 1) * (h + 1)];
            for (int y = 0; y < h; y++) { long row = 0; for (int x = 0; x < w; x++) { row += gray[y * w + x]; sum[(y + 1) * (w + 1) + x + 1] = sum[y * (w + 1) + x + 1] + row; } }
            int r = Math.Max(8, Math.Min(w, h) / 12);
            var dark = new bool[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int x0 = Math.Max(0, x - r), x1 = Math.Min(w, x + r + 1), y0 = Math.Max(0, y - r), y1 = Math.Min(h, y + r + 1);
                    double mean = (sum[y1 * (w + 1) + x1] - sum[y0 * (w + 1) + x1] - sum[y1 * (w + 1) + x0] + sum[y0 * (w + 1) + x0]) / (double)((x1 - x0) * (y1 - y0));
                    dark[y * w + x] = gray[y * w + x] < mean - 4 != light;
                }
            return dark;
        }

        private static IEnumerable<string> Read(bool[] dark, int w, int h)
        {
            List<Mark> marks = Marks(dark, w, h).OrderByDescending(m => m.Hits).Take(24).ToList();
            for (int a = 0; a < marks.Count; a++)
                for (int b = 0; b < marks.Count; b++)
                    for (int c = b + 1; c < marks.Count; c++)
                    {
                        if (b == a || c == a) continue;
                        Mark p = marks[a], q = marks[b], r = marks[c]; // p soll die Ecke oben links sein
                        double unit = (p.Unit + q.Unit + r.Unit) / 3;
                        if (new[] { p, q, r }.Any(m => m.Unit > unit * 1.5 || m.Unit < unit * 0.6)) continue;
                        double ux = q.X - p.X, uy = q.Y - p.Y, vx = r.X - p.X, vy = r.Y - p.Y, u = Math.Sqrt(ux * ux + uy * uy), v = Math.Sqrt(vx * vx + vy * vy);
                        if (u < unit * 11 || v < unit * 11 || u > v * 1.25 || v > u * 1.25 || Math.Abs(ux * vx + uy * vy) > 0.2 * u * v) continue;
                        if (ux * vy - uy * vx < 0) { (ux, uy, vx, vy) = (vx, vy, ux, uy); } // u zeigt nach rechts, v nach unten
                        int guess = (int)Math.Round(((u + v) / 2 / unit + 7 - 17) / 4);
                        foreach (int version in new[] { guess, guess - 1, guess + 1, guess - 2, guess + 2 }.Where(n => n >= 1 && n <= 40))
                        {
                            int size = version * 4 + 17; double span = size - 7;
                            bool At(int x, int y)
                            {
                                double fx = (x - 3) / span, fy = (y - 3) / span;
                                int px = (int)Math.Floor(p.X + ux * fx + vx * fy + 0.5), py = (int)Math.Floor(p.Y + uy * fx + vy * fy + 0.5);
                                return px >= 0 && py >= 0 && px < w && py < h && dark[py * w + px];
                            }
                            int ok = 0; for (int i = 8; i < size - 8; i++) { if (At(i, 6) == (i % 2 == 0)) ok++; if (At(6, i) == (i % 2 == 0)) ok++; }
                            if (ok < (size - 16) * 2 * 0.86) continue; // Taktstreifen passen nicht: falsche Größe
                            string text = null;
                            try { text = Decode(At, version); } catch (Exception ex) when (ex is IndexOutOfRangeException || ex is ArgumentException) { }
                            if (!string.IsNullOrEmpty(text)) { yield return text; break; }
                        }
                    }
        }

        /// <summary>Sucht das Muster 1:1:3:1:1 waagerecht und prüft es senkrecht nach.</summary>
        private static List<Mark> Marks(bool[] dark, int w, int h)
        {
            var found = new List<Mark>();
            var run = new int[5];
            for (int y = 0; y < h; y++)
            {
                Array.Clear(run); bool last = false; int x = 0;
                for (; x <= w; x++)
                {
                    bool on = x < w && dark[y * w + x];
                    if (x < w && on == last) { run[4]++; continue; }
                    if (last && Fits(run))
                    {
                        double unit = run.Sum() / 7.0, cx = x - run[4] - run[3] - run[2] / 2.0 - 0.5;
                        if (Cross(dark, w, h, (int)Math.Round(cx), y, 0, 1, unit) is double cy && Cross(dark, w, h, (int)Math.Round(cx), (int)Math.Round(cy), 1, 0, unit) is double exact)
                        {
                            int same = found.FindIndex(m => Math.Abs(m.X - exact) < unit * 2 && Math.Abs(m.Y - cy) < unit * 2);
                            if (same < 0) found.Add(new Mark { X = exact, Y = cy, Unit = unit, Hits = 1 });
                            else { Mark m = found[same]; int n = m.Hits; m.X = (m.X * n + exact) / (n + 1); m.Y = (m.Y * n + cy) / (n + 1); m.Unit = (m.Unit * n + unit) / (n + 1); m.Hits++; found[same] = m; }
                        }
                    }
                    Array.Copy(run, 1, run, 0, 4); run[4] = 1; last = on;
                }
            }
            return found;
        }

        private static bool Fits(int[] run)
        {
            if (run.Any(r => r == 0)) return false;
            double unit = run.Sum() / 7.0, slack = unit * 0.55 + 0.35;
            return run.Sum() >= 7 && Math.Abs(run[0] - unit) < slack && Math.Abs(run[1] - unit) < slack && Math.Abs(run[2] - unit * 3) < slack * 2.2 && Math.Abs(run[3] - unit) < slack && Math.Abs(run[4] - unit) < slack;
        }

        /// <summary>Vom Punkt aus in beide Richtungen; liefert die genaue Mitte in dieser Richtung.</summary>
        private static double? Cross(bool[] dark, int w, int h, int x, int y, int dx, int dy, double unit)
        {
            bool On(int k) { int px = x + dx * k, py = y + dy * k; return px >= 0 && py >= 0 && px < w && py < h && dark[py * w + px]; }
            bool Inside(int k) { int px = x + dx * k, py = y + dy * k; return px >= 0 && py >= 0 && px < w && py < h; }
            if (!On(0)) return null;
            var run = new int[5]; int limit = (int)(unit * 6) + 3;
            int i = 0; while (On(i) && i < limit) { run[2]++; i++; }
            while (Inside(i) && !On(i) && run[3] <= limit) { run[3]++; i++; }
            while (On(i) && run[4] <= limit) { run[4]++; i++; }
            int right = i - run[4] - run[3];
            i = -1; while (On(i) && -i < limit) { run[2]++; i--; }
            int left = i + 1;
            while (Inside(i) && !On(i) && run[1] <= limit) { run[1]++; i--; }
            while (On(i) && run[0] <= limit) { run[0]++; i--; }
            if (!Fits(run) || Math.Abs(run.Sum() / 7.0 - unit) > unit * 0.6 + 0.4) return null;
            return (dx != 0 ? x : y) + (left + right - 1) / 2.0;
        }

        // ------------------------------------------------------------------ Inhalt

        private static string Decode(Func<int, int, bool> at, int version)
        {
            int size = version * 4 + 17, one = 0, two = 0;
            for (int i = 0; i <= 5; i++) one |= (at(8, i) ? 1 : 0) << i;
            one |= (at(8, 7) ? 1 : 0) << 6 | (at(8, 8) ? 1 : 0) << 7 | (at(7, 8) ? 1 : 0) << 8;
            for (int i = 9; i < 15; i++) one |= (at(14 - i, 8) ? 1 : 0) << i;
            for (int i = 0; i < 8; i++) two |= (at(size - 1 - i, 8) ? 1 : 0) << i;
            for (int i = 8; i < 15; i++) two |= (at(8, size - 15 + i) ? 1 : 0) << i;
            int best = 99, format = 0;
            for (int f = 0; f < 32; f++)
            {
                int rest = f; for (int i = 0; i < 10; i++) rest = rest << 1 ^ (rest >> 9) * 0x537;
                int bits = (f << 10 | rest) ^ 0x5412, d = Math.Min(System.Numerics.BitOperations.PopCount((uint)(bits ^ one)), System.Numerics.BitOperations.PopCount((uint)(bits ^ two)));
                if (d < best) { best = d; format = f; }
            }
            if (best > 3) return null;
            int level = new[] { 1, 0, 3, 2 }[format >> 3], mask = format & 7; // 01 = L, 00 = M, 11 = Q, 10 = H
            bool[,] taken = Fixed(version, size);
            int raw = Raw(version); var words = new byte[raw]; int n = 0;
            for (int right = size - 1; right >= 1; right -= 2)
            {
                if (right == 6) right = 5;
                for (int v = 0; v < size; v++)
                    for (int j = 0; j < 2; j++)
                    {
                        int x = right - j, y = (right + 1 & 2) == 0 ? size - 1 - v : v;
                        if (taken[x, y] || n >= raw * 8) continue;
                        if (at(x, y) ^ Flip(mask, x, y)) words[n >> 3] |= (byte)(128 >> (n & 7));
                        n++;
                    }
            }
            int count = Blocks[level][version - 1], ecc = Ecc[level][version - 1], small = count - raw % count, length = raw / count;
            var blocks = new byte[count][]; for (int i = 0; i < count; i++) blocks[i] = new byte[length + (i < small ? 0 : 1)];
            int k = 0;
            for (int i = 0; i <= length - ecc; i++) for (int b = 0; b < count; b++) if (i < blocks[b].Length - ecc) blocks[b][i] = words[k++];
            for (int i = 0; i < ecc; i++) for (int b = 0; b < count; b++) blocks[b][blocks[b].Length - ecc + i] = words[k++];
            var data = new List<byte>();
            foreach (byte[] b in blocks) { if (!Correct(b, ecc)) return null; data.AddRange(b.Take(b.Length - ecc)); }
            return Text(data.ToArray(), version);
        }

        private static int Raw(int v)
        {
            int n = (16 * v + 128) * v + 64;
            if (v >= 2) { int a = v / 7 + 2; n -= (25 * a - 10) * a - 55; if (v >= 7) n -= 36; }
            return n / 8;
        }

        private static bool Flip(int mask, int x, int y)
        {
            switch (mask)
            {
                case 0: return (x + y) % 2 == 0;
                case 1: return y % 2 == 0;
                case 2: return x % 3 == 0;
                case 3: return (x + y) % 3 == 0;
                case 4: return (x / 3 + y / 2) % 2 == 0;
                case 5: return x * y % 2 + x * y % 3 == 0;
                case 6: return (x * y % 2 + x * y % 3) % 2 == 0;
                default: return ((x + y) % 2 + x * y % 3) % 2 == 0;
            }
        }

        private static bool[,] Fixed(int version, int size)
        {
            var t = new bool[size, size];
            void Box(int x0, int y0, int w, int h) { for (int x = x0; x < x0 + w; x++) for (int y = y0; y < y0 + h; y++) t[x, y] = true; }
            Box(0, 0, 9, 9); Box(size - 8, 0, 8, 9); Box(0, size - 8, 9, 8); Box(0, 6, size, 1); Box(6, 0, 1, size);
            if (version >= 7) { Box(size - 11, 0, 3, 6); Box(0, size - 11, 6, 3); }
            if (version == 1) return t;
            int n = version / 7 + 2, step = version == 32 ? 26 : (version * 4 + n * 2 + 1) / (n * 2 - 2) * 2;
            var at = new int[n]; at[0] = 6;
            for (int i = n - 1, p = size - 7; i >= 1; i--, p -= step) at[i] = p;
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (!(i == 0 && j == 0 || i == 0 && j == n - 1 || i == n - 1 && j == 0)) Box(at[i] - 2, at[j] - 2, 5, 5);
            return t;
        }

        private static readonly int[] Exp = new int[512], Log = new int[256];
        static QrRead() { for (int i = 0, x = 1; i < 255; i++) { Exp[i] = Exp[i + 255] = x; Log[x] = i; x <<= 1; if (x > 255) x ^= 0x11D; } }
        private static int Mul(int a, int b) { return a == 0 || b == 0 ? 0 : Exp[Log[a] + Log[b]]; }
        private static int Inv(int a) { return Exp[255 - Log[a]]; }

        /// <summary>Fehlerkorrektur nach Reed und Solomon (Berlekamp-Massey, Forney); false = zu viel beschädigt.</summary>
        private static bool Correct(byte[] block, int ecc)
        {
            int n = block.Length;
            int[] Syndromes() { var s = new int[ecc]; for (int i = 0; i < ecc; i++) foreach (byte b in block) s[i] = Mul(s[i], Exp[i]) ^ b; return s; }
            int[] syn = Syndromes();
            if (syn.All(s => s == 0)) return true;
            var sigma = new int[ecc + 1]; var old = new int[ecc + 1]; sigma[0] = old[0] = 1;
            int errors = 0, shift = 1, last = 1;
            for (int i = 0; i < ecc; i++)
            {
                int d = syn[i]; for (int j = 1; j <= errors; j++) d ^= Mul(sigma[j], syn[i - j]);
                if (d == 0) { shift++; continue; }
                var before = (int[])sigma.Clone(); int f = Mul(d, Inv(last));
                for (int j = 0; j + shift <= ecc; j++) sigma[j + shift] ^= Mul(f, old[j]);
                if (2 * errors <= i) { errors = i + 1 - errors; old = before; last = d; shift = 1; } else shift++;
            }
            if (errors * 2 > ecc) return false;
            var omega = new int[ecc]; for (int i = 0; i < ecc; i++) for (int j = 0; j <= i && j <= errors; j++) omega[i] ^= Mul(sigma[j], syn[i - j]);
            int roots = 0;
            for (int p = 0; p < n; p++)
            {
                int back = (255 - p % 255) % 255, v = 0; // Kehrwert der Stelle
                for (int j = 0; j <= errors; j++) v ^= Mul(sigma[j], Exp[back * j % 255]);
                if (v != 0) continue;
                roots++;
                int top = 0, bottom = 0;
                for (int j = 0; j < ecc; j++) top ^= Mul(omega[j], Exp[back * j % 255]);
                for (int j = 1; j <= errors; j += 2) bottom ^= Mul(sigma[j], Exp[back * (j - 1) % 255]);
                if (bottom == 0) return false;
                block[n - 1 - p] ^= (byte)Mul(Mul(top, Inv(bottom)), Exp[p % 255]); // erste Nullstelle ist 1, daher der Faktor X
            }
            return roots == errors && Syndromes().All(s => s == 0);
        }

        private const string Signs = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:";

        private static string Text(byte[] data, int version)
        {
            int at = 0, total = data.Length * 8, group = version < 10 ? 0 : version < 27 ? 1 : 2; bool utf = false;
            int Bits(int n) { int v = 0; for (int i = 0; i < n; i++, at++) v = v << 1 | (at < total ? data[at >> 3] >> (7 - (at & 7)) & 1 : 0); return v; }
            var bytes = new List<byte>(); var text = new StringBuilder();
            void Flush()
            {
                if (bytes.Count == 0) return;
                byte[] b = bytes.ToArray(); bytes.Clear();
                try { text.Append(new UTF8Encoding(false, true).GetString(b)); }
                catch (ArgumentException) when (!utf) { text.Append(Encoding.Latin1.GetString(b)); }
            }
            while (total - at >= 4)
            {
                int mode = Bits(4);
                if (mode == 0) break;
                if (mode == 4) { int n = Bits(group == 0 ? 8 : 16); if (n * 8 > total - at) return null; for (int i = 0; i < n; i++) bytes.Add((byte)Bits(8)); continue; }
                if (mode == 7) { int e = Bits(8); if ((e & 0xC0) == 0x80) e = (e & 0x3F) << 8 | Bits(8); else if ((e & 0xE0) == 0xC0) e = (e & 0x1F) << 16 | Bits(16); utf = e == 26; continue; }
                if (mode == 3) { Bits(16); continue; } // Teil einer Reihe
                if (mode == 5) continue;
                if (mode == 9) { Bits(8); continue; }
                Flush();
                if (mode == 1)
                {
                    int n = Bits(new[] { 10, 12, 14 }[group]); if (n * 3 > total - at) return null;
                    for (; n >= 3; n -= 3) text.Append(Bits(10).ToString("000"));
                    if (n == 2) text.Append(Bits(7).ToString("00")); else if (n == 1) text.Append(Bits(4));
                }
                else if (mode == 2)
                {
                    int n = Bits(new[] { 9, 11, 13 }[group]); if (n * 5 > total - at) return null;
                    for (; n >= 2; n -= 2) { int v = Bits(11); if (v >= 2025) return null; text.Append(Signs[v / 45]).Append(Signs[v % 45]); }
                    if (n == 1) { int v = Bits(6); if (v >= 45) return null; text.Append(Signs[v]); }
                }
                else return null; // Kanji und Unbekanntes
            }
            Flush();
            return text.ToString();
        }
    }
}
