using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Zweite Ziele, Lücken, Listen, eigenes Bild und eigene Aufgaben der Mitte.</summary>
    internal sealed partial class DockForm
    {
        private string _hubFile;
        private Bitmap _hubPicture;
        private int _hubTurn;
        private DateTime _taskAt;
        private TaskItem _task;

        /// <summary>Das zweite Ziel eines Symbols, ausgelöst mit Strg oder der mittleren Taste.</summary>
        private void StartOther(DockItem item, string target)
        {
            if (Locks.Closed(item)) { Locks.Ask(this, item, () => StartOther(item, target)); return; }
            Launch(new DockItem { Name = item.Name, Target = target, Browser = DockItem.IsWebAddress(target) ? item.Browser : null }, false);
        }

        /// <summary>Gibt den Tastaturfokus an das vorige Fenster zurück, damit gesendete Tasten dort ankommen.</summary>
        internal void LetGo() { if (HasFocus && _giveBack != IntPtr.Zero) { Native.ForceForeground(_giveBack); _giveBack = IntPtr.Zero; } }

        private void OpenAsList(DockItem item)
        {
            void Show(List<DockItem> items)
            {
                var menu = new ContextMenuStrip(); ThemedControls.Style(menu);
                foreach (DockItem i in items.Where(i => i.Kind != ItemKind.Gap && !Features.Hides(i) && !ItemRules.Hides(i)).Take(60)) { DockItem one = i; menu.Items.Add(new ToolStripMenuItem((one.Name ?? "").Replace("&", "&&"), null, (s, e) => BeginInvoke(new Action(() => Activate(one))))); }
                if (menu.Items.Count == 0) { ShowHint(L.T("RingEmpty"), 3); return; }
                menu.Closed += (s, e) => { _menuOpen = false; BeginInvoke(new Action(menu.Dispose)); };
                _menuOpen = true;
                if (Native.GetForegroundWindow() != Handle) TakeFocus();
                ThemedControls.ShowAt(menu, Cursor.Position);
            }
            if (item.Kind == ItemKind.Group) { Show(item.Children); return; }
            string folder = item.ExpandedTarget;
            ReadRing(() => { try { return Directory.EnumerateFileSystemEntries(folder).Where(f => (File.GetAttributes(f) & (FileAttributes.Hidden | FileAttributes.System)) == 0).OrderBy(f => !Directory.Exists(f)).ThenBy(f => f, StringComparer.CurrentCultureIgnoreCase).Take(60).Select(ItemFactory.FromFile).ToList(); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return new List<DockItem>(); } }, Show);
        }

        private void AddTemplate(string name, DockItem[] items)
        {
            List<DockItem> all = items.Where(i => i.Kind != ItemKind.System || SystemActions.All.Contains(i.Target) || Helpers.Has(i.Target)).Where(i => !Features.Hides(i)).ToList();
            var page = new DockPage { Root = new DockItem { Kind = ItemKind.Group, Name = name, Children = all } };
            if (string.IsNullOrEmpty(page.Id)) page.Id = Guid.NewGuid().ToString("N").Substring(0, 8);
            _config.Docks.Add(page);
            SaveConfig();
            Replaced?.Invoke();
            ShowHint(L.T("TemplateDone", name), 4);
        }

        // ------------------------------------------------------------------ Zeichnen

        /// <summary>Lücke; mit "|" als Name eine feine Trennlinie zur Mitte hin.</summary>
        private void DrawGap(Graphics g, DockItem item, PointF pos, float size, float opacity)
        {
            if (item.Name != "|") return;
            float length = (float)Math.Sqrt(pos.X * pos.X + pos.Y * pos.Y);
            PointF way = length < 1 ? new PointF(0, 1) : S.Shape == DockShape.Bar ? (S.HalfSide == DockSide.Left || S.HalfSide == DockSide.Right ? new PointF(1, 0) : new PointF(0, 1)) : new PointF(pos.X / length, pos.Y / length);
            float h = size * 0.42f;
            using (var pen = new Pen(Color.FromArgb((int)(110 * opacity), TextColor), Math.Max(1, 1.6f * _scale)) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(pen, pos.X - way.X * h, pos.Y - way.Y * h, pos.X + way.X * h, pos.Y + way.Y * h);
        }

        private void DrawSign(Graphics g, string sign, RectangleF box, float opacity)
        {
            float d = box.Width * 0.4f;
            using (var font = new Font("Segoe UI Emoji", d * 0.62f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                float w = Math.Max(d, g.MeasureString(sign, font).Width + d * 0.1f);
                var spot = new RectangleF(box.X - d * 0.15f, box.Bottom - d * 0.85f, w, d);
                using (GraphicsPath path = RoundRect(spot, d / 2)) using (var back = new SolidBrush(Color.FromArgb((int)(240 * opacity), _colors.Accent))) g.FillPath(back, path);
                using (var ink = new SolidBrush(Color.FromArgb((int)(255 * opacity), _colors.OnAccent))) g.DrawString(sign, font, ink, spot, f);
            }
        }

        private static Color? TintOf(DockItem group)
        {
            if (group.Tint == null || group.Tint.Length != 7 || group.Tint[0] != '#' || !int.TryParse(group.Tint.Substring(1), System.Globalization.NumberStyles.HexNumber, null, out int rgb)) return null;
            return Color.FromArgb(255, Color.FromArgb(rgb));
        }

        private Bitmap HubPicture()
        {
            if (_path.Count > 1 || string.IsNullOrEmpty(S.HubImage) || HubInfo) return null;
            if (_hubFile == S.HubImage) return _hubPicture;
            _hubFile = S.HubImage; _hubPicture?.Dispose(); _hubPicture = null;
            try { using (Image i = Image.FromStream(new MemoryStream(File.ReadAllBytes(_hubFile)))) { float k = Math.Min(1, 512f / Math.Max(i.Width, i.Height)); _hubPicture = new Bitmap(i, Math.Max(1, (int)(i.Width * k)), Math.Max(1, (int)(i.Height * k))); } }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is OutOfMemoryException) { ErrorLog.Write(ex); }
            return _hubPicture;
        }

        private static void DrawHubPicture(Graphics g, Bitmap logo, float r)
        {
            GraphicsState state = g.Save();
            using (var circle = new GraphicsPath())
            {
                circle.AddEllipse(-r * 0.94f, -r * 0.94f, r * 1.88f, r * 1.88f); g.SetClip(circle, CombineMode.Intersect);
                float k = r * 1.88f / Math.Min(logo.Width, logo.Height); // füllt den Kreis
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(logo, -logo.Width * k / 2, -logo.Height * k / 2, logo.Width * k, logo.Height * k);
            }
            g.Restore(state);
        }

        private TaskItem NextTask()
        {
            if (DateTime.UtcNow - _taskAt > TimeSpan.FromSeconds(10)) { _taskAt = DateTime.UtcNow; _task = TaskStore.Allowed ? TaskStore.Open().FirstOrDefault() : null; }
            return _task;
        }

        /// <summary>Anzeige einer Remotedesktop-Verbindung: Vollbild, alle Monitore oder ein Fenster.</summary>
        private void AddRdpEntries(DockItem item)
        {
            ToolStripMenuItem menu = AddSubmenu(L.T("RdpView"));
            string bare = System.Text.RegularExpressions.Regex.Replace(item.Arguments, @"\s*/(f|multimon|span|w:\d+|h:\d+)\b", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Trim();
            foreach ((string name, string args) in new[] { (L.T("RdpDefault"), ""), (L.T("RdpFull"), " /f"), (L.T("RdpAll"), " /f /multimon"), ("1280 x 720", " /w:1280 /h:720"), ("1600 x 900", " /w:1600 /h:900"), ("1920 x 1080", " /w:1920 /h:1080") })
                menu.DropDownItems.Add(Entry(name, () => { item.Arguments = bare + args; SaveConfig(); }, item.Arguments.Trim() == (bare + args).Trim()));
        }

        private double _swing, _swingSpeed;

        /// <summary>Langsamer Umlauf der Symbole, solange die Maus nicht auf dem Dock ist; einmal herum dauert rund drei Minuten.</summary>
        private void Circle(double seconds)
        {
            if (!S.Orbit || IsFlow || S.Shape == DockShape.Bar || _dragging || _menuOpen || Searching || _keyboardFocus || _anim.Enabled || _cells.Count < 2 || Bounds.Contains(Cursor.Position)) return;
            _rotation = _targetRotation += seconds * Math.PI * 2 / 180;
        }

        /// <summary>Das Dock als Bild mit durchsichtigem Rand, so wie es gerade aussieht.</summary>
        internal Bitmap Portrait()
        {
            if (_surface == null || _layout == null) return null;
            Render();
            RectangleF body = _layout.Body; body.Offset(_surface.Size.Width / 2f, _surface.Size.Height / 2f); body.Inflate(34 * _scale, 34 * _scale);
            Rectangle part = Rectangle.Intersect(Rectangle.Ceiling(body), new Rectangle(Point.Empty, _surface.Size));
            var b = new Bitmap(part.Width, part.Height);
            using (Bitmap all = _surface.Copy()) using (Graphics g = Graphics.FromImage(b)) g.DrawImage(all, new Rectangle(Point.Empty, part.Size), part, GraphicsUnit.Pixel);
            return b;
        }

        /// <summary>Namen und Ziele aller Einträge, Gruppen eingerückt.</summary>
        internal List<string> Contents()
        {
            var lines = new List<string>();
            void Add(DockItem root, string gap) { foreach (DockItem i in root.Children.Where(c => c.Kind != ItemKind.Gap && !Features.Hides(c))) { lines.Add(gap + i.Name + (i.Kind == ItemKind.Shortcut && !string.IsNullOrEmpty(i.Target) ? "   " + i.Target : "")); if (!Locks.Closed(i)) Add(i, gap + "      "); } }
            Add(Root, "");
            return lines;
        }

        private Bitmap _coverSource, _coverSoft;

        /// <summary>Albumbild des laufenden Titels, weichgezeichnet und gedämpft, damit Symbole und Namen lesbar bleiben.</summary>
        private void DrawCover(Graphics g, RectangleF box)
        {
            Bitmap cover = _media.Current?.Cover;
            if (cover == null) return;
            if (cover != _coverSource)
            {
                _coverSource = cover; _coverSoft?.Dispose(); _coverSoft = new Bitmap(24, 24);
                using (Graphics s = Graphics.FromImage(_coverSoft)) { s.InterpolationMode = InterpolationMode.HighQualityBicubic; s.DrawImage(cover, 0, 0, 24, 24); }
            }
            InsideDisc(g, () => Designs.InEllipse(g, box, () =>
            {
                float side = Math.Max(box.Width, box.Height), x = box.X + (box.Width - side) / 2, y = box.Y + (box.Height - side) / 2;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(_coverSoft, x - side * .03f, y - side * .03f, side * 1.06f, side * 1.06f);
                using (var veil = new SolidBrush(Color.FromArgb(150, _colors.Back))) g.FillRectangle(veil, box);
            }));
        }

        // ------------------------------------------------------------------ Mitte

        private void ClickHub()
        {
            switch (S.HubClick)
            {
                case HubAction.Search: BringToFront(); OpenSearch(); break;
                case HubAction.NextDock: StepDock(1); break;
                case HubAction.Settings: SettingsRequested?.Invoke(); break;
                case HubAction.Overview: Helpers.Open(DayTools.Overview); break;
            }
        }

        private void TurnHub(int delta)
        {
            if (Math.Sign(delta) != Math.Sign(_hubTurn)) _hubTurn = 0;
            _hubTurn += delta;
            if (Math.Abs(_hubTurn) < 120) return;
            bool up = _hubTurn > 0; _hubTurn = 0;
            if (S.HubWheel == HubWheel.Docks) StepDock(up ? -1 : 1);
            else SystemActions.Run(up ? SystemActions.VolumeUp : SystemActions.VolumeDown, null);
        }
    }
}
