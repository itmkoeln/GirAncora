using System;
using System.Collections.Generic;

namespace GirAncora
{
    /// <summary>Setzt Bilder eines Fensters, das Stück für Stück weitergeblättert wird, zu einem langen zusammen. Kopf- und Fußzeilen, die stehen bleiben, erscheinen nur einmal.</summary>
    internal sealed class LongShot
    {
        private readonly int _w, _h, _from, _to;
        private readonly List<int[]> _rows = new List<int[]>();
        private int[] _last;
        private ulong[] _marks;
        private int _foot;

        public int Width => _w;
        public int Height => _rows.Count + _foot;

        public LongShot(int[] first, int w, int h)
        {
            _w = w; _h = h; _last = first;
            _from = w / 20; _to = w - Math.Max(w / 12, Math.Min(26, w / 4)); // rechts liegt die Bildlaufleiste, die wandert
            _marks = Marks(first);
            for (int y = 0; y < h; y++) _rows.Add(Row(first, y));
        }

        private int[] Row(int[] frame, int y) { var r = new int[_w]; Array.Copy(frame, y * _w, r, 0, _w); return r; }

        private ulong[] Marks(int[] frame)
        {
            var marks = new ulong[_h];
            for (int y = 0; y < _h; y++)
            {
                ulong m = 14695981039346656037; bool plain = true; int one = frame[y * _w + _from] & 0xFFFFFF;
                for (int x = _from; x < _to; x++) { int c = frame[y * _w + x] & 0xFFFFFF; if (c != one) plain = false; m = (m ^ (uint)c) * 1099511628211; }
                marks[y] = plain ? 0 : m | 1; // einfarbige Zeilen sagen nichts über die Lage
            }
            return marks;
        }

        /// <summary>false: Es hat sich nichts mehr bewegt oder die Bilder passen nicht zusammen, dann ist Schluss.</summary>
        public bool Add(int[] frame)
        {
            ulong[] now = Marks(frame);
            bool Same(int y) { for (int x = _from; x < _to; x++) if (((frame[y * _w + x] ^ _last[y * _w + x]) & 0xFFFFFF) != 0) return false; return true; }
            int top = 0, foot = 0;
            while (top < _h && Same(top)) top++;
            if (top >= _h) return false;
            while (foot < _h - top && Same(_h - 1 - foot)) foot++;
            int best = 0; double score = 0;
            for (int d = 1; d < _h - top - foot - 12; d++)
            {
                int hits = 0, all = 0;
                for (int y = top; y < _h - foot - d; y++) { if (now[y] == 0 && _marks[y + d] == 0) continue; all++; if (now[y] == _marks[y + d]) hits++; }
                if (hits < 6) continue;
                double s = hits / (double)all;
                if (s > score + 1e-9) { score = s; best = d; }
            }
            if (best == 0 || score < 0.82) return false;
            // Alles bis zur Fußzeile gilt; die Fußzeile kann von Bild zu Bild verschieden hoch erscheinen, wenn darüber eine leere Zeile steht.
            int cut = _h - foot, had = _h - _foot;
            if (cut < had) _rows.RemoveRange(_rows.Count - (had - cut), had - cut);
            else for (int y = had; y < cut; y++) _rows.Add(Row(_last, y));
            for (int y = cut - best; y < cut; y++) _rows.Add(Row(frame, y));
            _foot = foot; _last = frame; _marks = now;
            return true;
        }

        public int[] Result()
        {
            var all = new int[_w * Height];
            for (int y = 0; y < _rows.Count; y++) Array.Copy(_rows[y], 0, all, y * _w, _w);
            Array.Copy(_last, (_h - _foot) * _w, all, _rows.Count * _w, _foot * _w);
            for (int i = 0; i < all.Length; i++) all[i] |= unchecked((int)0xFF000000);
            return all;
        }
    }
}
