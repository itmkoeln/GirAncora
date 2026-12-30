using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Xml.Serialization;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Beiseitegelegtes Fenster. Steht in Local.xml, damit es auch nach einem Absturz von GirAncora wieder auftaucht.</summary>
    public class AsideWindow
    {
        [XmlAttribute] public long Window { get; set; }
        [XmlAttribute] public int Process { get; set; }
        /// <summary>Startzeit des Programms: Fensternummern werden von Windows wiederverwendet.</summary>
        [XmlAttribute] public long Started { get; set; }
        [XmlAttribute] public string Title { get; set; } = "";
        public string Target { get; set; }
        public string IconPath { get; set; }
    }

    /// <summary>Fenster beiseitelegen: weg von Bildschirm und Taskleiste, im Ring "Beiseitegelegt" wieder zu holen. Beim Beenden kommen alle zurück.</summary>
    internal static class Aside
    {
        public const string Action = "PutAside";
        private static List<AsideWindow> List => LocalState.Current.Aside;

        internal static readonly Gadget[] Gadgets =
        {
            new Gadget { Action = Action, Feature = Features.Helpers, Name = () => L.T("Aside"), Rgb = 0x5B6B8C, Group = 2, Ring = Read, Live = () => List.Count == 0 ? null : List.Count.ToString(),
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -27, -20, 34, 28); g.DrawLine(pen, -27, -11, 7, -11); g.DrawLines(pen, new[] { P(16, -20), P(27, -9), P(16, 2) }); g.DrawLine(pen, -20, 20, 26, 20); } },
            new Gadget { Action = Pip.Action, Feature = Features.Helpers, Name = () => L.T("Pip"), Rgb = 0x1D7A8C, Group = 2, Ring = Pip.Choices, Empty = () => L.T("PipNone"),
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -28, -21, 56, 42); g.FillRectangle(brush, 2, 2, 20, 13); } }
        };

        private static bool Alive(AsideWindow a)
        {
            var window = new IntPtr(a.Window);
            Native.GetWindowThreadProcessId(window, out int process);
            return process != 0 && process == a.Process && StartOf(process) == a.Started;
        }

        private static long StartOf(int process)
        {
            try { using (Process p = Process.GetProcessById(process)) return p.StartTime.ToFileTimeUtc(); }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is System.ComponentModel.Win32Exception) { return 0; }
        }

        private static void Clean() { if (List.RemoveAll(a => !Alive(a) || Native.IsWindowVisible(new IntPtr(a.Window))) > 0) LocalState.Current.Save(); }

        /// <summary>Hinweis fürs Dock. Aufrufen im UI-Thread.</summary>
        public static string Put(IntPtr window)
        {
            Native.GetWindowThreadProcessId(window, out int process);
            if (window == IntPtr.Zero || process == Environment.ProcessId || !AppWindows.IsAppWindow(window)) return L.T("AsideNone");
            string title = AppWindows.TitleOf(window);
            DockItem program = AppWindows.ItemOf(window);
            // Erst aufschreiben, dann verstecken: Bricht hier etwas ab, ist das Fenster nicht verloren.
            var a = new AsideWindow { Window = window.ToInt64(), Process = process, Started = StartOf(process), Title = title, Target = program?.Target, IconPath = program?.IconPath };
            Clean();
            List.Add(a);
            LocalState.Current.Save();
            bool sent = Native.ShowWindowAsync(window, 0); // nicht auf ein hängendes Programm warten
            for (int i = 0; sent && i < 30 && Native.IsWindowVisible(window); i++) System.Threading.Thread.Sleep(20);
            if (!Native.IsWindowVisible(window)) return L.T("AsideDone", title.Length > 50 ? title.Substring(0, 50) + "…" : title);
            List.Remove(a);
            LocalState.Current.Save();
            return L.T("AsideFailed"); // läuft mit höheren Rechten
        }

        /// <summary>true: war beiseitegelegt und ist wieder da.</summary>
        public static bool Back(IntPtr window)
        {
            AsideWindow a = List.Find(x => x.Window == window.ToInt64());
            if (a == null) return false;
            if (Alive(a)) Native.ShowWindowAsync(window, 5);
            List.Remove(a);
            LocalState.Current.Save();
            return true;
        }

        public static void BackAll()
        {
            if (List.Count == 0) return;
            foreach (AsideWindow a in List.Where(Alive)) Native.ShowWindowAsync(new IntPtr(a.Window), 5);
            List.Clear();
            LocalState.Current.Save();
        }

        /// <summary>Fenster dieses Programms, das gerade beiseiteliegt. Ein Klick aufs Programm holt es, statt ein zweites zu starten.</summary>
        public static IntPtr Of(DockItem item)
        {
            if (List.Count == 0) return IntPtr.Zero;
            AppWindows.Identity id = AppWindows.Resolve(item);
            if (id == null) return IntPtr.Zero;
            foreach (AsideWindow a in List.ToArray().Reverse())
            {
                if (!Alive(a)) continue;
                if (id.Exe.Length > 0 && AppWindows.ProcessPath(a.Process).Equals(id.Exe, StringComparison.OrdinalIgnoreCase) || id.AppId.Length > 0 && (a.Target ?? "").EndsWith(id.AppId, StringComparison.OrdinalIgnoreCase)) return new IntPtr(a.Window);
            }
            return IntPtr.Zero;
        }

        private static IntPtr _work;
        /// <summary>Vor dem Öffnen des Rings: Welches Fenster war vorn?</summary>
        public static void Ask(IntPtr work) { _work = work; }

        private static List<DockItem> Read()
        {
            var list = List.ToArray().Where(a => Alive(a) && !Native.IsWindowVisible(new IntPtr(a.Window))).Reverse().Take(18)
                .Select(a => new DockItem { Kind = ItemKind.Window, Window = new IntPtr(a.Window), Name = a.Title, Target = a.Target, IconPath = a.IconPath }).ToList();
            IntPtr work = _work;
            if (work != IntPtr.Zero && AppWindows.IsAppWindow(work))
            {
                string title = AppWindows.TitleOf(work);
                list.Insert(0, Entry(L.T("AsidePut") + ": " + title, Action, d => { return Put(work); }, true));
            }
            if (list.Count(i => i.Kind == ItemKind.Window) > 1) list.Add(Entry(L.T("AsideAll"), "Desktops", d => { BackAll(); return null; }));
            return list;
        }
    }

    /// <summary>Bild im Bild für jedes Fenster: ein kleines, lebendes Abbild, das vorn bleibt. Windows zeichnet es selbst (DWM), das kostet kaum Leistung.</summary>
    internal sealed class Pip : Form
    {
        public const string Action = "PictureInPicture";
        private static readonly List<Pip> All = new List<Pip>();
        private readonly IntPtr _source;
        private readonly Timer _watch = new Timer { Interval = 500 };
        private IntPtr _thumb;
        private Rectangle _crop;      // im Inneren des Fensters; leer = alles
        private Size _whole;
        private Point _from; private Rectangle _was;
        private int _grip;            // 0 nichts, 1 verschieben, 2 rechts unten ziehen
        private bool _moved, _over;
        private readonly float _scale;
        private readonly ContextMenuStrip _menu = new ContextMenuStrip();

        /// <summary>Alle Fenster zur Auswahl; läuft im Hintergrund.</summary>
        internal static List<DockItem> Choices()
        {
            return AppWindows.All().Take(24).Select(w => { DockItem p = AppWindows.ItemOf(w.Handle); return new DockItem { Kind = ItemKind.Answer, Name = w.Title, Target = p?.Target, IconPath = p?.IconPath, Data = new SearchAction { Run = d => Open(w.Handle) } }; }).ToList();
        }

        /// <summary>null oder ein Hinweis, warum es nicht geht.</summary>
        public static string Open(IntPtr window)
        {
            Native.GetWindowThreadProcessId(window, out int process);
            if (process == Environment.ProcessId || !AppWindows.IsAppWindow(window)) return L.T("AsideNone");
            if (Native.IsIconic(window)) Native.ShowWindowAsync(window, 4); // sichtbar, ohne den Fokus zu nehmen
            if (All.Find(p => p._source == window) is Pip there) { there.Activate(); return null; }
            var pip = new Pip(window);
            if (pip._thumb == IntPtr.Zero) { pip.Dispose(); return L.T("PipFailed"); }
            pip.Show();
            Native.KeepOnTop(pip.Handle);
            return null;
        }

        public static void CloseAll() { foreach (Pip p in All.ToArray()) p.Close(); }

        private Pip(IntPtr source)
        {
            _source = source;
            Text = L.T("Pip") + ": " + AppWindows.TitleOf(source); AccessibleName = Text;
            _scale = Native.ScaleAt(Cursor.Position);
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; BackColor = Color.Black; DoubleBuffered = true;
            Cursor = Cursors.SizeAll;
            All.Add(this);
            CreateHandle();
            if (DwmRegisterThumbnail(Handle, source, out _thumb) != 0) { _thumb = IntPtr.Zero; return; }
            _whole = Inside(source);
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            int w = Math.Min((int)(420 * _scale), area.Width / 3);
            Size = Fit(w);
            int row = (All.Count - 1) % 5;
            Location = new Point(area.Right - Width - (int)(16 * _scale), Math.Max(area.Top, area.Bottom - (Height + (int)(12 * _scale)) * (row + 1)));
            ThemedControls.Style(_menu);
            _menu.Items.Add(" "); // sonst geht das Menü beim ersten Mal nicht auf
            _menu.Opening += (s, e) => FillMenu();
            ContextMenuStrip = _menu;
            _watch.Tick += (s, e) => Follow();
            _watch.Start();
            Arrange();
        }

        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= Native.WS_EX_TOOLWINDOW | 0x08000000 | 0x8; p.ClassStyle |= 0x20000; return p; } }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }

        private static Size Inside(IntPtr window) { return GetClientRect(window, out Native.RECT r) ? new Size(r.Right - r.Left, r.Bottom - r.Top) : Size.Empty; }
        private Size Part => _crop.IsEmpty ? _whole : _crop.Size;
        private Size Fit(int width) { Size p = Part; float ratio = p.Width < 1 || p.Height < 1 ? 0.6f : p.Height / (float)p.Width; return new Size(Math.Max(80, width), Math.Max(45, (int)(Math.Max(80, width) * ratio))); }

        /// <summary>Nach dem Ändern der Größe wieder ganz auf den Bildschirm, soweit es passt.</summary>
        private void Inside()
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;
            Location = new Point(Math.Max(area.Left, Math.Min(area.Right - Width, Left)), Math.Max(area.Top, Math.Min(area.Bottom - Height, Top)));
        }

        private void Arrange()
        {
            if (_thumb == IntPtr.Zero) return;
            var p = new Properties { Flags = 0x1 | 0x2 | 0x4 | 0x8 | 0x10, Opacity = 255, Visible = 1, ClientOnly = 1 };
            p.Destination = new Native.RECT { Left = 0, Top = 0, Right = ClientSize.Width, Bottom = ClientSize.Height };
            Rectangle from = _crop.IsEmpty ? new Rectangle(Point.Empty, _whole) : _crop;
            p.Source = new Native.RECT { Left = from.Left, Top = from.Top, Right = from.Right, Bottom = from.Bottom };
            DwmUpdateThumbnailProperties(_thumb, ref p);
        }

        private void Follow()
        {
            if (!IsWindow(_source)) { Close(); return; }
            Size now = Inside(_source);
            if (now != _whole && now.Width > 0 && now.Height > 0 && !Native.IsIconic(_source))
            {
                _whole = now;
                if (!_crop.IsEmpty) { _crop.Intersect(new Rectangle(Point.Empty, now)); if (_crop.Width < 20 || _crop.Height < 20) _crop = Rectangle.Empty; }
                Size = Fit(Width);
                Arrange();
            }
            bool over = Bounds.Contains(Cursor.Position);
            if (over != _over) { _over = over; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            _from = Cursor.Position; _was = Bounds; _moved = false;
            _grip = InCorner(e.Location) ? 2 : 1;
        }
        private bool InCorner(Point p) { int c = (int)(26 * _scale); return p.X > Width - c && p.Y > Height - c; }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_grip == 0) { Cursor = InCorner(e.Location) ? Cursors.SizeNWSE : Cursors.SizeAll; return; }
            int dx = Cursor.Position.X - _from.X, dy = Cursor.Position.Y - _from.Y;
            if (!_moved && Math.Abs(dx) + Math.Abs(dy) < 6 * _scale) return;
            _moved = true;
            if (_grip == 1) Location = new Point(_was.X + dx, _was.Y + dy);
            else { Size = Fit(Math.Min(Screen.FromControl(this).Bounds.Width, _was.Width + dx)); Arrange(); }
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Middle) { Close(); return; }
            if (_grip == 0 || e.Button != MouseButtons.Left) return;
            _grip = 0;
            if (!_moved) AppWindows.Activate(_source); // Klick holt das echte Fenster
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if ((ModifierKeys & Keys.Control) != 0) { Opacity = Math.Max(0.25, Math.Min(1, Opacity + Math.Sign(e.Delta) * 0.1)); return; }
            var middle = new Point(Left + Width / 2, Top + Height / 2);
            Size = Fit((int)Math.Min(Screen.FromControl(this).Bounds.Width, Width * (e.Delta > 0 ? 1.1f : 1 / 1.1f)));
            Location = new Point(middle.X - Width / 2, middle.Y - Height / 2);
            Inside();
            Arrange();
        }

        private void FillMenu()
        {
            while (_menu.Items.Count > 0) _menu.Items[0].Dispose();
            ToolStripItem show = _menu.Items.Add(L.T("PipShow"), null, (s, e) => AppWindows.Activate(_source));
            show.Font = new Font(show.Font, FontStyle.Bold);
            _menu.Items.Add(L.T("PipCrop"), null, (s, e) => Crop());
            if (!_crop.IsEmpty) _menu.Items.Add(L.T("PipWhole"), null, (s, e) => { _crop = Rectangle.Empty; Size = Fit(Width); Arrange(); });
            var see = new ToolStripMenuItem(L.T("PipOpacity"));
            foreach (int percent in new[] { 100, 85, 70, 50, 30 }) see.DropDownItems.Add(new ToolStripMenuItem(percent + " %", null, (s, e) => Opacity = percent / 100.0) { Checked = Math.Abs(Opacity * 100 - percent) < 4 });
            _menu.Items.Add(see);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(L.T("Close"), null, (s, e) => BeginInvoke(new Action(Close)));
        }

        /// <summary>Das echte Fenster nach vorn, dann dort ein Rechteck aufziehen.</summary>
        private void Crop()
        {
            AppWindows.Activate(_source);
            Visible = false;
            var wait = new Timer { Interval = 450 };
            wait.Tick += (s, e) =>
            {
                wait.Dispose();
                if (IsDisposed) return;
                RegionForm.PickArea(L.T("PipCropHint"), area =>
                {
                    if (IsDisposed) return;
                    Visible = true;
                    if (area.IsEmpty) return;
                    var corner = new Point(0, 0);
                    ClientToScreen(_source, ref corner);
                    area.Offset(-corner.X, -corner.Y);
                    _whole = Inside(_source);
                    area.Intersect(new Rectangle(Point.Empty, _whole));
                    if (area.Width < 20 || area.Height < 20) { Quiet.Notice(L.T("Pip"), L.T("PipCropOutside"), null, true); return; }
                    _crop = area;
                    Size = Fit(Width);
                    Inside();
                    Arrange();
                });
            };
            wait.Start();
        }

        protected override void Dispose(bool disposing)
        {
            All.Remove(this);
            if (_thumb != IntPtr.Zero) { DwmUnregisterThumbnail(_thumb); _thumb = IntPtr.Zero; }
            if (disposing) { _watch.Dispose(); _menu.Dispose(); }
            base.Dispose(disposing);
        }

        [StructLayout(LayoutKind.Sequential)] private struct Properties { public int Flags; public Native.RECT Destination, Source; public byte Opacity; public int Visible, ClientOnly; }
        [DllImport("dwmapi.dll")] private static extern int DwmRegisterThumbnail(IntPtr to, IntPtr from, out IntPtr thumb);
        [DllImport("dwmapi.dll")] private static extern int DwmUnregisterThumbnail(IntPtr thumb);
        [DllImport("dwmapi.dll")] private static extern int DwmUpdateThumbnailProperties(IntPtr thumb, ref Properties p);
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr window);
        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window, out Native.RECT r);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr window, ref Point p);
    }
}
