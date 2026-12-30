using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Thread = System.Threading.Thread;
using ApartmentState = System.Threading.ApartmentState;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>
    /// Aufgaben aus der Sprungliste eines Programms, etwa "Neues privates Fenster". Windows legt sie je Programm in einer Datei ab,
    /// deren Name eine Prüfsumme der App-Kennung ist. Nur lesen; was sich nicht verstehen lässt, wird übergangen.
    /// </summary>
    internal static class JumpTasks
    {
        internal sealed class Entry { public string Name, Target, Arguments, Folder; }

        /// <summary>CRC-64 über die Kennung in Großbuchstaben, UTF-16.</summary>
        internal static string FileName(string appId)
        {
            ulong c = ulong.MaxValue;
            foreach (byte b in Encoding.Unicode.GetBytes(appId.ToUpperInvariant())) { c ^= b; for (int i = 0; i < 8; i++) c = (c & 1) != 0 ? c >> 1 ^ 0x92C64265D32139A4UL : c >> 1; }
            return c.ToString("x") + ".customDestinations-ms";
        }

        /// <summary>In einem STA-Thread aufrufen.</summary>
        public static List<Entry> Read(string appId, int most)
        {
            var found = new List<Entry>();
            string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Recent), "CustomDestinations", FileName(appId));
            if (appId.Length == 0 || !File.Exists(file) || new FileInfo(file).Length > 4 << 20) return found;
            byte[] data;
            using (var from = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { data = new byte[from.Length]; from.ReadExactly(data); }
            IStream stream = SHCreateMemStream(data, data.Length);
            if (stream == null) return found;
            try
            {
                int Number() { var b = new byte[4]; stream.Read(b, 4, IntPtr.Zero); return BitConverter.ToInt32(b, 0); }
                void Skip(int bytes) { stream.Seek(bytes, 1, IntPtr.Zero); }
                Number(); int groups = Number(); Number();
                for (int g = 0; g < groups && g < 20; g++)
                {
                    int kind = Number();
                    if (kind == 1) { Number(); Number(); continue; } // "Zuletzt verwendet" oder "Häufig": nur ein Verweis
                    if (kind == 0) { var two = new byte[2]; stream.Read(two, 2, IntPtr.Zero); Skip(BitConverter.ToUInt16(two, 0) * 2); }
                    else if (kind != 2) break;
                    int count = Number();
                    for (int i = 0; i < count && i < 100; i++)
                    {
                        var id = new byte[16]; stream.Read(id, 16, IntPtr.Zero);
                        if (new Guid(id) != ShellLink) return found; // unbekannte Art: Ihre Länge steht nirgends
                        object link = Activator.CreateInstance(Type.GetTypeFromCLSID(ShellLink, true));
                        try { ((IPersistStream)link).Load(stream); if (kind == 2 && Take(link) is Entry e) found.Add(e); }
                        finally { Marshal.FinalReleaseComObject(link); }
                        if (found.Count >= most) return found;
                    }
                    Number(); // Endmarke
                }
            }
            catch (Exception ex) when (ex is COMException || ex is InvalidCastException || ex is ArgumentException || ex is TypeLoadException) { Debug.WriteLine(ex.Message); }
            finally { Marshal.ReleaseComObject(stream); }
            return found;
        }

        private static readonly Guid ShellLink = new Guid("00021401-0000-0000-C000-000000000046");

        private static Entry Take(object link)
        {
            var shell = (IShellLinkW)link;
            var text = new StringBuilder(2048);
            string Read1(Action<StringBuilder> read) { text.Clear(); read(text); return text.ToString(); }
            string target = Read1(b => shell.GetPath(b, b.Capacity, IntPtr.Zero, 4)), title = Title(link); // 4 = SLGP_RAWPATH
            if (title.Length == 0) title = Read1(b => shell.GetDescription(b, b.Capacity));
            if (title.StartsWith("@", StringComparison.Ordinal)) title = SHLoadIndirectString(title, text, text.Capacity, IntPtr.Zero) == 0 ? text.ToString() : "";
            if (target.Length == 0 || title.Trim().Length == 0) return null; // Trennlinie
            return new Entry { Name = title.Trim(), Target = Environment.ExpandEnvironmentVariables(target), Arguments = Read1(b => shell.GetArguments(b, b.Capacity)), Folder = Read1(b => shell.GetWorkingDirectory(b, b.Capacity)) };
        }

        private static string Title(object link)
        {
            var key = new PropertyKey { Format = new Guid("F29F85E0-4FF9-1068-AB91-08002B27B3D9"), Id = 2 };
            if (!(link is IPropertyStore store) || store.GetValue(ref key, out PropVariant v) != 0) return "";
            try { return v.Type == 31 && v.Text != IntPtr.Zero ? Marshal.PtrToStringUni(v.Text) ?? "" : ""; } finally { PropVariantClear(ref v); }
        }

        public static void Start(Entry e)
        {
            using (Process.Start(new ProcessStartInfo(e.Target, e.Arguments ?? "") { UseShellExecute = true, WorkingDirectory = Directory.Exists(Environment.ExpandEnvironmentVariables(e.Folder ?? "")) ? Environment.ExpandEnvironmentVariables(e.Folder) : "" })) { }
        }

        [StructLayout(LayoutKind.Sequential)] private struct PropertyKey { public Guid Format; public int Id; }
        [StructLayout(LayoutKind.Sequential)] private struct PropVariant { public short Type; public short A, B, C; public IntPtr Text, More; }
        [DllImport("ole32.dll")] private static extern int PropVariantClear(ref PropVariant v);
        [DllImport("shlwapi.dll")] private static extern IStream SHCreateMemStream(byte[] data, int size);
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] private static extern int SHLoadIndirectString(string source, StringBuilder text, int size, IntPtr reserved);

        [ComImport, Guid("0000000C-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IStream
        {
            void Read([Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] byte[] data, int size, IntPtr read);
            void Write(byte[] data, int size, IntPtr written);
            void Seek(long move, int origin, IntPtr position);
        }
        [ComImport, Guid("00000109-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPersistStream { void GetClassID(out Guid id); [PreserveSig] int IsDirty(); void Load(IStream from); }
        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyStore { [PreserveSig] int GetCount(out int count); [PreserveSig] int GetAt(int index, out PropertyKey key); [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value); }
        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int size, IntPtr data, int flags);
            void GetIDList(out IntPtr list); void SetIDList(IntPtr list);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int size); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder folder, int size); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string folder);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder arguments, int size);
        }
    }

    /// <summary>Fächer neben einem Symbol: offene Fenster, zuletzt benutzte Dateien und Aufgaben des Programms. Kommt beim Schweben und nimmt nie den Fokus.</summary>
    internal sealed class FanForm : Form
    {
        internal sealed class Row { public string Text; public string Icon; public Action Go; public bool Head; }

        private static FanForm _open;
        private readonly List<Row> _rows;
        private readonly Rectangle _icon;
        private readonly System.Windows.Forms.Timer _watch = new System.Windows.Forms.Timer { Interval = 120 };
        private readonly IconLoader _icons;
        private readonly Palette _p = ThemedControls.Current;
        private readonly float _scale;
        private int _hot = -1, _away;

        /// <summary>Zählt für das Dock als "darüber", sonst schlösse ein Klick hier das Dock, bevor er ankommt.</summary>
        public static bool Covers(Point screen) { return _open != null && _open.Bounds.Contains(screen); }
        public static void Shut() { _open?.Close(); }
        public static bool ShownFor(Rectangle icon) { return _open != null && _open._icon == icon; }

        /// <summary>icon: Symbol auf dem Bildschirm; to: Richtung von der Dockmitte weg.</summary>
        public static void Open(List<Row> rows, Rectangle icon, PointF to, float scale, IconLoader icons)
        {
            Shut();
            if (rows.Count == 0) return;
            _open = new FanForm(rows, icon, scale, icons);
            _open.Place(to);
            _open.Show();
            Native.KeepOnTop(_open.Handle);
        }

        private int RowHeight => (int)(30 * _scale);
        private int Pad => (int)(7 * _scale);

        private FanForm(List<Row> rows, Rectangle icon, float scale, IconLoader icons)
        {
            _rows = rows; _icon = icon; _scale = scale; _icons = icons;
            Text = L.T("HoverFan"); AccessibleName = L.T("HoverFan"); AccessibleRole = AccessibleRole.MenuPopup;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BackColor = _p?.Back ?? SystemColors.Window; ForeColor = _p?.Text ?? SystemColors.WindowText;
            Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 12.5f * scale, GraphicsUnit.Pixel);
            int widest = rows.Max(r => TextRenderer.MeasureText(r.Text, Font).Width);
            Size = new Size(Math.Max((int)(170 * scale), Math.Min((int)(340 * scale), widest + (int)(48 * scale))), rows.Count * RowHeight + 2 * Pad);
            using (var path = new GraphicsPath()) { float d = 16 * scale, w = Width, h = Height; path.AddArc(0, 0, d, d, 180, 90); path.AddArc(w - d, 0, d, d, 270, 90); path.AddArc(w - d, h - d, d, d, 0, 90); path.AddArc(0, h - d, d, d, 90, 90); path.CloseFigure(); Region = new Region(path); }
            _icons.Loaded += Invalidate;
            _watch.Tick += (s, e) => Watch();
            _watch.Start();
        }

        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= Native.WS_EX_TOOLWINDOW | 0x08000000 | 0x8; p.ClassStyle |= 0x20000; return p; } } // nie aktiv, mit Schatten
        protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }

        private void Place(PointF to)
        {
            Rectangle area = Screen.FromRectangle(_icon).WorkingArea;
            int gap = (int)(6 * _scale), x, y;
            if (Math.Abs(to.X) >= Math.Abs(to.Y) * 0.6f) { x = to.X >= 0 ? _icon.Right + gap : _icon.Left - gap - Width; y = _icon.Top + _icon.Height / 2 - Height / 2; }
            else { x = _icon.Left + _icon.Width / 2 - Width / 2; y = to.Y >= 0 ? _icon.Bottom + gap : _icon.Top - gap - Height; }
            if (x < area.Left) x = _icon.Right + gap; else if (x + Width > area.Right) x = _icon.Left - gap - Width; // auf die andere Seite
            if (y < area.Top) y = area.Top; else if (y + Height > area.Bottom) y = area.Bottom - Height;
            Location = new Point(Math.Max(area.Left, Math.Min(area.Right - Width, x)), y);
        }

        /// <summary>Bleibt, solange der Zeiger auf dem Symbol, dem Fächer oder auf dem Weg dazwischen ist.</summary>
        private void Watch()
        {
            Point p = Cursor.Position;
            Rectangle near = Bounds; near.Inflate((int)(10 * _scale), (int)(10 * _scale));
            _away = near.Contains(p) || _icon.Contains(p) ? 0 : _away + 1;
            bool way = Rectangle.Union(_icon, Bounds).Contains(p);
            if (_away > (way ? 8 : 2)) Close();
        }

        private int RowAt(Point p) { int i = (p.Y - Pad) / RowHeight; return p.Y >= Pad && i < _rows.Count && !_rows[i].Head ? i : -1; }
        private void SetHot(int i) { if (i == _hot) return; _hot = i; Invalidate(); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); SetHot(RowAt(e.Location)); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); SetHot(-1); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int i = RowAt(e.Location);
            if (e.Button != MouseButtons.Left || i < 0) return;
            Action go = _rows[i].Go;
            Close();
            go();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            Color faint = Contrast.Mix(BackColor, ForeColor, 0.62f);
            for (int i = 0; i < _rows.Count; i++)
            {
                Row r = _rows[i];
                var box = new Rectangle(Pad, Pad + i * RowHeight, Width - 2 * Pad, RowHeight);
                if (r.Head) { using (var small = new Font(Font.FontFamily, 11f * _scale, FontStyle.Bold, GraphicsUnit.Pixel)) TextRenderer.DrawText(g, r.Text, small, new Rectangle(box.X + (int)(4 * _scale), box.Y, box.Width, box.Height), faint, TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis); continue; }
                Color text = ForeColor;
                if (i == _hot)
                {
                    text = _p?.OnAccent ?? SystemColors.HighlightText;
                    using (var b = new SolidBrush(_p?.Accent ?? SystemColors.Highlight)) g.FillRectangle(b, box);
                }
                int s = (int)(18 * _scale), left = box.X + (int)(5 * _scale);
                if (r.Icon != null && _icons.Get(new DockItem { Name = r.Text, Target = r.Icon }).Source is Bitmap bmp) IconImage.Draw(g, bmp, new RectangleF(left, box.Y + (box.Height - s) / 2f, s, s));
                TextRenderer.DrawText(g, r.Text, Font, Rectangle.FromLTRB(left + s + (int)(6 * _scale), box.Y, box.Right - (int)(4 * _scale), box.Bottom), text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            }
            using (var pen = new Pen(Contrast.Mix(BackColor, ForeColor, 0.25f), Math.Max(1, _scale))) using (var path = new GraphicsPath()) { float d = 16 * _scale, w = Width - 1, h = Height - 1; path.AddArc(0, 0, d, d, 180, 90); path.AddArc(w - d, 0, d, d, 270, 90); path.AddArc(w - d, h - d, d, d, 0, 90); path.AddArc(0, h - d, d, d, 90, 90); path.CloseFigure(); g.DrawPath(pen, path); }
        }

        protected override void Dispose(bool disposing) { if (disposing) { if (_open == this) _open = null; _icons.Loaded -= Invalidate; _watch.Dispose(); Region?.Dispose(); } base.Dispose(disposing); }
    }

    internal sealed partial class DockForm
    {
        private readonly System.Windows.Forms.Timer _fan = new System.Windows.Forms.Timer { Interval = 550 };
        private DockItem _fanFor; // nicht der Platz: Den legt jeder Neuaufbau des Docks neu an

        private void WatchFan(Cell hot)
        {
            _fan.Stop();
            _fanFor = null;
            if (!S.HoverFan || hot == null || hot.Item.Kind != ItemKind.Shortcut || hot.Item.IsUrl || hot.Item.OpenWith != null || Control.MouseButtons != MouseButtons.None || GuestMode.On || Presenting.On || _menuOpen || DialogOpen || Current.Kind == ItemKind.WindowList || Touch.Finger) return;
            _fanFor = hot.Item;
            _fan.Start();
        }

        private void OpenFan()
        {
            _fan.Stop();
            Cell cell = _hot;
            if (cell == null || cell.Item != _fanFor || !Visible || _dragging || _menuOpen) return;
            DockItem item = cell.Item;
            float half = _layout.Icon * 0.6f;
            var icon = new Rectangle((int)(_center.X + cell.Home.X - half), (int)(_center.Y + cell.Home.Y - half), (int)(half * 2), (int)(half * 2));
            if (FanForm.ShownFor(icon)) return;
            PointF to = cell.Home;
            bool recent = HasRecent(item);
            var thread = new Thread(() =>
            {
                var windows = new List<AppWindow>(); var files = new List<string>(); var tasks = new List<JumpTasks.Entry>();
                try
                {
                    windows = AppWindows.Find(item);
                    AppWindows.Identity id = AppWindows.Resolve(item);
                    if (id != null && RecentFiles.Allowed) tasks = JumpTasks.Read(RecentFiles.IdOf(id), 6);
                    if (recent) RecentFiles.Read(item, f => files = f).Join(900);
                }
                catch (Exception ex) { Debug.WriteLine(ex.Message); }
                Post(() =>
                {
                    if (_hot?.Item != item || !Visible || _dragging || _menuOpen || DialogOpen) return;
                    var rows = new List<FanForm.Row>();
                    void Part(string head, IEnumerable<FanForm.Row> more) { List<FanForm.Row> list = more.ToList(); if (list.Count == 0) return; rows.Add(new FanForm.Row { Head = true, Text = head }); rows.AddRange(list); }
                    Part(L.T("FanWindows"), windows.Take(6).Select(w => new FanForm.Row { Text = w.Title.Length > 0 ? w.Title : item.Name, Icon = item.Target, Go = () => { AppWindows.Activate(w.Handle); AfterLaunch(null); } }));
                    Part(L.T("FanFiles"), files.Take(7).Select(f => new FanForm.Row { Text = Path.GetFileName(f.TrimEnd('\\')), Icon = f, Go = () => { FileActions.OpenWith(item, new[] { f }, ShowError); AfterLaunch(null); } }));
                    Part(L.T("FanTasks"), tasks.Select(t => new FanForm.Row { Text = t.Name, Icon = item.Target, Go = () => { try { JumpTasks.Start(t); AfterLaunch(null); } catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is IOException || ex is InvalidOperationException) { ShowError(L.T("StartFailed", t.Name) + "\n\n" + ex.Message); } } }));
                    if (rows.Count > 0) FanForm.Open(rows, icon, to, _dpi, _icons);
                });
            }) { IsBackground = true, Name = "Fächer" };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }
    }
}
