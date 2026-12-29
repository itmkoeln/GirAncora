using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    public class HistoryEntry
    {
        [XmlAttribute] public DateTime Time { get; set; }
        [XmlAttribute] public string File { get; set; } = "";
        public string Text { get; set; } = "";
    }

    /// <summary>
    /// Die letzten 20 Änderungen am Dock mit einem Bild davon, nur auf diesem PC. Was innerhalb von anderthalb Minuten nacheinander geändert wird,
    /// zählt als eine Änderung.
    /// </summary>
    internal static class History
    {
        private const int Keep = 20;
        private static readonly TimeSpan Together = TimeSpan.FromSeconds(90);
        private static readonly object Gate = new object();
        private static readonly Timer Wait = new Timer { Interval = 900 }; // bis das Dock die Änderung zeigt
        private static byte[] _pending;
        private static List<HistoryEntry> _list;
        private static string _what;

        /// <summary>Gesetzt von TrayApp: das sichtbare Dock als Bild, sonst null.</summary>
        public static Func<Bitmap> Picture = () => null;
        public static string Folder => Path.Combine(LocalState.Folder, "Verlauf");
        private static string ListFile => Path.Combine(Folder, "Verlauf.xml");

        static History() { Wait.Tick += (s, e) => { Wait.Stop(); Flush(); }; }

        public static List<HistoryEntry> Entries { get { lock (Gate) return Load().ToList(); } }

        private static List<HistoryEntry> Load()
        {
            if (_list != null) return _list;
            try { if (File.Exists(ListFile)) using (var r = new StreamReader(ListFile, Encoding.UTF8)) return _list = ((HistoryEntry[])new XmlSerializer(typeof(HistoryEntry[])).Deserialize(r)).Where(e => File.Exists(Path.Combine(Folder, e.File + ".zip"))).ToList(); }
            catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is UnauthorizedAccessException) { ErrorLog.Write(ex); }
            return _list = new List<HistoryEntry>();
        }

        /// <summary>Nach jedem Speichern, im Bedienfaden. what: feste Beschreibung statt des Vergleichs.</summary>
        public static void Saved(byte[] xml, string what = null)
        {
            _pending = xml; _what = what ?? _what;
            Wait.Stop(); Wait.Start();
        }

        public static void Flush()
        {
            byte[] xml = _pending; string what = _what;
            _pending = null; _what = null;
            if (xml == null) return;
            Bitmap picture = null;
            try { picture = Picture(); } catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException) { }
            // Beim Beenden bliebe für eine Aufgabe keine Zeit; die Dateien sind klein.
            lock (Gate)
                try { Store(xml, picture, what); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is System.Runtime.InteropServices.ExternalException) { ErrorLog.Write(ex); }
                finally { picture?.Dispose(); }
        }

        private static void Store(byte[] xml, Bitmap picture, string what)
        {
            List<HistoryEntry> list = Load();
            DockConfig now = ConfigStore.Parse(xml);
            if (now == null) return;
            HistoryEntry last = list.FirstOrDefault();
            bool replace = last != null && what == null && list.Count > 1 && DateTime.UtcNow - last.Time < Together;
            HistoryEntry before = replace ? list[1] : last;
            string text = what ?? (before == null ? L.T("HistoryFirst") : Describe(Transfer.Read(PathOf(before)), now));
            if (text == null) { if (replace) { Remove(last); list.Remove(last); SaveList(); } return; } // nichts Sichtbares geändert oder alles wieder wie vorher
            Directory.CreateDirectory(Folder);
            var entry = new HistoryEntry { Time = DateTime.UtcNow, Text = text, File = DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff") };
            string content = Encoding.UTF8.GetString(xml);
            using (var zip = new ZipArchive(File.Create(PathOf(entry)), ZipArchiveMode.Create))
            {
                using (Stream s = zip.CreateEntry("GirAncora.xml").Open()) s.Write(xml, 0, xml.Length);
                // Nur die Symbole und Verknüpfungen, die dieser Stand benutzt
                foreach (string folder in new[] { ConfigStore.LinksDir, ConfigStore.IconsDir })
                    if (Directory.Exists(folder))
                        foreach (string path in Directory.GetFiles(folder).Where(f => content.Contains(System.Security.SecurityElement.Escape(Path.GetFileName(f)))))
                            try { zip.CreateEntryFromFile(path, Path.GetFileName(folder) + "/" + Path.GetFileName(path)); } catch (IOException) { }
            }
            if (picture != null) picture.Save(ImageOf(entry), ImageFormat.Png);
            else if (before != null && File.Exists(ImageOf(before)) && !replace) { }
            if (replace) { Remove(last); list.Remove(last); }
            list.Insert(0, entry);
            foreach (HistoryEntry old in list.Skip(Keep).ToList()) { Remove(old); list.Remove(old); }
            SaveList();
        }

        private static void SaveList()
        {
            using (var w = new StreamWriter(ListFile + ".tmp", false, new UTF8Encoding(false))) new XmlSerializer(typeof(HistoryEntry[])).Serialize(w, _list.ToArray());
            File.Move(ListFile + ".tmp", ListFile, true);
        }

        public static string PathOf(HistoryEntry e) { return Path.Combine(Folder, Path.GetFileName(e.File) + ".zip"); }
        public static string ImageOf(HistoryEntry e) { return Path.Combine(Folder, Path.GetFileName(e.File) + ".png"); }
        private static void Remove(HistoryEntry e) { File.Delete(PathOf(e)); File.Delete(ImageOf(e)); }

        // ------------------------------------------------------------------ Was hat sich geändert?

        /// <summary>null, wenn beide gleich sind.</summary>
        internal static string Describe(DockConfig a, DockConfig b)
        {
            if (a == null) return L.T("HistoryChanged");
            var parts = new List<string>();
            List<string> Names(DockConfig c)
            {
                var all = new List<string>();
                void Walk(DockItem i) { foreach (DockItem x in i.Children) { all.Add(x.Kind == ItemKind.System ? Drives.Is(x) ? x.Name.Split('(').Last() is string end && end.Length < x.Name.Length ? "(" + end : x.Name : SystemActions.Name(x.Target) : string.IsNullOrWhiteSpace(x.Name) ? "–" : x.Name); Walk(x); } }
                foreach (DockItem root in c.Roots) Walk(root);
                return all;
            }
            List<string> old = Names(a), now = Names(b), gone = Minus(old, now), fresh = Minus(now, old);
            if (gone.Count == 1 && fresh.Count == 1 && old.Count == now.Count) parts.Add(L.T("HistoryRenamed", gone[0], fresh[0]));
            else
            {
                if (fresh.Count > 0) parts.Add(L.T("HistoryAdded", List(fresh)));
                if (gone.Count > 0) parts.Add(L.T("HistoryRemoved", List(gone)));
            }
            List<string> docksA = a.Docks.Select(d => d.Name).ToList(), docksB = b.Docks.Select(d => d.Name).ToList();
            if (Minus(docksB, docksA).Count > 0) parts.Add(L.T("HistoryDockAdded", List(Minus(docksB, docksA))));
            if (Minus(docksA, docksB).Count > 0) parts.Add(L.T("HistoryDockRemoved", List(Minus(docksA, docksB))));
            if (a.Settings.Design != b.Settings.Design) parts.Add(L.T("HistoryDesign", Designs.Name(b.Settings.Design)));
            else if (Text(a.Settings) != Text(b.Settings)) parts.Add(L.T("HistorySettings"));
            if (parts.Count == 0 && Text(a.Roots.ToArray()) != Text(b.Roots.ToArray())) parts.Add(old.SequenceEqual(now) ? L.T("HistoryEdited") : L.T("HistoryOrder"));
            if (parts.Count == 0 && Text(a.Docks) != Text(b.Docks)) parts.Add(L.T("HistoryChanged"));
            return parts.Count == 0 ? null : string.Join(". ", parts);
        }

        private static List<string> Minus(List<string> a, List<string> b) { List<string> rest = a.ToList(); foreach (string x in b) rest.Remove(x); return rest; }
        private static string List(List<string> names) { return string.Join(", ", names.Take(3)) + (names.Count > 3 ? " +" + (names.Count - 3) : ""); }
        private static string Text(object o) { using (var w = new StringWriter()) { new XmlSerializer(o.GetType()).Serialize(w, o); return w.ToString(); } }
    }

    internal sealed class HistoryForm : Form
    {
        private readonly ListBox _list = new ListBox { DrawMode = DrawMode.OwnerDrawFixed, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
        private readonly Button _back;
        private readonly Action<HistoryEntry> _restore;
        private readonly Dictionary<HistoryEntry, Bitmap> _images = new Dictionary<HistoryEntry, Bitmap>();

        private sealed class Row { public HistoryEntry Entry; public override string ToString() { return When(Entry) + ", " + Entry.Text; } }

        public HistoryForm(Action<HistoryEntry> restore)
        {
            _restore = restore;
            Dialogs.Setup(this, L.T("HistoryTitle"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = L.T("HistoryHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(500, 0), Margin = new Padding(3, 2, 3, 8) });
            _list.Size = new Size(500, 380);
            _list.ItemHeight = LogicalToDeviceUnits(78);
            _list.AccessibleName = L.T("HistoryTitle");
            _list.Items.AddRange(History.Entries.Select(e => (object)new Row { Entry = e }).ToArray());
            _list.DrawItem += DrawRow;
            t.Controls.Add(_list);
            Controls.Add(t);
            FlowLayoutPanel foot = Dialogs.OkCancel(this, L.T("HistoryRestore"));
            Controls.Add(foot);
            _back = (Button)AcceptButton;
            _list.SelectedIndexChanged += (s, e) => _back.Enabled = _list.SelectedIndex > 0; // der oberste Stand ist der jetzige
            _list.DoubleClick += (s, e) => { if (_back.Enabled) DialogResult = DialogResult.OK; };
            _back.Enabled = false;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            if (_list.Items.Count > 1) _list.SelectedIndex = 1;
            FormClosing += (s, e) => { if (DialogResult == DialogResult.OK && _list.SelectedItem is Row r) _restore(r.Entry); };
        }

        protected override void Dispose(bool disposing) { if (disposing) foreach (Bitmap b in _images.Values) b?.Dispose(); base.Dispose(disposing); }

        private static string When(HistoryEntry e)
        {
            DateTime t = e.Time.ToLocalTime();
            return t.Date == DateTime.Today ? L.T("Today") + ", " + t.ToString("t", L.Culture) : t.Date == DateTime.Today.AddDays(-1) ? L.T("Yesterday") + ", " + t.ToString("t", L.Culture) : t.ToString("g", L.Culture);
        }

        private Bitmap ImageOf(HistoryEntry e)
        {
            if (_images.TryGetValue(e, out Bitmap b)) return b;
            try { if (File.Exists(History.ImageOf(e))) using (var stream = new MemoryStream(File.ReadAllBytes(History.ImageOf(e)))) using (var raw = new Bitmap(stream)) b = new Bitmap(raw); }
            catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is UnauthorizedAccessException) { }
            return _images[e] = b;
        }

        private void DrawRow(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            HistoryEntry entry = ((Row)_list.Items[e.Index]).Entry;
            Palette p = ThemedControls.Current;
            bool chosen = (e.State & DrawItemState.Selected) != 0;
            Color back = chosen ? p.HighContrast ? p.Accent : Contrast.Mix(_list.BackColor, p.Accent, 0.18f) : _list.BackColor, text = chosen && p.HighContrast ? p.OnAccent : _list.ForeColor;
            float u = DeviceDpi / 96f;
            using (var brush = new SolidBrush(back)) e.Graphics.FillRectangle(brush, e.Bounds);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            float s = e.Bounds.Height - 10 * u;
            if (ImageOf(entry) is Bitmap image) e.Graphics.DrawImage(image, e.Bounds.X + 6 * u, e.Bounds.Y + 5 * u, s, s);
            else using (var pen = new Pen(Contrast.Mix(back, text, 0.3f), 1.5f * u)) { e.Graphics.DrawEllipse(pen, e.Bounds.X + 10 * u, e.Bounds.Y + 9 * u, s - 8 * u, s - 8 * u); e.Graphics.DrawEllipse(pen, e.Bounds.X + 6 * u + s * 0.33f, e.Bounds.Y + 5 * u + s * 0.33f, s * 0.34f, s * 0.34f); }
            int x = (int)(e.Bounds.X + s + 18 * u);
            using (var bold = new Font(Font, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, When(entry) + (e.Index == 0 ? "  ·  " + L.T("HistoryNow") : ""), bold, new Rectangle(x, e.Bounds.Y + (int)(10 * u), e.Bounds.Right - x - 6, (int)(20 * u)), text, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(e.Graphics, entry.Text, Font, new Rectangle(x, e.Bounds.Y + (int)(32 * u), e.Bounds.Right - x - 6, TextRenderer.MeasureText("Ag", Font).Height * 2 + 2), text, TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if ((e.State & DrawItemState.Focus) != 0) e.DrawFocusRectangle();
        }
    }
}
