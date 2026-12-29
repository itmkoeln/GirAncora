using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Cover Flow, bewegter Hintergrund und Symbolpakete im Dock.</summary>
    internal sealed partial class DockForm
    {
        private const float Mirror = 0.26f; // Spiegelung unter dem Cover, im Verhältnis zu seiner Höhe
        private double _shownRotation;
        private int[] _coverIn, _coverOut;

        private bool IsFlow => _layout != null && _layout.IsFlow;
        /// <summary>Cover, das gerade vorn steht.</summary>
        private Cell Front => _cells.Count == 0 ? null : _cells[Enumerable.Range(0, _cells.Count).OrderBy(i => Math.Abs(_layout.FrameOf(i, _shownRotation).Offset)).First()];

        private void DrawFlow(Graphics g)
        {
            foreach (int i in Enumerable.Range(0, _cells.Count).OrderByDescending(i => Math.Abs(_layout.FrameOf(i, _shownRotation).Offset))) DrawCover(g, _cells[i], _layout.FrameOf(i, _shownRotation));
        }

        private RectangleF CoverBox(Cell c, DockLayout.Frame f)
        {
            float size = _layout.Icon * f.Scale * (1 - 0.1f * c.Press) * (0.6f + 0.4f * c.Appear), w = size * (1 - 0.46f * Math.Abs(f.Lean));
            return new RectangleF(c.Pos.X - w / 2, c.Pos.Y - size / 2, w, size);
        }

        private void DrawCover(Graphics g, Cell c, DockLayout.Frame f)
        {
            float opacity = (_dragging && c == _pressed ? 0.25f : _contentOpacity) * c.Appear * f.Alpha;
            if (opacity <= 0.02f) return;
            RectangleF box = CoverBox(c, f);
            int size = Math.Max(8, (int)Math.Round(box.Height)), width = Math.Max(4, (int)Math.Round(box.Width)), height = (int)(size * (1 + Mirror));
            using (var flat = new Bitmap(size, size, PixelFormat.Format32bppPArgb))
            {
                using (Graphics cover = Graphics.FromImage(flat))
                {
                    cover.SmoothingMode = SmoothingMode.AntiAlias; cover.PixelOffsetMode = PixelOffsetMode.HighQuality; cover.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    DrawCoverFace(cover, c, size);
                }
                using (Bitmap tilted = Tilt(flat, width, height, f.Lean))
                using (var attr = new ImageAttributes())
                {
                    attr.SetColorMatrix(new ColorMatrix { Matrix33 = opacity });
                    g.DrawImage(tilted, new Rectangle((int)Math.Round(box.X), (int)Math.Round(box.Y), width, height), 0, 0, width, height, GraphicsUnit.Pixel, attr);
                }
            }
            if (Math.Abs(f.Lean) < 0.25f && c.Appear >= 1) { DrawRunning(g, c, size); DrawArrival(g, c, size); }
        }

        private void DrawCoverFace(Graphics g, Cell c, int size)
        {
            var r = new RectangleF(0.5f, 0.5f, size - 1, size - 1);
            bool image = c.Item.Preview != null;
            Color color = IconPacks.ColorOf(c.Item, image || Drives.Is(c.Item) ? null : _icons.Get(c.Item));
            using (GraphicsPath path = RoundRect(r, size * 0.07f))
            {
                using (var ground = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), Contrast.Mix(_colors.Back, color, 0.38f), Contrast.Mix(_colors.Back, color, 0.12f), 90f)) g.FillPath(ground, path);
                DrawIcon(g, c.Item, new PointF(size / 2f, size / 2f), size * (image ? 0.92f : 0.64f), false, 1);
                bool marked = c == _dropTarget || c == _hot;
                using (var edge = new Pen(marked ? Accent(255) : Color.FromArgb(70, TextColor), marked ? Math.Max(2, size * 0.022f) : Math.Max(1, _scale)))
                using (GraphicsPath line = RoundRect(RectangleF.Inflate(r, -edge.Width / 2, -edge.Width / 2), size * 0.065f)) g.DrawPath(edge, line);
            }
        }

        /// <summary>
        /// Kippt das Bild um die senkrechte Achse, die äußere Kante bleibt vorn, und hängt eine auslaufende Spiegelung an.
        /// GDI+ kann das nicht selbst; die paar tausend Bildpunkte sind schneller gerechnet als in Streifen gezeichnet.
        /// </summary>
        private Bitmap Tilt(Bitmap flat, int width, int height, float lean)
        {
            int size = flat.Width;
            if (_coverIn == null || _coverIn.Length < size * size) _coverIn = new int[size * size];
            if (_coverOut == null || _coverOut.Length < width * height) _coverOut = new int[width * height];
            int[] source = _coverIn, target = _coverOut;
            BitmapData data = flat.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            Marshal.Copy(data.Scan0, source, 0, size * size);
            flat.UnlockBits(data);
            float tilt = Math.Abs(lean), step = size / (float)width, foot = size * Mirror;
            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width, k = 1 - 0.24f * tilt * (lean < 0 ? u : 1 - u), shade = 1 - 0.22f * tilt;
                for (int y = 0; y < height; y++)
                {
                    float sy = (y + 0.5f - size / 2f) / k + size / 2f, light = shade;
                    if (sy > size) { light *= 0.34f * Math.Max(0, 1 - (sy - size) / foot); sy = 2 * size - sy; }
                    float a = 0, r = 0, gr = 0, b = 0;
                    for (int part = 0; part < 2; part++) // zwei Proben je Spalte, damit schmale Cover nicht flimmern
                    {
                        float fx = (x + 0.25f + part * 0.5f) * step - 0.5f, fy = sy - 0.5f;
                        int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy);
                        float dx = fx - x0, dy = fy - y0;
                        for (int j = 0; j < 4; j++)
                        {
                            int px = Math.Max(0, Math.Min(size - 1, x0 + (j & 1))), py = y0 + (j >> 1);
                            if (py < 0 || py >= size) continue;
                            float w = ((j & 1) == 0 ? 1 - dx : dx) * (j < 2 ? 1 - dy : dy) * 0.5f;
                            int v = source[py * size + px];
                            a += ((v >> 24) & 255) * w; r += ((v >> 16) & 255) * w; gr += ((v >> 8) & 255) * w; b += (v & 255) * w;
                        }
                    }
                    bool mirrored = light < shade;
                    float all = mirrored ? light : 1, dim = mirrored ? light : shade; // vorn dunkler, in der Spiegelung durchsichtig
                    target[y * width + x] = (int)(a * all + 0.5f) << 24 | (int)(r * dim + 0.5f) << 16 | (int)(gr * dim + 0.5f) << 8 | (int)(b * dim + 0.5f);
                }
            }
            var result = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
            data = result.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            for (int y = 0; y < height; y++) Marshal.Copy(target, y * width, data.Scan0 + y * data.Stride, width);
            result.UnlockBits(data);
            return result;
        }

        /// <summary>Titel zwischen Covern und Mitte: der gewählte Eintrag, sonst der vordere.</summary>
        private void DrawFlowTitle(Graphics g)
        {
            Cell c = _hot ?? Front;
            if (c == null || Labels == LabelMode.Never || _hot == null && Labels == LabelMode.Hover && _dragging || string.IsNullOrEmpty(c.Item.Name)) return;
            float y = -_layout.HubRadius - 15 * _scale, room = _layout.Extent.Width * 1.3f;
            using (var font = new Font(FontName, Math.Max(9, 13 * _scale), FontStyle.Bold, GraphicsUnit.Pixel))
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                string text = LabelOf(c.Item, true);
                SizeF t = g.MeasureString(text, font);
                var box = new RectangleF(-Math.Min(room, t.Width + 16 * _scale) / 2, y - t.Height / 2 - 2 * _scale, Math.Min(room, t.Width + 16 * _scale), t.Height + 4 * _scale);
                using (GraphicsPath path = RoundRect(box, 6 * _scale)) using (var plate = new SolidBrush(Color.FromArgb((int)(205 * _contentOpacity), _colors.Back))) g.FillPath(plate, path);
                using (var brush = new SolidBrush(Color.FromArgb((int)(255 * _contentOpacity), TextColor))) g.DrawString(text, font, brush, box, format);
            }
        }

        private Cell HitFlow(PointF p)
        {
            foreach (int i in Enumerable.Range(0, _cells.Count).OrderBy(i => Math.Abs(_layout.FrameOf(i, _shownRotation).Offset)))
            {
                DockLayout.Frame f = _layout.FrameOf(i, _shownRotation);
                if (f.Alpha > 0.4f && CoverBox(_cells[i], f).Contains(p)) return _cells[i];
            }
            return null;
        }

        /// <summary>Waagerecht über die Cover ziehen blättert.</summary>
        private double FlowAngle(PointF p) { return p.X / (_layout.Icon * 0.9) * _layout.Step; }

        /// <summary>Das Cover nach vorn holen, etwa bei Auswahl mit der Tastatur.</summary>
        private void Turn(Cell cell, bool jump = false)
        {
            if (!IsFlow || cell == null) return;
            _targetRotation = _layout.RotationTo(_cells.IndexOf(cell));
            if (jump) { _rotation = _targetRotation; _turnSpeed = 0; }
        }

        // ------------------------------------------------------------------ Bewegter Hintergrund

        private double _liveTime;
        private long _liveLast;
        private bool _liveOn;
        private DateTime _liveCheck;
        private readonly Timer _liveTimer = new Timer { Interval = 66 }; // 15 Bilder je Sekunde genügen für langsame Bewegung

        private bool Sweeps => S.LiveBack == LiveBack.None && Basis == DockDesign.Radar && UseAnimation;
        private bool HasLive => (S.LiveBack != LiveBack.None || Sweeps) && !HasImage && !_colors.HighContrast || S.Orbit;

        /// <summary>Bewegt sich nur, wenn jemand zusieht: nicht im Akkubetrieb, bei Vollbild, ohne Eingaben, in Fernsitzungen oder verdeckt.</summary>
        private void TickLive()
        {
            bool on = false;
            if (HasLive && Visible && !_suspended && UseAnimation)
            {
                if (DateTime.UtcNow < _liveCheck) on = _liveOn;
                else
                {
                    _liveCheck = DateTime.UtcNow.AddSeconds(1);
                    IntPtr front = Native.GetForegroundWindow();
                    on = SystemInformation.PowerStatus.PowerLineStatus != PowerLineStatus.Offline && Native.IdleSeconds() < 60 && !(front != Handle && CoversDock(front))
                      && (Bounds.Contains(Cursor.Position) || Native.WindowFromPoint(new Native.POINT(_center.X, _center.Y)) == Handle);
                }
            }
            if (on != _liveOn) { _liveOn = on; _liveLast = _clock.ElapsedMilliseconds; _liveTimer.Enabled = on; }
            _liveTimer.Interval = S.LiveBack == LiveBack.Cover ? 1000 : S.LiveBack == LiveBack.Gradient ? 160 : 66; // der Verlauf wandert so langsam, dass 6 Bilder je Sekunde reichen
        }

        private void DrawLive(Graphics g, float sx, float sy)
        {
            if (!HasLive) return;
            long now = _clock.ElapsedMilliseconds;
            if (_liveOn) { _liveTime += Math.Min(200, now - _liveLast) / 1000.0; Circle(Math.Min(200, now - _liveLast) / 1000.0); }
            _liveLast = now;
            if (S.LiveBack == LiveBack.None && !Sweeps || HasImage || _colors.HighContrast) return; // nur die Symbole wandern
            float a = _layout.Extent.Width * sx - 1.5f, b = _layout.Extent.Height * sy - 1.5f;
            if (Sweeps) { InsideDisc(g, () => Scenes.Sweep(g, new RectangleF(_layout.Shift.X * sx - a, _layout.Shift.Y * sy - b, a * 2, b * 2), _liveTime, 1)); return; }
            if (S.LiveBack == LiveBack.Cover) { DrawCover(g, new RectangleF(_layout.Shift.X * sx - a, _layout.Shift.Y * sy - b, a * 2, b * 2)); return; }
            InsideDisc(g, () => LiveBacks.Draw(g, S.LiveBack, new RectangleF(_layout.Shift.X * sx - a, _layout.Shift.Y * sy - b, a * 2, b * 2), _liveTime, _scale, _colors, Math.Min(1, 0.35f + _opacity)));
        }

        // ------------------------------------------------------------------ Symbolpakete

        private bool DrawPacked(Graphics g, DockItem item, IconImage icon, RectangleF box, float opacity)
        {
            if (S.IconPack == IconPack.None || _colors.HighContrast) return false;
            if (S.IconPack == IconPack.Lines || S.IconPack == IconPack.Flat) { IconPacks.Draw(g, S.IconPack, IconPacks.GlyphOf(item), item.Name, IconPacks.ColorOf(item, icon), box, TextColor, opacity); return true; }
            if (S.IconPack == IconPack.System)
            {
                string glyph = IconPacks.GlyphOf(item);
                SystemIcons.Draw(g, glyph, SystemIcons.StyleFor(S, Design), box, _colors.Accent, opacity, glyph == null ? IconPacks.ColorOf(item, icon) : (Color?)null, item.Name);
                return true;
            }
            if (icon.Source == null) return false;
            if (S.IconPack == IconPack.Glass) IconPacks.Glass(g, icon, IconPacks.ColorOf(item, icon), box, (int)Math.Round(_layout.Icon), opacity);
            else IconPacks.DrawPixels(g, icon.Pixels, box, opacity);
            return true;
        }
    }
}
