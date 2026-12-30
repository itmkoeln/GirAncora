using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GirAncora
{
    internal enum DiskHealth { Unknown, Good, Watch, Bad }

    /// <summary>Eine Festplatte, wie smartctl sie beschreibt, mit einem Urteil in Klartext.</summary>
    internal sealed class DiskReport
    {
        public string Device, Type, Model = "", Serial = "", TestText;
        public long Bytes;
        public int? Temperature, Hours, Used, Moved, Pending, Lost, Spare;
        public int TestLeft = -1; // 0 bis 100: läuft gerade
        public bool Solid, TestFailed;
        public DiskHealth Health;
        public readonly List<string> Reasons = new List<string>();
        public DateTime When;

        public string Title => (Model.Length > 0 ? Model : Device) + (Bytes > 0 ? "  ·  " + SizeText : "");
        private string SizeText => Bytes >= 1000000000000 ? (Bytes / 1e12).ToString("0.#", L.Culture) + " TB" : (Bytes / 1e9).ToString("0", L.Culture) + " GB";
        public string Key => Serial.Length > 0 ? Serial : Model + Device;

        public static DiskReport Parse(string json, DateTime when)
        {
            using (JsonDocument doc = JsonDocument.Parse(json))
            {
                JsonElement root = doc.RootElement;
                JsonElement? At(string path)
                {
                    JsonElement e = root;
                    foreach (string part in path.Split('.')) if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(part, out e)) return null;
                    return e;
                }
                string Text(string path) { return At(path) is JsonElement e && e.ValueKind == JsonValueKind.String ? e.GetString().Trim() : ""; }
                long? Number(string path) { return At(path) is JsonElement e && e.ValueKind == JsonValueKind.Number && e.TryGetDouble(out double d) ? (long)Math.Clamp(d, long.MinValue / 2, long.MaxValue / 2) : null; }
                int? Small(string path) { long? n = Number(path); return n == null ? null : (int)Math.Clamp(n.Value, 0, int.MaxValue); }
                IEnumerable<JsonElement> List(string path) { return At(path) is JsonElement e && e.ValueKind == JsonValueKind.Array ? e.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Object).ToList() : Enumerable.Empty<JsonElement>(); }

                var r = new DiskReport { When = when, Device = Text("device.name"), Type = Text("device.type") };
                r.Model = Text("model_name"); if (r.Model.Length == 0) r.Model = Text("scsi_model_name"); if (r.Model.Length == 0) r.Model = (Text("scsi_vendor") + " " + Text("scsi_product")).Trim();
                r.Serial = Text("serial_number"); r.Bytes = Number("user_capacity.bytes") ?? Number("nvme_total_capacity") ?? 0;
                r.Solid = Number("rotation_rate") == 0 || Text("device.protocol") == "NVMe";
                int? heat = Small("temperature.current"); if (heat > 0 && heat < 130) r.Temperature = heat;
                r.Hours = Small("power_on_time.hours");
                r.Used = Small("nvme_smart_health_information_log.percentage_used") ?? Small("endurance_used.current_percent");
                r.Spare = Small("nvme_smart_health_information_log.available_spare");
                r.Lost = Small("nvme_smart_health_information_log.media_errors");
                bool? passed = At("smart_status.passed") is JsonElement p && (p.ValueKind == JsonValueKind.True || p.ValueKind == JsonValueKind.False) ? p.GetBoolean() : null;

                bool any = false; var failing = new List<string>();
                foreach (JsonElement a in List("ata_smart_attributes.table"))
                {
                    int Of(string name) { return a.TryGetProperty(name, out JsonElement e) && e.ValueKind == JsonValueKind.Number && e.TryGetInt32(out int n) ? n : -1; }
                    string Str(string name) { return a.TryGetProperty(name, out JsonElement e) && e.ValueKind == JsonValueKind.String ? e.GetString() : ""; }
                    any = true;
                    // Manche Hersteller packen mehrere Zahlen in den Rohwert; lesbar ist die erste Zahl im Text
                    string raw = a.TryGetProperty("raw", out JsonElement w) && w.ValueKind == JsonValueKind.Object && w.TryGetProperty("string", out JsonElement s) && s.ValueKind == JsonValueKind.String ? s.GetString() : "";
                    int? count = Regex.Match(raw, @"^\s*(\d{1,9})(?!\d)") is Match m && m.Success ? int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : null;
                    int id = Of("id"); string label = Str("name");
                    if (id == 5) r.Moved = count; else if (id == 197) r.Pending = count; else if (id == 198 || id == 187) r.Lost = Math.Max(r.Lost ?? 0, count ?? 0);
                    if (r.Used == null && Regex.IsMatch(label, "Wear_Leveling_Count|SSD_Life_Left|Media_Wearout|Lifetime_Remain|Remaining_Life", RegexOptions.IgnoreCase) && Of("value") is int left && left >= 0 && left <= 100) { r.Used = 100 - left; r.Solid = true; }
                    if (Str("when_failed") == "now") failing.Add(label.Replace('_', ' '));
                }

                // Selbsttest: läuft einer, und wie ging der letzte aus?
                int state = Small("ata_smart_data.self_test.status.value") ?? -1;
                if (state >= 0 && state >> 4 == 15) r.TestLeft = Math.Clamp(Small("ata_smart_data.self_test.status.remaining_percent") ?? (state & 15) * 10, 0, 100);
                if (Small("nvme_self_test_log.current_self_test_operation.value") > 0) r.TestLeft = Math.Clamp(100 - (Small("nvme_self_test_log.current_self_test_completion_percent") ?? 0), 0, 100);
                JsonElement last = List("ata_smart_self_test_log.extended.table").Concat(List("ata_smart_self_test_log.standard.table")).Concat(List("nvme_self_test_log.table")).FirstOrDefault();
                if (last.ValueKind == JsonValueKind.Object)
                {
                    JsonElement result = last.TryGetProperty("status", out JsonElement one) ? one : last.TryGetProperty("self_test_result", out one) ? one : default;
                    if (result.ValueKind == JsonValueKind.Object && result.TryGetProperty("value", out JsonElement v) && v.TryGetInt32(out int code))
                    {
                        // ATA: oberes Halbbyte 0 gut, 1/2 abgebrochen, 15 läuft; NVMe: 0 gut, 5 bis 7 Fehler
                        bool nvme = last.TryGetProperty("self_test_result", out _); int kind = nvme ? code : code >> 4;
                        r.TestFailed = nvme ? code >= 5 && code <= 7 : kind >= 3 && kind <= 8;
                        r.TestText = r.TestFailed ? L.T("DiskTestBad") : kind == 0 ? L.T("DiskTestGood") : kind == 15 && !nvme ? null : L.T("DiskTestStopped");
                    }
                }

                // Urteil
                void Say(DiskHealth health, string why) { if (health > r.Health) r.Health = health; r.Reasons.Add(why); }
                if (passed != null || any || r.Used != null || r.Spare != null) r.Health = DiskHealth.Good;
                if (passed == false || Small("nvme_smart_health_information_log.critical_warning") > 0) Say(DiskHealth.Bad, L.T("DiskWhyFailed"));
                if (failing.Count > 0) Say(DiskHealth.Bad, L.T("DiskWhyValue", string.Join(", ", failing.Take(3))));
                if (r.Spare != null && r.Spare < (Small("nvme_smart_health_information_log.available_spare_threshold") ?? 0)) /* 0 und 0: Das Gerät macht keine Angabe */ Say(DiskHealth.Bad, L.T("DiskWhySpare"));
                if (r.TestFailed) Say(DiskHealth.Bad, L.T("DiskTestBad"));
                if (r.Pending > 0) Say(DiskHealth.Watch, L.T("DiskWhyPending", r.Pending));
                if (r.Lost > 0) Say(DiskHealth.Watch, L.T("DiskWhyLost", r.Lost));
                if (r.Moved > 0) Say(DiskHealth.Watch, L.T("DiskWhyMoved", r.Moved));
                if (r.Used >= 90) Say(DiskHealth.Watch, L.T("DiskWhyUsed", Math.Min(r.Used.Value, 999)));
                if (r.Temperature >= (r.Solid ? 75 : 58)) Say(DiskHealth.Watch, L.T("DiskWhyHot"));
                if (r.Health == DiskHealth.Good) r.Reasons.Add(L.T("DiskFine"));
                if (r.Health == DiskHealth.Unknown) r.Reasons.Add(L.T("DiskNoData"));
                return r;
            }
        }
    }

    /// <summary>
    /// Zustand der Festplatten über das mitgelieferte smartctl (smartmontools, eigenes Programm unter GPLv2). Lesen dürfen das nur Administratoren:
    /// Ein Klick startet GirAncora kurz mit erhöhten Rechten, das smartctl in einen nur für Administratoren beschreibbaren Ordner legt und die Berichte dorthin schreibt.
    /// Das tägliche Prüfen erledigt eine Windows-Aufgabe, die nur Dateien aus diesem Ordner startet.
    /// </summary>
    internal static class Disks
    {
        public const string Action = "DiskHealth", Order = "--disks", TaskName = "GirAncora Festplatten";
        private const string History = "DiskHistory", Told = "DiskTold", ScriptName = "pruefen.cmd", DailyFile = "taeglich.txt";
        private static readonly Regex DeviceName = new Regex(@"^/dev/[a-z0-9]{1,16}(,[0-9]{1,4}){0,3}$"), TypeName = new Regex(@"^[a-z0-9_]{1,16}([,+/][a-z0-9_]{1,16}){0,4}$");
        private static DateTime _next;

        internal static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "GirAncora-smartctl");
        public static bool Daily => File.Exists(Path.Combine(Folder, DailyFile));
        /// <summary>Beim Übersetzen auf dem eigenen Rechner fehlt smartctl, in den fertigen Programmen nie.</summary>
        public static bool Included => typeof(Disks).Assembly.GetManifestResourceInfo("smartctl.exe") != null;

        // ------------------------------------------------------------------ ohne besondere Rechte

        public static List<DiskReport> Read()
        {
            var list = new List<DiskReport>();
            try
            {
                if (!Directory.Exists(Folder)) return list;
                foreach (string file in Directory.GetFiles(Folder, "disk-*.json").OrderBy(f => f.Length).ThenBy(f => f, StringComparer.OrdinalIgnoreCase))
                    try { if (new FileInfo(file).Length < 4 << 20) list.Add(DiskReport.Parse(File.ReadAllText(file), File.GetLastWriteTime(file))); }
                    catch (Exception ex) when (ex is JsonException || ex is FileNotFoundException || ex is InvalidOperationException) { Debug.WriteLine(ex.Message); }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Debug.WriteLine(ex.Message); }
            return list;
        }

        /// <summary>GirAncora mit erhöhten Rechten für genau einen Auftrag; Fehlertext oder null.</summary>
        public static async Task<string> Elevated(params string[] order)
        {
            if (Environment.ProcessPath is not string me) return L.T("DiskFailed");
            try
            {
                var start = new ProcessStartInfo(me) { UseShellExecute = true, Verb = "runas" };
                start.ArgumentList.Add(Order); foreach (string o in order) start.ArgumentList.Add(o);
                using (Process p = Process.Start(start))
                {
                    if (p == null) return L.T("DiskFailed");
                    using (var limit = new System.Threading.CancellationTokenSource(TimeSpan.FromMinutes(4)))
                        try { await p.WaitForExitAsync(limit.Token); } catch (OperationCanceledException) { return L.T("DiskFailed"); }
                    return p.ExitCode == 0 ? null : L.T("DiskFailed");
                }
            }
            catch (System.ComponentModel.Win32Exception ex) { return ex.NativeErrorCode == 1223 ? L.T("ToolCancelled") : ex.Message; }
            catch (InvalidOperationException ex) { return ex.Message; }
        }

        /// <summary>Verlauf je Platte: höchstens ein Eintrag am Tag, 400 Tage. Aufbau: Schlüssel, Tag, Temperatur, Abnutzung, ausgetauschte Sektoren, Stunden.</summary>
        public static void Remember(List<DiskReport> reports)
        {
            if (reports.Count == 0) return;
            List<string> lines = ToolBox.Lines(History); int before = lines.Count; bool changed = false;
            foreach (DiskReport r in reports.Where(r => r.Health != DiskHealth.Unknown))
            {
                string head = Clean(r.Key) + "|" + r.When.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "|", line = head + r.Temperature + "|" + r.Used + "|" + r.Moved + "|" + r.Hours;
                int at = lines.FindIndex(l => l.StartsWith(head, StringComparison.Ordinal));
                if (at < 0) { lines.Add(line); changed = true; } else if (lines[at] != line) { lines[at] = line; changed = true; }
            }
            string oldest = DateTime.Today.AddDays(-400).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            lines.RemoveAll(l => l.Split('|') is string[] p && (p.Length != 6 || string.CompareOrdinal(p[1], oldest) < 0));
            if (changed || lines.Count != before) ToolBox.Write(History, string.Join("\n", lines));
        }
        private static string Clean(string key) { return Regex.Replace(key, @"[|\r\n]", " "); }

        public static List<(DateTime Day, int? Heat, int? Used, int? Moved)> Past(DiskReport r)
        {
            int? N(string t) { return int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : null; }
            return ToolBox.Lines(History).Select(l => l.Split('|')).Where(p => p.Length == 6 && p[0] == Clean(r.Key) && DateTime.TryParseExact(p[1], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                .Select(p => (DateTime.ParseExact(p[1], "yyyy-MM-dd", CultureInfo.InvariantCulture), N(p[2]), N(p[3]), N(p[4]))).OrderBy(x => x.Item1).ToList();
        }

        /// <summary>Jede Viertelstunde: neue Berichte der täglichen Aufgabe in den Verlauf; wird eine Platte schlechter, einmal Bescheid geben.</summary>
        public static void Watch()
        {
            if (DateTime.UtcNow < _next) return;
            _next = DateTime.UtcNow.AddMinutes(15);
            if (Daily) Note(Read());
        }

        public static void Note(List<DiskReport> reports)
        {
            Remember(reports);
            List<string> told = ToolBox.Lines(Told); bool changed = false;
            foreach (DiskReport r in reports)
            {
                string key = Clean(r.Key) + "|"; int at = told.FindIndex(t => t.StartsWith(key, StringComparison.Ordinal));
                int was = at >= 0 && int.TryParse(told[at].Substring(key.Length), out int n) ? n : (int)DiskHealth.Good, now = (int)r.Health;
                if (now == was || now == 0) continue;
                if (at >= 0) told[at] = key + now; else told.Add(key + now);
                changed = true;
                if (now > was && now >= (int)DiskHealth.Watch) Quiet.Notice(L.T("DiskHealth"), r.Title + ": " + r.Reasons[0] + (now == (int)DiskHealth.Bad ? " " + L.T("DiskSave") : ""), () => MiniForm.Open<DiskForm>());
            }
            if (changed) ToolBox.Write(Told, string.Join("\n", told));
        }

        public static string Live()
        {
            List<DiskReport> all = Read();
            if (all.Count == 0) return null;
            DiskReport worst = all.OrderByDescending(r => r.Health).First();
            return worst.Health <= DiskHealth.Good ? L.T("DiskAllFine", all.Count(r => r.Health == DiskHealth.Good)) : worst.Title + ": " + worst.Reasons[0];
        }

        // ------------------------------------------------------------------ mit erhöhten Rechten

        /// <summary>Läuft im erhöhten zweiten Aufruf, ohne Fenster. Alles, was hier ankommt, stammt aus einem Aufruf ohne Rechte und wird deshalb geprüft.</summary>
        public static int Run(string[] args)
        {
            try
            {
                switch (args.Length > 0 ? args[0] : "")
                {
                    case "read": Unpack(); Check(); return 0;
                    case "test":
                        if (args.Length != 4 || !(args[1] == "short" || args[1] == "long" || args[1] == "stop") || !DeviceName.IsMatch(args[2]) || !TypeName.IsMatch(args[3])) return 2;
                        Unpack();
                        int code = args[1] == "stop" ? Execute(Smartctl, 60, "-X", "-d", args[3], args[2]) : Execute(Smartctl, 60, "-t", args[1], "-d", args[3], args[2]);
                        Check(); return (code & 7) == 0 ? 0 : 3; // Bits 0 bis 2: falscher Aufruf, Gerät nicht erreichbar, Befehl abgelehnt
                    case "daily": Unpack(); if (!Schedule()) return 4; File.WriteAllText(Path.Combine(Folder, DailyFile), "1"); Check(); return 0;
                    case "manual": Unschedule(); File.Delete(Path.Combine(Folder, DailyFile)); return 0;
                    case "remove": if (Directory.Exists(Folder)) { Unschedule(); Directory.Delete(Folder, true); } return 0;
                }
                return 2;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException) { return 1; }
        }

        /// <summary>"--disks-uninstall": räumt beim Entfernen von GirAncora auf; fragt nur nach Rechten, wenn es etwas aufzuräumen gibt.</summary>
        public static void Uninstall() { if (Directory.Exists(Folder)) Elevated("remove").GetAwaiter().GetResult(); }

        private static string Smartctl => Path.Combine(Folder, "smartctl.exe");

        /// <summary>Unter "Programme" darf nur ein Administrator schreiben: Niemand kann der Aufgabe dort ein anderes Programm unterschieben.</summary>
        private static void Unpack()
        {
            Directory.CreateDirectory(Folder);
            Write("smartctl.exe", Smartctl); Write("Lizenzen/5-smartctl (smartmontools) - GPLv2", Path.Combine(Folder, "COPYING.txt"));
            File.WriteAllText(Path.Combine(Folder, "LIESMICH.txt"), "smartctl " + "(smartmontools), GNU General Public License v2 or later, see COPYING.txt.\r\nSource code: https://github.com/itmkoeln/GirAncora-Releases/releases and https://www.smartmontools.org\r\n\r\nGirAncora: " + L.T("DiskHealth") + "\r\n");
            File.WriteAllText(Path.Combine(Folder, ScriptName), Script, new UTF8Encoding(false));

            void Write(string resource, string path)
            {
                using (Stream s = typeof(Disks).Assembly.GetManifestResourceStream(resource) ?? throw new FileNotFoundException(resource))
                using (FileStream f = File.Create(path)) s.CopyTo(f);
            }
        }

        /// <summary>Fragt jede Platte ab und ersetzt die Berichte erst am Ende. Dasselbe Skript benutzt die tägliche Aufgabe.</summary>
        private const string Script = "@echo off\r\nsetlocal\r\ncd /d \"%~dp0\"\r\ndel /q neu-*.json 2>nul\r\nset N=0\r\nfor /f \"tokens=1,3\" %%a in ('smartctl.exe --scan') do call :eine \"%%a\" \"%%b\"\r\ndel /q disk-*.json 2>nul\r\nfor %%f in (neu-*.json) do call :fertig %%f\r\nexit /b 0\r\n"
            + ":eine\r\nset /a N+=1\r\nsmartctl.exe -a -j -d %2 %1 > neu-%N%.json\r\nexit /b 0\r\n:fertig\r\nset F=%1\r\nren %1 disk-%F:~4%\r\nexit /b 0\r\n";

        private static void Check() { Execute(Path.Combine(Environment.SystemDirectory, "cmd.exe"), 180, "/d", "/c", Path.Combine(Folder, ScriptName)); }

        private static int Execute(string path, int seconds, params string[] args)
        {
            var start = new ProcessStartInfo(path) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Directory.Exists(Folder) ? Folder : Environment.SystemDirectory };
            foreach (string a in args) start.ArgumentList.Add(a);
            using (Process p = Process.Start(start))
            {
                if (!p.WaitForExit(seconds * 1000)) { p.Kill(true); return -1; }
                return p.ExitCode;
            }
        }

        private static bool Schedule()
        {
            string x(string t) { return System.Security.SecurityElement.Escape(t); }
            string xml = "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><RegistrationInfo><Author>GirAncora</Author><Description>smartctl</Description></RegistrationInfo>"
                + "<Triggers><CalendarTrigger><StartBoundary>2026-01-01T12:00:00</StartBoundary><Enabled>true</Enabled><ScheduleByDay><DaysInterval>1</DaysInterval></ScheduleByDay></CalendarTrigger></Triggers>"
                + "<Principals><Principal id=\"Author\"><UserId>S-1-5-18</UserId><RunLevel>HighestAvailable</RunLevel></Principal></Principals>"
                + "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><StartWhenAvailable>true</StartWhenAvailable><ExecutionTimeLimit>PT10M</ExecutionTimeLimit><Enabled>true</Enabled></Settings>"
                + "<Actions Context=\"Author\"><Exec><Command>" + x(Path.Combine(Environment.SystemDirectory, "cmd.exe")) + "</Command><Arguments>" + x("/d /c \"\"" + Path.Combine(Folder, ScriptName) + "\"\"") + "</Arguments></Exec></Actions></Task>";
            string file = Path.Combine(Folder, "aufgabe.xml");
            File.WriteAllText(file, xml, Encoding.Unicode);
            try { return Execute(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), 30, "/create", "/tn", TaskName, "/xml", file, "/f") == 0; }
            finally { File.Delete(file); }
        }
        private static void Unschedule() { Execute(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), 30, "/delete", "/tn", TaskName, "/f"); }
    }

    // ---------------------------------------------------------------------- Fenster

    internal sealed class DiskForm : MiniForm
    {
        private readonly Canvas _view;
        private readonly Label _state = Hint("", 620);
        private readonly Toggle _daily;
        private readonly Button _read, _short, _long;
        private List<DiskReport> _all = new List<DiskReport>();
        private int _chosen; private bool _busy, _setting;
        private const int Head = 62;

        public DiskForm() : base(L.T("DiskHealth"))
        {
            _view = new Canvas(640, 330, L.T("DiskHealth"), Draw) { TabStop = true };
            _view.MouseDown += (s, e) => { int i = (int)(e.Y / (Head * _view.Width / 640f)); if (i < Math.Min(_all.Count, 4) && _all.Count > 1) { _chosen = First + i; Show(); } };
            _view.MouseWheel += (s, e) => Step(e.Delta > 0 ? -1 : 1);
            _view.PreviewKeyDown += (s, e) => { if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down) { e.IsInputKey = true; Step(e.KeyCode == Keys.Up ? -1 : 1); } };
            T.Controls.Add(_view); T.Controls.Add(_state);
            _read = Btn(L.T("DiskRead"), () => Do("read")); _short = Btn(L.T("DiskShort"), () => Test("short")); _long = Btn(L.T("DiskLong"), () => Test("long"));
            T.Controls.Add(Row(_read, _short, _long, Btn(L.T("PutCopy"), () => { if (Current != null) Copy(Text(Current)); })));
            _daily = Check(L.T("DiskDaily"), Disks.Daily, () => { if (!_setting) Do(_daily.Checked ? "daily" : "manual"); });
            T.Controls.Add(_daily);
            T.Controls.Add(Hint(L.T("DiskHint"), 620));
            Finish();
            Load();
            if (!Disks.Included) { _read.Enabled = _daily.Enabled = false; _state.Text = L.T("DiskMissing"); }
        }

        private DiskReport Current => _chosen >= 0 && _chosen < _all.Count ? _all[_chosen] : null;
        private int First => Math.Clamp(_chosen - 2, 0, Math.Max(0, _all.Count - 4));
        private void Step(int by) { if (_all.Count == 0) return; _chosen = Math.Clamp(_chosen + by, 0, _all.Count - 1); Show(); }

        private new void Load()
        {
            string was = Current?.Key;
            _all = Disks.Read();
            _chosen = Math.Max(0, was != null ? _all.FindIndex(r => r.Key == was) : _all.FindIndex(r => r.Health == _all.Max(x => x.Health)));
            Disks.Remember(_all);
            if (_all.Count > 0) _view.Height = (int)((Math.Min(_all.Count, 4) * Head + 226) * _view.Width / 640f);
            Show();
        }

        private new void Show()
        {
            DiskReport r = Current;
            _short.Enabled = _long.Enabled = !_busy && Disks.Included && r != null && r.Health != DiskHealth.Unknown;
            _short.Text = r != null && r.TestLeft >= 0 ? L.T("DiskStop") : L.T("DiskShort"); _long.Visible = r == null || r.TestLeft < 0;
            _state.Text = _busy ? L.T("DiskWait") : r == null ? L.T("DiskFirst") : L.T("DiskWhen", r.When.ToString("g", L.Culture));
            _view.Invalidate();
        }

        private void Test(string kind)
        {
            if (Current is not DiskReport r) return;
            if (r.TestLeft >= 0) kind = "stop";
            else if (kind == "long" && !MessageForm.Ask(this, L.T("DiskLong"), L.T("DiskLongAsk"))) return;
            Do("test", kind, r.Device, r.Type);
        }

        private async void Do(params string[] order)
        {
            if (_busy) return;
            _busy = true; _read.Enabled = _daily.Enabled = false; Show();
            string wrong = await Disks.Elevated(order);
            if (IsDisposed) return;
            _busy = false; _read.Enabled = _daily.Enabled = true;
            _setting = true; _daily.Checked = Disks.Daily; _setting = false;
            Load();
            if (wrong != null) _state.Text = wrong;
            else if (order[0] == "test" && order[1] != "stop") _state.Text = L.T("DiskTestRuns");
            else if (_all.Count == 0 && order[0] != "manual") _state.Text = L.T("DiskNone");
        }

        private static string Text(DiskReport r)
        {
            return r.Title + "\r\n" + string.Join("\r\n", r.Reasons.Concat(Facts(r).Select(f => f.Item1 + ": " + f.Item2))) + "\r\n" + L.T("DiskWhen", r.When.ToString("g", L.Culture));
        }

        private static List<(string, string)> Facts(DiskReport r)
        {
            var list = new List<(string, string)>();
            if (r.Temperature != null) list.Add((L.T("DiskHeat"), r.Temperature + " °C"));
            if (r.Hours != null) list.Add((L.T("DiskHours"), r.Hours.Value.ToString("N0", L.Culture) + (r.Hours >= 1000 ? "  (≈ " + (r.Hours.Value / 8766.0).ToString("0.0", L.Culture) + " " + L.T("DiskYears") + ")" : "")));
            if (r.Used != null) list.Add((L.T("DiskUsed"), r.Used + " %"));
            if (r.Spare != null) list.Add((L.T("DiskSpare"), r.Spare + " %"));
            if (r.Moved != null) list.Add((L.T("DiskMoved"), r.Moved.Value.ToString("N0", L.Culture)));
            if (r.TestLeft >= 0) list.Add((L.T("DiskTest"), L.T("DiskTestLeft", r.TestLeft))); else if (r.TestText != null) list.Add((L.T("DiskTest"), r.TestText));
            if (r.Serial.Length > 0) list.Add((L.T("DiskSerial"), r.Serial));
            return list;
        }

        internal static Color ColorOf(DiskHealth h) { return h == DiskHealth.Good ? Color.FromArgb(46, 170, 90) : h == DiskHealth.Watch ? Color.FromArgb(235, 165, 20) : h == DiskHealth.Bad ? Color.FromArgb(222, 60, 60) : Color.FromArgb(135, 140, 150); }

        private void Draw(Graphics g, Size size)
        {
            float k = size.Width / 640f;
            Color ink = ForeColor, soft = Color.FromArgb(150, ink);
            using (var bold = new Font(Font, FontStyle.Bold)) using (var text = new SolidBrush(ink)) using (var dim = new SolidBrush(soft)) using (var line = new Pen(Color.FromArgb(50, ink)))
            using (var clip = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter })
            {
                if (_all.Count == 0)
                {
                    using (var mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(L.T("DiskFirst"), Font, dim, new RectangleF(40 * k, 0, size.Width - 80 * k, size.Height), mid);
                    return;
                }
                float y = 0; int first = First, rows = Math.Min(_all.Count, 4);
                for (int i = first; i < first + rows; i++, y += Head * k)
                {
                    DiskReport r = _all[i];
                    if (i == _chosen && _all.Count > 1) using (var back = new SolidBrush(Color.FromArgb(28, ink))) g.FillRectangle(back, 0, y, size.Width, (Head - 4) * k);
                    // Ampel mit Zeichen, damit es auch ohne Farbe verständlich ist
                    using (var c = new SolidBrush(ColorOf(r.Health))) g.FillEllipse(c, 10 * k, y + 11 * k, 36 * k, 36 * k);
                    using (var w = new Pen(Color.White, 3.2f * k) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
                    {
                        float cx = 28 * k, cy = y + 29 * k;
                        if (r.Health == DiskHealth.Good) g.DrawLines(w, new[] { new PointF(cx - 8 * k, cy), new PointF(cx - 2 * k, cy + 6 * k), new PointF(cx + 8 * k, cy - 6 * k) });
                        else if (r.Health == DiskHealth.Bad) { g.DrawLine(w, cx - 6 * k, cy - 6 * k, cx + 6 * k, cy + 6 * k); g.DrawLine(w, cx + 6 * k, cy - 6 * k, cx - 6 * k, cy + 6 * k); }
                        else if (r.Health == DiskHealth.Watch) { g.DrawLine(w, cx, cy - 9 * k, cx, cy + 2 * k); g.DrawLine(w, cx, cy + 9 * k, cx, cy + 9.2f * k); }
                        else g.DrawLine(w, cx - 6 * k, cy, cx + 6 * k, cy);
                    }
                    g.DrawString(r.Title, bold, text, new RectangleF(58 * k, y + 9 * k, size.Width - 66 * k, 22 * k), clip);
                    g.DrawString(r.Reasons[0], Font, dim, new RectangleF(58 * k, y + 31 * k, size.Width - 66 * k, 22 * k), clip);
                }
                DiskReport now = Current; if (now == null) return;
                g.DrawLine(line, 0, y, size.Width, y); y += 8 * k;
                if (now.Reasons.Count > 1)
                {
                    string all = string.Join("\n", now.Reasons.Select(t => "•  " + t)); float room = size.Width - 20 * k, high = Math.Min(g.MeasureString(all, Font, (int)room).Height, 84 * k);
                    g.DrawString(all, Font, text, new RectangleF(10 * k, y, room, high + 2 * k)); y += high + 8 * k;
                }
                float left = 330 * k, top = y;
                foreach ((string name, string value) in Facts(now)) { if (y + 20 * k > size.Height) break; g.DrawString(name, Font, dim, new RectangleF(10 * k, y, 140 * k, 20 * k), clip); g.DrawString(value, Font, text, new RectangleF(152 * k, y, 172 * k, 20 * k), clip); y += 21 * k; }

                if (now.Health == DiskHealth.Unknown) return;
                // Verlauf: Temperatur, bei SSDs dazu die Abnutzung
                var past = Disks.Past(now).TakeLast(90).ToList();
                var box = new RectangleF(left, top + 18 * k, size.Width - left - 10 * k, Math.Max(40 * k, size.Height - top - 40 * k));
                g.DrawString(L.T("DiskHeat") + " / " + (now.Used != null ? L.T("DiskUsed") : L.T("DiskMoved")), Font, dim, new RectangleF(left, top, box.Width, 18 * k), clip);
                if (box.Height < 45 * k) return;
                g.DrawRectangle(line, box.X, box.Y, box.Width, box.Height);
                if (past.Count < 2) { using (var mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(L.T("DiskNoHistory"), Font, dim, box, mid); return; }
                double span = Math.Max(1, (past[past.Count - 1].Day - past[0].Day).TotalDays);
                void Curve(Func<(DateTime Day, int? Heat, int? Used, int? Moved), int?> of, double most, Color color)
                {
                    PointF[] points = past.Where(p => of(p) != null).Select(p => new PointF(box.X + (float)((p.Day - past[0].Day).TotalDays / span) * box.Width, box.Bottom - (float)Math.Min(1, of(p).Value / most) * box.Height)).ToArray();
                    if (points.Length > 1) using (var pen = new Pen(color, 2 * k) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round }) g.DrawLines(pen, points);
                }
                Curve(p => p.Heat, 100, Color.FromArgb(235, 110, 40));
                if (now.Used != null) Curve(p => p.Used, 100, Color.FromArgb(60, 140, 230)); else Curve(p => p.Moved, Math.Max(10, past.Max(p => p.Moved ?? 0) * 1.2), Color.FromArgb(60, 140, 230));
                g.DrawString(past[0].Day.ToString("d", L.Culture), Font, dim, box.X, box.Bottom + 1 * k);
                string end = past[past.Count - 1].Day.ToString("d", L.Culture); g.DrawString(end, Font, dim, box.Right - g.MeasureString(end, Font).Width, box.Bottom + 1 * k);
            }
        }
    }
}
