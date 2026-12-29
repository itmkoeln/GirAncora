using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;

namespace GirAncora
{
    /// <summary>Eigener Erzeuger für QR-Codes nach ISO/IEC 18004: Bytes (UTF-8), Fehlerkorrektur M, Version 1 bis 40.</summary>
    internal sealed class QrCode
    {
        private static readonly int[] Ecc = { 10, 16, 26, 18, 24, 16, 18, 22, 22, 26, 30, 22, 22, 24, 24, 28, 28, 26, 26, 26, 26, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28 };
        private static readonly int[] Blocks = { 1, 1, 1, 2, 2, 4, 4, 4, 5, 5, 5, 8, 9, 9, 10, 10, 11, 13, 14, 16, 17, 17, 18, 20, 21, 23, 25, 26, 28, 29, 31, 33, 35, 37, 38, 40, 43, 45, 47, 49 };
        public readonly int Size;
        private readonly int _version;
        private readonly bool[,] _dark, _fixed;

        public bool this[int x, int y] => _dark[x, y];

        /// <summary>null, wenn der Text zu lang ist.</summary>
        public static QrCode Of(string text)
        {
            byte[] data = Encoding.UTF8.GetBytes(text);
            for (int v = 1; v <= 40; v++)
                if (4 + (v < 10 ? 8 : 16) + data.Length * 8 <= Capacity(v) * 8) return new QrCode(v, data);
            return null;
        }

        private static int Raw(int v)
        {
            int n = (16 * v + 128) * v + 64;
            if (v >= 2) { int a = v / 7 + 2; n -= (25 * a - 10) * a - 55; if (v >= 7) n -= 36; }
            return n / 8;
        }
        private static int Capacity(int v) { return Raw(v) - Ecc[v - 1] * Blocks[v - 1]; }

        private QrCode(int version, byte[] data)
        {
            _version = version; Size = version * 4 + 17;
            _dark = new bool[Size, Size]; _fixed = new bool[Size, Size];
            Patterns();
            Place(Protect(Encode(data)));
            int best = 0; long least = long.MaxValue;
            for (int m = 0; m < 8; m++) { Mask(m); Format(m); long p = Penalty(); if (p < least) { least = p; best = m; } Mask(m); }
            Mask(best); Format(best);
        }

        private byte[] Encode(byte[] data)
        {
            var bits = new List<bool>();
            void Add(int value, int count) { for (int i = count - 1; i >= 0; i--) bits.Add((value >> i & 1) != 0); }
            Add(4, 4); Add(data.Length, _version < 10 ? 8 : 16);
            foreach (byte b in data) Add(b, 8);
            int room = Capacity(_version) * 8;
            Add(0, Math.Min(4, room - bits.Count));
            Add(0, (8 - bits.Count % 8) % 8);
            for (int pad = 0xEC; bits.Count < room; pad ^= 0xEC ^ 0x11) Add(pad, 8);
            var result = new byte[bits.Count / 8];
            for (int i = 0; i < bits.Count; i++) if (bits[i]) result[i >> 3] |= (byte)(128 >> (i & 7));
            return result;
        }

        private static byte Times(int x, int y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--) { z = z << 1 ^ (z >> 7) * 0x11D; z ^= (y >> i & 1) * x; }
            return (byte)z;
        }

        /// <summary>Fehlerkorrektur nach Reed und Solomon; Blöcke verschränkt.</summary>
        private byte[] Protect(byte[] data)
        {
            int count = Blocks[_version - 1], ecc = Ecc[_version - 1], raw = Raw(_version), small = count - raw % count, length = raw / count;
            var divisor = new byte[ecc]; divisor[ecc - 1] = 1;
            for (int i = 0, root = 1; i < ecc; i++, root = Times(root, 2))
                for (int j = 0; j < ecc; j++) { divisor[j] = Times(divisor[j], root); if (j + 1 < ecc) divisor[j] ^= divisor[j + 1]; }
            var blocks = new List<(byte[] Data, byte[] Ecc)>();
            for (int i = 0, at = 0; i < count; i++)
            {
                byte[] part = data.AsSpan(at, length - ecc + (i < small ? 0 : 1)).ToArray();
                at += part.Length;
                var rest = new byte[ecc];
                foreach (byte b in part)
                {
                    int factor = b ^ rest[0];
                    Array.Copy(rest, 1, rest, 0, ecc - 1); rest[ecc - 1] = 0;
                    for (int j = 0; j < ecc; j++) rest[j] ^= Times(divisor[j], factor);
                }
                blocks.Add((part, rest));
            }
            var result = new List<byte>(raw);
            for (int i = 0; i <= length - ecc; i++) foreach (var b in blocks) if (i < b.Data.Length) result.Add(b.Data[i]);
            for (int i = 0; i < ecc; i++) foreach (var b in blocks) result.Add(b.Ecc[i]);
            return result.ToArray();
        }

        private void Set(int x, int y, bool dark) { _dark[x, y] = dark; _fixed[x, y] = true; }

