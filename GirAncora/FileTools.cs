using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.IO.Enumeration;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    public class ShelfEntry { [XmlAttribute] public string Path { get; set; } = ""; [XmlAttribute] public DateTime Added { get; set; } }

    /// <summary>Ablagefach: Dateien und Ordner kurz merken und später anderswo hinziehen. Die Dateien bleiben, wo sie sind.</summary>
    internal static class Shelf
    {
        public const string Action = "Shelf";
        private const int Most = 60;
        private static List<ShelfEntry> List => LocalState.Current.Shelf;

        /// <summary>Was noch da ist; Abgelaufenes fällt heraus. Dateien im Netz gelten als vorhanden, statt darauf zu warten.</summary>
        public static List<string> Files()
        {
            int days = Features.Settings().ShelfDays;
            int gone = List.RemoveAll(e => days > 0 && DateTime.UtcNow - e.Added > TimeSpan.FromDays(days) || !Paths.ExistsOrNetwork(e.Path));
            if (gone > 0) LocalState.Current.Save();
            SharedShelf.Refresh();
            return SharedShelf.Known.Concat(List.Select(e => e.Path)).ToList();
        }

        public static int Count => List.Count + SharedShelf.Known.Count;

        public static void Add(IEnumerable<string> files)
        {
            foreach (string f in files)
            {
                List.RemoveAll(e => e.Path.Equals(f, StringComparison.OrdinalIgnoreCase));
                List.Insert(0, new ShelfEntry { Path = f, Added = DateTime.UtcNow });
            }
            if (List.Count > Most) List.RemoveRange(Most, List.Count - Most);
            LocalState.Current.Save();
        }

        public static void Remove(string file) { if (SharedShelf.Has(file)) { SharedShelf.Remove(new[] { file }); return; } List.RemoveAll(e => e.Path.Equals(file, StringComparison.OrdinalIgnoreCase)); LocalState.Current.Save(); }
        public static void Clear() { SharedShelf.Remove(SharedShelf.Known); List.Clear(); LocalState.Current.Save(); }

        public static DockItem Item(string path)
        {
            string name = Path.GetFileName(path.TrimEnd('\\'));
            return new DockItem { Kind = !Paths.IsNetwork(path) && Directory.Exists(path) ? ItemKind.LiveFolder : ItemKind.Shortcut, Name = name.Length > 0 ? name : path, Target = path };
        }
    }

    /// <summary>Das Neueste aus dem Ordner "Downloads".</summary>
    internal static class DownloadList
    {
        public const string Action = "Downloads";
        private const int Most = 15;

        public static string Folder
        {
            get
            {
                if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out IntPtr text) != 0) return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                try { return Marshal.PtrToStringUni(text); } finally { Marshal.FreeCoTaskMem(text); }
            }
        }

        /// <summary>Neuestes zuerst; was gerade noch lädt, fehlt.</summary>
        public static List<DockItem> Read()
        {
            string[] parts = { ".crdownload", ".part", ".partial", ".tmp", ".download", ".opdownload" };
            return new DirectoryInfo(Folder).EnumerateFileSystemInfos().Where(f => (f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0 && !parts.Contains(f.Extension.ToLowerInvariant()))
                .OrderByDescending(f => f.LastWriteTimeUtc > f.CreationTimeUtc ? f.LastWriteTimeUtc : f.CreationTimeUtc).Take(Most).Select(f => Shelf.Item(f.FullName)).ToList();
        }

        [DllImport("shell32.dll")] private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, int flags, IntPtr token, out IntPtr path);
    }

    /// <summary>Drucker als Ziel für Dateien. "Printer" ist der Standarddrucker, "Printer:Name" ein bestimmter.</summary>
    internal static class Printers
    {
        public const string Default = "Printer", Prefix = "Printer:";
        public static bool Is(string target) { return target == Default || target != null && target.StartsWith(Prefix, StringComparison.Ordinal); }
        public static bool Is(DockItem item) { return item.Kind == ItemKind.System && Is(item.Target); }

        /// <summary>Der Standarddrucker kann im Netz liegen; die Abfrage steht dann schon im Druckdienst.</summary>
        public static string NameOf(string target)
        {
            if (target != Default) return target.Substring(Prefix.Length);
            try { return new PrinterSettings().PrinterName; } catch (Exception ex) when (ex is Win32Exception || ex is InvalidPrinterException) { return ""; }
        }

        public static List<string> Installed()
        {
            try { return PrinterSettings.InstalledPrinters.Cast<string>().OrderBy(p => p, StringComparer.CurrentCultureIgnoreCase).ToList(); }
            catch (Win32Exception) { return new List<string>(); }
        }

        /// <summary>Warteschlange öffnen.</summary>
        public static void OpenQueue(string target, Action<string> error)
        {
            string name = NameOf(target);
            if (name.Length == 0) { error(L.T("PrinterNone")); return; }
            try { using (Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "rundll32.exe")) { UseShellExecute = false, ArgumentList = { "printui.dll,PrintUIEntry", "/o", "/n", name } })) { } }
            catch (Win32Exception ex) { error(ex.Message); }
        }

        /// <summary>Druckt mit dem Programm, das Windows für den Dateityp kennt.</summary>
        public static void Print(string target, IReadOnlyList<string> files, Action<string> error, Action<int> done)
        {
            string name = NameOf(target);
            if (name.Length == 0) { error(L.T("PrinterNone")); return; }
            var thread = new Thread(() =>
            {
                var failed = new List<string>();
                int sent = 0;
                foreach (string file in files.Where(File.Exists))
                    try
                    {
                        var info = new ProcessStartInfo(file) { UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true };
                        if (info.Verbs.Contains("printto", StringComparer.OrdinalIgnoreCase)) { info.Verb = "printto"; info.Arguments = "\"" + name + "\""; }
                        else if (target == Default && info.Verbs.Contains("print", StringComparer.OrdinalIgnoreCase)) info.Verb = "print";
                        else { failed.Add(Path.GetFileName(file)); continue; }
                        using (Process.Start(info)) { }
                        sent++;
                    }
                    catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException || ex is IOException) { failed.Add(Path.GetFileName(file)); }
                failed.AddRange(files.Where(Directory.Exists).Select(f => Path.GetFileName(f)));
                if (sent > 0) done(sent);
                if (failed.Count > 0) error(L.T("PrintFailed", string.Join(", ", failed.Take(8))));
            }) { IsBackground = true, Name = "Drucken" };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }
    }

    // ---------------------------------------------------------------------- Speicherfresser

    /// <summary>Welche Ordner und Dateien belegen den Platz? Liest nur Größen, löscht nichts.</summary>
    internal sealed class SpaceForm : Form
    {
        private sealed class Row { public string Name, Path; public long Size; public bool Folder, Done; public override string ToString() { return Name + ", " + SysLoad.Bytes(Size); } }

        private static SpaceForm _open;
        private readonly Label _where = new Label { AutoEllipsis = true, UseMnemonic = false, Size = new Size(470, 20), Margin = new Padding(3, 4, 3, 2) }, _state = new Label { AutoSize = true, Tag = "hinweis", Margin = new Padding(3, 4, 3, 4) };
        private readonly ListBox _list = new ListBox { DrawMode = DrawMode.OwnerDrawFixed, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle, Size = new Size(560, 380) };
        private readonly Button _up = new Button { AutoSize = true, MinimumSize = new Size(80, 28) }, _show = new Button { AutoSize = true, MinimumSize = new Size(110, 28) }, _stop = new Button { AutoSize = true, MinimumSize = new Size(90, 28) };
        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 300 };
        private readonly string _root;
        private string _path;
        private List<Row> _rows = new List<Row>();
        private CancellationTokenSource _cancel;
        private volatile bool _busy;
        private long _files;

        public static void Open(string root)
        {
            _open?.Close();
            _open = new SpaceForm(root);
            _open.FormClosed += (s, e) => _open = null;
            _open.Show(); _open.Activate();
        }

        private SpaceForm(string root)
        {
            _root = root;
            Dialogs.Setup(this, L.T("SpaceTitle"));
            TopMost = false; ShowInTaskbar = true;
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            _up.Text = L.T("SpaceUp"); _show.Text = L.T("ShowInExplorer"); _stop.Text = L.T("SpaceStop");
            var head = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            head.Controls.Add(_up); head.Controls.Add(_where);
            t.Controls.Add(head); t.Controls.Add(_list); t.Controls.Add(_state);
            var foot = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            foot.Controls.Add(_show); foot.Controls.Add(_stop);
            t.Controls.Add(foot);
            t.Controls.Add(new Label { Text = L.T("SpaceHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(560, 0), Margin = new Padding(3, 4, 3, 6) });
            Controls.Add(t);
            _list.ItemHeight = LogicalToDeviceUnits(30);
            _list.AccessibleName = L.T("SpaceTitle");
            _list.DrawItem += DrawRow;
            _list.DoubleClick += (s, e) => Enter2();
            _list.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.Handled = true; Enter2(); } if (e.KeyCode == Keys.Back) Up(); };
            _up.Click += (s, e) => Up();
            _show.Click += (s, e) => { string p = (_list.SelectedItem as Row)?.Path ?? _path; Task.Run(() => Launcher.ShowInExplorer(p)); };
            _stop.Click += (s, e) => { if (_busy) _cancel?.Cancel(); else Go(_path); };
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) { if (_busy) _cancel.Cancel(); else Close(); } };
            Load += (s, e) => Helpers.Place(this);
            _timer.Tick += (s, e) => Refresh2();
            Shown += (s, e) => Go(root);
        }

        protected override void Dispose(bool disposing) { if (disposing) { _cancel?.Cancel(); _timer.Dispose(); } base.Dispose(disposing); }

        private void Enter2() { if (_list.SelectedItem is Row r && r.Folder) Go(r.Path); }
        private void Up() { if (!Same(_path, _root) && Path.GetDirectoryName(_path.TrimEnd('\\')) is string p) Go(p); }
        private static bool Same(string a, string b) { return a.TrimEnd('\\').Equals(b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); }

        private void Go(string path)
        {
            _cancel?.Cancel();
            var cancel = _cancel = new CancellationTokenSource();
            _path = path; _where.Text = path; _files = 0; _busy = true;
            var rows = _rows = new List<Row>();
            _list.Items.Clear();
            Task.Run(() => Scan(path, rows, cancel.Token)).ContinueWith(_ => { try { BeginInvoke((Action)(() => { if (_cancel == cancel) { _busy = false; Refresh2(); _timer.Stop(); } })); } catch (InvalidOperationException) { } });
            _timer.Start();
            Refresh2();
        }

        private void Scan(string path, List<Row> rows, CancellationToken stop)
        {
            var folders = new List<Row>();
            try
            {
                foreach (FileSystemInfo f in new DirectoryInfo(path).EnumerateFileSystemInfos("*", new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = 0 }))
                {
                    if (stop.IsCancellationRequested) return;
                    if ((f.Attributes & FileAttributes.ReparsePoint) != 0 && !IsCloud(f.Attributes)) continue; // Verweise zählen woanders
                    var row = new Row { Name = f.Name, Path = f.FullName, Folder = f is DirectoryInfo };
                    if (row.Folder) folders.Add(row); else { row.Size = SizeOf(f.Attributes, ((FileInfo)f).Length); row.Done = true; Interlocked.Increment(ref _files); }
                    lock (rows) rows.Add(row);
                }
                Parallel.ForEach(folders, new ParallelOptions { MaxDegreeOfParallelism = 4 }, (row, loop) => { if (stop.IsCancellationRequested) { loop.Stop(); return; } Measure(row, stop); });
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is AggregateException) { Debug.WriteLine(ex.Message); }
        }

        /// <summary>Nur in der Cloud gespeicherte Dateien belegen hier nichts.</summary>
        private static bool IsCloud(FileAttributes a) { return ((int)a & 0x440000) != 0 || (a & FileAttributes.Offline) != 0; }
        private static long SizeOf(FileAttributes a, long length) { return IsCloud(a) ? 0 : length; }

        private void Measure(Row row, CancellationToken stop)
        {
            long sum = 0; int n = 0;
            var all = new FileSystemEnumerable<long>(row.Path, (ref FileSystemEntry e) => SizeOf(e.Attributes, e.Length), new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = true, AttributesToSkip = 0 })
            {
                ShouldIncludePredicate = (ref FileSystemEntry e) => !e.IsDirectory,
                ShouldRecursePredicate = (ref FileSystemEntry e) => (e.Attributes & FileAttributes.ReparsePoint) == 0 || IsCloud(e.Attributes)
            };
            try
            {
                foreach (long size in all)
                {
                    sum += size;
                    if ((++n & 255) != 0) continue;
                    if (stop.IsCancellationRequested) return;
                    row.Size = sum; Interlocked.Add(ref _files, 256);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Debug.WriteLine(ex.Message); }
            row.Size = sum; row.Done = true; Interlocked.Add(ref _files, n & 255);
        }

        private long _total;

        private void Refresh2()
        {
            List<Row> now;
            lock (_rows) now = _rows.OrderByDescending(r => r.Size).Take(200).ToList();
            lock (_rows) _total = _rows.Sum(r => r.Size);
            Row chosen = _list.SelectedItem as Row;
            int top = _list.TopIndex;
            _list.BeginUpdate();
            _list.Items.Clear();
            _list.Items.AddRange(now.ToArray());
            if (chosen != null && now.Contains(chosen)) _list.SelectedItem = chosen; else if (now.Count > 0 && !_busy) _list.SelectedIndex = 0;
            if (top < now.Count && now.Count > 0) _list.TopIndex = top;
            _list.EndUpdate();
            _up.Enabled = !Same(_path, _root);
            string stop = _busy ? L.T("SpaceStop") : L.T("SpaceAgain");
            if (_stop.Text != stop) _stop.Text = stop;
            _state.Text = _busy ? L.T("SpaceBusy", SysLoad.Bytes(_total), _files.ToString("N0", L.Culture)) : L.T("SpaceDone", SysLoad.Bytes(_total), _files.ToString("N0", L.Culture));
        }

        private void DrawRow(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _list.Items.Count) return;
            var row = (Row)_list.Items[e.Index];
            Palette p = ThemedControls.Current;
            bool chosen = (e.State & DrawItemState.Selected) != 0;
            Color back = chosen ? p.HighContrast ? p.Accent : Contrast.Mix(_list.BackColor, p.Accent, 0.18f) : _list.BackColor, text = chosen && p.HighContrast ? p.OnAccent : _list.ForeColor;
            float u = DeviceDpi / 96f;
            using (var brush = new SolidBrush(back)) e.Graphics.FillRectangle(brush, e.Bounds);
            if (_total > 0) using (var bar = new SolidBrush(Contrast.Mix(back, p.Accent, 0.30f))) e.Graphics.FillRectangle(bar, e.Bounds.X + 4 * u, e.Bounds.Bottom - 6 * u, (float)((e.Bounds.Width - 8 * u) * (row.Size / (double)_total)), 3 * u);
            int right = (int)(110 * u);
            TextRenderer.DrawText(e.Graphics, (row.Folder ? "▸ " : "    ") + row.Name, Font, new Rectangle(e.Bounds.X + (int)(6 * u), e.Bounds.Y + (int)(3 * u), e.Bounds.Width - right, e.Bounds.Height), text, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(e.Graphics, SysLoad.Bytes(row.Size) + (row.Done ? "" : " …"), Font, new Rectangle(e.Bounds.Right - right, e.Bounds.Y + (int)(3 * u), right - (int)(8 * u), e.Bounds.Height), text, TextFormatFlags.Right | TextFormatFlags.NoPrefix);
            if ((e.State & DrawItemState.Focus) != 0) e.DrawFocusRectangle();
        }
    }
}
