using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Zeigt das gewählte Design und öffnet beim Anklicken die Galerie. Bedient sich im Code wie eine Auswahlliste.</summary>
    internal sealed class DesignBox : Button
    {
        private readonly string _none;
        private int _index = -1;
        public event EventHandler SelectedIndexChanged;
        /// <summary>Vor der Galerie: merken, was beim Abbrechen zurückkommen soll.</summary>
        public event Action Opening;
        /// <summary>Die Änderung ist das Zurücknehmen nach Abbrechen.</summary>
        public bool Restoring { get; private set; }

        /// <summary>none: zusätzlicher erster Punkt, etwa "wie die anderen".</summary>
        public DesignBox(string none = null)
        {
            _none = none;
            TextAlign = ContentAlignment.MiddleLeft; Height = 28; UseMnemonic = false;
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public int SelectedIndex
        {
            get => _index;
            set
            {
                if (_index == value) return;
                _index = value;
                if (value == int.MinValue) return; // nur Vorbereitung, damit dieselbe Nummer noch einmal gemeldet wird
                Text = _none != null && value <= 0 ? _none : Designs.Name(Design);
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public DockDesign Design => (DockDesign)Math.Max(0, _none == null ? _index : _index - 1);

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            int before = _index;
            bool picked = false;
            Opening?.Invoke();
            using (var form = new DesignGallery(_none, _index, i => { picked = true; SelectedIndex = i; }))
                if (form.ShowDialog(FindForm()) == DialogResult.OK || !picked) return;
            Restoring = true;
            _index = int.MinValue; // auch melden, wenn am Ende wieder dasselbe Design gewählt war
            SelectedIndex = before;
            Restoring = false;
        }
    }

    /// <summary>Alle Designs als kleine Bilder. Ein Klick zeigt das Design sofort am Dock, Abbrechen nimmt es zurück.</summary>
    internal sealed class DesignGallery : Form
    {
        private static readonly DockDesign[] ModernOnes = { DockDesign.Standard, DockDesign.Flat, DockDesign.Glow, DockDesign.Synthwave, DockDesign.Android, DockDesign.ChromeOs };
        private static readonly DockDesign[] AppleOnes = { DockDesign.Liquid, DockDesign.LiquidPhone, DockDesign.Aqua, DockDesign.BrushedMetal, DockDesign.Rhapsody, DockDesign.Platinum, DockDesign.System7 };
        private static readonly DockDesign[] WindowsOnes = { DockDesign.Windows11, DockDesign.Win10, DockDesign.Win8, DockDesign.Aero, DockDesign.VistaBasic, DockDesign.Plex, DockDesign.Slate, DockDesign.Jade, DockDesign.Luna, DockDesign.LunaOlive, DockDesign.LunaSilver, DockDesign.Royale, DockDesign.RoyaleNoir, DockDesign.Zune, DockDesign.MediaCenter, DockDesign.WinMe, DockDesign.Win2000, DockDesign.WinNT4, DockDesign.WinPlus, DockDesign.Win95, DockDesign.WinBob, DockDesign.Win31, DockDesign.Win1, DockDesign.Phone8, DockDesign.Phone7 };
        private static readonly DockDesign[] Others = { DockDesign.BeOS, DockDesign.NextStep, DockDesign.OS2, DockDesign.Amiga };

        /// <summary>Kommt von der App: eigene Designs speichern und zeigen.</summary>
        public static Action Changed;

        private readonly string _none;
        private readonly Action<int> _pick;
        private readonly Panel _page = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        private readonly List<DesignTile> _tiles = new List<DesignTile>();
        private readonly Button _edit, _delete, _save, _upload;
        private int _selected;
        private int Shift => _none == null ? 0 : 1;
        private OwnDesign Own => _selected < Shift ? null : OwnDesigns.Of((DockDesign)(_selected - Shift));

        public DesignGallery(string none, int selected, Action<int> pick)
        {
            _none = none; _pick = pick; _selected = Math.Max(0, selected);
            Dialogs.Setup(this, L.T("GalleryTitle"));
            StartPosition = FormStartPosition.CenterParent;
            SuspendLayout();
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(12, 8, 8, 4) };
            Button Small(string text, Action click)
            {
                var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(80, 28), Margin = new Padding(3, 3, 5, 3) };
                b.Click += (s, e) => click();
                bar.Controls.Add(b);
                return b;
            }
            Small(L.T("OwnDesignNew"), () => { DockDesign from = _selected < Shift ? DockDesign.Standard : (DockDesign)(_selected - Shift); Edit(OwnDesigns.From(from), true); });
            _edit = Small(L.T("OwnDesignEdit"), () => Edit(Own.Copy(), false));
            _delete = Small(L.T("TaskDelete"), Delete);
            _save = Small(L.T("OwnDesignSave"), Save2);
            Small(L.T("OwnDesignLoad"), Load2);
            if (!Policy.Current.IsOff(Policy.NoteSharing)) _upload = Small(L.T("UploadButton"), () => { using (var form = new DesignUploadForm(Own)) form.ShowDialog(this); });
            Small(L.T("TimeTravel") + "…", Travel);
            Fill();
            Controls.Add(_page);
            Controls.Add(bar);
            Controls.Add(Dialogs.OkCancel(this));
            ClientSize = new Size(7 * (DesignTile.W + 6) + 40, Math.Min(none == null ? 680 : 790, Screen.FromPoint(Cursor.Position).WorkingArea.Height * 96 / DeviceDpi - 130));
            ThemedControls.Apply(this);
            ResumeLayout(true);
            Shown += (s, e) => ToChosen();
        }

        private void ToChosen() { DesignTile now = _tiles.Find(t => t.Chosen); if (now != null) { now.Select(); _page.ScrollControlIntoView(now); } }

        private void Fill()
        {
            foreach (Control c in _page.Controls.Cast<Control>().ToList()) c.Dispose();
            _tiles.Clear();
            var rows = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Location = new Point(LogicalToDeviceUnits(12), LogicalToDeviceUnits(4)), Padding = new Padding(0, 0, 0, 8) };
            FlowLayoutPanel flow = null;
            void Row() { flow = new FlowLayoutPanel { AutoSize = true, MaximumSize = new Size(LogicalToDeviceUnits(7 * (DesignTile.W + 6)), 0), Margin = Padding.Empty }; rows.Controls.Add(flow); }
            void Tile(int index, DockDesign? design, string text)
            {
                var tile = new DesignTile(design, text) { Index = index, Chosen = index == _selected, Size = LogicalToDeviceUnits(new Size(DesignTile.W, DesignTile.H)) };
                tile.Click += (s, e) => { foreach (DesignTile o in _tiles) o.Chosen = o == tile; _selected = index; Enable(); _pick(index); };
                tile.DoubleClick += (s, e) => DialogResult = DialogResult.OK;
                _tiles.Add(tile);
                flow.Controls.Add(tile);
            }
            void Group(string title, IEnumerable<DockDesign> designs)
            {
                rows.Controls.Add(Dialogs.Heading(title));
                Row();
                foreach (DockDesign d in designs) Tile((int)d + Shift, d, Designs.Name(d));
            }
            if (_none != null) { Row(); Tile(0, null, _none); }
            if (OwnDesigns.All.Count > 0) Group(L.T("GalleryOwn"), OwnDesigns.All.OrderBy(o => o.Name, StringComparer.CurrentCultureIgnoreCase).Select(o => o.Value));
            Group(L.T("GalleryModern"), ModernOnes);
            Group(L.T("GalleryWindows"), WindowsOnes);
            Group(L.T("GalleryApple"), AppleOnes);
            Group(L.T("GalleryLinux"), MoreLooks.Linux);
            Group(L.T("GalleryOthers"), Others.Concat(MoreLooks.Classics).Concat(Scenes.Systems));
            Group(L.T("GalleryPlaces"), Scenes.Places);
            Group(L.T("GalleryThings"), Scenes.Things);
            Group(L.T("GalleryArts"), Scenes.Arts);
            Group(L.T("GalleryFeasts"), Scenes.Feasts.Append(DockDesign.Carnival));
            Group(L.T("GalleryFantasy"), MoreLooks.Fantasy.Where(d => d != DockDesign.Carnival));
            _page.Controls.Add(rows);
            Enable();
        }

        private void Enable() { _edit.Enabled = _delete.Enabled = _save.Enabled = Own != null; if (_upload != null) _upload.Enabled = Own != null; }

        private void Renew(int select)
        {
            _selected = select;
            Changed();
            Fill();
            ThemedControls.Apply(this);
            ToChosen();
            _pick(int.MinValue); // auch melden, wenn die Nummer gleich geblieben ist
            _pick(select);
        }

        private void Edit(OwnDesign design, bool isNew)
        {
            int before = _selected, index = (int)design.Value + Shift;
            OwnDesigns.Editing = design;
            void Show2() { _pick(int.MinValue); _pick(index); }
            Show2();
            bool ok;
            try { using (var form = new OwnDesignForm(design, Show2)) ok = form.ShowDialog(this) == DialogResult.OK; }
            finally { OwnDesigns.Editing = null; }
            if (!ok) { _pick(int.MinValue); _pick(before); return; }
            design.Tidy();
            if (isNew) OwnDesigns.All.Add(design);
            else OwnDesigns.All[OwnDesigns.All.FindIndex(o => o.Id == design.Id)] = design;
            Renew(index);
        }

        private void Delete()
        {
            OwnDesign own = Own;
            if (ChoiceForm.Ask(this, L.T("GalleryTitle"), L.T("OwnDesignDeleteAsk", own.Name), L.T("TaskDelete"), L.T("Cancel")) != 0) return;
            OwnDesigns.All.Remove(own);
            Renew((int)own.Base + Shift);
        }

        private void Travel()
        {
            int before = _selected;
            using (var form = new TimeTravelForm(before < Shift ? DockDesign.Standard : (DockDesign)(before - Shift), d => _pick((int)d + Shift)))
                _selected = form.ShowDialog(this) == DialogResult.OK ? (int)form.Design + Shift : before;
            for (int i = 0; i < _tiles.Count; i++) _tiles[i].Chosen = _tiles[i].Index == _selected;
            _pick(int.MinValue); _pick(_selected);
            Enable();
            ToChosen();
        }

        private void Save2()
        {
            using (var dialog = new SaveFileDialog { FileName = string.Join("-", Own.Name.Split(System.IO.Path.GetInvalidFileNameChars())) + OwnDesigns.Extension, Filter = "GirAncora Design|*" + OwnDesigns.Extension })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try { OwnDesigns.Write(dialog.FileName, Own); }
                catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException) { Dialogs.Error(this, ex.Message); }
            }
        }

        private void Load2()
        {
            using (var dialog = new OpenFileDialog { Filter = "GirAncora Design|*" + OwnDesigns.Extension })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                OwnDesign design = OwnDesigns.Read(dialog.FileName);
                if (design == null) { Dialogs.Error(this, L.T("OwnDesignBad")); return; }
                design = OwnDesigns.Add(design);
                if (design != null) Renew((int)design.Value + Shift);
            }
        }
    }

    /// <summary>Ein Design als Bild mit Namen.</summary>
    internal sealed class DesignTile : Button
    {
        public const int W = 112, H = 114;
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public int Index { get; set; }
        private readonly DockDesign? _design;
        private Bitmap _image;
        private bool _chosen;

        public DesignTile(DockDesign? design, string text)
        {
            _design = design;
            Text = text; UseMnemonic = false;
            Size = new Size(W, H); Margin = new Padding(3);
            AccessibleRole = AccessibleRole.RadioButton;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, true);
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool Chosen { get => _chosen; set { if (_chosen == value) return; _chosen = value; AccessibleDescription = value ? L.T("GalleryChosen") : null; Invalidate(); } }

        /// <summary>Eingabe wählt und bestätigt, die Leertaste wählt nur.</summary>
        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData != Keys.Enter) return base.ProcessDialogKey(keyData);
            PerformClick();
            if (FindForm() is Form form) form.DialogResult = DialogResult.OK;
            return true;
        }

        protected override void Dispose(bool disposing) { if (disposing) _image?.Dispose(); base.Dispose(disposing); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float f = DeviceDpi / 96f;
            Color back = Parent?.BackColor ?? BackColor, text = Parent?.ForeColor ?? ForeColor, accent = ThemedControls.Current?.Accent ?? SystemColors.Highlight;
            bool hot = ClientRectangle.Contains(PointToClient(Cursor.Position));
            g.Clear(back);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_chosen || hot || Focused) Modern.Box(g, ClientRectangle, (int)(8 * f), Contrast.Mix(back, _chosen ? accent : text, _chosen ? 0.16f : 0.06f), _chosen || Focused ? accent : Contrast.Mix(back, text, 0.2f));
            int size = (int)(68 * f);
            if (_image == null || _image.Width != size) { _image?.Dispose(); _image = Draw(_design, size); }
            g.DrawImage(_image, (Width - size) / 2, (int)(7 * f), size, size);
            var r = new Rectangle((int)(3 * f), (int)(77 * f), Width - (int)(6 * f), Height - (int)(79 * f));
            TextRenderer.DrawText(g, Text, Font, r, text, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        internal static Bitmap Draw(DockDesign? design, int size)
        {
            var image = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(image))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var all = new Rectangle(0, 0, size, size);
                // Ein Stück bunter Hintergrund, damit Glas als Glas zu erkennen ist
                using (GraphicsPath p = Modern.Round(new Rectangle(0, 0, size - 1, size - 1), size / 7))
                using (var sky = new LinearGradientBrush(all, Color.FromArgb(0x3E, 0x7C, 0xB8), Color.FromArgb(0xC8, 0x5A, 0x86), 50f)) { g.FillPath(sky, p); g.SetClip(p); }
                using (var spot = new SolidBrush(Color.FromArgb(120, 0xF2, 0xB2, 0x5A))) g.FillEllipse(spot, size * 0.05f, size * 0.5f, size * 0.6f, size * 0.6f);
                if (design == null)
                {
                    using (var font = new Font("Segoe UI", size * 0.42f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString("=", font, Brushes.White, all, f);
                    return image;
                }
                DockDesign d = design.Value;
                Palette dock = Designs.Colors(Palette.Read(new Settings()), d), hub = Designs.HubColors(d) ?? dock;
                float s = size / 210f, opacity = 1 - Designs.Transparency(d) / 100f, radius = size * 0.43f, c = size / 2f;
                var r = new RectangleF(c - radius, c - radius, radius * 2, radius * 2);
                using (var fill = new SolidBrush(Color.FromArgb((int)(255 * opacity), dock.Back))) g.FillEllipse(fill, r);
                Designs.Surface(g, d, r, dock, opacity, s);
                g.TranslateTransform(c, c);
                float inner = radius * 0.40f;
                using (var fill = new SolidBrush(d == DockDesign.Flat ? Contrast.Mix(dock.Back, dock.Text, 0.08f) : hub.Back)) if (hub != dock || d == DockDesign.Flat || d == DockDesign.Glow) g.FillEllipse(fill, -inner, -inner, inner * 2, inner * 2);
                Designs.Hub(g, d, inner, hub, s * 1.4f, false);
                Color[] colors = { Color.FromArgb(0xF0, 0xB4, 0x1E), Color.FromArgb(0xDC, 0x3C, 0x34), Color.FromArgb(0x2A, 0x9D, 0x5C), Color.FromArgb(0x2A, 0x6E, 0xDC), Color.FromArgb(0x8A, 0x4F, 0xC8), Color.FromArgb(0x1A, 0x9A, 0x9A) };
                float dot = radius * 0.23f, way = radius * 0.70f;
                for (int i = 0; i < colors.Length; i++)
                {
                    double a = -Math.PI / 2 + i * Math.PI * 2 / colors.Length;
                    var at = new RectangleF((float)Math.Cos(a) * way - dot / 2, (float)Math.Sin(a) * way - dot / 2, dot, dot);
                    using (var brush = new SolidBrush(colors[i])) { IconShapes.Current = OwnDesigns.Of(d)?.Icons ?? IconShape.Original; if (Designs.IsRetro(OwnDesigns.BaseOf(d)) && IconShapes.Current == IconShape.Original) g.FillRectangle(brush, at); else if (IconShapes.Current == IconShape.Original) g.FillEllipse(brush, at); else using (GraphicsPath shape = IconShapes.Path(at, 0)) g.FillPath(brush, shape); }
                }
            }
            return image;
        }
    }
}
