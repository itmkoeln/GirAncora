using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Befehle von außen: Befehlszeile (vertraut) und girancora://-Links (fremd). Eine laufende Instanz bekommt sie über eine Pipe desselben Benutzers.</summary>
    internal static class Door
    {
        public const string Scheme = "girancora";
        private const string ClassKey = @"Software\Classes\" + Scheme;
        private static readonly string Pipe = "GirAncora." + Process.GetCurrentProcess().SessionId;

        /// <summary>Was ein Befehl tun soll. Link: kommt aus einem Link und gilt als fremd.</summary>
        internal sealed class Order
        {
            public string Verb = "", Name = "", Text = "";
            public int Minutes;
            public bool Link;
        }

        /// <summary>Aus der Befehlszeile: eine Zeile für Parse, null = kein Befehl. Beginnt sie mit einem Link, zählt nur dieser.</summary>
        public static string FromArguments(string[] args)
        {
            if (args.Length == 0) return null;
            if (args[0].StartsWith(Scheme + ":", StringComparison.OrdinalIgnoreCase)) return "L" + args[0];
            string verb = args[0].TrimStart('-', '/').ToLowerInvariant();
            if (args[0].Length < 3 || !args[0].StartsWith("--", StringComparison.Ordinal) || !Verbs.Contains(verb)) return null;
            string rest = Uri.EscapeDataString(string.Join(" ", args.Skip(verb == "timer" ? 2 : 1)));
            return "C" + Scheme + "://" + verb + (verb == "timer" ? "?minutes=" + Uri.EscapeDataString(args.ElementAtOrDefault(1) ?? "") + "&text=" + rest : "?name=" + rest);
        }

        private static readonly string[] Verbs = { "show", "hide", "search", "settings", "timer", "open", "layout" };

        internal static Order Parse(string line)
        {
            if (string.IsNullOrEmpty(line) || line.Length > 2000 || !Uri.TryCreate(line.Substring(1).Trim(), UriKind.Absolute, out Uri u) || u.Scheme != Scheme) return null;
            var o = new Order { Link = line[0] != 'C', Verb = (u.Host.Length > 0 ? u.Host : u.AbsolutePath.Trim('/')).ToLowerInvariant() };
            if (!Verbs.Contains(o.Verb)) return null;
            foreach (string pair in u.Query.TrimStart('?').Split('&'))
            {
                int at = pair.IndexOf('=');
                if (at < 1) continue;
                string value = new string(Uri.UnescapeDataString(pair.Substring(at + 1).Replace('+', ' ')).Where(c => !char.IsControl(c)).Take(120).ToArray()).Trim();
                switch (pair.Substring(0, at).ToLowerInvariant())
                {
                    case "name": case "page": o.Name = value; break;
                    case "text": o.Text = value; break;
                    case "minutes": int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out o.Minutes); break;
                }
            }
            return o;
        }

        /// <summary>An die laufende Instanz schicken; false = keine hört zu.</summary>
        public static bool Send(string line)
        {
            try
            {
                using (var pipe = new NamedPipeClientStream(".", Pipe, PipeDirection.Out, PipeOptions.CurrentUserOnly))
                {
                    pipe.Connect(3000);
                    Native.AllowSetForegroundWindow(-1);
                    byte[] data = Encoding.UTF8.GetBytes(line);
                    pipe.Write(data, 0, data.Length);
                }
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is TimeoutException || ex is UnauthorizedAccessException) { return false; }
        }

        /// <summary>Hört auf Befehle, bis das Programm endet.</summary>
        public static void Listen(SynchronizationContext ui)
        {
            Task.Run(async () =>
            {
                for (int failed = 0; failed < 5;)
                    try
                    {
                        using (var pipe = new NamedPipeServerStream(Pipe, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly))
                        {
                            await pipe.WaitForConnectionAsync().ConfigureAwait(false);
                            var data = new byte[4000]; int length = 0, n;
                            using (var limit = new CancellationTokenSource(2000))
                                while (length < data.Length && (n = await pipe.ReadAsync(data, length, data.Length - length, limit.Token).ConfigureAwait(false)) > 0) length += n;
                            string line = Encoding.UTF8.GetString(data, 0, length);
                            ui.Post(_ => Run(line), null);
                            failed = 0;
                        }
                    }
                    catch (OperationCanceledException) { }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { failed++; await Task.Delay(500).ConfigureAwait(false); }
            });
        }

        /// <summary>Im UI-Thread. Harmloses geschieht sofort; was ein Link starten will, wird erst gezeigt und gefragt.</summary>
        public static void Run(string line)
        {
            DockForm dock = SafeTools.Dock?.Invoke();
            Order o = Parse(line);
            if (dock == null || dock.IsDisposed) return;
            if (o == null) { dock.ShowHint(L.T("DoorUnknown"), 4); return; }
            if (o.Link && !Features.Settings().OpenLinks || GuestMode.On && o.Verb != "show" && o.Verb != "hide") return;
            Journal.Write("Befehl " + o.Verb + (o.Link ? " (Link)" : ""));
            switch (o.Verb)
            {
                case "show": ShowAll?.Invoke(); break;
                case "hide": dock.HideDock(); break;
                case "search": ShowAll?.Invoke(); dock.SearchFor(o.Name.Length > 0 ? o.Name : o.Text); break;
                case "settings": dock.OpenSettingsPage(SettingsForm.PageNames().FirstOrDefault(p => p.Equals(o.Name, StringComparison.CurrentCultureIgnoreCase))); break;
                case "timer":
                    if (!Features.On(Features.Helpers) || o.Minutes < 1 || o.Minutes > 1440) { dock.ShowHint(L.T("DoorUnknown"), 4); break; }
                    if (LocalState.Current.Alarms.Count > 30) break; // ein Link soll keine Flut auslösen
                    Alarms.Add(new Alarm { Due = DateTime.UtcNow.AddMinutes(o.Minutes), Text = o.Text });
                    dock.ShowHint(L.T("CommandTimer", Alarms.Format(TimeSpan.FromMinutes(o.Minutes))), 3);
                    break;
                case "layout":
                    WindowLayout layout = Layouts.Active.FirstOrDefault(l => string.Equals(l.Name, o.Name, StringComparison.CurrentCultureIgnoreCase));
                    if (layout == null) dock.ShowHint(L.T("DoorMissing", o.Name), 4);
                    else if (Allowed(dock, o, layout.Name)) dock.ApplyLayout(layout);
                    break;
                case "open":
                    DockItem item = dock.FindByName(o.Name);
                    if (item == null) dock.ShowHint(L.T("DoorMissing", o.Name), 4);
                    else if (Allowed(dock, o, item.Name + "\n" + item.Target)) dock.Activate(item);
                    break;
            }
        }

        public static Action ShowAll;

        private static bool Allowed(DockForm dock, Order o, string what)
        {
            if (!o.Link) return true;
            bool yes = false;
            dock.RunDialog(() => yes = MessageForm.Ask(null, "GirAncora", L.T("DoorQuestion", what)));
            return yes;
        }

        /// <summary>Links bei Windows anmelden oder wieder abmelden, nur für diesen Benutzer. Fremde Einträge bleiben stehen.</summary>
        public static void Register(bool on)
        {
            string exe = Environment.ProcessPath, command = "\"" + exe + "\" \"%1\"";
            try
            {
                string now;
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(ClassKey + @"\shell\open\command")) now = k?.GetValue(null) as string;
                if (on == (now == command)) { if (on || now == null) return; }
                if (!on) { if (now.Contains("GirAncora", StringComparison.OrdinalIgnoreCase)) Registry.CurrentUser.DeleteSubKeyTree(ClassKey, false); return; }
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(ClassKey)) { k.SetValue(null, "URL:GirAncora"); k.SetValue("URL Protocol", ""); }
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(ClassKey + @"\DefaultIcon")) k.SetValue(null, "\"" + exe + "\",0");
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(ClassKey + @"\shell\open\command")) k.SetValue(null, command);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.Security.SecurityException || ex is IOException) { ErrorLog.Write(ex); }
        }
    }

    // ---------------------------------------------------------------------- Protokoll

    /// <summary>Ablauf-Protokoll zur Fehlersuche, nur auf Wunsch und höchstens 24 Stunden. Ohne Namen von Programmen, Dateien und Aufgaben.</summary>
    internal static class Journal
    {
        private static readonly object Gate = new object();
        private static DateTime _until;
        private static string FilePath => Path.Combine(LocalState.Folder, "Protokoll.log");
        public static bool On => DateTime.UtcNow < _until;

        public static void Load() { if (DateTime.TryParse(ToolBox.Read("Journal"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime until) && until < DateTime.UtcNow.AddDays(1.1)) _until = until; }
        public static void Turn(bool on)
        {
            if (on) try { File.Delete(FilePath); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
            _until = on ? DateTime.UtcNow.AddHours(24) : default(DateTime);
            ToolBox.Write("Journal", on ? _until.ToString("o", CultureInfo.InvariantCulture) : null);
            Write("Protokoll beginnt");
        }

        public static void Write(string line)
        {
            if (!On) return;
            lock (Gate)
                try
                {
                    if (File.Exists(FilePath) && new FileInfo(FilePath).Length > 1 << 20) File.Move(FilePath, FilePath + ".alt", true);
                    File.AppendAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff ", CultureInfo.InvariantCulture) + line + Environment.NewLine);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
        }

        public static string Recent()
        {
            lock (Gate)
                try { string t = File.Exists(FilePath) ? File.ReadAllText(FilePath) : ""; return ErrorLog.Anonymous(t.Length > 4000 ? "…" + t.Substring(t.Length - 4000) : t).Trim(); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return ""; }
        }
    }

    // ---------------------------------------------------------------------- Selbsttest

    internal static class SelfTest
    {
        internal sealed class Line { public bool Good; public string Text; }

        /// <summary>Alles, was sich ohne Internet prüfen lässt. Im UI-Thread, darum nur kurze Prüfungen; Netzlaufwerke werden übersprungen.</summary>
        public static List<Line> Run()
        {
            var all = new List<Line>();
            void Add(bool good, string text) { all.Add(new Line { Good = good, Text = text }); }
            Settings s = Features.Settings();
            Add(true, L.T("TestSystem", System.Runtime.InteropServices.RuntimeInformation.OSDescription.Trim(), Environment.Version));
            Add(true, L.T("TestScreens", string.Join(", ", Screen.AllScreens.Select(m => m.Bounds.Width + " × " + m.Bounds.Height + " (" + (int)Math.Round(Native.ScaleAt(new Point(m.Bounds.X + m.Bounds.Width / 2, m.Bounds.Y + m.Bounds.Height / 2)) * 100) + " %)"))));
            bool far = Paths.IsNetwork(ConfigStore.DataDir);
            if (!far) Add(DataForm.IsWritable(ConfigStore.DataDir), L.T("TestFolder", ConfigStore.DataDir));
            DockConfig saved = far ? null : ConfigStore.ReadCurrent();
            if (!far) Add(saved != null, L.T("TestConfig"));
            string backups = Backups.Folder;
            if (!Paths.IsNetwork(backups)) { int n = Backups.List(backups).Count(); Add(n > 0, L.T("TestBackups", n)); }
            List<string> gone = saved == null ? new List<string>() : saved.Roots.SelectMany(Deep).Where(Missing).Select(i => i.Name).ToList();
            Add(gone.Count == 0, L.T("TestTargets", gone.Count == 0 ? L.T("TestAllFound") : string.Join(", ", gone.Take(6)) + (gone.Count > 6 ? " …" : "")));
            List<string> taken = TrayApp.KeysTaken;
            Add(taken.Count == 0, L.T("TestKeys", taken.Count == 0 ? L.T("TestAllFree") : string.Join(", ", taken)));
            int errors = ErrorLog.Days(7);
            Add(errors == 0, L.T("TestErrors", errors));
            using (Process p = Process.GetCurrentProcess()) Add(p.PrivateMemorySize64 < 400L << 20, L.T("TestMemory", (int)(p.PrivateMemorySize64 >> 20), DockForm.FrameTime.ToString("0.0", L.Culture)));
            Add(true, L.T("TestStart", Autostart.Enabled ? L.T("TestYes") : L.T("TestNo")));
            if (s.OpenLinks) Add(true, L.T("TestLinks"));
            return all;
        }

        private static IEnumerable<DockItem> Deep(DockItem i) { return i.Children.SelectMany(c => new[] { c }.Concat(Deep(c))); }
        private static bool Missing(DockItem i)
        {
            if (i.Kind != ItemKind.Shortcut && i.Kind != ItemKind.LiveFolder || i.IsUrl) return false;
            string t = i.ExpandedTarget;
            return Path.IsPathFullyQualified(t) && !Paths.IsNetwork(t) && !File.Exists(t) && !Directory.Exists(t);
        }
    }

    internal sealed class SelfTestForm : MiniForm
    {
        public SelfTestForm() : base(L.T("SelfTest"))
        {
            List<SelfTest.Line> all = SelfTest.Run();
            T.Controls.Add(Hint(L.T("SelfTestHint"), 460));
            foreach (SelfTest.Line l in all)
                T.Controls.Add(new Label { Text = (l.Good ? "✓  " : "⚠  ") + l.Text, AutoSize = true, MaximumSize = new Size(460, 0), Margin = new Padding(3, 3, 3, 3), Font = l.Good ? Font : new Font(Font, FontStyle.Bold), UseMnemonic = false });
            var log = Check(L.T("Journal"), Journal.On, () => { });
            log.Margin = new Padding(3, 12, 3, 3);
            log.CheckedChanged += (s, e) => Journal.Turn(log.Checked);
            T.Controls.Add(log);
            T.Controls.Add(Hint(L.T("JournalHint"), 460));
            T.Controls.Add(Row(Btn(L.T("PutCopy"), () => Copy(ErrorLog.Anonymous(string.Join("\r\n", all.Select(l => (l.Good ? "OK  " : "!   ") + l.Text))))), Btn(L.T("OpenDataFolder"), () => Launcher.ShowInExplorer(LocalState.Folder)), Btn(L.T("Close"), Close)));
            Finish();
        }
    }

    // ---------------------------------------------------------------------- Erweiterungen

    /// <summary>
    /// Erweiterungen liefern nur Daten: eine JSON-Datei je Quelle im Ordner "Extensions" des Datenordners. Andere Programme schreiben sie, GirAncora liest sie.
    /// Fremder Code läuft hier nie; was eine Datei öffnen will und keine Webadresse ist, wird vorher gezeigt und gefragt.
    /// </summary>
    internal static class Extensions
    {
        public const string Action = "Extensions";
        internal static readonly Gadget[] Gadgets =
        {
            new Gadget { Action = Action, Feature = Features.Tech, Name = () => L.T("Extensions"), Rgb = 0x6B5AA8, Group = 4, Ring = Read, Empty = () => L.T("ExtensionsEmpty"), Setup = Setup,
                Draw = (g, pen, brush) => { g.DrawLines(pen, new[] { P(-26, -8), P(-10, -8), P(-10, -26), P(8, -26), P(8, -8), P(26, -8), P(26, 24), P(-26, 24), P(-26, -8) }); g.FillEllipse(brush, -7, 2, 14, 14); } }
        };
        private static string Folder => Path.Combine(ConfigStore.DataDir, "Extensions");

        private static List<DockItem> Read()
        {
            var list = new List<DockItem>();
            string folder = Folder;
            try { if (!Directory.Exists(folder)) return list; foreach (FileInfo f in new DirectoryInfo(folder).EnumerateFiles("*.json").OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase).Take(20)) if (f.Length <= 256 << 10) list.AddRange(ReadOne(File.ReadAllText(f.FullName), Path.GetFileNameWithoutExtension(f.Name))); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
            return list.Take(36).ToList();
        }

        internal static List<DockItem> ReadOne(string json, string file)
        {
            var list = new List<DockItem>();
            try
            {
                using (JsonDocument doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip, MaxDepth = 8 }))
                {
                    if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("entries", out JsonElement entries) || entries.ValueKind != JsonValueKind.Array) throw new JsonException("entries");
                    foreach (JsonElement e in entries.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object).Take(36))
                    {
                        string name = Text(e, "name", 60), value = Text(e, "value", 60), open = Text(e, "open", 1000), glyph = Text(e, "sign", 4);
                        if (name.Length + value.Length == 0) continue;
                        DockItem item = Entry(name + (name.Length > 0 && value.Length > 0 ? ": " : "") + value, Action, dock => Open(dock, name, value, open));
                        if (glyph.Length > 0) ((SearchAction)item.Data).Emoji = glyph;
                        list.Add(item);
                    }
                }
            }
            catch (JsonException) { list.Add(Entry(L.T("ExtensionBroken", file), Action, _ => null)); }
            return list;
        }

        private static string Text(JsonElement e, string key, int max)
        {
            if (!e.TryGetProperty(key, out JsonElement v)) return "";
            string t = v.ValueKind == JsonValueKind.String ? v.GetString() : v.ValueKind == JsonValueKind.Number ? v.GetRawText() : "";
            return new string(t.Where(c => !char.IsControl(c)).Take(max).ToArray()).Trim();
        }

        private static string Open(DockForm dock, string name, string value, string open)
        {
            if (open.Length == 0) return value.Length == 0 ? null : ToolBox.Copy(value);
            bool web = Uri.TryCreate(open, UriKind.Absolute, out Uri u) && (u.Scheme == "https" || u.Scheme == "http");
            if (!web)
            {
                bool yes = false;
                dock.RunDialog(() => yes = MessageForm.Ask(null, L.T("Extensions"), L.T("ExtensionQuestion", name, open)));
                if (!yes) return null;
            }
            return ToolBox.Start(web ? u.AbsoluteUri : open);
        }

        private static void Setup()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                if (!Directory.EnumerateFiles(Folder).Any())
                    File.WriteAllText(Path.Combine(Folder, "Beispiel.json"), "{\n  \"entries\": [\n    { \"name\": \"Solar\", \"value\": \"12,4 kWh\", \"sign\": \"☀\" },\n    { \"name\": \"GitHub\", \"open\": \"https://github.com\" }\n  ]\n}\n", new UTF8Encoding(false));
                Launcher.ShowInExplorer(Folder);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Dialogs.Error(null, ex.Message); }
        }
    }

    // ---------------------------------------------------------------------- Übernahme

    /// <summary>Programme aus Taskleiste, Startmenü, Desktop oder einem Ordner mit Verknüpfungen übernehmen, z. B. dem eines anderen Docks.</summary>
    internal sealed class AdoptForm : Form
    {
        private readonly CheckedListBox _list = new CheckedListBox { Width = 420, Height = 300, CheckOnClick = true, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
        private readonly ComboBox _from = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 420 };
        private readonly Label _none = new Label { AutoSize = true, Tag = "hinweis", MaximumSize = new Size(420, 0), Text = L.T("AdoptNone"), Margin = new Padding(3, 3, 3, 3) };
        private List<string> _files = new List<string>();
        private string _folder;

        public List<DockItem> Picked { get; private set; } = new List<DockItem>();

        public AdoptForm()
        {
            Dialogs.Setup(this, L.T("Adopt"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = L.T("AdoptHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(420, 0), Margin = new Padding(3, 2, 3, 8) });
            _from.Items.AddRange(L.T("AdoptSources").Split(';').Select(x => (object)x.Trim()).ToArray());
            t.Controls.Add(_from); t.Controls.Add(_list); t.Controls.Add(_none);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this, L.T("AdoptAdd")));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            _from.SelectedIndexChanged += (s, e) => { if (_from.SelectedIndex == 3) { _folder = DataForm.PickFolder(this, _folder); if (_folder == null) { _from.SelectedIndex = 0; return; } } Fill(); };
            _from.SelectedIndex = 0;
        }

        private void Fill()
        {
            string At(Environment.SpecialFolder f, string sub = "") => Path.Combine(Environment.GetFolderPath(f), sub);
            int kind = _from.SelectedIndex;
            _files = (kind == 0 ? Links(At(Environment.SpecialFolder.ApplicationData, @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"), false)
                : kind == 1 ? Links(At(Environment.SpecialFolder.StartMenu), true).Concat(Links(At(Environment.SpecialFolder.CommonStartMenu), true))
                : kind == 2 ? Links(At(Environment.SpecialFolder.DesktopDirectory), false).Concat(Links(At(Environment.SpecialFolder.CommonDesktopDirectory), false))
                : Links(_folder, true)).GroupBy(f => Path.GetFileNameWithoutExtension(f), StringComparer.CurrentCultureIgnoreCase).Select(g => g.First()).OrderBy(f => Path.GetFileName(f), StringComparer.CurrentCultureIgnoreCase).ToList();
            _list.BeginUpdate(); _list.Items.Clear();
            foreach (string f in _files) _list.Items.Add(Path.GetFileNameWithoutExtension(f), kind == 0);
            _list.EndUpdate();
            _none.Visible = _files.Count == 0;
        }

        private static List<string> Links(string folder, bool deep)
        {
            try
            {
                return string.IsNullOrEmpty(folder) || !Directory.Exists(folder) ? new List<string>()
                    : new DirectoryInfo(folder).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = deep, MaxRecursionDepth = 6, IgnoreInaccessible = true }).Where(f => f.Extension.ToLowerInvariant() is string x && (x == ".lnk" || x == ".url")).Take(800).Select(f => f.FullName).ToList();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return new List<string>(); }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            try { Picked = _list.CheckedIndices.Cast<int>().Take(60).Select(i => ItemFactory.FromFile(_files[i])).ToList(); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Dialogs.Error(this, ex.Message); e.Cancel = true; }
        }
    }
}
