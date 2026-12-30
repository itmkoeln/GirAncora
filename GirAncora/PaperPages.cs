using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Seiten zeichnen, drucken und als PDF ablegen. Gezeichnet wird immer in Millimetern; das PDF macht der Drucker, den Windows mitbringt.</summary>
    internal static class PaperPages
    {
        private const string PdfPrinter = "Microsoft Print to PDF";
        /// <summary>Zeichnet Seite n (ab 0) auf die angegebene Größe in Millimetern; liefert, ob noch eine folgt.</summary>
        public delegate bool Page(Graphics g, SizeF size, int n);

        public static bool CanPdf { get { try { return PrinterSettings.InstalledPrinters.Cast<string>().Contains(PdfPrinter); } catch (Win32Exception) { return false; } } }
        public static bool Metric { get { try { return new RegionInfo(CultureInfo.CurrentCulture.Name).IsMetric; } catch (ArgumentException) { return true; } } }
        public static SizeF Sheet(bool wide) { SizeF s = Metric ? new SizeF(210, 297) : new SizeF(215.9f, 279.4f); return wide ? new SizeF(s.Height, s.Width) : s; }

        public static void SavePdf(IWin32Window owner, string name, bool wide, Page draw)
        {
            if (!CanPdf) { Dialogs.Error(owner, L.T("PaperNoPdf")); return; }
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '-');
            using (var d = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = name + ".pdf", AddExtension = true })
            {
                if (d.ShowDialog(owner) != DialogResult.OK) return;
                try { if (File.Exists(d.FileName)) File.Delete(d.FileName); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Dialogs.Error(owner, ex.Message); return; }
                using (PrintDocument p = Document(name, wide, draw))
                {
                    p.PrinterSettings.PrinterName = PdfPrinter; p.PrinterSettings.PrintToFile = true; p.PrinterSettings.PrintFileName = d.FileName;
                    Size(p, wide);
                    if (Run(owner, p)) Helpers.Say(L.T("PaperSaved", Path.GetFileName(d.FileName)), 4);
                }
            }
        }

        public static void Print(IWin32Window owner, string name, bool wide, Page draw)
        {
            using (PrintDocument p = Document(name, wide, draw)) using (var d = new PrintDialog { Document = p, UseEXDialog = true })
            {
                Size(p, wide);
                if (d.ShowDialog(owner) == DialogResult.OK) Run(owner, p);
            }
        }

        private static void Size(PrintDocument p, bool wide)
        {
            try
            {
                PaperKind want = Metric ? PaperKind.A4 : PaperKind.Letter;
                PaperSize size = p.PrinterSettings.PaperSizes.Cast<PaperSize>().FirstOrDefault(s => s.Kind == want);
                if (size != null) p.DefaultPageSettings.PaperSize = size;
                p.DefaultPageSettings.Landscape = wide;
            }
            catch (Exception ex) when (ex is InvalidPrinterException || ex is Win32Exception) { }
        }

        private static bool Run(IWin32Window owner, PrintDocument p)
        {
            try { p.Print(); return true; }
            catch (Exception ex) when (ex is InvalidPrinterException || ex is Win32Exception || ex is IOException) { Dialogs.Error(owner, ex.Message); return false; }
        }

        private static PrintDocument Document(string name, bool wide, Page draw)
        {
            int n = 0;
            var p = new PrintDocument { DocumentName = name, PrintController = new StandardPrintController(), OriginAtMargins = false };
            p.BeginPrint += (s, e) => n = 0;
            p.PrintPage += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.PageUnit = GraphicsUnit.Pixel;
                float x = g.DpiX / 25.4f, y = g.DpiY / 25.4f;
                g.TranslateTransform(-e.PageSettings.HardMarginX / 100f * g.DpiX, -e.PageSettings.HardMarginY / 100f * g.DpiY); // der Drucker beginnt erst am bedruckbaren Rand
                g.ScaleTransform(x, y);
                Prepare(g);
                e.HasMorePages = draw(g, new SizeF(e.PageBounds.Width * 0.254f, e.PageBounds.Height * 0.254f), n++) && n < 500;
            };
            return p;
        }

        internal static void Prepare(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; }

        /// <summary>Vorschau einer Seite in einem Fenster.</summary>
        public static Canvas Preview(int width, bool wide, string name, Page draw, Func<int> page)
        {
            SizeF size = Sheet(wide);
            return new Canvas(width, (int)(width * size.Height / size.Width), name, (g, at) =>
            {
                g.FillRectangle(Brushes.White, 0, 0, at.Width, at.Height);
                g.ScaleTransform(at.Width / size.Width, at.Height / size.Height);
                Prepare(g);
                draw(g, size, page());
            });
        }

        public static Font Font(float millimeters, FontStyle style = FontStyle.Regular) { return new Font(SystemFonts.MessageBoxFont.FontFamily, millimeters, style, GraphicsUnit.Pixel); }
    }
}
