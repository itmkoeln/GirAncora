using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace GirAncora
{
    /// <summary>Zeichenfläche mit Alphakanal, die direkt an ein Layered Window übergeben wird.</summary>
    internal sealed class LayeredSurface : IDisposable
    {
        private readonly IntPtr _dc, _dib, _old;
        private readonly Bitmap _bitmap;
        public Graphics Graphics { get; }
        public Size Size { get; }

        public LayeredSurface(Size size)
        {
            Size = size;
            var info = new Native.BITMAPINFOHEADER { Size = 40, Width = size.Width, Height = -size.Height, Planes = 1, BitCount = 32 };
            _dc = Native.CreateCompatibleDC(IntPtr.Zero);
            _dib = Native.CreateDIBSection(_dc, ref info, 0, out IntPtr bits, IntPtr.Zero, 0);
            if (_dib == IntPtr.Zero)
            {
                Native.DeleteDC(_dc);
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            _old = Native.SelectObject(_dc, _dib);
            _bitmap = new Bitmap(size.Width, size.Height, size.Width * 4, PixelFormat.Format32bppPArgb, bits);
            Graphics = Graphics.FromImage(_bitmap);
            Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        }

        /// <summary>Kopie in voller Größe.</summary>
        public Bitmap Copy()
        {
            Graphics.Flush(FlushIntention.Sync);
            return new Bitmap(_bitmap);
        }

        /// <summary>Verkleinerte Kopie des gerade Gezeigten.</summary>
        public Bitmap Copy(int size)
        {
            Graphics.Flush(FlushIntention.Sync);
            var copy = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(copy))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                float f = Math.Min(size / (float)Size.Width, size / (float)Size.Height);
                g.DrawImage(_bitmap, (size - Size.Width * f) / 2, (size - Size.Height * f) / 2, Size.Width * f, Size.Height * f);
            }
            return copy;
        }

        public void Present(IntPtr hwnd, Point location, byte alpha)
        {
            Graphics.Flush(FlushIntention.Sync);
            var dst = new Native.POINT(location.X, location.Y);
            var src = new Native.POINT(0, 0);
            var size = new Native.SIZE(Size.Width, Size.Height);
            var blend = new Native.BLENDFUNCTION { Alpha = alpha, Format = 1 };
            Native.UpdateLayeredWindow(hwnd, IntPtr.Zero, ref dst, ref size, _dc, ref src, 0, ref blend, 2);
        }

        public void Dispose()
        {
            Graphics.Dispose();
            _bitmap.Dispose();
            Native.SelectObject(_dc, _old);
            Native.DeleteObject(_dib);
            Native.DeleteDC(_dc);
        }
    }
}
