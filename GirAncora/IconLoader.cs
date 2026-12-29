using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace GirAncora
{
    /// <summary>Ein geladenes Symbol in Originalauflösung samt passend verkleinerter Fassung.</summary>
    internal sealed class IconImage
    {
        private Bitmap _scaled;
        /// <summary>Bestes gefundenes Bild (meist 256 x 256), null solange oder falls nichts geladen ist.</summary>
        public Bitmap Source { get; private set; }

        private readonly System.Collections.Generic.List<Color> _sample = new System.Collections.Generic.List<Color>();
        private readonly System.Collections.Generic.Dictionary<Color, bool> _plateNeeded = new System.Collections.Generic.Dictionary<Color, bool>();

        public void SetSource(Bitmap bmp)
        {
            Source = bmp;
            _scaled?.Dispose(); _scaled = null;
            _pixels?.Dispose(); _pixels = null;
            _zoomed?.Dispose(); _zoomed = null;
            _plateNeeded.Clear();
            _sample.Clear();
            for (int y = 0; y < 24; y++)
                for (int x = 0; x < 24; x++)
                {
                    Color c = bmp.GetPixel((2 * x + 1) * bmp.Width / 48, (2 * y + 1) * bmp.Height / 48);
                    if (c.A > 128) _sample.Add(Color.FromArgb(c.R, c.G, c.B));
                }
            GlowColor = FindGlow();
        }

        /// <summary>
        /// Prüft, ob das Symbol auf dieser Fläche untergeht (z. B. schwarzes Logo im Dunkelmodus):
        /// wahr, wenn sich weniger als ein Viertel seiner Fläche vom Hintergrund abhebt.
        /// Bringt es eine eigene Kachel mit (gefüllt, kein bloßes Logo), genügt ein sichtbares Motiv darauf; ein heller Kasten darum sähe aus wie ein Rahmen.
        /// </summary>
        public bool NeedsPlate(Color back)
        {
            if (_plateNeeded.TryGetValue(back, out bool needed)) return needed;
            if (_plateNeeded.Count > 64) _plateNeeded.Clear();
            return _plateNeeded[back] = _sample.Count > 0 && VisibleShare(back) < (_sample.Count > 24 * 24 * 0.6 ? 0.05 : 0.25);
        }

        /// <summary>Füllt seine Fläche fast ganz aus, bringt also eine eigene Kachel mit.</summary>
        public bool Fills => _sample.Count > 24 * 24 * 0.86;

        /// <summary>Kräftigste Farbe des Symbols für das Leuchten; null bei grauen Symbolen.</summary>
        public Color? GlowColor { get; private set; }

        private Color? FindGlow()
        {
            double r = 0, g = 0, b = 0, sum = 0;
            foreach (Color c in _sample)
            {
                double w = (Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B))) / 255.0;
                w *= w;
                r += c.R * w; g += c.G * w; b += c.B * w; sum += w;
            }
            return _sample.Count == 0 || sum / _sample.Count < 0.03 ? (Color?)null : Color.FromArgb((int)(r / sum), (int)(g / sum), (int)(b / sum));
        }

        private static bool Different(Color a, Color b)
        {
            int r = a.R - b.R, g = a.G - b.G, l = a.B - b.B;
            return r * r + g * g + l * l >= 95 * 95;
        }

        /// <summary>Anteil der Symbolfläche, der sich von dieser Farbe abhebt.</summary>
        public double VisibleShare(Color back)
        {
            if (_sample.Count == 0) return 1;
            int visible = 0;
            // Auch ein kräftiger Farbunterschied zählt: Ein gelber Ordner ist auf hellem Grund gut zu sehen.
            foreach (Color c in _sample) if (Contrast.Ratio(c, back) >= 1.8 || Different(c, back)) visible++;
            return (double)visible / _sample.Count;
        }

        /// <summary>Hochwertig auf genau diese Pixelgröße verkleinert; wird 1:1 gezeichnet und bleibt dadurch scharf.</summary>
        public Bitmap Scaled(int size)
        {
            if (Source == null) return null;
            if (_scaled != null && _scaled.Width == size) return _scaled;
            _scaled?.Dispose();
            _scaled = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(_scaled))
                Draw(g, Source, new RectangleF(0, 0, size, size));
            return _scaled;
        }

        private Bitmap _pixels;
        /// <summary>Grob gerastert für das Symbolpaket „Pixel“.</summary>
        public Bitmap Pixels => _pixels ??= IconPacks.Pixelate(Source);

        private Bitmap _zoomed;
        /// <summary>Wie Scaled, für die vergrößerte Fassung unter dem Mauszeiger.</summary>
        public Bitmap Zoomed(int size)
        {
            if (_zoomed != null && _zoomed.Width == size) return _zoomed;
            _zoomed?.Dispose();
            _zoomed = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(_zoomed)) Draw(g, Source, new RectangleF(0, 0, size, size));
            return _zoomed;
        }

        /// <summary>Zeichnet proportional eingepasst in bester Qualität.</summary>
        public static void Draw(Graphics g, Bitmap bmp, RectangleF box)
        {
            float f = Math.Min(box.Width / bmp.Width, box.Height / bmp.Height);
            float w = bmp.Width * f, h = bmp.Height * f;
            GraphicsState state = g.Save();
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using (var attr = new ImageAttributes())
            {
                attr.SetWrapMode(WrapMode.TileFlipXY); // verhindert dunkle Ränder
                var points = new[]
                {
                    new PointF(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2),
                    new PointF(box.X + (box.Width + w) / 2, box.Y + (box.Height - h) / 2),
                    new PointF(box.X + (box.Width - w) / 2, box.Y + (box.Height + h) / 2)
                };
                g.DrawImage(bmp, points, new RectangleF(0, 0, bmp.Width, bmp.Height), GraphicsUnit.Pixel, attr);
            }
            g.Restore(state);
        }
    }

    /// <summary>
    /// Lädt Symbole im Hintergrund. Reihenfolge:
    /// 1. eigenes Symbol, 2. größtes Symbol direkt aus den Ressourcen der EXE/ICO-Datei (verlustfrei),
    /// 3. 256-px-Symbol der Windows-Shell (Store-Apps, Dokumente, Ordner, MSC ...).
    /// </summary>
    internal sealed class IconLoader : IDisposable
    {
        private const int BestSize = 256;
        private static readonly object ImageListLock = new object();
        private readonly Dictionary<string, IconImage> _cache = new Dictionary<string, IconImage>(StringComparer.OrdinalIgnoreCase);
        private readonly BlockingCollection<KeyValuePair<string, IconImage>> _queue = new BlockingCollection<KeyValuePair<string, IconImage>>();
        private readonly SynchronizationContext _ui;

        /// <summary>Wird im UI-Thread ausgelöst, sobald ein Symbol fertig ist.</summary>
        public event Action Loaded;

        public IconLoader(SynchronizationContext ui)
        {
            _ui = ui;
            for (int i = 0; i < 2; i++)
            {
                var thread = new Thread(Work) { IsBackground = true, Name = "Symbole " + i };
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
            }
        }

        public void Dispose() { _queue.CompleteAdding(); }

        public IconImage Get(DockItem item)
        {
            string key = !string.IsNullOrWhiteSpace(item.IconPath)
                ? "i|" + Environment.ExpandEnvironmentVariables(item.IconPath)
                : (item.Foreign ? "f|" : "t|") + item.ExpandedTarget;
            if (_cache.TryGetValue(key, out IconImage image)) return image;
            image = new IconImage();
            _cache[key] = image;
            if (key.Length > 2 && !(key[0] != 'i' && item.IsUrl) && !_queue.IsAddingCompleted)
                _queue.Add(new KeyValuePair<string, IconImage>(key, image));
            return image;
        }

        /// <summary>Verwirft alles, damit geänderte Symbole neu gelesen werden.</summary>
        public void Clear() { _cache.Clear(); }

        private void Work()
        {
            foreach (KeyValuePair<string, IconImage> job in _queue.GetConsumingEnumerable())
            {
                Bitmap bmp = null;
                try { bmp = job.Key[0] == 'f' ? LoadForeign(job.Key.Substring(2)) : LoadBest(job.Key.Substring(2), job.Key[0] == 'i'); }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Symbol " + job.Key + ": " + ex.Message); }
                if (bmp == null) continue;
                IconImage target = job.Value;
                _ui.Post(_ => { target.SetSource(bmp); Loaded?.Invoke(); }, null);
            }
        }

        // ------------------------------------------------------------------ Quellen

        /// <summary>Eintrag aus einer fremden Datei: nur, was auf diesem PC liegt. Nichts davon darf einen fremden Server ansprechen.</summary>
        private static Bitmap LoadForeign(string path)
        {
            string ext = SafeExtension(path);
            if (Paths.IsUnc(path) || ext == ".url") return null;
            Bitmap bmp = ext == ".lnk" ? FromShortcut(path, true) : FromFile(path, 0, false);
            return bmp == null ? null : Trim(bmp);
        }

        internal static Bitmap LoadBest(string path, bool isIconPath)
        {
            int index = 0;
            if (isIconPath) SplitIconLocation(path, out path, out index);
            Bitmap bmp = FromFile(path, index, isIconPath);
            return bmp == null ? null : Trim(bmp);
        }

        private static Bitmap FromFile(string path, int index, bool isIconPath)
        {
            switch (SafeExtension(path))
            {
                case ".exe": case ".dll": case ".scr": case ".cpl": case ".icl": case ".mun":
                    return FromResources(path, index) ?? FromMun(path, index) ?? FromShell(path, true);
                case ".ico":
                    return FromIcoFile(path) ?? FromShell(path, true);
                case ".png": case ".jpg": case ".jpeg": case ".bmp": case ".gif": case ".tif": case ".tiff":
                    return isIconPath ? FromImageFile(path) : FromShell(path, false);
                case ".lnk":
                    return FromShortcut(path) ?? FromShell(path, true);
                default:
                    return FromShell(path, true);
            }
        }

        private static string SafeExtension(string path)
        {
            if (path.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)) return "";
            try { return (Path.GetExtension(path) ?? "").ToLowerInvariant(); }
            catch (ArgumentException) { return ""; }
        }

        /// <summary>Zerlegt "datei.dll,3" in Pfad und Index.</summary>
        internal static void SplitIconLocation(string text, out string path, out int index)
        {
            path = text.Trim().Trim('"');
            index = 0;
            int comma = path.LastIndexOf(',');
            if (comma > 0 && int.TryParse(path.Substring(comma + 1).Trim(), out int i))
            {
                index = i;
                path = path.Substring(0, comma).Trim().Trim('"');
            }
        }

        private static Bitmap FromImageFile(string path)
        {
            // Über einen Stream, damit die Datei nicht gesperrt bleibt.
            using (var stream = new MemoryStream(File.ReadAllBytes(path)))
            using (var raw = new Bitmap(stream))
            {
                float f = Math.Min(1f, 512f / Math.Max(raw.Width, raw.Height));
                var bmp = new Bitmap(Math.Max(1, (int)(raw.Width * f)), Math.Max(1, (int)(raw.Height * f)), PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(bmp)) IconImage.Draw(g, raw, new RectangleF(0, 0, bmp.Width, bmp.Height));
                return bmp;
            }
        }

        /// <summary>Verknüpfung auflösen: eingetragenes Symbol, sonst Symbol der Zieldatei.</summary>
        private static Bitmap FromShortcut(string path, bool localOnly = false)
        {
            Type type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null) return null;
            object shell = null, link = null;
            try
            {
                shell = Activator.CreateInstance(type);
                link = ComGet(shell, "CreateShortcut", BindingFlags.InvokeMethod, path);
                string icon = Environment.ExpandEnvironmentVariables((string)ComGet(link, "IconLocation") ?? "");
                string target = Environment.ExpandEnvironmentVariables((string)ComGet(link, "TargetPath") ?? "");
                SplitIconLocation(icon, out string iconFile, out int index);
                foreach (var candidate in new[] { Tuple.Create(iconFile, index), Tuple.Create(target, 0) })
                {
                    if (candidate.Item1.Length == 0 || localOnly && Paths.IsUnc(candidate.Item1) || !File.Exists(candidate.Item1)) continue;
                    string ext = SafeExtension(candidate.Item1);
                    if (ext == ".lnk") continue;
                    // Auch Symboldateien ohne übliche Endung (MSI) enthalten oft normale Ressourcen.
                    Bitmap bmp = ext == ".ico" ? FromIcoFile(candidate.Item1)
                        : FromResources(candidate.Item1, candidate.Item2) ?? FromMun(candidate.Item1, candidate.Item2);
                    if (bmp != null) return bmp;
                }
                return null;
            }
            catch (TargetInvocationException) { return null; }
            catch (COMException) { return null; }
            finally
            {
                if (link != null) Marshal.ReleaseComObject(link);
                if (shell != null) Marshal.ReleaseComObject(shell);
            }
        }

        internal static object ComGet(object target, string member, BindingFlags flags = BindingFlags.GetProperty, params object[] args)
        {
            return target.GetType().InvokeMember(member, flags, null, target, args);
        }

        /// <summary>Neuere Windows-Versionen lagern Symbole der Systemprogramme nach SystemResources\*.mun aus.</summary>
        private static Bitmap FromMun(string path, int index)
        {
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if (!path.StartsWith(windows, StringComparison.OrdinalIgnoreCase)) return null;
            string mun = Path.Combine(windows, "SystemResources", Path.GetFileName(path) + ".mun");
            return File.Exists(mun) ? FromResources(mun, index) : null;
        }

        /// <summary>Liest aus der Symbolgruppe das größte Einzelbild mit der höchsten Farbtiefe.</summary>
        private static Bitmap FromResources(string file, int index)
        {
            var typeGroup = new IntPtr(14);
            var typeIcon = new IntPtr(3);
            IntPtr module = Native.LoadLibraryEx(file, IntPtr.Zero, Native.LOAD_AS_DATAFILE | Native.LOAD_AS_IMAGE_RESOURCE);
            if (module == IntPtr.Zero) return null;
            try
            {
                byte[] group = null;
                if (index < 0) group = ReadResource(module, new IntPtr(-index), typeGroup);
                if (group == null)
                {
                    int wanted = Math.Max(0, index), i = 0;
                    Native.EnumResourceNames(module, typeGroup, (m, t, name, p) =>
                    {
                        if (i++ == wanted || group == null) group = ReadResource(m, name, t) ?? group;
                        return i <= wanted;
                    }, IntPtr.Zero);
                }
                if (group == null || group.Length < 6) return null;

                int count = BitConverter.ToUInt16(group, 4), bestScore = -1, bestId = 0, bestSize = 0;
                for (int e = 0; e < count && 6 + e * 14 + 14 <= group.Length; e++)
                {
                    int o = 6 + e * 14;
                    int size = group[o] == 0 ? 256 : group[o];
                    int score = size * 100 + BitConverter.ToUInt16(group, o + 6);
                    if (score <= bestScore) continue;
                    bestScore = score; bestSize = size; bestId = BitConverter.ToUInt16(group, o + 12);
                }
                byte[] data = bestScore < 0 ? null : ReadResource(module, new IntPtr(bestId), typeIcon);
                return data == null ? null : DecodeIcon(data, bestSize);
            }
            finally { Native.FreeLibrary(module); }
        }

        private static byte[] ReadResource(IntPtr module, IntPtr name, IntPtr type)
        {
            IntPtr res = Native.FindResource(module, name, type);
            if (res == IntPtr.Zero) return null;
            int size = Native.SizeofResource(module, res);
            IntPtr ptr = Native.LockResource(Native.LoadResource(module, res));
            if (ptr == IntPtr.Zero || size <= 0) return null;
            var data = new byte[size];
            Marshal.Copy(ptr, data, 0, size);
            return data;
        }

        private static Bitmap FromIcoFile(string file)
        {
            byte[] d = File.ReadAllBytes(file);
            if (d.Length < 22 || BitConverter.ToUInt16(d, 2) != 1) return null;
            int count = BitConverter.ToUInt16(d, 4), bestScore = -1, offset = 0, length = 0, bestSize = 0;
            for (int e = 0; e < count && 6 + e * 16 + 16 <= d.Length; e++)
            {
                int o = 6 + e * 16;
                int size = d[o] == 0 ? 256 : d[o];
                int score = size * 100 + BitConverter.ToUInt16(d, o + 6);
                if (score <= bestScore) continue;
                bestScore = score; bestSize = size;
                length = BitConverter.ToInt32(d, o + 8); offset = BitConverter.ToInt32(d, o + 12);
            }
            if (bestScore < 0 || offset < 0 || length <= 0 || (long)offset + length > d.Length) return null;
            var data = new byte[length];
            Array.Copy(d, offset, data, 0, length);
            return DecodeIcon(data, bestSize);
        }

        /// <summary>Einzelbild eines Symbols: PNG oder DIB.</summary>
        private static Bitmap DecodeIcon(byte[] d, int size)
        {
            if (d.Length > 8 && d[0] == 0x89 && d[1] == 0x50)
            {
                using (var stream = new MemoryStream(d))
                using (var png = new Bitmap(stream))
                    return png.Clone(new Rectangle(0, 0, png.Width, png.Height), PixelFormat.Format32bppPArgb);
            }

            if (d.Length > 40 && BitConverter.ToInt32(d, 0) == 40 && BitConverter.ToUInt16(d, 14) == 32)
            {
                int w = BitConverter.ToInt32(d, 4), h = BitConverter.ToInt32(d, 8) / 2;
                if (w > 0 && h > 0 && d.Length >= 40 + w * h * 4)
                {
                    var pixels = new byte[w * h * 4];
                    for (int y = 0; y < h; y++) Array.Copy(d, 40 + (h - 1 - y) * w * 4, pixels, y * w * 4, w * 4);
                    bool alpha = false;
                    for (int i = 3; i < pixels.Length && !alpha; i += 4) alpha = pixels[i] != 0;
                    if (alpha) return FromPixels(pixels, w, h, false);
                }
            }

            // Ältere Farbtiefen und Symbole, deren Transparenz nur in der Maske steht
            IntPtr handle = Native.CreateIconFromResourceEx(d, d.Length, true, 0x30000, size, size, 0);
            if (handle == IntPtr.Zero) return null;
            try { return FromIconHandle(handle); }
            finally { Native.DestroyIcon(handle); }
        }

        private static Bitmap FromShell(string path, bool iconOnly)
        {
            Bitmap bmp = FromImageFactory(path, iconOnly);
            if (bmp != null) return bmp;
            lock (ImageListLock) return FromSystemImageList(path); // die Systembildliste ist nicht für parallele Zugriffe gedacht
        }

        /// <summary>Rückfallweg: Systembildliste mit 256 px, sonst 48 px.</summary>
        private static Bitmap FromSystemImageList(string path)
        {
            var info = new Native.SHFILEINFO();
            if (Native.SHGetFileInfo(path, 0, ref info, Marshal.SizeOf(info), 0x4000) == IntPtr.Zero) return null; // SHGFI_SYSICONINDEX
            var iid = new Guid("46EB5926-582E-4017-9FDF-E8998DAA0950"); // IImageList
            foreach (int list in new[] { 4, 2 }) // SHIL_JUMBO, SHIL_EXTRALARGE
            {
                if (Native.SHGetImageList(list, ref iid, out IntPtr images) != 0 || images == IntPtr.Zero) continue;
                IntPtr handle = Native.ImageList_GetIcon(images, info.Index, 1);
                if (handle == IntPtr.Zero) continue;
                try { return FromIconHandle(handle); }
                finally { Native.DestroyIcon(handle); }
            }
            return null;
        }

        private static Bitmap FromImageFactory(string path, bool iconOnly)
        {
            Guid iid = typeof(Native.IShellItemImageFactory).GUID;
            if (Native.SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out Native.IShellItemImageFactory factory) != 0 || factory == null) return null;
            IntPtr hbmp = IntPtr.Zero;
            try
            {
                int flags = 1 | (iconOnly ? 4 : 0); // BIGGERSIZEOK | ICONONLY
                if (factory.GetImage(new Native.SIZE(BestSize, BestSize), flags, out hbmp) != 0 || hbmp == IntPtr.Zero) return null;
                return FromHBitmap(hbmp);
            }
            finally
            {
                if (hbmp != IntPtr.Zero) Native.DeleteObject(hbmp);
                Marshal.ReleaseComObject(factory);
            }
        }

        /// <summary>Liest die Farbebene samt Alphakanal; Icon.ToBitmap verliert ihn auf manchen Systemen.</summary>
        private static Bitmap FromIconHandle(IntPtr handle)
        {
            if (Native.GetIconInfo(handle, out Native.ICONINFO info))
                try
                {
                    Bitmap bmp = info.Color == IntPtr.Zero ? null : FromHBitmap(info.Color, true);
                    if (bmp != null) return bmp;
                }
                finally
                {
                    if (info.Color != IntPtr.Zero) Native.DeleteObject(info.Color);
                    if (info.Mask != IntPtr.Zero) Native.DeleteObject(info.Mask);
                }
            using (Icon icon = Icon.FromHandle(handle)) return icon.ToBitmap(); // ohne Alphakanal: Maske anwenden
        }

        private static Bitmap FromHBitmap(IntPtr hbmp, bool isIcon = false)
        {
            if (Native.GetObject(hbmp, Marshal.SizeOf(typeof(Native.BITMAP)), out Native.BITMAP info) == 0) return null;
            int w = info.Width, h = Math.Abs(info.Height);
            if (w < 16 || h < 16) return null;
            var header = new Native.BITMAPINFOHEADER { Size = 40, Width = w, Height = -h, Planes = 1, BitCount = 32 };
            var pixels = new byte[w * h * 4];
            IntPtr dc = Native.CreateCompatibleDC(IntPtr.Zero);
            try { if (Native.GetDIBits(dc, hbmp, 0, h, pixels, ref header, 0) == 0) return null; }
            finally { Native.DeleteDC(dc); }

            bool anyAlpha = false, premultiplied = true;
            for (int i = 0; i < pixels.Length; i += 4)
            {
                byte a = pixels[i + 3];
                if (a != 0) anyAlpha = true;
                if (pixels[i] > a || pixels[i + 1] > a || pixels[i + 2] > a) premultiplied = false;
            }
            if (isIcon) return anyAlpha ? FromPixels(pixels, w, h, false) : null; // Symbole sind nie vormultipliziert
            if (!anyAlpha && !Array.Exists(pixels, b => b != 0)) return null; // leeres Bild
            if (!anyAlpha) for (int i = 3; i < pixels.Length; i += 4) pixels[i] = 255;
            return FromPixels(pixels, w, h, anyAlpha && premultiplied);
        }

        private static Bitmap FromPixels(byte[] pixels, int w, int h, bool premultiplied)
        {
            if (!premultiplied)
                for (int i = 0; i < pixels.Length; i += 4)
                {
                    int a = pixels[i + 3];
                    pixels[i] = (byte)(pixels[i] * a / 255);
                    pixels[i + 1] = (byte)(pixels[i + 1] * a / 255);
                    pixels[i + 2] = (byte)(pixels[i + 2] * a / 255);
                }
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
            bmp.UnlockBits(data);
            return bmp;
        }

        /// <summary>
        /// Entfernt große leere Ränder (z. B. ein 48-px-Symbol in einer 256er-Fläche, Store-Kacheln),
        /// damit alle Symbole im Dock gleich groß wirken.
        /// </summary>
        private static Bitmap Trim(Bitmap bmp)
        {
            int w = bmp.Width, h = bmp.Height;
            BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            var px = new byte[data.Stride * h];
            Marshal.Copy(data.Scan0, px, 0, px.Length);
            int stride = data.Stride;
            bmp.UnlockBits(data);

            int left = w, top = h, right = -1, bottom = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (px[y * stride + x * 4 + 3] > 8)
                    {
                        if (x < left) left = x;
                        if (x > right) right = x;
                        if (y < top) top = y;
                        if (y > bottom) bottom = y;
                    }
            if (right < 0) return bmp;
            int side = Math.Max(right - left + 1, bottom - top + 1);
            if (side > Math.Max(w, h) * 0.8) return bmp;

            int full = side + Math.Max(2, side / 16);
            var result = new Bitmap(full, full, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(result))
                g.DrawImage(bmp, new Rectangle((full - (right - left + 1)) / 2, (full - (bottom - top + 1)) / 2, right - left + 1, bottom - top + 1),
                    new Rectangle(left, top, right - left + 1, bottom - top + 1), GraphicsUnit.Pixel);
            bmp.Dispose();
            return result;
        }
    }
}
