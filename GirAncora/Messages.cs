using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Meldung oder Ja-Nein-Frage im Stil der übrigen Dialoge. Strg+C kopiert den Text wie bei Windows.</summary>
    internal sealed class MessageForm : Form
    {
        private MessageForm(string title, string text, bool question, bool yes = false)
        {
            Dialogs.Setup(this, title);
            SuspendLayout();
            var t = Dialogs.Table(2);
            t.Controls.Add(new Sign { Size = new Size(36, 36), Margin = new Padding(3, 4, 14, 4), Question = question }, 0, 0);
            t.Controls.Add(new Label { Text = text, AutoSize = true, MaximumSize = new Size(430, 0), MinimumSize = new Size(250, 0), Margin = new Padding(3, 6, 3, 14), UseMnemonic = false }, 1, 0);
            Controls.Add(t);
            var row = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(10) };
            if (Modern.On) row.Paint += (s, e) => { using (var pen = new Pen(Modern.Line)) e.Graphics.DrawLine(pen, 0, 0, row.Width, 0); };
            Button Add(string caption, DialogResult result) { var b = new Button { Text = caption, DialogResult = result, AutoSize = true, MinimumSize = new Size(96, 28) }; row.Controls.Add(b); return b; }
            Button first;
            if (question)
            {
                // Rückfragen betreffen fast immer Endgültiges oder Vertrauen: Enter antwortet deshalb sonst mit Nein.
                Button no = Add(L.T("No"), DialogResult.No);
                Button agree = Add(L.T("Yes"), DialogResult.Yes);
                CancelButton = no; AcceptButton = yes ? agree : no; first = yes ? agree : no;
            }
            else { Button ok = Add(L.T("Ok"), DialogResult.OK); AcceptButton = CancelButton = first = ok; }
            Controls.Add(row);
            KeyPreview = true;
            KeyDown += (s, e) => { if (!e.Control || e.KeyCode != Keys.C) return; try { Clipboard.SetText(text); } catch (System.Runtime.InteropServices.ExternalException) { } };
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            Shown += (s, e) => { Native.MessageBeep(question ? 0x20 : 0x30); Native.ForceForeground(Handle); first.Select(); };
        }

        private sealed class Sign : Control
        {
            [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public bool Question { get; set; }
            public Sign() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); SetStyle(ControlStyles.Selectable, false); TabStop = false; }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                Color c = Question ? ThemedControls.Current?.Accent ?? SystemColors.Highlight : Color.FromArgb(0xE0, 0x8A, 0x12);
                using (var fill = new SolidBrush(Color.FromArgb(38, c))) g.FillEllipse(fill, 1, 1, Width - 3, Height - 3);
                using (var pen = new Pen(c, Math.Max(1.5f, Width / 22f))) g.DrawEllipse(pen, 1, 1, Width - 3, Height - 3);
                using (var font = new Font("Segoe UI", Height * 0.52f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var brush = new SolidBrush(c)) using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(Question ? "?" : "!", font, brush, new RectangleF(0, 0, Width, Height), f);
            }
        }

        private static DialogResult Show(IWin32Window owner, MessageForm form)
        {
            using (form)
            {
                // Ohne sichtbares Elternfenster in die Mitte des Bildschirms
                if (owner is Control c && c.IsHandleCreated && c.Visible && !(c is DockForm)) form.StartPosition = FormStartPosition.CenterParent;
                return form.ShowDialog(owner);
            }
        }

        public static void Tell(IWin32Window owner, string text) { Show(owner, new MessageForm(L.T("ErrorTitle"), text, false)); }
        public static bool Ask(IWin32Window owner, string title, string text, bool yes = false) { return Show(owner, new MessageForm(title, text, true, yes)) == DialogResult.Yes; }
    }

    /// <summary>Zeichen aus der Symbolschrift von Windows vor den Menüpunkten.</summary>
    internal static class MenuGlyphs
    {
        private static readonly string FontName = new[] { "Segoe Fluent Icons", "Segoe MDL2 Assets" }.FirstOrDefault(n => FontFamily.Families.Any(f => f.Name == n));
        private static Dictionary<string, char> _map;
        private static string _language;
        private static Font _font;

        private static Dictionary<string, char> Build()
        {
            var m = new Dictionary<string, char>();
            void Add(string text, char glyph) { m[text.Replace("&", "&&")] = glyph; }
            Add(L.T("AddMenu"), '\uE710'); Add(L.T("GroupMenu"), '\uE8F4'); Add(L.T("DocksMenu"), '\uE8A9'); Add(L.T("LayoutsMenu"), '\uE7C4');
            Add(L.T("KeepInFront"), '\uE718'); Add(L.T("KeepBehind"), '\uE77A'); Add(L.T("SettingsMenu"), '\uE713'); Add(L.T("DataMenu"), '\uE74E');
            Add(L.T("HelpMenu"), '\uE897'); Add(L.T("Hide"), '\uED1A'); Add(L.T("ExitApp"), '\uE7E8'); Add(L.T("Exit"), '\uE7E8');
            Add(L.T("Open"), '\uE8E5'); Add(L.T("NewWindow"), '\uE78B'); Add(L.T("RunAsAdmin"), '\uE7EF'); Add(L.T("MoveWindow"), '\uE7F4');
            Add(L.T("ShowInExplorer"), '\uEC50'); Add(L.T("MoveToDock"), '\uE8DE'); Add(L.T("RecentShow"), '\uE81C'); Add(L.T("PlaceRemember"), '\uE840'); Add(L.T("PlaceForget"), '\uE77A');
            Add(L.T("ChangeIcon"), '\uE8B9'); Add(L.T("PropertiesMenu"), '\uE946'); Add(L.T("Remove"), '\uE74D'); Add(L.T("AddToDock"), '\uE710'); Add(L.T("StartAll"), '\uE768');
            Add(L.T("AddAppMenu"), '\uE71D'); Add(L.T("AddFileMenu"), '\uE8A5'); Add(L.T("AddFolderMenu"), '\uE8B7'); Add(L.T("AddUrlMenu"), '\uE774'); Add(L.T("NewGroupMenu"), '\uE8F4'); Add(L.T("ServerMenu"), '\uE977'); Add(L.T("ServerCheck"), '\uE839');
            Add(L.T("SequenceMenu"), '\uE768'); Add(L.T("SystemMenu"), '\uE7E8'); Add(L.T("HelpersMenu"), '\uE90F'); Add(L.T("AboutMenu"), '\uE946'); Add(L.T("ReportMenu"), '\uEBE8');
            Add(L.T("NewsMenu"), '\uE734'); Add(L.T("LayoutSaveMenu"), '\uE74E'); Add(L.T("LayoutEditMenu"), '\uE70F'); Add(L.T("DockNewMenu"), '\uE710'); Add(L.T("DocksEdit"), '\uE70F');
            Add(L.T("DockShare"), '\uE72D'); Add(L.T("DockImportMenu"), '\uE8B5'); Add(L.T("MonitorsMenu"), '\uE7F4'); Add(L.T("SysEmptyBin"), '\uE74D'); Add(L.T("PageAgendaMenu"), '\uE713');
            Add(L.T("DrivesMenu"), '\uEDA2'); Add(L.T("DriveEject"), '\uF847'); Add(L.T("DriveReconnect"), '\uE72C'); Add(L.T("DriveRename"), '\uE70F'); Add(L.T("DrivePin"), '\uE718'); Add(L.T("DriveHide"), '\uED1A'); Add(L.T("DriveUnhide"), '\uE890'); Add(L.T("DrivesSettings"), '\uE713');
            Add(L.T("ShowDock"), '\uE8A9'); Add(L.T("OpenDataFolder"), '\uE8B7');
            return m;
        }

        /// <summary>Zeichnet das Zeichen in den Rand links; angehakte Punkte behalten ihren Haken.</summary>
        public static void Draw(Graphics g, ToolStripItem item, Color color)
        {
            if (FontName == null || item.Text == null || (item as ToolStripMenuItem)?.Checked == true) return;
            string language = L.Culture.Name;
            if (_map == null || _language != language) { _map = Build(); _language = language; }
            if (!_map.TryGetValue(item.Text, out char glyph)) return;
            float size = item.Height * 0.52f;
            if (_font == null || _font.Size != size) _font = new Font(FontName, size, FontStyle.Regular, GraphicsUnit.Pixel); // je Skalierung einmal
            TextRenderer.DrawText(g, glyph.ToString(), _font, new Rectangle(0, 0, (int)(item.Height * 1.15f), item.Height), color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }
}
