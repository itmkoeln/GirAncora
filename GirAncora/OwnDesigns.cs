using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Form der Symbole im Dock; Original lässt sie, wie die Programme sie mitbringen.</summary>
    public enum IconShape { Original, Circle, Rounded, Square }

    /// <summary>
    /// Selbst gestaltetes Design auf der Grundlage eines vorhandenen. Als DockDesign ist es eine Zahl ab 1000, damit alles, was mit
    /// Designs umgeht, ohne Sonderweg funktioniert; gespeichert werden Vorlage und Nummer getrennt.
    /// </summary>
    public class OwnDesign
    {
        [XmlAttribute] public int Id { get; set; }
        [XmlAttribute] public string Name { get; set; } = "";
        [XmlAttribute] public DockDesign Base { get; set; }
        /// <summary>Farben als 0xRRGGBB.</summary>
        [XmlAttribute] public int Back { get; set; }
        [XmlAttribute] public int Accent { get; set; }
        [XmlAttribute] public int Hub { get; set; }
        /// <summary>Rand und Glanz der Vorlage behalten; sonst gelten die drei Werte darunter.</summary>
        [XmlAttribute] public bool BaseEdge { get; set; } = true;
        [XmlAttribute] public int Border { get; set; } = 2;
        [XmlAttribute] public int BorderColor { get; set; } = 0xFFFFFF;
        [XmlAttribute] public int Gloss { get; set; } = 40;
        [XmlAttribute, DefaultValue(IconShape.Original)] public IconShape Icons { get; set; }

        public OwnDesign Copy() { return (OwnDesign)MemberwiseClone(); }
        [XmlIgnore] internal DockDesign Value => (DockDesign)(OwnDesigns.First + Id);

        /// <summary>Werte aus Dateien in den erlaubten Bereich bringen.</summary>
        internal void Tidy()
        {
            Name = new string((Name ?? "").Where(c => !char.IsControl(c)).Take(40).ToArray()).Trim();
            if (Name.Length == 0) Name = L.T("OwnDesignName");
            if (!Enum.IsDefined(Base)) Base = DockDesign.Standard;
            if (!Enum.IsDefined(Icons)) Icons = IconShape.Original;
            Back &= 0xFFFFFF; Accent &= 0xFFFFFF; Hub &= 0xFFFFFF; BorderColor &= 0xFFFFFF;
            Border = Math.Clamp(Border, 0, 12); Gloss = Math.Clamp(Gloss, 0, 100);
        }
    }

    internal static class OwnDesigns
    {
        public const int First = 1000;
        public const string Extension = ".girdesign";
        private const int Most = 60;

        /// <summary>Wird gerade bearbeitet und deshalb schon so gezeigt.</summary>
        public static OwnDesign Editing;

        public static List<OwnDesign> All => Features.Settings?.Invoke()?.OwnDesignList ?? new List<OwnDesign>();
        public static bool Is(DockDesign d) { return (int)d >= First; }
        public static OwnDesign Of(DockDesign d) { return !Is(d) ? null : Editing != null && Editing.Value == d ? Editing : All.Find(o => o.Value == d); }
        /// <summary>Vorlage eines eigenen Designs; ein gelöschtes wird zum Standard.</summary>
        public static DockDesign BaseOf(DockDesign d) { return !Is(d) ? d : Of(d)?.Base ?? DockDesign.Standard; }

        /// <summary>Neu auf Grundlage dessen, was gerade gewählt ist.</summary>
        public static OwnDesign From(DockDesign d)
        {
            if (Of(d) is OwnDesign other) { OwnDesign copy = other.Copy(); copy.Id = NextId(); copy.Name = FreeName(other.Name); return copy; }
            d = BaseOf(d);
            Palette p = Designs.Colors(Palette.Read(Features.Settings()), d), hub = Designs.HubColors(d) ?? p;
            return new OwnDesign { Id = NextId(), Name = FreeName(Designs.Name(d)), Base = d, Back = Rgb(p.Back), Accent = Rgb(p.Accent), Hub = Rgb(hub == p ? Contrast.Mix(p.Back, p.Text, 0.07f) : hub.Back) };
        }

        private static int Rgb(Color c) { return c.ToArgb() & 0xFFFFFF; }
        private static int NextId() { return All.Count == 0 ? 1 : All.Max(o => o.Id) + 1; }
        private static string FreeName(string name)
        {
            string stem = name; int n = 2;
            while (All.Any(o => o.Name.Equals(name, StringComparison.CurrentCultureIgnoreCase)) || Enum.GetValues(typeof(DockDesign)).Cast<DockDesign>().Any(d => Designs.Name(d) == name)) name = stem + " " + n++;
            return name;
        }

        /// <summary>Gleiches Design schon da? Sonst unter neuer Nummer aufnehmen.</summary>
        public static OwnDesign Add(OwnDesign d)
        {
            d.Tidy();
            OwnDesign same = All.Find(o => { OwnDesign c = o.Copy(); c.Id = d.Id; return Text(c) == Text(d); });
            if (same != null) return same;
            if (All.Count >= Most) return null;
            d.Id = NextId(); d.Name = FreeName(d.Name);
            All.Add(d);
            return d;
        }

        private static string Text(OwnDesign d) { using (var w = new StringWriter()) { new XmlSerializer(typeof(OwnDesign)).Serialize(w, d); return w.ToString(); } }
        public static void Write(string file, OwnDesign d) { File.WriteAllText(file, Text(d), new UTF8Encoding(false)); }

        /// <summary>null, wenn es keine Design-Datei ist. Sie enthält nur Name, Zahlen und Farben, nichts Ausführbares.</summary>
        public static OwnDesign Read(string file)
        {
            try
            {
                if (new FileInfo(file).Length > 64 * 1024) return null;
                using (var reader = XmlReader.Create(new StringReader(File.ReadAllText(file)), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
                {
                    var d = (OwnDesign)new XmlSerializer(typeof(OwnDesign)).Deserialize(reader);
                    d.Tidy();
                    return d;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is XmlException) { return null; }
        }

        // ------------------------------------------------------------------ Zeichnen

        public static Palette Colors(OwnDesign o) { return Xp.Make(Palette.Rgb(o.Back), Palette.Rgb(o.Accent)); }
        public static Palette HubColors(OwnDesign o) { return Xp.Make(Palette.Rgb(o.Hub), Palette.Rgb(o.Accent)); }

        /// <summary>Eigener Glanz und Rand für Fläche und Mitte.</summary>
        public static void Edge(Graphics g, OwnDesign o, RectangleF r, float s, float share)
        {
            if (o.Gloss > 0)
                Designs.InEllipse(g, r, () =>
                {
                    int a = (int)(1.7f * o.Gloss);
                    using (var path = new GraphicsPath())
                    {
                        path.AddRectangle(new RectangleF(r.X, r.Y, r.Width, r.Height * 0.38f));
                        path.AddEllipse(r.X - r.Width * 0.25f, r.Y + r.Height * 0.25f, r.Width * 1.5f, r.Height * 0.26f);
                        path.FillMode = FillMode.Winding;
                        using (var brush = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height * 0.52f + 2), Color.FromArgb(a, Color.White), Color.FromArgb(a / 6, Color.White), 90f)) g.FillPath(brush, path);
                    }
                });
            float w = o.Border * s * share;
            if (w > 0) using (var pen = new Pen(Palette.Rgb(o.BorderColor), w)) g.DrawEllipse(pen, Designs.Grow(r, -w / 2 + 0.5f));
        }
    }

    /// <summary>Form der Kacheln und Symbole. Current gilt für das Dock, das gerade gezeichnet wird.</summary>
    internal static class IconShapes
    {
        [ThreadStatic] public static IconShape Current;

        /// <summary>Kachel; usual = Eckenradius, wenn das Design keine Form vorgibt.</summary>
        public static GraphicsPath Path(RectangleF r, float usual)
        {
            var path = new GraphicsPath();
            if (Current == IconShape.Circle) { path.AddEllipse(r); return path; }
            float d = 2 * (Current == IconShape.Square ? 0 : Current == IconShape.Rounded ? r.Width * 0.22f : usual);
            if (d <= 0) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90); path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>
        /// Symbol in der gewählten Form. Was seine Fläche ohnehin füllt, wird zugeschnitten; ein freies Motiv kommt etwas kleiner auf eine Kachel.
        /// </summary>
        public static void Draw(Graphics g, IconImage icon, RectangleF box, int size, float opacity)
        {
            var r = RectangleF.Inflate(box, -box.Width * 0.03f, -box.Width * 0.03f);
            using (GraphicsPath path = Path(r, 0))
            {
                if (icon.Fills)
                {
                    Bitmap full = icon.Scaled(size);
                    using (var attr = new System.Drawing.Imaging.ImageAttributes())
                    {
                        attr.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = opacity });
                        attr.SetWrapMode(WrapMode.TileFlipXY);
                        using (var brush = new TextureBrush(full, new Rectangle(0, 0, full.Width, full.Height), attr))
                        {
                            float cut = full.Width * 0.05f, f = r.Width / (full.Width - 2 * cut); // abgerundete Ecken des Originals fallen weg
                            brush.TranslateTransform(r.X - cut * f, r.Y - cut * f);
                            brush.ScaleTransform(f, f);
                            g.FillPath(brush, path);
                        }
                    }
                    return;
                }
                Color light = Color.FromArgb(0xF6, 0xF6, 0xF6), dark = Color.FromArgb(0x2B, 0x2D, 0x33);
                using (var brush = new SolidBrush(Color.FromArgb((int)(255 * opacity), icon.VisibleShare(light) >= Math.Min(0.5, icon.VisibleShare(dark)) ? light : dark))) g.FillPath(brush, path);
                using (var line = new Pen(Color.FromArgb((int)(38 * opacity), Color.Black), Math.Max(1, box.Width * 0.012f))) g.DrawPath(line, path);
                float share = Current == IconShape.Circle ? 0.64f : 0.74f;
                Bitmap small = icon.Scaled((int)Math.Round(size * share));
                var inner = new RectangleF(box.X + box.Width * (1 - share) / 2, box.Y + box.Height * (1 - share) / 2, box.Width * share, box.Height * share);
                using (var attr = new System.Drawing.Imaging.ImageAttributes())
                {
                    attr.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = opacity });
                    g.DrawImage(small, Rectangle.Round(inner), 0, 0, small.Width, small.Height, GraphicsUnit.Pixel, attr);
                }
            }
        }
    }

    internal sealed class Pick { public object Value { get; set; } public string Text { get; set; } public override string ToString() { return Text; } }

    /// <summary>Eigenes Design bearbeiten. Jede Änderung ist sofort am Dock und in der Vorschau zu sehen.</summary>
    internal sealed class OwnDesignForm : Form
    {
        private readonly OwnDesign _design;
        private readonly Action _changed;
        private readonly DrawBox _preview;
        private bool _loading = true;

        public OwnDesignForm(OwnDesign design, Action changed)
        {
            _design = design; _changed = changed;
            Dialogs.Setup(this, L.T("OwnDesignTitle"));
            StartPosition = FormStartPosition.CenterParent;
            SuspendLayout();
            _preview = new DrawBox(220, 220, L.T("OwnDesignPreview"), (g, u, s, p) => Preview(g, (int)(220 * u), u)) { Margin = new Padding(8, 8, 16, 8) };
            TableLayoutPanel t = Dialogs.Table(2);
            t.Dock = DockStyle.None;
            int row = 0;
            void Add(string caption, Control c) { if (caption != null) { t.Controls.Add(Dialogs.Caption(caption), 0, row); t.Controls.Add(c, 1, row); } else { t.Controls.Add(c, 0, row); t.SetColumnSpan(c, 2); } row++; }

            var name = new TextBox { Text = design.Name, Width = 210, MaxLength = 40 };
            name.TextChanged += (s, e) => design.Name = name.Text;
            Add(L.T("Name"), name);
            var bases = Enum.GetValues(typeof(DockDesign)).Cast<DockDesign>().Select(d => new Pick { Value = d, Text = Designs.Name(d) }).ToArray();
            var from = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210, DisplayMember = "Text" };
            from.Items.AddRange(bases);
            from.SelectedIndex = Array.FindIndex(bases, b => (DockDesign)b.Value == design.Base);
            Add(L.T("OwnDesignBase"), from);
            Button back = ColorButton(design.Back, v => design.Back = v), accent = ColorButton(design.Accent, v => design.Accent = v), hub = ColorButton(design.Hub, v => design.Hub = v);
            Add(L.T("OwnDesignBack"), back); Add(L.T("OwnDesignHub"), hub); Add(L.T("CustomAccent"), accent);
            from.SelectedIndexChanged += (s, e) =>
            {
                // Eine andere Vorlage bringt ihre Farben mit
                OwnDesign fresh = OwnDesigns.From((DockDesign)((Pick)from.SelectedItem).Value);
                design.Base = fresh.Base;
                back.BackColor = Palette.Rgb(fresh.Back); hub.BackColor = Palette.Rgb(fresh.Hub); accent.BackColor = Palette.Rgb(fresh.Accent);
                Show2();
            };

            var keep = new CheckBox { Text = L.T("OwnDesignBaseEdge"), AutoSize = true, Checked = design.BaseEdge, Margin = new Padding(3, 10, 3, 3) };
            Add(null, keep);
            var border = new NumericUpDown { Minimum = 0, Maximum = 12, Value = design.Border, Width = 70 };
            border.ValueChanged += (s, e) => { design.Border = (int)border.Value; Show2(); };
            Button edge = ColorButton(design.BorderColor, v => design.BorderColor = v);
            var gloss = new TrackBar { Minimum = 0, Maximum = 100, Value = design.Gloss, TickStyle = TickStyle.None, SmallChange = 5, LargeChange = 20, Width = 210, AutoSize = false, Height = 28, AccessibleName = L.T("OwnDesignGloss") };
            gloss.ValueChanged += (s, e) => { design.Gloss = gloss.Value; Show2(); };
            Add(L.T("OwnDesignBorder"), border); Add(L.T("OwnDesignBorderColor"), edge); Add(L.T("OwnDesignGloss"), gloss);
            void Enable() { border.Enabled = edge.Enabled = gloss.Enabled = !keep.Checked; }
            keep.CheckedChanged += (s, e) => { design.BaseEdge = keep.Checked; Enable(); Show2(); };
            Enable();

            var shapes = new[] { new Pick { Value = IconShape.Original, Text = L.T("IconShapeOriginal") }, new Pick { Value = IconShape.Circle, Text = L.T("IconShapeCircle") }, new Pick { Value = IconShape.Rounded, Text = L.T("IconShapeRounded") }, new Pick { Value = IconShape.Square, Text = L.T("IconShapeSquare") } };
            var shape = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210, DisplayMember = "Text" };
            shape.Items.AddRange(shapes);
            shape.SelectedIndex = (int)design.Icons;
            shape.SelectedIndexChanged += (s, e) => { design.Icons = (IconShape)shape.SelectedIndex; Show2(); };
            Add(L.T("IconShape"), shape);
            Add(null, new Label { Text = L.T("OwnDesignHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(400, 0), Margin = new Padding(3, 8, 3, 6) });

            var both = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Padding = new Padding(8, 6, 8, 6), Dock = DockStyle.Fill };
            both.Controls.Add(_preview); both.Controls.Add(t);
            Controls.Add(both);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            _loading = false;
            Shown += (s, e) => name.SelectAll();
        }

        private void Show2() { if (_loading) return; _preview.Invalidate(); _changed(); }

        private Button ColorButton(int rgb, Action<int> set)
        {
            var button = new Button { Tag = "farbe", Width = 80, Height = 26, BackColor = Palette.Rgb(rgb), FlatStyle = FlatStyle.Flat };
            button.BackColorChanged += (s, e) => { set(button.BackColor.ToArgb() & 0xFFFFFF); Show2(); };
            button.Click += (s, e) =>
            {
                using (var dialog = new ColorDialog { Color = button.BackColor, FullOpen = true })
                    if (dialog.ShowDialog(this) == DialogResult.OK) button.BackColor = dialog.Color;
            };
            return button;
        }

        private void Preview(Graphics g, int size, float u)
        {
            using (Bitmap image = DesignTile.Draw(_design.Value, size)) { GraphicsState state = g.Save(); g.ResetTransform(); g.DrawImage(image, 0, 0, size, size); g.Restore(state); }
        }
    }
}
