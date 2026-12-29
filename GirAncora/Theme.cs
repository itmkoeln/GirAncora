using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GirAncora
{
    /// <summary>Kontrastberechnung nach WCAG 2.</summary>
    internal static class Contrast
    {
        public const double Text = 4.5, Graphic = 3.0;

        public static double Luminance(Color c)
        {
            return 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);
        }

        private static double Linear(byte v)
        {
            double s = v / 255.0;
            return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        public static double Ratio(Color a, Color b)
        {
            double x = Luminance(a), y = Luminance(b);
            return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
        }

        public static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        /// <summary>Sichtbare Farbe, wenn "top" mit dieser Deckkraft über "below" liegt.</summary>
        public static Color Over(Color top, float opacity, Color below) { return Mix(below, top, opacity); }

        /// <summary>Verschiebt eine Farbe so weit in Richtung "toward", bis sie sich genug vom Hintergrund abhebt.</summary>
        public static Color Ensure(Color color, Color back, Color toward, double ratio)
        {
            for (float t = 0; t < 1; t += 0.05f)
            {
                Color c = Mix(color, toward, t);
                if (Ratio(c, back) >= ratio) return c;
            }
            return toward;
        }
    }

    /// <summary>Farben des Docks und der Dialoge, abgeleitet aus den Windows-Einstellungen.</summary>
    internal sealed class Palette
    {
        public bool Dark, HighContrast;
        /// <summary>Gesetzt, wenn auch Fenster im Stil von Windows XP erscheinen sollen.</summary>
        public Xp Look;
        /// <summary>Gesetzt, wenn Fenster und Menüs zum Look des Docks passen sollen.</summary>
        public WindowSkin Skin;
        public Color Back, Control, Text, SecondaryText, Accent, OnAccent;

        private const string Personalize = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        private const string AccentKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent";

        public static Palette Read(Settings s)
        {
            if (SystemInformation.HighContrast)
            {
                return new Palette
                {
                    HighContrast = true, Dark = Contrast.Luminance(SystemColors.Window) < 0.18,
                    Back = SystemColors.Window, Control = SystemColors.Control, Text = SystemColors.WindowText,
                    SecondaryText = SystemColors.WindowText, Accent = SystemColors.Highlight, OnAccent = SystemColors.HighlightText
                };
            }

            bool dark = s.Theme == ThemeMode.Dark || s.Theme != ThemeMode.Light && WindowsIsDark();
            var p = new Palette { Dark = dark };
            // Flächen- und Textfarben von Windows 11 (WinUI 3)
            p.Back = dark ? Color.FromArgb(0x20, 0x20, 0x20) : Color.FromArgb(0xF3, 0xF3, 0xF3);
            p.Control = dark ? Color.FromArgb(0x2D, 0x2D, 0x2D) : Color.FromArgb(0xFB, 0xFB, 0xFB);
            p.Accent = WindowsAccent(dark);
            if (s.Theme == ThemeMode.Custom)
            {
                p.Back = Rgb(s.BackColorRgb);
                p.Accent = Rgb(s.AccentColorRgb);
                p.Dark = Contrast.Ratio(p.Back, Color.White) >= Contrast.Ratio(p.Back, Color.Black);
                p.Control = Contrast.Mix(p.Back, p.Dark ? Color.White : Color.Black, 0.06f);
            }
            p.Finish();
            return p;
        }

        /// <summary>Leitet aus Fläche und Akzent alles ab, was dazu lesbar sein muss.</summary>
        public void Finish()
        {
            if (Control.IsEmpty) Control = Contrast.Mix(Back, Dark ? Color.White : Color.Black, 0.06f);
            Text = Dark ? Color.White : Color.FromArgb(0x1A, 0x1A, 0x1A);
            SecondaryText = Contrast.Ensure(Contrast.Mix(Text, Back, 0.25f), Control, Text, Contrast.Text);
            Accent = Contrast.Ensure(Accent, Back, Text, Contrast.Graphic);
            OnAccent = Contrast.Ratio(Accent, Color.White) >= Contrast.Ratio(Accent, Color.Black) ? Color.White : Color.Black;
        }

        public static Color Rgb(int rgb) { return Color.FromArgb(255, Color.FromArgb(rgb)); }

        private static bool WindowsIsDark()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(Personalize))
            {
                // Das Dock gehört wie die Taskleiste zur Oberfläche: zuerst "Windows-Modus", dann "App-Modus".
                object value = key?.GetValue("SystemUsesLightTheme") ?? key?.GetValue("AppsUseLightTheme");
                return value is int light && light == 0;
            }
        }

        /// <summary>
        /// Windows legt zur Akzentfarbe eine Palette mit acht Stufen ab (hell nach dunkel).
        /// Wie WinUI: im Dunkelmodus "Light 2", im Hellmodus "Dark 1".
        /// </summary>
        private static Color WindowsAccent(bool dark)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AccentKey))
                if (key?.GetValue("AccentPalette") is byte[] b && b.Length >= 32)
                {
                    int o = (dark ? 1 : 4) * 4;
                    return Color.FromArgb(b[o], b[o + 1], b[o + 2]);
                }
            return dark ? Color.FromArgb(0x60, 0xCD, 0xFF) : Color.FromArgb(0x00, 0x5F, 0xB8);
        }
    }

    /// <summary>
    /// Merkt sich ein grobes Raster der Bildschirmfarben hinter dem Dock (nur im Arbeitsspeicher),
    /// um die Erkennbarkeit an jeder Stelle des Monitors prüfen zu können.
    /// </summary>
    internal sealed class BackdropProbe
    {
        private const int Columns = 128, Rows = 72;
        private Rectangle _area;
        private Color[] _grid;
        private bool[] _covered; // Punkte, auf denen das Dock selbst liegt

        /// <summary>Ist das Dock sichtbar, wird seine eigene Fläche (dock) ausgelassen und nur die Umgebung gemessen.</summary>
        public void Capture(Rectangle monitor, Rectangle dock = default(Rectangle))
        {
            _grid = null;
            _covered = new bool[Columns * Rows];
            if (!dock.IsEmpty)
                for (int i = 0; i < _covered.Length; i++)
                {
                    Point p = CellCenter(monitor, i);
                    double dx = (p.X - dock.X - dock.Width / 2.0) / (dock.Width / 2.0 + 4), dy = (p.Y - dock.Y - dock.Height / 2.0) / (dock.Height / 2.0 + 4);
                    _covered[i] = dx * dx + dy * dy <= 1;
                }
            _area = monitor;
            IntPtr screen = Native.GetDC(IntPtr.Zero);
            if (screen == IntPtr.Zero) return;
            var info = new Native.BITMAPINFOHEADER { Size = 40, Width = Columns, Height = -Rows, Planes = 1, BitCount = 32 };
            IntPtr dc = Native.CreateCompatibleDC(screen);
            IntPtr dib = Native.CreateDIBSection(dc, ref info, 0, out IntPtr bits, IntPtr.Zero, 0);
            try
            {
                if (dib == IntPtr.Zero) return;
                IntPtr old = Native.SelectObject(dc, dib);
                Native.SetStretchBltMode(dc, 3); // COLORONCOLOR: einzelne Punkte, sehr schnell
                bool ok = Native.StretchBlt(dc, 0, 0, Columns, Rows, screen, monitor.X, monitor.Y, monitor.Width, monitor.Height, 0x00CC0020);
                Native.GdiFlush();
                if (ok)
                {
                    var px = new int[Columns * Rows];
                    Marshal.Copy(bits, px, 0, px.Length);
                    _grid = px.Select(Palette.Rgb).ToArray();
                }
                Native.SelectObject(dc, old);
            }
            finally
            {
                if (dib != IntPtr.Zero) Native.DeleteObject(dib);
                Native.DeleteDC(dc);
                Native.ReleaseDC(IntPtr.Zero, screen);
            }
        }

        private static Point CellCenter(Rectangle area, int i)
        {
            return new Point(area.X + (2 * (i % Columns) + 1) * area.Width / (2 * Columns), area.Y + (2 * (i / Columns) + 1) * area.Height / (2 * Rows));
        }

        /// <summary>Dunkle und helle Stellen (5. und 95. Perzentil) in einem Bereich; ohne Messung Schwarz und Weiß.</summary>
        public Color[] Extremes(Rectangle region)
        {
            // Reicht die freie Fläche unter dem Dock nicht (es liegt ja selbst dort), die nahe Umgebung dazunehmen.
            for (int step = 0; _grid != null && step < 4; step++)
            {
                List<Color> found = _grid.Where((c, i) => !_covered[i] && region.Contains(CellCenter(_area, i))).OrderBy(Contrast.Luminance).ToList();
                if (found.Count >= 20) return new[] { found[found.Count / 20], found[found.Count - 1 - found.Count / 20] };
                region.Inflate(region.Width / 6, region.Height / 6);
            }
            return new[] { Color.Black, Color.White };
        }
    }

    /// <summary>Überträgt die Farben auf Dialoge und Menüs.</summary>
    internal static class ThemedControls
    {
        private static Palette _current;

        /// <summary>Aktuelle Farben; das Dock setzt sie bei jeder Änderung neu.</summary>
        public static Palette Current
        {
            get => _current;
            set
            {
                if (value != null && !value.HighContrast && (_current == null || _current.Dark != value.Dark))
                    // Native Steuerelemente (Bildlaufleisten, Auswahllisten) zeichnen damit selbst dunkel.
                    Application.SetColorMode(value.Dark ? SystemColorMode.Dark : SystemColorMode.Classic);
                if (_current == null || value == null || _current.HighContrast || value.HighContrast) { _current = value; return; }
                Modern.Tones before = Modern.Now();
                _current = value;
                // offene Fenster ziehen mit, etwa wenn in den Einstellungen ein anderes Design ausprobiert wird
                if (!before.Equals(Modern.Now())) foreach (Form form in Application.OpenForms.Cast<Form>().Where(f => Modern.Has(f)).ToList()) Modern.Restyle(form, before);
            }
        }

        public static void Apply(Form form)
        {
            Palette p = Current;
            if (p == null || p.HighContrast) return; // Windows-Kontrastdesigns unverändert lassen
            if (Modern.On) { Modern.Apply(form); return; }
            form.BackColor = p.Back;
            form.ForeColor = p.Text;
            ApplyTo(form, p);
            form.HandleCreated += (s, e) => TitleBar(form.Handle, p);
            if (form.IsHandleCreated) TitleBar(form.Handle, p);
        }

        private static void ApplyTo(Control parent, Palette p)
        {
            foreach (Control c in parent.Controls)
            {
                switch (c)
                {
                    case Button b:
                        if (b.Tag as string == "farbe") break;
                        if (p.Look != null)
                        {
                            b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; b.UseVisualStyleBackColor = false; b.BackColor = p.Control; b.ForeColor = p.Text;
                            if (Painted.TryGetValue(b, out _)) break;
                            Painted.Add(b, p.Look);
                            b.Paint += (s, e) => p.Look.PaintButton((Button)s, e.Graphics);
                            break;
                        }
                        bool primary = b.DialogResult == DialogResult.OK;
                        b.FlatStyle = FlatStyle.Flat;
                        b.UseVisualStyleBackColor = false;
                        b.BackColor = primary ? p.Accent : p.Control;
                        b.ForeColor = primary ? p.OnAccent : p.Text;
                        b.FlatAppearance.BorderColor = primary ? p.Accent : Contrast.Mix(p.Control, p.Text, 0.3f);
                        break;
                    case TextBoxBase _: case NumericUpDown _: case ListView _: case ListBox _:
                        c.BackColor = p.Control; c.ForeColor = p.Text;
                        break;
                    case ComboBox combo:
                        combo.FlatStyle = FlatStyle.Flat; combo.BackColor = p.Control; combo.ForeColor = p.Text;
                        break;
                    case Label l when l.Tag as string == "hinweis":
                        l.ForeColor = p.SecondaryText;
                        break;
                }
                if (p.Dark && (c is ListView || c is ListBox || c is TextBoxBase || c is ScrollableControl || c is NumericUpDown))
                    c.HandleCreated += (s, e) => DarkScrollbars(((Control)s).Handle);
                ApplyTo(c, p);
            }
        }

        internal static void DarkScrollbars(IntPtr hwnd)
        {
            try { Native.SetWindowTheme(hwnd, "DarkMode_Explorer", null); }
            catch (EntryPointNotFoundException) { }
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Button, Xp> Painted = new System.Runtime.CompilerServices.ConditionalWeakTable<Button, Xp>();

        private static void TitleBar(IntPtr hwnd, Palette p)
        {
            int on = p.Dark ? 1 : 0;
            // 20 ab Windows 10 2004, 19 davor; ältere Systeme lehnen beides folgenlos ab.
            if (Native.DwmSetWindowAttribute(hwnd, 20, ref on, 4) != 0) Native.DwmSetWindowAttribute(hwnd, 19, ref on, 4);
            if (p.Look == null) return;
            // Titelleiste einfärben geht ab Windows 11, sonst bleibt sie, wie sie ist.
            int title = ColorTranslator.ToWin32(p.Look.Title), text = 0xFFFFFF;
            Native.DwmSetWindowAttribute(hwnd, 35, ref title, 4);
            Native.DwmSetWindowAttribute(hwnd, 34, ref title, 4);
            Native.DwmSetWindowAttribute(hwnd, 36, ref text, 4);
        }

        /// <summary>Runde Ecken ab Windows 11, eckige zu den alten Looks.</summary>
        internal static int Corners => Current?.Skin is WindowSkin s && s.Kind != SkinKind.Soft ? 1 : 2;

        public static void Style(ContextMenuStrip menu)
        {
            menu.HandleCreated += (s, e) => { int round = Corners; Native.DwmSetWindowAttribute(menu.Handle, 33, ref round, 4); };
            menu.Opening += (s, e) =>
            {
                WatchSubmenus(menu.Items);
                Palette p = Current;
                if (p == null || p.HighContrast) { menu.RenderMode = ToolStripRenderMode.System; return; }
                menu.Renderer = new MenuRenderer(p);
                menu.BackColor = p.Skin?.Back ?? p.Control;
                menu.ForeColor = p.Text;
            };
        }

        // ---------------- Menüs bleiben auf ihrem Monitor

        /// <summary>WinForms misst am Nachbarmonitor, sobald ein Menü zum größeren Teil dort läge, und lässt es dann dort. Deshalb hier selbst rechnen.</summary>
        public static void ShowAt(ContextMenuStrip menu, Point at)
        {
            Rectangle area = Screen.FromPoint(at).WorkingArea;
            Size size = menu.GetPreferredSize(Size.Empty);
            menu.Show(new Point(Math.Max(area.Left, Math.Min(at.X, area.Right - size.Width)), Math.Max(area.Top, Math.Min(at.Y, area.Bottom - size.Height))));
        }

        private static void WatchSubmenus(ToolStripItemCollection items)
        {
            foreach (ToolStripMenuItem item in items.OfType<ToolStripMenuItem>()) item.Padding = new Padding(item.Padding.Left, Touch.Finger ? 11 : 4, item.Padding.Right, Touch.Finger ? 11 : 4); // mit dem Finger größere Zeilen
            foreach (ToolStripMenuItem item in items.OfType<ToolStripMenuItem>().Where(i => i.HasDropDownItems))
            {
                if (item.DropDown is ToolStripDropDown drop && drop.Tag == null) { drop.Tag = "rund"; drop.HandleCreated += (s, e) => { int round = Corners; Native.DwmSetWindowAttribute(drop.Handle, 33, ref round, 4); }; }
                item.DropDownOpening -= ChooseSide; item.DropDownOpening += ChooseSide;
                item.DropDownOpened -= KeepOnMonitor; item.DropDownOpened += KeepOnMonitor;
                WatchSubmenus(item.DropDownItems);
            }
        }

        private static void ChooseSide(object sender, EventArgs e)
        {
            var item = (ToolStripMenuItem)sender;
            if (item.Owner == null) return;
            Rectangle owner = item.Owner.Bounds, area = Screen.FromRectangle(owner).WorkingArea;
            int width = item.DropDown.GetPreferredSize(Size.Empty).Width;
            bool right = owner.Right + width <= area.Right || owner.Left - width < area.Left && area.Right - owner.Right >= owner.Left - area.Left;
            item.DropDownDirection = right ? ToolStripDropDownDirection.Right : ToolStripDropDownDirection.Left;
        }

        /// <summary>Letzte Sicherung, etwa oben und unten oder wenn auf keiner Seite genug Platz ist.</summary>
        private static void KeepOnMonitor(object sender, EventArgs e)
        {
            var item = (ToolStripMenuItem)sender;
            if (item.Owner == null) return;
            Rectangle area = Screen.FromRectangle(item.Owner.Bounds).WorkingArea, b = item.DropDown.Bounds;
            var to = new Point(Math.Max(area.Left, Math.Min(b.X, area.Right - b.Width)), Math.Max(area.Top, Math.Min(b.Y, area.Bottom - b.Height)));
            if (to != b.Location) item.DropDown.Location = to;
        }

        private sealed class MenuRenderer : ToolStripProfessionalRenderer
        {
            private readonly Palette _p;
            public MenuRenderer(Palette p) : base(new MenuColors(p)) { _p = p; RoundedEdges = false; }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                if (!e.Item.Selected && !e.Item.Pressed || !e.Item.Enabled) return;
                if (Classic)
                {
                    // bis Windows 10 füllte die Auswahl die ganze Zeile
                    using (var b = new SolidBrush(_p.Skin.Kind == SkinKind.Mono ? _p.Text : _p.Accent)) e.Graphics.FillRectangle(b, new Rectangle(3, 0, e.Item.Width - 5, e.Item.Height));
                    return;
                }
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                Color hover = Contrast.Mix(_p.Skin?.Back ?? _p.Control, _p.Text, 0.10f);
                Modern.Box(e.Graphics, new Rectangle(4, 1, e.Item.Width - 7, e.Item.Height - 2), Math.Max(4, e.Item.Height / 5), hover, hover);
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                bool chosen = Classic && (e.Item.Selected || e.Item.Pressed) && e.Item.Enabled;
                Color over = _p.Skin?.Kind == SkinKind.Mono ? _p.Skin.Back : _p.OnAccent;
                if (e.Text == e.Item.Text) MenuGlyphs.Draw(e.Graphics, e.Item, chosen ? over : e.Item.Enabled ? _p.Accent : _p.SecondaryText); // nicht noch einmal bei der Tastenanzeige
                e.TextColor = chosen ? over : e.Item.Enabled ? _p.Text : _p.SecondaryText;
                e.TextRectangle = new Rectangle(e.TextRectangle.X, 0, e.TextRectangle.Width, e.Item.Height);
                e.TextFormat = e.TextFormat & ~TextFormatFlags.Bottom | TextFormatFlags.VerticalCenter;
                base.OnRenderItemText(e);
            }

            private bool Classic => _p.Skin != null && _p.Skin.Kind != SkinKind.Soft;

            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
            {
                e.ArrowColor = Classic && e.Item.Selected && e.Item.Enabled ? _p.Skin.Kind == SkinKind.Mono ? _p.Skin.Back : _p.OnAccent : _p.Text;
                base.OnRenderArrow(e);
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                if (_p.Skin?.Kind != SkinKind.Bevel) { base.OnRenderToolStripBorder(e); return; }
                _p.Skin.Edge(e.Graphics, new Rectangle(Point.Empty, e.ToolStrip.Size), false, 1);
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                Rectangle r = e.ImageRectangle;
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var pen = new Pen(_p.Accent, Math.Max(2f, r.Width / 8f)))
                    e.Graphics.DrawLines(pen, new[] { new PointF(r.X + r.Width * 0.2f, r.Y + r.Height * 0.52f), new PointF(r.X + r.Width * 0.42f, r.Y + r.Height * 0.74f), new PointF(r.X + r.Width * 0.82f, r.Y + r.Height * 0.28f) });
            }
        }

        private sealed class MenuColors : ProfessionalColorTable
        {
            private readonly Color _back, _hover, _line;
            public MenuColors(Palette p)
            {
                UseSystemColors = false;
                _back = p.Skin?.Back ?? p.Control;
                _hover = Contrast.Mix(_back, p.Text, 0.10f);
                _line = p.Skin?.Line ?? Contrast.Mix(p.Control, p.Text, 0.22f);
            }
            public override Color ToolStripDropDownBackground => _back;
            public override Color ImageMarginGradientBegin => _back;
            public override Color ImageMarginGradientMiddle => _back;
            public override Color ImageMarginGradientEnd => _back;
            public override Color MenuItemSelected => _hover;
            public override Color MenuItemSelectedGradientBegin => _hover;
            public override Color MenuItemSelectedGradientEnd => _hover;
            public override Color MenuItemBorder => _hover;
            public override Color MenuBorder => _line;
            public override Color SeparatorDark => _line;
            public override Color SeparatorLight => _back;
        }
    }
}
