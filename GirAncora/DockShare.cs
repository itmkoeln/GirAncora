using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Ein einzelnes Dock als Datei zum Weitergeben: Dock.xml mit den benutzten Verknüpfungen und Symbolen als ZIP.</summary>
    internal static class DockFile
    {
        public const string Extension = ".girdock";
        public static string Filter => "GirAncora Dock|*" + Extension;
        private const long MaxBytes = 50L * 1024 * 1024;

        /// <summary>Ohne Tasten, Bedingungen und Benutzernamen in Pfaden: Die sagen nur dem etwas, der sie angelegt hat.</summary>
        public static void Write(string file, DockPage page)
        {
            var copy = new DockPage { Id = "", Root = page.Root.Copy(), Design = page.Design, Opacity = page.Opacity };
            if (page.Design is DockDesign look && OwnDesigns.Of(look) is OwnDesign own) { copy.Shared = own.Copy(); copy.OwnDesign = 0; }
            if (copy.Root.Name.Length == 0 || copy.Root.Name == "Dock") copy.Root.Name = L.T("DockMain");
            string temp = file + ".tmp";
            using (var zip = new ZipArchive(File.Create(temp), ZipArchiveMode.Create))
            {
                var packed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                string Pack(string path, string folder, params string[] kinds)
                {
                    if (string.IsNullOrEmpty(path)) return path;
                    string full = Environment.ExpandEnvironmentVariables(path);
                    if (!kinds.Contains(Path.GetExtension(full).ToLowerInvariant()) || !File.Exists(full)) return General(path);
                    if (packed.TryGetValue(full, out string known)) return known;
                    string entry = folder + "/" + (packed.Count + 1) + Path.GetExtension(full).ToLowerInvariant();
                    zip.CreateEntryFromFile(full, entry);
                    return packed[full] = entry;
                }
                void Walk(DockItem i)
                {
                    if (i.Kind == ItemKind.Shortcut) i.Target = i.IsUrl ? i.Target : Pack(i.Target, "Links", ".lnk", ".url");
                    else if (i.Kind == ItemKind.LiveFolder) i.Target = General(i.Target);
                    i.IconPath = Pack(i.IconPath, "Icons", ".png", ".ico", ".jpg", ".jpeg", ".bmp", ".gif");
                    i.Rules = null; i.Uid = null; // Netzwerknamen und Programme sagen nur hier etwas
                    i.Check = i.CtrlTarget = i.MiddleTarget = i.Browser = null; i.AsUser = false; // Serveradressen und eigene Pfade; beim Einlesen fielen sie ohnehin weg
                    i.Site = i.Note = null; // Kunden und Notizen gehören nicht in fremde Hände
                    i.Arguments = General(i.Arguments); i.WorkingDirectory = General(i.WorkingDirectory);
                    i.Children.RemoveAll(c => c.Kind == ItemKind.System && (Layouts.Is(c.Target) || Drives.Is(c.Target))); // gehören zu den Monitoren dieses PCs
                    foreach (DockItem c in i.Children) Walk(c);
                }
                Walk(copy.Root);
                using (var w = new StreamWriter(zip.CreateEntry("Dock.xml").Open(), new UTF8Encoding(false))) Xml.Save<DockPage>(w, copy);
            }
            File.Move(temp, file, true);
        }

        /// <summary>C:\Users\anna\Documents wird %USERPROFILE%\Documents: passt dann auch bei anderen.</summary>
        internal static string General(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;
            foreach (string name in new[] { "LOCALAPPDATA", "APPDATA", "OneDrive", "USERPROFILE", "ProgramFiles", "ProgramFiles(x86)", "ProgramData", "windir" })
            {
                string value = Environment.GetEnvironmentVariable(name)?.TrimEnd('\\');
                if (string.IsNullOrEmpty(value) || value.Length < 4) continue;
                for (int at = path.IndexOf(value, StringComparison.OrdinalIgnoreCase); at >= 0; at = path.IndexOf(value, at + name.Length + 2, StringComparison.OrdinalIgnoreCase))
                {
                    int end = at + value.Length;
                    if (end < path.Length && path[end] != '\\' && path[end] != '"' && path[end] != ' ') { at = end - name.Length - 2; continue; } // C:\Program Files (x86) ist nicht C:\Program Files
                    if (end < path.Length && path[end] == ' ' && value.IndexOf(' ') >= 0) { at = end - name.Length - 2; continue; }
                    path = path.Substring(0, at) + "%" + name + "%" + path.Substring(end);
                }
            }
            return path;
        }

        /// <summary>null, wenn es keine Dock-Datei ist. Fremde Dateien: Größe und Art der Einträge werden geprüft, Administratorrechte fallen weg.</summary>
        public static DockPage Read(string file)
        {
            try
            {
                using (ZipArchive zip = ZipFile.OpenRead(file))
                {
                    ZipArchiveEntry xml = zip.GetEntry("Dock.xml");
                    if (xml == null || xml.Length > 5 << 20 || zip.Entries.Count > 1000 || zip.Entries.Sum(e => e.Length) > MaxBytes) return null;
                    DockPage page;
                    using (Stream s = xml.Open()) page = Xml.Load<DockPage>(s);
                    if (page.Root == null) return null;
                    page.Id = Guid.NewGuid().ToString("N").Substring(0, 8);
                    page.Keys = 0; page.Win = false; page.Rules = new List<DockRule>();
                    page.Root.Kind = ItemKind.Group;
                    page.OwnDesign = 0; page.Shared?.Tidy();
                    int left = 500;
                    void Walk(DockItem i, int depth)
                    {
                        i.RunAsAdmin = false; i.Check = null; i.Site = null; i.Note = null; i.Rules = null; i.Uid = null;
                        i.Children = i.Children?.Where(c => c != null && c.Kind <= ItemKind.System && !Layouts.Is(c.Target) && !Drives.Is(c.Target) && left-- > 0 && depth < 8).ToList() ?? new List<DockItem>();
                        i.Name = i.Name ?? "";
                        foreach (DockItem c in i.Children) Walk(c, depth + 1);
                    }
                    Walk(page.Root, 0);
                    Paths.Clean(page.Root);
                    return page;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException || ex is InvalidOperationException) { return null; }
        }

        /// <summary>Wohin die mitgelieferten Verknüpfungen wirklich führen; sonst stünde in der Übersicht nur ein Dateiname.</summary>
        public static Dictionary<string, string> Reveal(string file, DockPage page)
        {
            var result = new Dictionary<string, string>();
            string temp = Path.Combine(Path.GetTempPath(), "GirAncora-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                using (ZipArchive zip = ZipFile.OpenRead(file))
                    foreach (string entry in Below(page.Root).Select(i => i.Target ?? "").Where(t => t.StartsWith("Links/", StringComparison.Ordinal)).Distinct())
                    {
                        result[entry] = "?";
                        ZipArchiveEntry e = zip.GetEntry(entry);
                        string ext = Path.GetExtension(entry).ToLowerInvariant();
                        if (e == null || ext != ".lnk" && ext != ".url") continue;
                        string copy = Path.Combine(temp, result.Count + ext);
                        e.ExtractToFile(copy, true);
                        try
                        {
                            object shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
                            object link = IconLoader.ComGet(shell, "CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, copy);
                            string target = (string)IconLoader.ComGet(link, "TargetPath") ?? "";
                            if (ext == ".lnk") target += " " + (string)IconLoader.ComGet(link, "Arguments");
                            if (target.Trim().Length > 0) result[entry] = target.Trim();
                        }
                        catch (Exception ex) when (ex is System.Reflection.TargetInvocationException || ex is System.Runtime.InteropServices.COMException || ex is ArgumentException || ex is TypeLoadException || ex is MissingMethodException) { }
                    }
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException) { }
            finally { try { Directory.Delete(temp, true); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } }
            return result;
        }

        private static IEnumerable<DockItem> Below(DockItem item) { return item.Children.SelectMany(c => new[] { c }.Concat(Below(c))); }

        /// <summary>Holt die mitgelieferten Dateien in den Datenordner. Der Name im Archiv zählt nie als Pfad.</summary>
        public static void Unpack(string file, DockPage page)
        {
            string temp = Path.Combine(Path.GetTempPath(), "GirAncora-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                using (ZipArchive zip = ZipFile.OpenRead(file))
                {
                    string Get(string entry, DockItem item, string folder, string into, params string[] kinds)
                    {
                        if (entry == null || !entry.StartsWith(folder + "/", StringComparison.Ordinal)) return entry;
                        ZipArchiveEntry e = zip.GetEntry(entry);
                        string ext = Path.GetExtension(entry).ToLowerInvariant();
                        if (e == null || !kinds.Contains(ext)) return null;
                        string name = string.Concat(item.Name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)).Trim('.', ' ');
                        string copy = Path.Combine(temp, (name.Length == 0 ? "Eintrag" : name.Length > 60 ? name.Substring(0, 60) : name) + ext);
                        e.ExtractToFile(copy, true);
                        return ConfigStore.CopyInto(into, copy); // beim Speichern wird der Pfad PC-unabhängig
                    }
                    void Walk(DockItem i)
                    {
                        if (i.Kind == ItemKind.Shortcut) i.Target = Get(i.Target, i, "Links", ConfigStore.LinksDir, ".lnk", ".url") ?? "";
                        i.IconPath = Get(i.IconPath, i, "Icons", ConfigStore.IconsDir, ".png", ".ico", ".jpg", ".jpeg", ".bmp", ".gif");
                        foreach (DockItem c in i.Children) Walk(c);
                    }
                    Walk(page.Root);
                }
            }
            finally { try { Directory.Delete(temp, true); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } }
        }
    }

    /// <summary>Zeigt vor dem Einfügen, was in einer fremden Dock-Datei steckt.</summary>
    internal sealed class DockImportForm : Form
    {
        /// <summary>null = abgebrochen oder keine Dock-Datei. Speichern muss der Aufrufer.</summary>
        public static DockPage Ask(IWin32Window owner, string file)
        {
            DockPage page = DockFile.Read(file);
            if (page == null) { Dialogs.Error(owner, L.T("NotADock", Path.GetFileName(file))); return null; }
            using (var form = new DockImportForm(page, DockFile.Reveal(file, page))) if (form.ShowDialog(owner) != DialogResult.OK) return null;
            try { DockFile.Unpack(file, page); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException) { Dialogs.Error(owner, ex.Message); return null; }
            if (page.Shared != null && OwnDesigns.Add(page.Shared) is OwnDesign own) page.Design = own.Value;
            page.Shared = null;
            return page;
        }

        private DockImportForm(DockPage page, Dictionary<string, string> links)
        {
            Dialogs.Setup(this, L.T("DockImport"));
            StartPosition = FormStartPosition.CenterParent;
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = page.Name, AutoSize = true, UseMnemonic = false, MaximumSize = new Size(520, 0), Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 12, FontStyle.Bold), Margin = new Padding(3, 2, 3, 6) });
            var list = new ListView { View = View.Details, FullRowSelect = true, HeaderStyle = ColumnHeaderStyle.None, Size = new Size(520, 260), ShowItemToolTips = true };
            list.Columns.Add(L.T("Name"), 180); list.Columns.Add(L.T("Target"), 316);
            void Walk(DockItem item, string indent)
            {
                foreach (DockItem i in item.Children)
                {
                    string target = i.Kind == ItemKind.Group || i.Kind == ItemKind.Sequence ? "" : i.Kind == ItemKind.System ? SystemActions.Name(i.Target ?? "") : ((links.TryGetValue(i.Target ?? "", out string real) ? real : i.Target ?? "") + " " + i.Arguments).Trim();
                    list.Items.Add(new ListViewItem(new[] { indent + i.Name, target }) { ToolTipText = target });
                    Walk(i, indent + "    ");
                }
            }
            Walk(page.Root, "");
            t.Controls.Add(list);
            t.Controls.Add(new Label { Text = L.T("DockImportHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(520, 0), Margin = new Padding(3, 6, 3, 3) });
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
        }
    }
}
