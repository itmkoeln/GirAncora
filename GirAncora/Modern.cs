using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>
    /// Alle Dialoge im Stil des Info-Dialogs: Kopf mit Logo statt Titelleiste, runde Rahmen, Schalter statt Kästchen.
    /// Die Steuerelemente bleiben echte von Windows (Tastatur, Bildschirmleser), nur ihr Bild ist selbst gezeichnet.
    /// Die Designs von Windows XP und der Kontrastmodus behalten ihr eigenes Aussehen.
    /// </summary>
    internal static class Modern
    {
        /// <summary>Kennzeichen in Control.Tag.</summary>
        public const string Nav = "nav", NavOn = "nav-an", Switch = "schalter";

        public static bool On => ThemedControls.Current is Palette p && !p.HighContrast && p.Look == null;
        private static Palette P => ThemedControls.Current;
        private static WindowSkin Skin => P?.Skin;
        public static Color Back => Skin != null ? Skin.Back : P.Dark ? Color.FromArgb(10, 10, 11) : Color.White;
        public static Color Card => Skin != null ? Skin.Card : P.Dark ? Color.FromArgb(17, 17, 19) : Color.FromArgb(247, 248, 250);
        public static Color Line => Skin != null ? Skin.Line : P.Dark ? Color.FromArgb(44, 44, 49) : Color.FromArgb(218, 221, 227);
        public static Color Pill => Skin != null ? Skin.Pill : P.Dark ? Color.FromArgb(34, 35, 39) : Color.FromArgb(232, 235, 240);
        private static Color Field => Skin != null ? Skin.Field : P.Dark ? Color.FromArgb(25, 25, 28) : Color.White;
        public static Color Dim => Skin != null ? Contrast.Ensure(Contrast.Mix(P.Text, Card, 0.28f), Card, P.Text, Contrast.Text) : Contrast.Ensure(P.Dark ? Color.FromArgb(139, 148, 165) : Color.FromArgb(92, 102, 118), Card, P.Text, Contrast.Text);

        private sealed class Mark { }
        private static readonly ConditionalWeakTable<Control, Mark> Dressed = new ConditionalWeakTable<Control, Mark>();
        private static bool First(Control c) { if (Dressed.TryGetValue(c, out _)) return false; Dressed.Add(c, new Mark()); return true; }

        public static int U(Control c, float v) { return (int)Math.Round(v * c.DeviceDpi / 96f); }

        internal struct Tones { public Color Back, Card, Text, Dim, Field; public WindowSkin Skin; }
        internal static Tones Now() { return new Tones { Back = Back, Card = Card, Text = P.Text, Dim = Dim, Field = Field, Skin = Skin }; }

        /// <summary>Tauscht die Farben eines offenen Fensters; Aufbau und Eingaben bleiben unberührt.</summary>
        internal static void Restyle(Form form, Tones old)
        {
            Tones now = Now();
            void Walk(Control c)
            {
                if (c.Tag as string != "farbe")
                {
                    Color back = c.BackColor, text = c.ForeColor;
                    if (c is TextBoxBase || c is ListBox || c is ListView || c is NumericUpDown || c is ComboBox) { c.BackColor = now.Field; c.ForeColor = now.Text; }
                    else
                    {
                        if (back == old.Card) c.BackColor = now.Card; else if (back == old.Back) c.BackColor = now.Back;
                        if (text == old.Dim) c.ForeColor = now.Dim; else if (text == old.Text) c.ForeColor = now.Text;
                    }
                }
                foreach (Control child in c.Controls) Walk(child);
            }
            Walk(form);
            if (form.IsHandleCreated) { int round = ThemedControls.Corners; Native.DwmSetWindowAttribute(form.Handle, 33, ref round, 4); }
            form.Invalidate(true);
            form.Update(); // laufende Animationen des Docks sollen das Neuzeichnen nicht aufschieben
        }

        /// <summary>Eigene Dialoge ohne Titelleiste von Windows.</summary>
        public static bool Has(Form form) { return form.Controls.OfType<HeaderBar>().Any(); }

        // ------------------------------------------------------------------ Fenster

        public static void Apply(Form form)
        {
            form.BackColor = Back;
            form.ForeColor = P.Text;
            Controls(form);
            if (!First(form) || form.FormBorderStyle != FormBorderStyle.FixedDialog && form.FormBorderStyle != FormBorderStyle.Sizable) return;
            bool sizable = form.FormBorderStyle == FormBorderStyle.Sizable;
            var header = new HeaderBar { Dock = DockStyle.Top, Height = HeaderBar.High, Text = form.Text };
            if (!form.AutoSize)
            {
                foreach (Control c in form.Controls.Cast<Control>().Where(c => c.Dock == DockStyle.None)) c.Top += HeaderBar.High;
                form.ClientSize = new Size(form.ClientSize.Width, form.ClientSize.Height + HeaderBar.High);
            }
            Size client = form.ClientSize;
            form.FormBorderStyle = FormBorderStyle.None;
            if (!form.AutoSize) form.ClientSize = client;
            form.Padding = new Padding(sizable ? 6 : Skin?.Kind == SkinKind.Bevel ? 3 : 1);
            form.Controls.Add(header); // zuletzt: Beim Andocken kommt es dann zuerst dran
            form.TextChanged += (s, e) => { header.Text = form.Text; header.Invalidate(); };
            form.Paint += (s, e) => { if (Skin?.Kind == SkinKind.Bevel) Skin.Edge(e.Graphics, form.ClientRectangle, false, 1); else using (var pen = new Pen(Line)) e.Graphics.DrawRectangle(pen, 0, 0, form.ClientSize.Width - 1, form.ClientSize.Height - 1); };
            form.SizeChanged += (s, e) => form.Invalidate();
            void Shown()
            {
                int round = ThemedControls.Corners, dark = P != null && P.Dark ? 1 : 0;
                Native.DwmSetWindowAttribute(form.Handle, 33, ref round, 4); // runde Ecken und Schatten ab Windows 11
                Native.DwmSetWindowAttribute(form.Handle, 20, ref dark, 4);
                if (sizable) new Edges(form);
            }
            form.HandleCreated += (s, e) => Shown();
            if (form.IsHandleCreated) Shown();
        }

        /// <summary>Größe an den Rändern ändern, obwohl das Fenster keinen Rahmen hat.</summary>
        private sealed class Edges : NativeWindow
        {
            private readonly Form _form;
            public Edges(Form form) { _form = form; AssignHandle(form.Handle); }

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                if (m.Msg == 0x82) { ReleaseHandle(); return; }
                if (m.Msg != 0x84 || (int)m.Result != 1) return;
                Point p = _form.PointToClient(Cursor.Position);
                int e = U(_form, 8), w = _form.ClientSize.Width, h = _form.ClientSize.Height;
                int x = p.X < e ? 1 : p.X >= w - e ? 2 : 0, y = p.Y < e ? 1 : p.Y >= h - e ? 2 : 0;
                if (x + y > 0) m.Result = new IntPtr(y == 1 ? 12 + x : y == 2 ? 15 + x : 9 + x); // HTLEFT bis HTBOTTOMRIGHT
            }
        }

        // ------------------------------------------------------------------ Steuerelemente

        private static void Controls(Control parent)
        {
            foreach (Control c in parent.Controls.Cast<Control>().ToList())
            {
                if (c is HeaderBar) continue;
                switch (c)
                {
                    case Button b: DressButton(b); break;
                    case CheckBox box: DressCheck(box); break;
                    case TextBoxBase _: case ListBox _: case ListView _: case NumericUpDown _: case ComboBox _: DressField(c, parent); break;
                    case Label l when l.Tag as string == "hinweis": l.ForeColor = Dim; break;
                }
                if (P.Dark && First2(c) && (c is ListView || c is ListBox || c is TextBoxBase || c is ScrollableControl || c is NumericUpDown))
                {
                    c.HandleCreated += (s, e) => ThemedControls.DarkScrollbars(((Control)s).Handle);
                    if (c.IsHandleCreated) ThemedControls.DarkScrollbars(c.Handle);
                }
                if (!(c is NumericUpDown)) Controls(c);
            }
        }

        private static readonly ConditionalWeakTable<Control, Mark> Scrolls = new ConditionalWeakTable<Control, Mark>();
        private static bool First2(Control c) { if (Scrolls.TryGetValue(c, out _)) return false; Scrolls.Add(c, new Mark()); return true; }

        private static void DressButton(Button b)
        {
            if (!First(b)) return;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.UseVisualStyleBackColor = false;
            if (b.Tag as string != "farbe") b.ForeColor = P.Text;
            b.Paint += (s, e) => PaintButton((Button)s, e.Graphics);
            b.MouseEnter += (s, e) => b.Invalidate();
            b.MouseLeave += (s, e) => b.Invalidate();
        }

        private static void PaintButton(Button b, Graphics g)
        {
            string tag = b.Tag as string;
            bool hot = b.Enabled && b.ClientRectangle.Contains(b.PointToClient(Cursor.Position)), primary = b.DialogResult == DialogResult.OK, nav = tag == Nav || tag == NavOn;
            Color under = b.Parent?.BackColor ?? Back, fill = under, line = Line, text = P.Text;
            if (tag == "farbe") fill = b.BackColor;
            else if (primary) { fill = hot ? Contrast.Mix(P.Accent, P.Text, 0.12f) : P.Accent; line = fill; text = P.OnAccent; }
            else if (tag == NavOn) { fill = Contrast.Mix(under, P.Accent, 0.16f); line = P.Accent; text = Contrast.Ensure(P.Accent, fill, P.Text, Contrast.Text); }
            else if (nav) { fill = line = hot ? Pill : under; text = hot ? P.Text : Dim; }
            else if (hot) { fill = Pill; line = Dim; }
            else fill = Contrast.Mix(under, P.Text, 0.035f);
            if (!b.Enabled) { text = Contrast.Mix(under, text, 0.45f); if (primary) fill = line = Pill; }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var u = new SolidBrush(under)) g.FillRectangle(u, b.ClientRectangle);
            if (Skin != null && tag != "farbe")
            {
                if (nav && tag == Nav && !hot && !b.Focused) text = Dim;
                else text = Skin.Button(g, b.ClientRectangle, Math.Max(1, U(b, 1)), P, primary, hot, hot && b.Capture, tag == NavOn, b.Enabled, b.Focused);
            }
            else Box(g, b.ClientRectangle, U(b, 7), fill, b.Focused && !primary ? P.Accent : line);
            if (b.Focused && primary && Skin == null) Outline(g, Rectangle.Inflate(b.ClientRectangle, -U(b, 3), -U(b, 3)), U(b, 5), P.OnAccent);
            bool left = b.TextAlign == ContentAlignment.MiddleLeft;
            if (b is DesignBox)
                using (var pen = new Pen(Dim, U(b, 1.5f))) { int x = b.Width - U(b, 16), y = b.Height / 2, w = U(b, 4); g.DrawLines(pen, new[] { new Point(x - w, y - w / 2), new Point(x, y + w / 2), new Point(x + w, y - w / 2) }); }
            var r = new Rectangle(U(b, left ? 11 : 4), 0, b.Width - U(b, left ? 16 : 8), b.Height);
            TextRenderer.DrawText(g, b.Text, b.Font, r, text, TextFormatFlags.VerticalCenter | (left ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter) | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding
                | (b.Height > b.Font.Height * 2 + 8 ? TextFormatFlags.WordBreak : TextFormatFlags.SingleLine) | (b.UseMnemonic ? TextFormatFlags.HidePrefix : TextFormatFlags.NoPrefix));
        }

        /// <summary>
        /// Platzbedarf eines Schalters mit Text. Jedes Mal aus der jetzigen Skalierung gerechnet: Ein fester Rand stimmte nicht mehr,
        /// wenn das Fenster auf einem Monitor mit anderer Skalierung erschien, und schnitt den Text ab.
        /// </summary>
        internal static Size SwitchSize(CheckBox c, Size room)
        {
            int before = U(c, 1) + U(c, 36) + U(c, 8), after = U(c, 4), low = U(c, 19) + U(c, 6);
            TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | (c.UseMnemonic ? 0 : TextFormatFlags.NoPrefix);
            int most = Math.Min(c.MaximumSize.Width > 0 ? c.MaximumSize.Width : int.MaxValue, room.Width > 1 ? room.Width : int.MaxValue);
            Size text = TextRenderer.MeasureText(c.Text, c.Font, new Size(int.MaxValue, int.MaxValue), flags & ~TextFormatFlags.WordBreak);
            if (most < int.MaxValue && before + text.Width + after > most) text = TextRenderer.MeasureText(c.Text, c.Font, new Size(Math.Max(U(c, 60), most - before - after), int.MaxValue), flags);
            return new Size(before + text.Width + after, Math.Max(low, text.Height + U(c, 6)));
        }

        private static void DressCheck(CheckBox c)
        {
            if (!First(c)) return;
            c.Paint += (s, e) => PaintCheck((CheckBox)s, e.Graphics);
            c.MouseEnter += (s, e) => c.Invalidate();
            c.MouseLeave += (s, e) => c.Invalidate();
        }

        private static void PaintCheck(CheckBox c, Graphics g)
        {
            Color under = c.Parent?.BackColor ?? Back;
            bool hot = c.Enabled && c.ClientRectangle.Contains(c.PointToClient(Cursor.Position));
            Color accent = c.Enabled ? P.Accent : Contrast.Mix(under, P.Accent, 0.45f), off = c.Enabled ? (hot ? P.Text : Dim) : Contrast.Mix(under, Dim, 0.5f);
            using (var u = new SolidBrush(under)) g.FillRectangle(u, c.ClientRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (c.Text.Length == 0) // zum Abhaken in Listen
            {
                int s = U(c, 18);
                var r = new Rectangle((c.Width - s) / 2, (c.Height - s) / 2, s, s);
                if (Skin != null && Skin.Check(g, Rectangle.Inflate(r, -U(c, 2), -U(c, 2)), Math.Max(1, U(c, 1)), P, c.Checked, c.Enabled)) return;
                Box(g, r, U(c, 5), c.Checked ? accent : under, c.Checked ? accent : c.Focused ? P.Accent : off);
                if (c.Checked) using (var pen = new Pen(P.OnAccent, U(c, 2)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(pen, new[] { new PointF(r.X + s * 0.26f, r.Y + s * 0.52f), new PointF(r.X + s * 0.43f, r.Y + s * 0.68f), new PointF(r.X + s * 0.74f, r.Y + s * 0.32f) });
                return;
            }
            bool right = c.Tag as string == Switch;
            int w = U(c, 36), h = U(c, 19), x = right ? c.Width - w - U(c, 2) : U(c, 1);
            var track = new Rectangle(x, (c.Height - h) / 2, w, h);
            int d = h - U(c, 8), px = Math.Max(1, U(c, 1)), k = U(c, 14);
            var square = new Rectangle(right ? track.Right - k - px : track.X + (w - k) / 2, (c.Height - k) / 2, k, k);
            bool ticked = Skin != null && Skin.Check(g, square, px, P, c.Checked, c.Enabled), hard = Skin?.Kind == SkinKind.Flat;
            if (!ticked) Box(g, track, hard ? 0 : h / 2, c.Checked ? accent : under, c.Checked ? accent : off);
            if (!ticked) using (var knob = new SolidBrush(c.Checked ? P.OnAccent : off))
            {
                var at = new RectangleF(c.Checked ? track.Right - d - U(c, 4) - 1 : track.X + U(c, 4), track.Y + (h - d) / 2f, d, d);
                if (hard) g.FillRectangle(knob, at); else g.FillEllipse(knob, at);
            }
            var t = right ? new Rectangle(U(c, 3), 0, x - U(c, 13), c.Height) : new Rectangle(track.Right + U(c, 8), 0, c.Width - track.Right - U(c, 8), c.Height);
            TextRenderer.DrawText(g, c.Text, c.Font, t, c.Enabled ? P.Text : Contrast.Mix(under, P.Text, 0.45f), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | (c.UseMnemonic ? TextFormatFlags.HidePrefix : TextFormatFlags.NoPrefix));
            if (c.Focused && ticked) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(square, 3 * px, 3 * px), P.Text, under);
            else if (c.Focused) Outline(g, Rectangle.Inflate(track, U(c, 2), U(c, 2)), hard ? 1 : h / 2 + U(c, 2), P.Text);
        }

        // ------------------------------------------------------------------ Eingabefelder: ohne eigenen Rand, der Rahmen kommt vom Elternelement

        private static void DressField(Control c, Control parent)
        {
            c.BackColor = Field;
            c.ForeColor = P.Text;
            if (!First(c)) return;
            int pad = 6, vertical = 6;
            switch (c)
            {
                case ComboBox combo: combo.FlatStyle = FlatStyle.Flat; pad = 3; vertical = 2; break;
                case TextBoxBase t: if (t.BorderStyle == BorderStyle.None) return; t.BorderStyle = BorderStyle.None; break;
                case ListBox l: l.BorderStyle = BorderStyle.None; break;
                case ListView v: v.BorderStyle = BorderStyle.None; break;
                case NumericUpDown n: n.BorderStyle = BorderStyle.None; vertical = 5; break;
            }
            if (c.Dock != DockStyle.None) return;
            if (parent is FlowLayoutPanel || parent is TableLayoutPanel) c.Margin = new Padding(c.Margin.Left + pad, c.Margin.Top + vertical, c.Margin.Right + pad, c.Margin.Bottom + vertical);
            else c.Bounds = new Rectangle(c.Left + pad, c.Top + vertical, c.Width - 2 * pad, Math.Max(8, c.Height - 2 * vertical));
            Rectangle Frame() => Rectangle.Inflate(c.Bounds, U(c, pad - 1), U(c, vertical - 1));
            parent.Paint += (s, e) =>
            {
                if (!c.Visible || c.Parent != parent) return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                if (Skin?.Kind == SkinKind.Bevel) { using (var b = new SolidBrush(Field)) e.Graphics.FillRectangle(b, Frame()); Skin.Edge(e.Graphics, Frame(), true, Math.Max(1, U(c, 1))); return; }
                Box(e.Graphics, Frame(), Skin != null && Skin.Kind != SkinKind.Soft ? 0 : U(c, 7), Field, c.ContainsFocus ? P.Accent : Line);
            };
            void Again(object s, EventArgs e) => parent.Invalidate();
            c.Enter += Again; c.Leave += Again; c.GotFocus += Again; c.LostFocus += Again; c.LocationChanged += Again; c.SizeChanged += Again; c.VisibleChanged += Again;
        }

        // ------------------------------------------------------------------ Karte mit Zeilen (Einstellungen)

        /// <summary>Beschriftung links, Eingabe rechts, dazwischen feine Linien.</summary>
        public static void Rows(TableLayoutPanel t)
        {
            t.Padding = new Padding(0, 6, 0, 6);
            t.ColumnStyles.Clear();
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var plain = new HashSet<int>(); // vor diesen Zeilen keine Linie
            foreach (Control c in t.Controls)
            {
                int row = t.GetRow(c), column = t.GetColumn(c);
                if (On && c is CheckBox box && t.GetColumnSpan(c) == 2) { box.AutoSize = false; box.Height = 24; box.Anchor = AnchorStyles.Left | AnchorStyles.Right; box.Tag = Switch; }
                bool hint = c.Tag as string == "hinweis", head = c is Label && c.Font.Bold;
                if (hint || row == 0) plain.Add(row);
                if (head) plain.Add(row + 1);
                Padding m = c.Margin;
                if (column == 1) { c.Anchor = AnchorStyles.Right; int gap = c is FlowLayoutPanel ? 2 : 5; c.Margin = new Padding(m.Left, Math.Max(gap, m.Top), 14, Math.Max(gap, m.Bottom)); }
                else c.Margin = new Padding(Math.Max(16, m.Left), hint ? 0 : head ? 12 : Math.Max(7, m.Top), 16, hint ? 9 : head ? 4 : Math.Max(7, m.Bottom));
                if (hint) c.MaximumSize = new Size(560, 0);
            }
            if (!On) return;
            t.BackColor = Card;
            t.CellPaint += (s, e) => { if (e.Column == 0 && !plain.Contains(e.Row) && e.Row < t.RowCount && e.CellBounds.Height > 1) using (var pen = new Pen(Line)) e.Graphics.DrawLine(pen, U(t, 16), e.CellBounds.Top, t.Width - U(t, 16), e.CellBounds.Top); };
            t.Paint += (s, e) => { e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; Frame2(e.Graphics, t); };
            t.SizeChanged += (s, e) => t.Invalidate();
        }

        /// <summary>Ecken außerhalb der Rundung in der Farbe dahinter, dann der Rand.</summary>
        private static void Frame2(Graphics g, Control t)
        {
            if (Skin?.Kind == SkinKind.Bevel) { Skin.Edge(g, t.ClientRectangle, true, 1); return; }
            Rectangle r = t.ClientRectangle; r.Width--; r.Height--;
            using (GraphicsPath p = Round(r, Skin != null && Skin.Kind != SkinKind.Soft ? 0 : U(t, 12)))
            using (var outside = new Region(t.ClientRectangle))
            using (var b = new SolidBrush(Back))
            using (var pen = new Pen(Line)) { outside.Exclude(p); g.FillRegion(b, outside); g.DrawPath(pen, p); }
        }

        // ------------------------------------------------------------------ Zeichnen

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Box(Graphics g, Rectangle r, int radius, Color fill, Color line)
        {
            r.Width--; r.Height--;
            using (GraphicsPath p = Round(r, radius)) using (var b = new SolidBrush(fill)) using (var pen = new Pen(line)) { g.FillPath(b, p); g.DrawPath(pen, p); }
        }

        private static void Outline(Graphics g, Rectangle r, int radius, Color line)
        {
            r.Width--; r.Height--;
            using (GraphicsPath p = Round(r, radius)) using (var pen = new Pen(line)) g.DrawPath(pen, p);
        }

        /// <summary>Kopf mit Logo, Titel und Schließen; daran lässt sich das Fenster ziehen.</summary>
        internal sealed class HeaderBar : Control
        {
            public const int High = 58;
            private static Bitmap _logo;
            private bool _hot;

            public HeaderBar()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                SetStyle(ControlStyles.Selectable, false);
                TabStop = false;
                AccessibleRole = AccessibleRole.TitleBar;
            }

            private Rectangle CloseBox { get { int s = U(this, 30); return new Rectangle(Width - s - U(this, 14), (Height - s) / 2, s, s); } }

            private static Bitmap Logo(int size)
            {
                if (_logo != null && _logo.Width == size) return _logo;
                using (Stream stream = typeof(Modern).Assembly.GetManifestResourceStream("GirAncora.png"))
                using (var full = new Bitmap(stream))
                {
                    var small = new Bitmap(size, size);
                    using (Graphics g = Graphics.FromImage(small)) IconImage.Draw(g, full, new RectangleF(0, 0, size, size));
                    return _logo = small; // die vorige Größe kann noch in Gebrauch sein, der Müllsammler räumt sie weg
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Back);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int size = U(this, 28), x = U(this, 18);
                if (Skin != null) { PaintSkin(g, size, x); return; }
                g.DrawImage(Logo(size), x, (Height - size) / 2, size, size);
                Rectangle close = CloseBox;
                x += size + U(this, 12);
                using (var font = new Font("Segoe UI", U(this, 17), FontStyle.Bold, GraphicsUnit.Pixel))
                    TextRenderer.DrawText(g, Text, font, new Rectangle(x, 0, close.X - x - U(this, 8), Height - 2), P.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                if (_hot) Box(g, close, U(this, 6), Pill, Pill);
                using (var pen = new Pen(_hot ? P.Text : Dim, U(this, 1.6f)))
                {
                    int cx = close.X + close.Width / 2, cy = close.Y + close.Height / 2, d = U(this, 5.5f);
                    g.DrawLine(pen, cx - d, cy - d, cx + d, cy + d); g.DrawLine(pen, cx - d, cy + d, cx + d, cy - d);
                }
                using (var pen = new Pen(Line)) g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
            }

            /// <summary>Titelleiste zum Look; Schließen als Schaltfläche.</summary>
            private void PaintSkin(Graphics g, int size, int x)
            {
                WindowSkin s = Skin;
                int px = Math.Max(1, U(this, 1)), left = x + size + U(this, 12);
                Rectangle close = CloseBox;
                using (var font = new Font(s.FontName ?? "Segoe UI", U(this, 16), FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    int width = Math.Min(close.X - left - U(this, 8), TextRenderer.MeasureText(g, Text, font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width + 2);
                    s.Title(g, new Rectangle(0, 0, Width, Height), px, x, left + width);
                    g.DrawImage(Logo(size), x, (Height - size) / 2, size, size);
                    TextRenderer.DrawText(g, Text, font, new Rectangle(left, 0, width, Height - 2), s.TitleText, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                }
                Color ink = s.Art == TitleArt.Tab ? P.Text : s.TitleText;
                if (s.Kind == SkinKind.Bevel) { close.Inflate(-U(this, 3), -U(this, 4)); ink = s.Button(g, close, px, P, false, _hot, _hot && MouseButtons == MouseButtons.Left, false, true, false); }
                else if (s.Kind == SkinKind.Mono) { close.Inflate(-U(this, 5), -U(this, 5)); ink = P.Text; using (var b = new SolidBrush(s.Back)) g.FillRectangle(b, close); using (var pen = new Pen(ink, px)) g.DrawRectangle(pen, close); }
                else if (_hot) Box(g, close, s.Kind == SkinKind.Flat ? 0 : U(this, 6), Contrast.Mix(s.TitleTo, s.TitleText, 0.22f), Contrast.Mix(s.TitleTo, s.TitleText, 0.4f));
                using (var pen = new Pen(ink, U(this, s.Kind == SkinKind.Bevel ? 2f : 1.6f)))
                {
                    int cx = close.X + close.Width / 2, cy = close.Y + close.Height / 2, d = U(this, 5);
                    g.DrawLine(pen, cx - d, cy - d, cx + d, cy + d); g.DrawLine(pen, cx - d, cy + d, cx + d, cy - d);
                }
                if (s.Kind != SkinKind.Bevel) using (var pen = new Pen(Line)) g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
            }

            private void Heat(bool on) { if (_hot == on) return; _hot = on; Invalidate(); }
            protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); Heat(CloseBox.Contains(e.Location)); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Heat(false); }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button != MouseButtons.Left || CloseBox.Contains(e.Location) || FindForm() == null) return;
                Native.ReleaseCapture();
                Native.SendMessage(FindForm().Handle, 0xA1, new IntPtr(2), IntPtr.Zero); // WM_NCLBUTTONDOWN auf die Titelleiste
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                if (e.Button == MouseButtons.Left && CloseBox.Contains(e.Location)) FindForm()?.Close();
            }
        }
    }

    /// <summary>Kontrollkästchen, das im neuen Stil als Schalter erscheint und seinen Platz selbst berechnet.</summary>
    internal sealed class Toggle : CheckBox
    {
        public override Size GetPreferredSize(Size proposedSize) { return Modern.On && Text.Length > 0 ? Modern.SwitchSize(this, proposedSize) : base.GetPreferredSize(proposedSize); }
        protected override void OnDpiChangedAfterParent(EventArgs e) { base.OnDpiChangedAfterParent(e); if (AutoSize) Parent?.PerformLayout(this, nameof(Font)); }
    }
}