        private void Patterns()
        {
            for (int i = 0; i < Size; i++) { Set(6, i, i % 2 == 0); Set(i, 6, i % 2 == 0); }
            foreach ((int cx, int cy) in new[] { (3, 3), (Size - 4, 3), (3, Size - 4) })
                for (int dy = -4; dy <= 4; dy++)
                    for (int dx = -4; dx <= 4; dx++)
                    {
                        int d = Math.Max(Math.Abs(dx), Math.Abs(dy)), x = cx + dx, y = cy + dy;
                        if (x >= 0 && x < Size && y >= 0 && y < Size) Set(x, y, d != 2 && d != 4);
                    }
            if (_version > 1)
            {
                int n = _version / 7 + 2, step = _version == 32 ? 26 : (_version * 4 + n * 2 + 1) / (n * 2 - 2) * 2;
                var at = new int[n]; at[0] = 6;
                for (int i = n - 1, p = Size - 7; i >= 1; i--, p -= step) at[i] = p;
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++)
                        if (!(i == 0 && j == 0 || i == 0 && j == n - 1 || i == n - 1 && j == 0))
                            for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) Set(at[i] + dx, at[j] + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
            }
            Format(0); // hält die Plätze frei
            if (_version < 7) return;
            int rest = _version;
            for (int i = 0; i < 12; i++) rest = rest << 1 ^ (rest >> 11) * 0x1F25;
            int bits = _version << 12 | rest;
            for (int i = 0; i < 18; i++) { bool on = (bits >> i & 1) != 0; int a = Size - 11 + i % 3, b = i / 3; Set(a, b, on); Set(b, a, on); }
        }

        private void Format(int mask)
        {
            int rest = mask; // Stufe M = 00
            for (int i = 0; i < 10; i++) rest = rest << 1 ^ (rest >> 9) * 0x537;
            int bits = (mask << 10 | rest) ^ 0x5412;
            bool Bit(int i) { return (bits >> i & 1) != 0; }
            for (int i = 0; i <= 5; i++) Set(8, i, Bit(i));
            Set(8, 7, Bit(6)); Set(8, 8, Bit(7)); Set(7, 8, Bit(8));
            for (int i = 9; i < 15; i++) Set(14 - i, 8, Bit(i));
            for (int i = 0; i < 8; i++) Set(Size - 1 - i, 8, Bit(i));
            for (int i = 8; i < 15; i++) Set(8, Size - 15 + i, Bit(i));
            Set(8, Size - 8, true);
        }

        private void Place(byte[] data)
        {
            int i = 0;
            for (int right = Size - 1; right >= 1; right -= 2)
            {
                if (right == 6) right = 5;
                for (int v = 0; v < Size; v++)
                    for (int j = 0; j < 2; j++)
                    {
                        int x = right - j, y = (right + 1 & 2) == 0 ? Size - 1 - v : v;
                        if (_fixed[x, y] || i >= data.Length * 8) continue;
                        _dark[x, y] = (data[i >> 3] >> 7 - (i & 7) & 1) != 0; i++;
                    }
            }
        }

        private void Mask(int mask)
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    if (_fixed[x, y]) continue;
                    bool flip = mask switch
                    {
                        0 => (x + y) % 2 == 0, 1 => y % 2 == 0, 2 => x % 3 == 0, 3 => (x + y) % 3 == 0,
                        4 => (x / 3 + y / 2) % 2 == 0, 5 => x * y % 2 + x * y % 3 == 0, 6 => (x * y % 2 + x * y % 3) % 2 == 0, _ => ((x + y) % 2 + x * y % 3) % 2 == 0
                    };
                    _dark[x, y] ^= flip;
                }
        }

        private long Penalty()
        {
            long total = 0; int dark = 0;
            for (int turn = 0; turn < 2; turn++)
                for (int a = 0; a < Size; a++)
                {
                    int run = 0, history = 0; bool last = false;
                    for (int b = 0; b < Size; b++)
                    {
                        bool on = turn == 0 ? _dark[b, a] : _dark[a, b];
                        if (turn == 0 && on) dark++;
                        if (b > 0 && on == last) run++; else run = 1;
                        last = on;
                        if (run == 5) total += 3; else if (run > 5) total++;
                        history = (history << 1 | (on ? 1 : 0)) & 0x7FF;
                        if (b >= 10 && (history == 0x5D0 || history == 0x05D)) total += 40;
                    }
                }
            for (int y = 0; y + 1 < Size; y++) for (int x = 0; x + 1 < Size; x++) if (_dark[x, y] == _dark[x + 1, y] && _dark[x, y] == _dark[x, y + 1] && _dark[x, y] == _dark[x + 1, y + 1]) total += 3;
            return total + Math.Abs(dark * 20 - Size * Size * 10) / (Size * Size) * 10;
        }

        /// <summary>Bild mit dem vorgeschriebenen hellen Rand von vier Feldern.</summary>
        public Bitmap Draw(int pixel)
        {
            int side = (Size + 8) * pixel;
            var picture = new Bitmap(side, side);
            using (Graphics g = Graphics.FromImage(picture))
            {
                g.Clear(Color.White);
                for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++) if (_dark[x, y]) g.FillRectangle(Brushes.Black, (x + 4) * pixel, (y + 4) * pixel, pixel, pixel);
            }
            return picture;
        }
    }
}
