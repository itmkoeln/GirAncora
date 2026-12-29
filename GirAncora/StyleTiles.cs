using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace GirAncora
{
    /// <summary>Kacheln, Anzeigen und Ausgabe der Symbole im Stil älterer Systeme.</summary>
    internal static partial class StyleIcons
    {
        /// <summary>Stile aus harten Bildpunkten.</summary>
        private static bool IsHard(SystemIconStyle style)
        {
            switch (style)
            {
                case SystemIconStyle.Windows1: case SystemIconStyle.Windows3: case SystemIconStyle.Windows95: case SystemIconStyle.System7: case SystemIconStyle.Platinum:
                case SystemIconStyle.NextStep: case SystemIconStyle.BeOS: case SystemIconStyle.Os2: case SystemIconStyle.Amiga: return true;
                default: return false;
            }
        }

        /// <summary>Kachel hinter Kalender, Wetter und Anzeigen; false = die übliche runde.</summary>
        public static bool Tile(Graphics g, SystemIconStyle style, RectangleF box, Color back, Color text, float opacity)
        {
            bool flat = style == SystemIconStyle.Phone || style == SystemIconStyle.Windows8 || style == SystemIconStyle.Windows10;
            if (!IsHard(style) && !flat || IconShapes.Current != IconShape.Original && flat) return false;
            int a = (int)(255 * opacity);
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.None;
            float px = Math.Max(1, (float)Math.Round(box.Width / 40));
            RectangleF r = Rectangle.Round(RectangleF.Inflate(box, -box.Width * 0.03f, -box.Width * 0.03f)), inner = RectangleF.Inflate(r, -px, -px);
            using (var fill = new SolidBrush(Color.FromArgb(a, Contrast.Mix(back, text, flat ? 0.12f : 0.05f))))
            {
                if (!flat) using (var edge = new SolidBrush(Color.FromArgb(a, text))) g.FillRectangle(edge, r);
                g.FillRectangle(fill, flat ? r : inner);
            }
            if (!flat && style != SystemIconStyle.Windows1 && style != SystemIconStyle.System7)
            {
                using (var light = new SolidBrush(Color.FromArgb(a, Contrast.Mix(back, Color.White, 0.7f)))) { g.FillRectangle(light, inner.X, inner.Y, inner.Width, px); g.FillRectangle(light, inner.X, inner.Y, px, inner.Height); }
                using (var dark = new SolidBrush(Color.FromArgb(a, Contrast.Mix(back, Color.Black, 0.45f)))) { g.FillRectangle(dark, inner.X, inner.Bottom - px, inner.Width, px); g.FillRectangle(dark, inner.Right - px, inner.Y, px, inner.Height); }
            }
            g.Restore(state);
            return true;
        }

        /// <summary>Zeichnet in den alten Stilen mit harten Bildpunkten, sonst ganz normal.</summary>
        public static void Hard(Graphics g, SystemIconStyle style, RectangleF box, float opacity, Action<Graphics, RectangleF, float> draw)
        {
            if (!IsHard(style)) { draw(g, box, opacity); return; }
            const int n = 48;
            using (var small = new Bitmap(n, n, PixelFormat.Format32bppArgb))
            {
                using (Graphics f = Graphics.FromImage(small)) { f.SmoothingMode = SmoothingMode.None; draw(f, new RectangleF(0, 0, n, n), 1); }
                IconPacks.DrawPixels(g, small, box, opacity);
            }
        }

        private static readonly string[] All =
        {
            "App:Browser", "App:Mail", "App:Text", "App:Table", "App:Slides", "App:Terminal", "App:Code", "App:Calc", "App:Music", "App:Video", "App:Image", "App:Chat", "App:Game", "App:Settings", "App:Folder", "App:Key", "App:Remote", "App:Cloud", "App:Store",
            "Folder:Documents", "Folder:Downloads", "Folder:Pictures", "Folder:Music", "Folder:Videos", "Folder:Desktop", "File:Archive", "File:Setup", "File:Other",
            SystemActions.Shutdown, SystemActions.Restart, SystemActions.SignOut, SystemActions.Lock, SystemActions.RecycleBin, SystemActions.Screenshot, SystemActions.VolumeUp, SystemActions.VolumeDown, SystemActions.Mute, SystemActions.PlayPause, SystemActions.NextTrack, SystemActions.PreviousTrack,
            Helpers.Timer, Helpers.Notes, Helpers.Picker, Helpers.Tasks, Helpers.Ruler, WorldClock.Action, Batteries.Action, SysLoad.Action, MostUsed.Action, Bookmarks.Action, Projects.Action, Drives.Ring
        };

        /// <summary>Speichert alle Zeichen in diesem Stil als PNG (256) und ICO (16 bis 256) und liefert ihre Zahl.</summary>
        public static int Export(string folder, SystemIconStyle style, Color accent)
        {
            Directory.CreateDirectory(folder);
            foreach (string action in All)
            {
                string name = Path.Combine(folder, action.Replace(':', ' '));
                var images = new List<(int Size, byte[] Data)>();
                foreach (int size in new[] { 16, 24, 32, 48, 64, 128, 256 })
                    using (var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb)) using (var data = new MemoryStream())
                    {
                        using (Graphics g = Graphics.FromImage(bitmap)) { g.SmoothingMode = SmoothingMode.AntiAlias; SystemIcons.Draw(g, action, style, new RectangleF(0, 0, size, size), accent, 1); }
                        bitmap.Save(data, ImageFormat.Png);
                        images.Add((size, data.ToArray()));
                    }
                File.WriteAllBytes(name + ".png", images[^1].Data);
                using (var ico = new BinaryWriter(File.Create(name + ".ico")))
                {
                    ico.Write((short)0); ico.Write((short)1); ico.Write((short)images.Count);
                    int at = 6 + 16 * images.Count;
                    foreach ((int size, byte[] data) in images)
                    {
                        ico.Write((byte)(size & 255)); ico.Write((byte)(size & 255)); ico.Write((short)0); ico.Write((short)1); ico.Write((short)32); // 256 steht als 0
                        ico.Write(data.Length); ico.Write(at); at += data.Length;
                    }
                    foreach ((int _, byte[] data) in images) ico.Write(data);
                }
            }
            return All.Length;
        }
    }
}
