using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Weitere Ringe: laufende Programme, Browser mit Profilen, Dateivorlagen, zuletzt geschlossen, Office-Dateien, Mail-Entwürfe, Tastenkürzel.</summary>
    internal static class RingTools
    {
        public const string Running = "Running", Browser = "Browsers", Template = "Templates", Closed = "ClosedApps", Office = "OfficeRecent", Mail = "MailDraft", Keys = "SendKeys";
        private static Gadget New(string action, Func<string> name, int rgb, Func<List<DockItem>> ring, Func<string> empty, Action<GlyphInk, Pen, SolidBrush> draw, Action setup = null) { return new Gadget { Action = action, Feature = Features.Rings, Name = name, Rgb = rgb, Group = 1, Ring = ring, Empty = empty, Draw = draw, Setup = setup, Ready = setup == null ? (Func<bool>)null : () => ToolBox.Read(action) != null }; }

        internal static readonly Gadget[] Gadgets =
        {
            New(Running, () => L.T("Running"), 0x2D6FB5, RunningPrograms, () => L.T("RunningEmpty"), (g, pen, brush) => { g.DrawRectangle(pen, -27, -24, 40, 30); g.DrawLine(pen, -27, -14, 13, -14); g.FillRectangle(brush, -11, 12, 38, 14); g.DrawRectangle(pen, -11, -4, 38, 30); }),
            New(Browser, () => L.T("Browsers"), 0x2A7F9E, Browsers.Ring, () => L.T("BrowsersEmpty"), (g, pen, brush) => { g.DrawEllipse(pen, -26, -26, 52, 52); g.DrawEllipse(pen, -11, -26, 22, 52); g.DrawLine(pen, -25, -9, 25, -9); g.DrawLine(pen, -25, 9, 25, 9); }),
            New(Template, () => L.T("Templates"), 0x6A7B3C, Templates.Read, () => L.T("TemplatesEmpty"), (g, pen, brush) => { g.DrawRectangle(pen, -24, -28, 34, 44); g.DrawLines(pen, new[] { P(-12, 24), P(22, 24), P(22, -16) }); g.DrawLine(pen, -7, -13, -7, 3); g.DrawLine(pen, -15, -5, 1, -5); }, Templates.Setup),
            New(Closed, () => L.T("ClosedApps"), 0x7A5C8E, ClosedApps.Read, () => L.T("ClosedAppsEmpty"), (g, pen, brush) => { g.DrawArc(pen, -24, -24, 48, 48, -60, 290); g.DrawLines(pen, new[] { P(-27, -22), P(-24, -8), P(-10, -11) }); g.DrawLine(pen, 0, -11, 0, 2); g.DrawLine(pen, 0, 2, 9, 8); }),
            New(Office, () => L.T("OfficeRecent"), 0xB7472A, OfficeFiles, () => L.T("OfficeRecentEmpty"), (g, pen, brush) => { g.DrawLines(pen, new[] { P(-20, -28), P(8, -28), P(20, -16), P(20, 28), P(-20, 28), P(-20, -28) }); g.DrawLine(pen, -10, -8, 10, -8); g.DrawLine(pen, -10, 4, 10, 4); g.DrawLine(pen, -10, 16, 3, 16); }),
            New(Mail, () => L.T("MailDraft"), 0x3A6FC0, MailDrafts, () => L.T("MailDraftHint"), (g, pen, brush) => { g.DrawRectangle(pen, -28, -20, 56, 40); g.DrawLines(pen, new[] { P(-28, -20), P(0, 4), P(28, -20) }); }, () => LinesForm.Edit(Mail, L.T("MailDraft"), L.T("MailDraftHint"))),
            New(Keys, () => L.T("SendKeys"), 0x505A6B, KeySender.Read, () => L.T("SendKeysHint"), (g, pen, brush) => { g.DrawRectangle(pen, -28, -18, 56, 36); g.DrawLine(pen, -12, 8, 12, 8); g.FillPolygon(brush, new[] { P(4, -14), P(-6, -1), P(1, -1), P(-3, 7), P(8, -5), P(1, -5) }); }, () => LinesForm.Edit(Keys, L.T("SendKeys"), L.T("SendKeysHint")))
        };

        private static List<DockItem> RunningPrograms()
        {
            var list = new List<DockItem>();
            foreach (AppWindow w in AppWindows.All().Take(36))
            {
                DockItem program = null;
                try { program = AppWindows.ItemOf(w.Handle); } catch (Exception ex) when (ex is COMException || ex is IOException || ex is InvalidOperationException) { }
                list.Add(new DockItem { Kind = ItemKind.Window, Window = w.Handle, Name = w.Title, Target = program?.Target, IconPath = program?.IconPath });
            }
            return list;
        }

        private static readonly string[] OfficeKinds = { ".docx", ".doc", ".docm", ".xlsx", ".xls", ".xlsm", ".pptx", ".ppt", ".pptm", ".odt", ".ods", ".odp", ".vsdx", ".one" };
        private static List<DockItem> OfficeFiles()
        {
            string folder = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
            try
            {
                return new DirectoryInfo(folder).EnumerateFiles("*.lnk").Where(f => OfficeKinds.Contains(Path.GetExtension(Path.GetFileNameWithoutExtension(f.Name)).ToLowerInvariant())).OrderByDescending(f => f.LastWriteTimeUtc).Take(20)
                    .Select(f => new DockItem { Name = Path.GetFileNameWithoutExtension(f.Name), Target = f.FullName, ForceNew = true }).ToList();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return new List<DockItem>(); }
        }

        /// <summary>"Name; adresse@beispiel.de; Betreff; Text": öffnet das eingestellte Mailprogramm mit einem fertigen Entwurf, gesendet wird nichts.</summary>
        private static List<DockItem> MailDrafts()
        {
            var list = new List<DockItem>();
            foreach (string[] p in ToolBox.Lines(Mail).Select(l => l.Split(';').Select(x => x.Trim()).ToArray()).Where(p => p.Length >= 2 && Regex.IsMatch(p[1], @"^[^\s@<>""?&]+@[^\s@<>""?&]+$")).Take(24))
            {
                string link = "mailto:" + Uri.EscapeDataString(p[1]).Replace("%40", "@") + "?" + string.Join("&", new[] { p.Length > 2 && p[2].Length > 0 ? "subject=" + Uri.EscapeDataString(p[2]) : null, p.Length > 3 ? "body=" + Uri.EscapeDataString(string.Join("; ", p.Skip(3)).Replace("\\n", "\r\n")) : null }.Where(x => x != null));
                list.Add(Entry(p[0] + "\n" + p[1], Mail, _ => ToolBox.Start(link)));
            }
            return list;
        }
    }

    /// <summary>Browser samt Profilen; Schlüssel "Chrome|Profile 1".</summary>
    internal static class Browsers
    {
        public static List<Bookmarks.Source> All()
        {
            try { return Bookmarks.Sources(true).Where(s => s.Exe != null).ToList(); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Text.Json.JsonException) { return new List<Bookmarks.Source>(); }
        }
        public static List<DockItem> Ring() { return All().Select(s => new DockItem { Kind = ItemKind.Answer, Name = s.Name, IconPath = s.Exe + ",0", Data = new SearchAction { Glyph = RingTools.Browser, Run = _ => Open(s, null) } }).ToList(); }

        /// <summary>url: nur http und https, bereits geprüft und maskiert; Fehlertext oder null.</summary>
        public static string Open(Bookmarks.Source s, string url)
        {
            string profile = s.Profile.Length == 0 ? "" : s.Firefox ? "-P \"" + (s.Profile.Contains('.') ? s.Profile.Substring(s.Profile.IndexOf('.') + 1) : s.Profile) + "\"" : "--profile-directory=\"" + s.Profile + "\"";
            return ToolBox.Start(s.Exe, profile + (url == null ? "" : " \"" + url + "\""));
        }

        /// <summary>Link in einem bestimmten Browser und Profil; false, wenn es das nicht mehr gibt.</summary>
        public static bool Open(DockItem item)
        {
            if (string.IsNullOrEmpty(item.Browser) && !item.WebWindow || !item.IsUrl || !Uri.TryCreate(item.ExpandedTarget, UriKind.Absolute, out Uri u) || u.Scheme != "http" && u.Scheme != "https") return false;
            Bookmarks.Source s = string.IsNullOrEmpty(item.Browser) ? null : All().Find(x => x.Key == item.Browser);
            if (item.WebWindow)
            {
                // Firefox kennt solche Fenster nicht; ohne Edge öffnet sich der Link wie gewohnt
                if (s == null || s.Firefox) s = All().Find(x => x.Browser == "Edge");
                if (s != null) return ToolBox.Start(s.Exe, (s.Profile.Length == 0 ? "" : "--profile-directory=\"" + s.Profile + "\" ") + "--app=\"" + u.AbsoluteUri + "\"") == null;
                return false;
            }
            return s != null && Open(s, u.AbsoluteUri) == null;
        }
    }

    /// <summary>Leere Dateien eines Ordners als Vorlage: Klick legt eine Kopie auf den Desktop und öffnet sie.</summary>
    internal static class Templates
    {
        public static void Setup()
        {
            using (var dialog = new FolderBrowserDialog { SelectedPath = ToolBox.Read(RingTools.Template) ?? "", Description = L.T("TemplatesHint"), UseDescriptionForTitle = true })
                if (dialog.ShowDialog() == DialogResult.OK) ToolBox.Write(RingTools.Template, dialog.SelectedPath);
        }
        public static List<DockItem> Read()
        {
            try
            {
                return new DirectoryInfo(ToolBox.Read(RingTools.Template) ?? "?").EnumerateFiles().Where(f => (f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0).OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase).Take(36)
                    .Select(f => new DockItem { Kind = ItemKind.Answer, Name = f.Name, Data = new SearchAction { Glyph = RingTools.Template, Run = _ => Make(f.FullName) } }).ToList();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException) { return new List<DockItem>(); }
        }
        private static string Make(string template)
        {
            string folder = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), name = Path.GetFileNameWithoutExtension(template), kind = Path.GetExtension(template), file = Path.Combine(folder, name + kind);
            for (int i = 2; File.Exists(file); i++) file = Path.Combine(folder, name + " " + i + kind);
            try { File.Copy(template, file); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return ex.Message; }
            return ToolBox.Start(file);
        }
    }

    /// <summary>Welche Programme gerade zugegangen sind. Merkt sich nur im Arbeitsspeicher etwas und nur, wenn der Ring benutzt wird.</summary>
    internal static class ClosedApps
    {
        private static Dictionary<string, DockItem> _open;
        private static readonly List<DockItem> Gone = new List<DockItem>();
        private static bool _busy;

        /// <summary>Alle 30 Sekunden; wanted: Das Symbol liegt in einem Dock.</summary>
        public static void Tick(bool wanted)
        {
            if (!wanted) { _open = null; Gone.Clear(); return; }
            if (_busy) return;
            _busy = true;
            var thread = new System.Threading.Thread(() =>
            {
                var now = new Dictionary<string, DockItem>(StringComparer.OrdinalIgnoreCase);
                try { foreach (AppWindow w in AppWindows.All()) if (AppWindows.ItemOf(w.Handle) is DockItem i && !string.IsNullOrEmpty(i.Target)) now[i.Target] = i; }
                catch (Exception ex) { Debug.WriteLine(ex.Message); now = null; }
                Helpers.Ui.Post(_ =>
                {
                    _busy = false;
                    if (now == null) return;
                    if (_open != null) foreach (KeyValuePair<string, DockItem> old in _open.Where(o => !now.ContainsKey(o.Key))) { Gone.RemoveAll(g => g.Target == old.Key); Gone.Insert(0, old.Value); }
                    Gone.RemoveAll(g => now.ContainsKey(g.Target)); if (Gone.Count > 16) Gone.RemoveRange(16, Gone.Count - 16);
                    _open = now;
                }, null);
            }) { IsBackground = true };
            thread.SetApartmentState(System.Threading.ApartmentState.STA);
            thread.Start();
        }
        public static List<DockItem> Read() { return Gone.Select(g => { DockItem i = g.Copy(); i.ForceNew = true; return i; }).ToList(); }
    }

    /// <summary>Tastenkürzel an das Programm, das gerade vorn ist: "Neuer Tab = Strg+T".</summary>
    internal static class KeySender
    {
        public static List<DockItem> Read()
        {
            var list = new List<DockItem>();
            foreach (string line in ToolBox.Lines(RingTools.Keys).Take(36))
            {
                int cut = line.LastIndexOf('=');
                if (cut < 1 || !(Parse(line.Substring(cut + 1)) is List<byte> keys)) continue;
                list.Add(Entry(line.Substring(0, cut).Trim() + "\n" + line.Substring(cut + 1).Trim(), RingTools.Keys, dock => { dock?.LetGo(); foreach (byte k in keys) Native.keybd_event(k, 0, Flags(k), IntPtr.Zero); foreach (byte k in Enumerable.Reverse(keys)) Native.keybd_event(k, 0, 2 | Flags(k), IntPtr.Zero); return null; }));
            }
            return list;
        }
        private static int Flags(byte k) { return k >= 0x21 && k <= 0x2E || k == 0x5B ? 1 : 0; } // erweiterte Tasten

        /// <summary>"Strg+Umschalt+Esc" in Tastencodes; null bei Unverständlichem.</summary>
        internal static List<byte> Parse(string text)
        {
            var keys = new List<byte>();
            foreach (string part in text.Split('+').Select(p => p.Trim()))
            {
                string p = part.ToLowerInvariant();
                if (p.Length == 0) return null;
                if (p == "strg" || p == "ctrl" || p == L.T("KeyCtrl").ToLowerInvariant()) keys.Add(0x11);
                else if (p == "umschalt" || p == "shift" || p == L.T("KeyShift").ToLowerInvariant()) keys.Add(0x10);
                else if (p == "alt") keys.Add(0x12);
                else if (p == "win") keys.Add(0x5B);
                else if (p.Length == 1 && (char.IsAsciiLetter(p[0]) || char.IsAsciiDigit(p[0]))) keys.Add((byte)char.ToUpperInvariant(p[0]));
                else if (p == "esc") keys.Add(0x1B);
                else if (p == "entf") keys.Add(0x2E);
                else if (p == "pos1") keys.Add(0x24);
                else if (p == "ende") keys.Add(0x23);
                else if (p == "bildauf") keys.Add(0x21);
                else if (p == "bildab") keys.Add(0x22);
                else if (p == "eingabe") keys.Add(0x0D);
                else if (p == "leertaste") keys.Add(0x20);
                else if (Enum.TryParse(p, true, out System.Windows.Forms.Keys k) && (int)k > 7 && (int)k < 255) keys.Add((byte)k);
                else return null;
            }
            return keys.Count is > 0 and <= 5 ? keys : null;
        }
    }

    /// <summary>Weitere Eigenschaften eines Symbols: Strg+Klick, Mittelklick, Zeichen, Browser, anderer Benutzer, Farbe der Gruppe.</summary>
    internal sealed class ItemMoreForm : Form
    {
        private readonly DockItem _item;
        private readonly TextBox _ctrl = new TextBox { Width = 320 }, _middle = new TextBox { Width = 320 }, _badge = new TextBox { Width = 60, MaxLength = 4 };
        private readonly ComboBox _browser = new ComboBox { Width = 320, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Toggle _user = new Toggle { Text = L.T("AsUser"), AutoSize = true }, _list = new Toggle { Text = L.T("AsList"), AutoSize = true }, _window = new Toggle { Text = L.T("WebWindow"), AutoSize = true };
        private readonly Button _color = new Button { Width = 90, Height = 28, Tag = "farbe" };
        private readonly List<Bookmarks.Source> _sources;
        private string _tint;

        public ItemMoreForm(DockItem item)
        {
            _item = item; _tint = item.Tint;
            Dialogs.Setup(this, L.T("ItemMore"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(3);
            int row = 0;
            void Add(string name, Control c, Control beside = null) { t.Controls.Add(Dialogs.Caption(name), 0, row); t.Controls.Add(c, 1, row); if (beside != null) t.Controls.Add(beside, 2, row); row++; }
            Button Browse(TextBox box) { var b = new Button { Text = "…", Width = 36, Height = 28 }; b.Click += (s, e) => { using (var d = new OpenFileDialog { Filter = L.T("FilterAll") + "|*.*" }) if (d.ShowDialog(this) == DialogResult.OK) box.Text = d.FileName; }; return b; }
            if (_tint != null && !System.Text.RegularExpressions.Regex.IsMatch(_tint, "^#[0-9A-Fa-f]{6}$")) _tint = null; // kann aus einer fremden Datei stammen
            _ctrl.Text = item.CtrlTarget; _middle.Text = item.MiddleTarget; _badge.Text = item.Badge; _user.Checked = item.AsUser; _list.Checked = item.AsList;
            Add(L.T("CtrlTarget"), _ctrl, Browse(_ctrl)); Add(L.T("MiddleTarget"), _middle, Browse(_middle));
            Add(L.T("BadgeSign"), _badge);
            if (item.IsUrl)
            {
                _sources = Browsers.All();
                _browser.Items.Add(L.T("BrowserDefault")); _browser.Items.AddRange(_sources.Select(s => (object)s.Name).ToArray());
                _browser.SelectedIndex = 1 + _sources.FindIndex(s => s.Key == item.Browser);
                Add(L.T("BrowserFor"), _browser);
                _window.Checked = item.WebWindow; t.Controls.Add(_window, 1, row++);
            }
            else if (item.Kind == ItemKind.Shortcut) { t.Controls.Add(_user, 1, row++); }
            if (item.Kind == ItemKind.LiveFolder || item.Kind == ItemKind.Group) t.Controls.Add(_list, 1, row++);
            if (item.Kind == ItemKind.Group)
            {
                void Show() { _color.Text = _tint == null ? L.T("TintNone") : ""; _color.BackColor = _tint == null ? SystemColors.Control : ColorTranslator.FromHtml(_tint); }
                _color.Click += (s, e) => { if (_tint != null) { _tint = null; Show(); return; } using (var d = new ColorDialog { FullOpen = true }) if (d.ShowDialog(this) == DialogResult.OK) { _tint = "#" + (d.Color.ToArgb() & 0xFFFFFF).ToString("X6"); Show(); } };
                Show(); Add(L.T("GroupTint"), _color);
            }
            t.Controls.Add(new Label { Text = L.T("ItemMoreHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(330, 0), Margin = new Padding(3, 6, 3, 3) }, 1, row);
            Controls.Add(t); Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this); ResumeLayout(true);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            string Of(TextBox b) { string x = b.Text.Trim().Trim('"'); return x.Length == 0 ? null : x; }
            _item.CtrlTarget = Of(_ctrl); _item.MiddleTarget = Of(_middle); _item.Badge = Of(_badge); _item.AsUser = _user.Checked; _item.AsList = _list.Checked; _item.Tint = _tint;
            if (_sources != null) _item.WebWindow = _window.Checked;
            if (_sources != null) _item.Browser = _browser.SelectedIndex <= 0 ? null : _sources[_browser.SelectedIndex - 1].Key;
        }
    }

    /// <summary>Fertige Docks als Anfang; alles darin lässt sich ändern.</summary>
    internal static class DockTemplates
    {
        public static List<(string Name, DockItem[] Items)> All()
        {
            DockItem S(string action) { return SystemActions.Item(action); }
            DockItem A(string name, string target) { return new DockItem { Name = name, Target = target }; }
            DockItem Gap() { return new DockItem { Kind = ItemKind.Gap, Name = "|" }; }
            return new List<(string, DockItem[])>
            {
                (L.T("TemplateOffice"), new[] { S(RingTools.Office), S(RingTools.Mail), S(Helpers.Calendar), S(Helpers.Tasks), Gap(), S(DayTools.Overview), S(DayTools.WorkEnd), S(Helpers.Notes), S(SmallTools.Convert) }),
                (L.T("TemplateAdmin"), new[] { S(Helpers.ServerView), S(TechTools.Services), S(TechTools.Network), S(TechTools.Ports), Gap(), S(SmallTools.Terminal), S(SmallTools.Subnet), A(L.T("TemplateManage"), "compmgmt.msc"), A("Registry", "regedit.exe") }),
                (L.T("TemplateDev"), new[] { S(Projects.Action), S(TechTools.Git), S(TechTools.GitHub), S(TechTools.Docker), S(TechTools.Wsl), Gap(), S(SmallTools.Terminal), S(TechTools.Ports), S(SmallTools.Palette) }),
                (L.T("TemplateSchool"), new[] { S(DayTools.Study), S(DayTools.Cards), S(DayTools.Habit), S(Helpers.Tasks), Gap(), S(SmallTools.Count), S(SmallTools.Convert), S(Helpers.Timer), S(Helpers.Notes) }),
                (L.T("TemplateShow"), new[] { S(PresentTools.Present), S(PresentTools.Sketch), S(PresentTools.Spot), S(PresentTools.Halo), Gap(), S(PresentTools.Keys), S(PresentTools.Big), S(SmallTools.Lens), S(PresentTools.Switches) })
            };
        }
    }
}
