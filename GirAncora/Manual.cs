using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>
    /// Inhalt des Handbuchs: "Erste Schritte" und "Häufige Fragen" aus Handbuch/*.md, dazwischen die Kapitel der README.
    /// So gibt es jeden Text nur einmal. Alles steckt in der EXE, das Handbuch braucht kein Internet.
    /// </summary>
    internal static class Manual
    {
        /// <summary>So viele Kapitel der README sind für Benutzer; danach kommen Bauen, Veröffentlichen, Übersetzen und Lizenz.</summary>
        internal const int ReadmeChapters = 22;

        internal sealed class Chapter { public string Title, Text; }

        /// <summary>Kürzel der Sprache, für die es ein Handbuch gibt; sonst Englisch wie bei allen Texten.</summary>
        /// <summary>Sprachen, in denen es Handbuch und Anleitung gibt; Kölsch liest Deutsch, die übrigen Englisch.</summary>
        internal static readonly string[] Written = { "de", "en", "es", "fr", "it", "pt", "tr" };
        private static string Language { get { string l = L.Culture.TwoLetterISOLanguageName; return Array.IndexOf(Written, l) >= 0 ? l : l == "ksh" ? "de" : "en"; } }

        public static List<Chapter> Read(ShortcutMap keys)
        {
            List<Chapter> own = Split(Load("Handbuch/" + Language)), readme = Split(Load("Readme/" + Language)).Take(ReadmeChapters).ToList();
            var table = new StringBuilder("| | |\n|---|---|\n");
            foreach (DockAction a in ShortcutMap.Actions) table.Append("| ").Append(ShortcutMap.Name(a)).Append(" | ").Append(keys[a].IsEmpty ? "–" : keys[a].ToString().Replace("|", "/")).Append(" |\n");
            var all = own.Take(1).ToList();
            all.Add(new Chapter { Title = L.T("PageShortcuts"), Text = table + "\n**" + Plain("SettingsMenu") + " > " + L.T("PageControl") + " > " + L.T("PageShortcuts") + "**" });
            all.AddRange(readme);
            all.AddRange(own.Skip(1));
            foreach (Chapter c in all) c.Text = Fill(c.Text, keys);
            return all;
        }

        private static string Load(string name)
        {
            using (Stream s = typeof(Manual).Assembly.GetManifestResourceStream(name)) { if (s == null) return ""; using (var r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd().Replace("\r", ""); }
        }

        internal static List<Chapter> Split(string text)
        {
            var all = new List<Chapter>();
            foreach (string part in Regex.Split(text, "^## ", RegexOptions.Multiline).Skip(1))
            {
                int end = part.IndexOf('\n');
                all.Add(new Chapter { Title = (end < 0 ? part : part.Substring(0, end)).Trim(), Text = end < 0 ? "" : part.Substring(end + 1).Trim() });
            }
            return all;
        }

        /// <summary>Menüname ohne Auslassungspunkte.</summary>
        internal static string Plain(string key) { return L.T(key).TrimEnd('…', '.'); }

        /// <summary>{{Schlüssel}} wird zum Text der Oberfläche, {{Taste:Aktion}} zur jetzigen Tastenkombination.</summary>
        private static string Fill(string text, ShortcutMap keys)
        {
            return Regex.Replace(text, @"\{\{(Taste:)?(\w+)\}\}", m => m.Groups[1].Length == 0 ? Plain(m.Groups[2].Value) : Enum.TryParse(m.Groups[2].Value, out DockAction a) ? keys[a].IsEmpty ? "–" : keys[a].ToString() : m.Value);
        }

        /// <summary>Text ohne Auszeichnung, zum Durchsuchen.</summary>
        internal static string Bare(string text) { return Regex.Replace(Regex.Replace(text, @"\]\([^)]*\)", ""), @"[*`\[\]|]|^#+ ", "", RegexOptions.Multiline); }
    }

    /// <summary>Handbuch mit Kapitelliste und Suche. Verweise auf Einstellungen öffnen die passende Seite.</summary>
    internal sealed class ManualForm : Form
    {
        /// <summary>Öffnet eine Seite der Einstellungen; gesetzt von TrayApp.</summary>
        public static Action<string> OpenSettings = page => { };
        /// <summary>Jetzige Tastenkombinationen; gesetzt von TrayApp.</summary>
        public static Func<ShortcutMap> Shortcuts = () => new ShortcutMap(null);

        private static ManualForm _open;
        private static Rectangle _last;

        private readonly List<Manual.Chapter> _chapters;
        private readonly TextBox _find = new TextBox { Width = 240, PlaceholderText = L.T("ManualFind"), Margin = new Padding(0, 0, 0, 8) };
        private readonly ListBox _list = new ListBox { DrawMode = DrawMode.OwnerDrawFixed, IntegralHeight = false, BorderStyle = BorderStyle.None, Dock = DockStyle.Fill };
        private readonly RichTextBox _text = new RichTextBox { ReadOnly = true, BorderStyle = BorderStyle.None, DetectUrls = false, Dock = DockStyle.Fill, ScrollBars = RichTextBoxScrollBars.Vertical, ShortcutsEnabled = true };
        private readonly Label _none = new Label { Text = L.T("ManualNothing"), AutoSize = true, Tag = "hinweis", Visible = false, Dock = DockStyle.Bottom };
        private readonly List<(int From, int To, string Target)> _links = new List<(int, int, string)>();
        private readonly List<int> _hits = new List<int>();
        private int _hit = -1;
        private string _settings;

        /// <summary>Handbuch zeigen, auf Wunsch gleich an der Stelle, die auf diese Einstellungsseite verweist.</summary>
        public static void Open(string page = null)
        {
            // Ein Fenster, das vor einem Dialog aufging, ist gesperrt, solange der Dialog offen ist. Dann ein neues nehmen.
            if (_open != null && !Native.IsWindowEnabled(_open.Handle)) _open.Close();
            if (_open == null) { var form = new ManualForm(); _open = form; form.FormClosed += (s, e) => { if (_open == form) _open = null; form.Dispose(); }; form.Show(); }
            if (page != null) _open.ShowPage(page);
            if (_open.WindowState == FormWindowState.Minimized) _open.WindowState = FormWindowState.Normal;
            _open.Activate();
        }

        private ManualForm()
        {
            _chapters = Manual.Read(Shortcuts());
            _settings = Manual.Plain("SettingsMenu") + " > ";
            Dialogs.Setup(this, L.T("ManualTitle"));
            ShowInTaskbar = true;
            FormBorderStyle = FormBorderStyle.Sizable;
            SuspendLayout();
            var side = new Panel { Dock = DockStyle.Left, Width = 292, Padding = new Padding(14, 14, 8, 14) };
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, WrapContents = false };
            top.Controls.Add(_find);
            side.Controls.Add(_list); side.Controls.Add(_none); side.Controls.Add(top);
            var page = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 16, 14, 14) };
            page.Controls.Add(_text);
            Controls.Add(page); Controls.Add(side);
            ClientSize = new Size(930, 640);
            MinimumSize = new Size(560, 380);
            _list.AccessibleName = L.T("ManualTitle");
            _text.AccessibleName = L.T("ManualTitle");
            _list.DrawItem += DrawChapter;
            ThemedControls.Apply(this);
            if (!SystemInformation.HighContrast) { _text.BackColor = BackColor; _list.BackColor = BackColor; }
            ResumeLayout(true);
            _list.ItemHeight = LogicalToDeviceUnits(30);
            _find.TextChanged += (s, e) => Filter();
            _list.SelectedIndexChanged += (s, e) => { if (_list.SelectedItem is Manual.Chapter c) Render(c); };
            _text.MouseUp += (s, e) => { if (e.Button == MouseButtons.Left && _text.SelectionLength == 0 && LinkAt(e.Location) is string t) Follow(t); };
            _text.MouseMove += (s, e) => { Cursor want = LinkAt(e.Location) != null ? Cursors.Hand : Cursors.IBeam; if (_text.Cursor != want) _text.Cursor = want; };
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            if (_last.Width > 0 && Screen.AllScreens.Any(x => x.WorkingArea.Contains(_last.Location))) { StartPosition = FormStartPosition.Manual; Bounds = _last; }
            else if (Height > area.Height - 40 || Width > area.Width - 40) Size = new Size(Math.Min(Width, area.Width - 40), Math.Min(Height, area.Height - 40));
            Filter();
            ActiveControl = _list;
        }

        protected override void OnFormClosing(FormClosingEventArgs e) { base.OnFormClosing(e); if (WindowState == FormWindowState.Normal) _last = Bounds; }
        protected override void OnDpiChanged(DpiChangedEventArgs e) { base.OnDpiChanged(e); _list.ItemHeight = LogicalToDeviceUnits(30); if (_list.SelectedItem is Manual.Chapter c) Render(c); }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.F)) { _find.Focus(); _find.SelectAll(); return true; }
            if (keyData == Keys.F3 || keyData == (Keys.Shift | Keys.F3) || keyData == Keys.Return && _find.Focused) { Next(keyData == (Keys.Shift | Keys.F3) ? -1 : 1); return true; }
            if (keyData == Keys.Down && _find.Focused) { _list.Focus(); return true; }
            if (keyData == Keys.Escape) { if (_find.TextLength > 0) _find.Clear(); else Close(); return true; }
            // Verweise auch ohne Maus: Eingabe folgt dem Verweis unter der Schreibmarke, sonst dem nächsten dahinter.
            if (keyData == Keys.Return && _text.Focused) { int at = _text.SelectionStart; (int From, int To, string Target) l = _links.FirstOrDefault(x => x.To > at); if (l.Target != null) Follow(l.Target); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ------------------------------------------------------------------ Kapitel und Suche

        private string[] Words => _find.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length > 1).ToArray();
        private static bool Has(string text, string word) { return L.Culture.CompareInfo.IndexOf(text, word, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0; }

        private void Filter()
        {
            string[] words = Words;
            object chosen = _list.SelectedItem;
            // Kapitel, deren Titel passt, zuerst; sonst bleibt die Reihenfolge
            List<Manual.Chapter> found = _chapters.Where(c => words.All(w => Has(c.Title + "\n" + Manual.Bare(c.Text), w))).OrderBy(c => words.Length > 0 && words.All(w => Has(c.Title, w)) ? 0 : 1).ToList();
            _none.Visible = found.Count == 0;
            _list.BeginUpdate();
            _list.Items.Clear();
            _list.Items.AddRange(found.ToArray());
            _list.EndUpdate();
            if (found.Count == 0) return;
            _list.SelectedItem = words.Length == 0 && chosen != null ? chosen : found[0];
        }

        private void ShowPage(string page)
        {
            string link = "**" + _settings + page + "**";
            // "Bedienung" gehört zum Kapitel mit allen Handgriffen, auch wenn andere Kapitel ebenfalls darauf verweisen
            Manual.Chapter c = page == L.T("PageControl") && _chapters.Count > 2 ? _chapters[2] : _chapters.Skip(1).FirstOrDefault(x => x.Text.Contains(link)) ?? _chapters[0];
            _find.Clear();
            if (_list.SelectedItem != c) _list.SelectedItem = c; else Render(c);
            (int From, int To, string Target) at = _links.FirstOrDefault(l => l.Target == ">" + page);
            if (at.Target != null) Reveal(at.From);
        }

        /// <summary>Die Stelle möglichst weit oben zeigen, nicht erst am unteren Rand.</summary>
        private void Reveal(int at)
        {
            _text.Select(_text.TextLength, 0); _text.ScrollToCaret();
            int line = _text.GetFirstCharIndexFromLine(Math.Max(0, _text.GetLineFromCharIndex(at) - 2));
            _text.Select(Math.Max(0, line), 0); _text.ScrollToCaret();
            _text.Select(at, 0);
        }

        private void Next(int step)
        {
            if (_hits.Count == 0) return;
            if (_hit + step >= _hits.Count || _hit + step < 0)
            {
                // Weiter ins nächste Kapitel
                int count = _list.Items.Count;
                if (count == 0) return;
                _list.SelectedIndex = (_list.SelectedIndex + step + count) % count;
                if (_hits.Count == 0) return;
                _hit = step > 0 ? 0 : _hits.Count - 1;
            }
            else _hit += step;
            Reveal(_hits[_hit]);
        }

        private void DrawChapter(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            Palette p = ThemedControls.Current;
            bool on = (e.State & DrawItemState.Selected) != 0, contrast = SystemInformation.HighContrast || p == null;
            Color back = contrast ? (on ? SystemColors.Highlight : _list.BackColor) : on ? Contrast.Mix(_list.BackColor, p.Accent, 0.18f) : _list.BackColor;
            Color text = contrast ? (on ? SystemColors.HighlightText : _list.ForeColor) : on ? Contrast.Ensure(p.Accent, back, p.Text, Contrast.Text) : p.Text;
            using (var under = new SolidBrush(_list.BackColor)) e.Graphics.FillRectangle(under, e.Bounds);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            if (on) using (var fill = new SolidBrush(back)) using (var path = Modern.Round(new Rectangle(e.Bounds.X, e.Bounds.Y + 1, e.Bounds.Width - 1, e.Bounds.Height - 3), LogicalToDeviceUnits(6))) e.Graphics.FillPath(fill, path);
            var r = new Rectangle(e.Bounds.X + LogicalToDeviceUnits(10), e.Bounds.Y, e.Bounds.Width - LogicalToDeviceUnits(12), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, ((Manual.Chapter)_list.Items[e.Index]).Title, _list.Font, r, text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        // ------------------------------------------------------------------ Verweise

        private string LinkAt(Point p)
        {
            int i = _text.GetCharIndexFromPosition(p);
            Point at = _text.GetPositionFromCharIndex(i);
            if (p.Y < at.Y || p.Y > at.Y + _text.Font.Height * 2 || p.X < at.X - LogicalToDeviceUnits(4) || p.X > at.X + _text.Font.Height * 2) return null; // neben der Zeile
            return _links.FirstOrDefault(l => i >= l.From && i < l.To).Target;
        }

        private void Follow(string target)
        {
            if (target.StartsWith(">", StringComparison.Ordinal))
            {
                string page = target.Substring(1);
                SettingsForm open = Application.OpenForms.OfType<SettingsForm>().FirstOrDefault();
                if (open != null) { open.Open(page); open.Activate(); } else OpenSettings(page);
                return;
            }
            try { using (Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })) { } }
            catch (System.ComponentModel.Win32Exception ex) { Dialogs.Error(this, ex.Message); }
        }

        // ------------------------------------------------------------------ Darstellung

        private static readonly Regex Inline = new Regex(@"\*\*(?<b>.+?)\*\*|`(?<c>[^`]+)`|\[(?<t>[^\]]+)\]\((?<u>[^)\s]+)\)|\*(?<i>[^*\s][^*]*)\*");

        private void Render(Manual.Chapter c)
        {
            Palette p = ThemedControls.Current;
            Color ink = SystemInformation.HighContrast || p == null ? SystemColors.WindowText : p.Text, dim = SystemInformation.HighContrast || p == null ? ink : p.SecondaryText;
            Color link = SystemInformation.HighContrast || p == null ? SystemColors.HotTrack : Contrast.Ensure(p.Accent, _text.BackColor, p.Text, Contrast.Text);
            string face = Font.FontFamily.Name;
            float size = Math.Max(9.5f, Font.SizeInPoints + 0.5f);
            _links.Clear(); _hits.Clear(); _hit = -1;
            using (var normal = new Font(face, size)) using (var bold = new Font(face, size, FontStyle.Bold)) using (var italic = new Font(face, size, FontStyle.Italic))
            using (var title = new Font(face, size + 7, FontStyle.Bold)) using (var head = new Font(face, size + 1.5f, FontStyle.Bold)) using (var code = new Font("Consolas", size))
            {
                _text.SuspendLayout();
                Native.SendMessage(_text.Handle, 0x000B, IntPtr.Zero, IntPtr.Zero); // erst zeichnen, wenn alles steht
                _text.Clear();
                void Put(string text, Font font, Color color) { _text.Select(_text.TextLength, 0); _text.SelectionFont = font; _text.SelectionColor = color; _text.SelectedText = text; }
                void Paragraph(int indent, int hang, int[] tabs) { _text.Select(_text.TextLength, 0); _text.SelectionIndent = LogicalToDeviceUnits(indent); _text.SelectionHangingIndent = LogicalToDeviceUnits(hang); _text.SelectionTabs = tabs.Select(x => LogicalToDeviceUnits(x)).ToArray(); }
                void Gap(float points) { using (var f = new Font(face, points)) Put("\n", f, ink); }
                void Rich(string text, Font usual)
                {
                    int at = 0;
                    foreach (Match m in Inline.Matches(text))
                    {
                        Put(text.Substring(at, m.Index - at), usual, ink);
                        at = m.Index + m.Length;
                        int from = _text.TextLength;
                        if (m.Groups["b"].Success)
                        {
                            string b = m.Groups["b"].Value;
                            string page = b.StartsWith(_settings, StringComparison.Ordinal) ? b.Substring(_settings.Length) : null;
                            Match inner = Inline.Match(b);
                            if (page != null) { Put(b, bold, link); _links.Add((from, _text.TextLength, ">" + page)); }
                            else if (inner.Success && inner.Groups["u"].Success) { Put(inner.Groups["t"].Value, bold, link); _links.Add((from, _text.TextLength, inner.Groups["u"].Value)); }
                            else Put(b, bold, ink);
                        }
                        else if (m.Groups["c"].Success) Put(m.Groups["c"].Value, code, ink);
                        else if (m.Groups["i"].Success) Put(m.Groups["i"].Value, italic, ink);
                        else if (Uri.TryCreate(m.Groups["u"].Value, UriKind.Absolute, out Uri u) && u.Scheme == "https") { Put(m.Groups["t"].Value, usual, link); _links.Add((from, _text.TextLength, u.AbsoluteUri)); }
                        else Put(m.Groups["t"].Value, usual, ink);
                    }
                    Put(text.Substring(at), usual, ink);
                }

                Paragraph(0, 0, new int[0]);
                Put(c.Title + "\n", title, ink); Gap(5);
                bool table = false, listed = false;
                foreach (string raw in c.Text.Split('\n'))
                {
                    string line = raw.TrimEnd();
                    bool row = line.StartsWith("|", StringComparison.Ordinal);
                    Match item = Regex.Match(line, @"^(-|\d+\.) (.*)$");
                    if (listed && !item.Success && line.Length > 0) Gap(5);
                    if (!row) table = false;
                    if (line.Length > 0) listed = item.Success;
                    if (line.Length == 0) continue;
                    if (row)
                    {
                        string[] cells = line.Trim('|').Split('|').Select(x => x.Trim()).ToArray();
                        bool first = !table; table = true;
                        if (cells.All(x => x.Length == 0 || x.All(ch => ch == '-' || ch == ':' || ch == ' '))) continue;
                        if (first) continue; // Spaltentitel: "Aktion, Wirkung" sagt nichts Neues
                        // Linke Spalte mit festem Einzug, rechte bricht unter sich selbst um
                        Paragraph(0, 0, new int[0]);
                        Rich(cells[0], bold); Put("\n", normal, ink);
                        if (cells.Length > 1) { Paragraph(18, 0, new int[0]); Rich(string.Join(", ", cells.Skip(1)), normal); Put("\n", normal, ink); }
                        Gap(4);
                    }
                    else if (line.StartsWith("### ", StringComparison.Ordinal)) { Paragraph(0, 0, new int[0]); Gap(6); Put(line.Substring(4) + "\n", head, ink); Gap(3); }
                    else if (item.Success)
                    {
                        Paragraph(4, 22, new[] { 26 });
                        Put((item.Groups[1].Value == "-" ? "•" : item.Groups[1].Value) + "\t", normal, dim); Rich(item.Groups[2].Value, normal); Put("\n", normal, ink);
                        Gap(3);
                    }
                    else { Paragraph(0, 0, new int[0]); Rich(line, normal); Put("\n", normal, ink); Gap(6); }
                }
                Mark(p);
                _text.Select(0, 0); _text.ScrollToCaret();
                Native.SendMessage(_text.Handle, 0x000B, new IntPtr(1), IntPtr.Zero);
                _text.ResumeLayout(); _text.Refresh();
            }
            if (_hits.Count > 0 && _hits[0] > c.Title.Length) { _hit = 0; Reveal(_hits[0]); }
        }

        private void Mark(Palette p)
        {
            string[] words = Words;
            if (words.Length == 0) return;
            string all = _text.Text;
            Color back = SystemInformation.HighContrast || p == null ? SystemColors.Highlight : Contrast.Mix(_text.BackColor, p.Accent, 0.35f);
            foreach (string w in words)
                for (int at = 0; at < all.Length;)
                {
                    int i = L.Culture.CompareInfo.IndexOf(all, w, at, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace);
                    if (i < 0) break;
                    _text.Select(i, w.Length); _text.SelectionBackColor = back;
                    if (SystemInformation.HighContrast) _text.SelectionColor = SystemColors.HighlightText;
                    _hits.Add(i); at = i + w.Length;
                }
            _hits.Sort();
        }
    }
}
