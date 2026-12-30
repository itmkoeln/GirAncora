using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Ein Benutzerprofil: eigene Docks, Einstellungen, Kalender, Zettel, Layouts und Abläufe.</summary>
    public class Profile
    {
        /// <summary>"" = das erste Profil; es benutzt die bisherigen Ordner.</summary>
        [XmlAttribute] public string Id { get; set; } = "";
        [XmlAttribute] public string Name { get; set; } = "";
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool All { get; set; }
        [XmlElement("When")] public List<DockRule> Rules { get; set; } = new List<DockRule>();
        /// <summary>null = ohne Kennwort.</summary>
        public ProfileSecret Secret { get; set; }

        /// <summary>Nach so vielen Minuten ohne Eingabe verschließen; 0 = nicht von selbst.</summary>
        [XmlAttribute, System.ComponentModel.DefaultValue(15)] public int LockMinutes { get; set; } = 15;
        /// <summary>Hierhin geht beim Verschließen eine verschlüsselte Sicherung; null = keine.</summary>
        [XmlAttribute] public string BackupFolder { get; set; }

        [XmlIgnore] public string Title => Name.Trim().Length > 0 ? Name.Trim() : L.T("ProfileFirst");
        internal Profile Copy() { var c = (Profile)MemberwiseClone(); c.Rules = Rules.Select(r => r.Clone()).ToList(); return c; }
    }

    [XmlRoot("Profiles")]
    public class ProfileList
    {
        [XmlAttribute] public string Active { get; set; } = "";
        /// <summary>Was die Bedingungen zuletzt ergaben. Eine Wahl von Hand bleibt, bis sich das Ergebnis ändert.</summary>
        [XmlAttribute] public string Decided { get; set; }
        /// <summary>Für das Fenster zum Entsperren; die Einstellungen sind dann noch verschlossen.</summary>
        [XmlAttribute] public string Language { get; set; }
        [XmlElement("Profile")] public List<Profile> Items { get; set; } = new List<Profile>();
        /// <summary>Laufende Timer ziehen beim Wechsel mit um.</summary>
        [XmlElement("Timer")] public List<Alarm> Timers { get; set; } = new List<Alarm>();
    }

    /// <summary>
    /// Ein Wechsel startet GirAncora mit anderen Ordnern neu. So bleibt vom vorigen Profil nichts im Speicher oder auf dem Bildschirm zurück.
    /// Diese Klasse darf weder LocalState noch ConfigStore benutzen: Beide lesen beim ersten Zugriff schon die Dateien des Profils.
    /// </summary>
    internal static class Profiles
    {
        public static readonly bool Portable = Directory.Exists(Path.Combine(AppContext.BaseDirectory, "Data"));
        /// <summary>Ordner des ersten Profils; darunter liegen die übrigen.</summary>
        public static readonly string Base = Portable ? Path.Combine(AppContext.BaseDirectory, "Data")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GirAncora");
        private static string FilePath => Path.Combine(Base, "Profiles.xml");
        public static readonly ProfileList List = Load();
        public static Profile Current { get; } = List.Items.Find(p => p.Id == List.Active && Exists(p)) ?? List.Items[0];
        /// <summary>Profil, aus dem gerade gewechselt wurde; null = gewöhnlicher Start.</summary>
        public static Profile CameFrom { get; private set; }

        public static string FolderOf(string id) { return Path.Combine(Base, "Profiles", id); }
        /// <summary>Verschlossen und noch nicht geöffnet; es läuft LockedApp.</summary>
        public static bool Locked { get; private set; }
        public static string LocalFolder => Locked ? FolderOf("_gesperrt") : Current.Id.Length == 0 ? Base : Path.Combine(FolderOf(Current.Id), "Local");
        public static string DataFolder => Locked ? FolderOf("_gesperrt") : Current.Id.Length > 0 ? Path.Combine(FolderOf(Current.Id), "Data") : Portable ? Base
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GirAncora");
        private static bool Exists(Profile p) { return p.Id.Length == 0 || Directory.Exists(FolderOf(p.Id)) || File.Exists(Vault.FileOf(p.Id)); }

        /// <summary>Hat die Firma den Datenordner festgelegt, gibt es nur ein Profil: Sonst teilten sich alle denselben.</summary>
        public static bool Offered => !Policy.Current.IsOff(Policy.Profiles) && Policy.Current.FixedDataFolder == null;
        public static bool Many => List.Items.Count > 1;

        // ------------------------------------------------------------------ Laden und Speichern

        private static ProfileList Load()
        {
            ProfileList list = null;
            foreach (string file in new[] { FilePath, FilePath + ".bak" })
            {
                for (int attempt = 0; list == null && File.Exists(file) && attempt < 6; attempt++)
                    try { using (var reader = new StreamReader(file, Encoding.UTF8)) list = Xml.Load<ProfileList>(reader); }
                    catch (InvalidOperationException) { break; } // beschädigt: die Sicherung nehmen
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Thread.Sleep(200); }
                if (list != null) break;
            }
            list = list ?? new ProfileList();
            list.Items.RemoveAll(p => p.Id == null || p.Id.Any(c => !char.IsLetterOrDigit(c)));
            if (!list.Items.Any(p => p.Id.Length == 0)) list.Items.Insert(0, new Profile());
            // Ist die Liste verloren gegangen, sind die Ordner noch da: lieber mit Behelfsnamen zeigen als verschweigen.
            string all = Path.Combine(Base, "Profiles");
            try
            {
                if (Directory.Exists(all))
                    foreach (string folder in Directory.GetDirectories(all))
                    {
                        string id = Path.GetFileName(folder);
                        if (id.All(char.IsLetterOrDigit) && !list.Items.Any(p => p.Id == id) && !File.Exists(Path.Combine(all, id + ".key"))) list.Items.Add(new Profile { Id = id, Name = id });
                    }
                // Ohne die Schlüsselangaben wäre ein verschlossenes Profil verloren, deshalb gibt es sie doppelt.
                if (Directory.Exists(all))
                    foreach (string key in Directory.GetFiles(all, "*.key"))
                        try
                        {
                            Profile p;
                            using (var reader = new StreamReader(key, Encoding.UTF8)) p = Xml.Load<Profile>(reader);
                            if (p?.Secret == null || p.Id != Path.GetFileNameWithoutExtension(key)) continue;
                            // Die Schlüsseldatei wird zuerst geschrieben. Stammt die Liste aus der älteren Sicherung, kennt sie das Kennwort noch nicht oder nur das vorige.
                            if (list.Items.Find(x => x.Id == p.Id) is Profile known) known.Secret = p.Secret; else list.Items.Add(p);
                        }
                        catch (InvalidOperationException) { }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
            return list;
        }

        internal static string KeyFile(string id) { return FolderOf(id) + ".key"; }

        /// <summary>false: nicht auf der Platte. Für Schlüssel zählt das, sonst wäre das Profil nach dem Verschließen verloren.</summary>
        public static bool Save()
        {
            try
            {
                if (!Locked && Features.Settings?.Invoke() is Settings now) List.Language = now.Language; // fürs Fenster zum Entsperren
                Directory.CreateDirectory(Base);
                string temp = FilePath + ".tmp";
                using (FileStream stream = File.Create(temp))
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false))) { Xml.Save(writer, List); writer.Flush(); stream.Flush(true); }
                foreach (Profile p in List.Items.Where(p => p.Id.Length > 0))
                {
                    string key = KeyFile(p.Id);
                    if (p.Secret == null) { if (File.Exists(key)) File.Delete(key); continue; }
                    using (var writer = new StreamWriter(key + ".tmp", false, new UTF8Encoding(false))) Xml.Save(writer, p);
                    File.Move(key + ".tmp", key, true);
                }
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, FilePath + ".bak", true); else File.Move(temp, FilePath);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { ErrorLog.Write(ex); return false; }
        }

        /// <summary>Liegt der Schlüssel zu diesem Profil wirklich in seiner Datei? Letzte Sicherung vor dem Verschließen.</summary>
        internal static bool KeyIsSafe(Profile p)
        {
            try { using (var reader = new StreamReader(KeyFile(p.Id), Encoding.UTF8)) return Xml.Load<Profile>(reader).Secret is ProfileSecret s && s.Key != null && s.Salt != null && p.Secret.Public.AsSpan().SequenceEqual(s.Public); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException) { return false; }
        }

        // ------------------------------------------------------------------ Start und Wechsel

        /// <summary>Allererster Schritt im Programm.</summary>
        public static void Begin(string[] args)
        {
            bool open = Current.Secret != null && args.Contains("--open") && Vault.IsOpen(Current.Id);
            Locked = Current.Secret != null && !open;
            if (open && !Vault.Hold(Current.Id)) { open = false; Locked = true; } // in einer anderen Sitzung offen
            Vault.CleanUp(open ? Current : null);
            int at = Array.IndexOf(args, "--from");
            if (at >= 0 && at + 1 < args.Length) CameFrom = List.Items.Find(p => p.Id == (args[at + 1] == "-" ? "" : args[at + 1]) && p != Current);
        }

        /// <summary>Beendet diese Instanz und startet mit dem anderen Profil. false: geht gerade nicht.</summary>
        public static bool Switch(string id, bool shown)
        {
            Profile to = List.Items.Find(p => p.Id == id);
            if (to == null || to == Current || !Exists(to) || Updater.AfterExit != null) return false;
            CarryTimers();
            List.Active = id;
            Save();
            Updater.Restart((shown ? "" : "--tray ") + "--from " + (Current.Id.Length == 0 ? "-" : Current.Id));
            return true;
        }

        /// <summary>Sprache für das Fenster zum Entsperren; dann sind die Einstellungen noch verschlossen.</summary>
        public static void Speak(string language)
        {
            if (Current.Secret == null || Locked || List.Language == language) return;
            List.Language = language;
            Save();
        }

        private static void CarryTimers()
        {
            List.Language = Features.Settings().Language;
            List<Alarm> running = LocalState.Current.Alarms.Where(a => !a.Daily).ToList();
            if (running.Count == 0) return;
            if (Current.Secret != null) { List.Timers.AddRange(running.Select(a => new Alarm { Due = a.Due, Clock = a.Clock })); return; } // aus einem geschützten Profil geht kein Text nach draußen; das Original bleibt drin
            LocalState.Current.Alarms.RemoveAll(running.Contains);
            LocalState.Current.Save();
            List.Timers.AddRange(running);
        }

        /// <summary>Verschließen und auf das Kennwort warten.</summary>
        public static void Lock()
        {
            if (Current.Secret == null || Locked || Updater.AfterExit != null) return;
            CarryTimers();
            Save();
            Updater.Restart("--wait");
        }

        /// <summary>Aus dem verschlossenen Zustand in ein anderes Profil.</summary>
        public static bool Leave(Profile to)
        {
            if (to == Current || !Exists(to) || Updater.AfterExit != null) return false;
            List.Active = to.Id;
            Save();
            Updater.Restart("");
            return true;
        }

        /// <summary>Entsperrt: mit dem geöffneten Ordner neu starten.</summary>
        public static void Opened() { Updater.Restart("--open" + (CameFrom == null ? "" : " --from " + (CameFrom.Id.Length == 0 ? "-" : CameFrom.Id))); }

        /// <summary>Allerletzter Schritt im Programm.</summary>
        public static void End()
        {
            if (Current.Secret != null && !Locked && Vault.Hold(Current.Id)) Vault.TrySeal(Current);
            Vault.Release(); // die nächste Instanz startet, während diese noch zu Ende geht
        }

        /// <summary>Umgezogene Timer übernehmen.</summary>
        public static void TakeTimers()
        {
            List<Alarm> mine = LocalState.Current.Alarms;
            bool rang = Current.Secret != null && mine.RemoveAll(a => !a.Daily && a.Due <= DateTime.UtcNow) > 0; // hat schon geklingelt, während verschlossen war
            if (List.Timers.Count == 0) { if (rang) LocalState.Current.Save(); return; }
            mine.AddRange(List.Timers.Where(t => !mine.Any(a => a.Due == t.Due)));
            LocalState.Current.Save();
            List.Timers.Clear();
            Save();
        }

        // ------------------------------------------------------------------ Anlegen und Löschen

        /// <summary>copy: alles aus dem gerade offenen Profil, sonst ein leeres mit schlankem Dock.</summary>
        public static Profile Create(string name, bool copy)
        {
            var p = new Profile { Id = Guid.NewGuid().ToString("N").Substring(0, 10), Name = name };
            string local = Path.Combine(FolderOf(p.Id), "Local"), data = Path.Combine(FolderOf(p.Id), "Data");
            try
            {
                Directory.CreateDirectory(local); Directory.CreateDirectory(data);
                LocalState now = LocalState.Current;
                if (copy)
                {
                    now.Save(); NoteStore.Save();
                    CopyTree(ConfigStore.DataDir, data);
                    CopyTree(LocalState.Folder, local);
                    string file = Path.Combine(local, "Local.xml");
                    if (File.Exists(file)) LocalState.Rewrite(file, s => { s.DataFolder = null; s.OldExe = null; s.Aside.Clear(); s.Alarms.Clear(); });
                }
                else
                {
                    DockConfig fresh = ConfigStore.Fresh();
                    Settings mine = Features.Settings();
                    fresh.Settings.Language = mine.Language; fresh.Settings.Theme = mine.Theme; fresh.Settings.Shortcuts = mine.Shortcuts.ToList();
                    fresh.Settings.Revision = mine.Revision;
                    File.WriteAllBytes(Path.Combine(data, "GirAncora.xml"), ConfigStore.Serialize(fresh));
                }
                if (!copy) LocalState.Rewrite(Path.Combine(local, "Local.xml"), s => { s.SetupDone = true; s.TourSeen = TourForm.Edition; s.FeaturesSeen = Features.Edition; s.CheckUpdates = now.CheckUpdates; });
                foreach (string name1 in new[] { "Policy.xml", "Groups.txt" }) // Vorgaben der Firma gelten auch ohne Netz sofort
                    if (File.Exists(Path.Combine(LocalState.Folder, name1))) File.Copy(Path.Combine(LocalState.Folder, name1), Path.Combine(local, name1), true);
            }
            catch { try { Directory.Delete(FolderOf(p.Id), true); } catch (IOException) { } throw; }
            return p;
        }

        private static readonly string[] NotCopied = { "Profiles", "Profiles.xml", "Profiles.xml.bak", "Cache.xml", "Fehler.log", "Protokoll.log", "Absturz.txt", "Verlauf", "Backup", "Ablage" };

        private static void CopyTree(string from, string to)
        {
            Directory.CreateDirectory(to);
            if (!Directory.Exists(from)) return;
            foreach (string file in Directory.GetFiles(from)) if (!NotCopied.Contains(Path.GetFileName(file), StringComparer.OrdinalIgnoreCase) && !file.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) File.Copy(file, Path.Combine(to, Path.GetFileName(file)), true);
            foreach (string folder in Directory.GetDirectories(from)) if (!NotCopied.Contains(Path.GetFileName(folder), StringComparer.OrdinalIgnoreCase)) CopyTree(folder, Path.Combine(to, Path.GetFileName(folder)));
        }

        public static void Delete(Profile p)
        {
            if (p.Id.Length == 0 || p == Current) return;
            if (Directory.Exists(FolderOf(p.Id))) Directory.Delete(FolderOf(p.Id), true);
            foreach (string f in new[] { KeyFile(p.Id), Vault.FileOf(p.Id), Vault.FileOf(p.Id) + ".alt" }) File.Delete(f);
        }

        // ------------------------------------------------------------------ Von selbst wechseln

        /// <summary>Passendes Profil; ohne Treffer das erste ohne Bedingung, null = bleiben.</summary>
        internal static Profile Decide(Surroundings now) { return List.Items.FirstOrDefault(p => p.Rules.Count > 0 && DockRule.Hold(p.Rules, p.All, now)) ?? List.Items.FirstOrDefault(p => p.Rules.Count == 0); }
        public static readonly RuleKind[] Kinds = { RuleKind.Time, RuleKind.Network, RuleKind.Monitors, RuleKind.RemoteDesktop, RuleKind.Battery, RuleKind.FileExists };
    }

    /// <summary>Prüft alle paar Sekunden, ob ein anderes Profil an der Reihe ist.</summary>
    internal sealed class ProfileWatch : IDisposable
    {
        private readonly System.Threading.Timer _timer;
        private readonly SynchronizationContext _ui;
        private readonly Func<Profile, bool> _switch;
        private int _busy, _steady;
        private string _seen;

        /// <summary>change läuft im UI-Thread und liefert false, wenn es gerade nicht passt; dann wird es weiter versucht.</summary>
        public ProfileWatch(SynchronizationContext ui, Func<Profile, bool> change)
        {
            _ui = ui; _switch = change;
            _timer = new System.Threading.Timer(Check, null, 4000, 2500);
        }

        public void Dispose() { _timer.Dispose(); }

        private void Check(object state)
        {
            if (Interlocked.Exchange(ref _busy, 1) == 1) return;
            bool waits = false;
            try
            {
                if (!Profiles.Many || !Profiles.List.Items.Any(p => p.Rules.Count > 0)) return;
                string program = "";
                Profile to = Profiles.Decide(Surroundings.Read(Profiles.List.Items.SelectMany(p => p.Rules).Select(r => r.Kind).Distinct().ToList(), ref program));
                if (to == null || to.Id == Profiles.List.Decided) { _steady = 0; return; }
                _steady = to.Id == _seen ? _steady + 1 : 0;
                _seen = to.Id;
                if (_steady < 2) return; // wackeliges WLAN soll nicht hin und her schalten
                waits = true;
                _ui.Post(_ =>
                {
                    try
                    {
                        if (to != Profiles.Current && !_switch(to)) return;
                        Profiles.List.Decided = to.Id;
                        Profiles.Save();
                    }
                    finally { _busy = 0; }
                }, null);
            }
            catch (InvalidOperationException) { } // Liste wird gerade bearbeitet
            catch (Exception ex) { ErrorLog.Write(ex); }
            finally { if (!waits) _busy = 0; }
        }
    }

    /// <summary>Profile anlegen, umbenennen, löschen und ihnen Bedingungen geben.</summary>
    internal sealed class ProfilesForm : Form
    {
        private readonly List<Profile> _all = Profiles.List.Items.Select(p => p.Copy()).ToList();
        private readonly List<Profile> _deleted = new List<Profile>();
        private readonly ListBox _list = new ListBox { Width = 170, Height = 250, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle, AccessibleName = L.T("Profiles") };
        private readonly TextBox _name = new TextBox { Width = 330 };
        private readonly RulesBox _when = new RulesBox(330, Profiles.Kinds);
        private readonly Button _remove, _open, _password, _noPassword, _backup, _folder;
        private readonly ComboBox _lock = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150, AccessibleName = L.T("ProfLockAfter") };
        private readonly FlowLayoutPanel _lockRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty }, _backupRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        private static readonly int[] LockTimes = { 1, 5, 15, 30, 60, 120, 0 };
        private readonly CheckBox _hello = new Toggle { Text = L.T("ProfileHello"), AutoSize = true };
        private readonly Label _passwordHint = new Label { AutoSize = true, Tag = "hinweis", MaximumSize = new Size(330, 0), Margin = new Padding(3, 2, 3, 4) };
        private readonly Label _backupHint = new Label { AutoSize = true, Tag = "hinweis", MaximumSize = new Size(330, 0), Margin = new Padding(3, 2, 3, 4) };
        private bool _loading;

        /// <summary>Nach dem Schließen dorthin wechseln; null = bleiben.</summary>
        public string Wanted { get; private set; }
        private Profile Shown => _all[Math.Max(0, _list.SelectedIndex)];

        public ProfilesForm()
        {
            Dialogs.Setup(this, L.T("Profiles"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(2);
            var hint = new Label { Text = L.T("ProfilesHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(530, 0), Margin = new Padding(3, 0, 3, 10) };
            t.Controls.Add(hint, 0, 0); t.SetColumnSpan(hint, 2);
            var left = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0, 0, 14, 0) };
            left.Controls.Add(_list);
            Button Small(string text, int least, Action click) { var b = new Button { Text = text, AutoSize = least > 40, MinimumSize = new Size(least, 27), Size = new Size(least, 27), Margin = new Padding(3, 3, 1, 3) }; b.Click += (s, e) => click(); return b; }
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            row.Controls.Add(Small(L.T("ProfileNew"), 110, Add));
            row.Controls.Add(_remove = Small("✕", 30, Remove)); _remove.AccessibleName = L.T("Remove");
            left.Controls.Add(row);
            left.Controls.Add(Small(L.T("ProfRestore"), 150, Restore));
            t.Controls.Add(left, 0, 1);

            var right = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = Padding.Empty };
            Label Head(string text) => new Label { Text = text, AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold), Margin = new Padding(3, 8, 3, 2) };
            right.Controls.Add(Head(L.T("Name"))); right.Controls.Add(_name);
            right.Controls.Add(Head(L.T("ProfileWhen")));
            right.Controls.Add(new Label { Text = L.T("ProfileWhenHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(330, 0), Margin = new Padding(3, 2, 3, 4) });
            right.Controls.Add(_when);
            right.Controls.Add(Head(L.T("ProfilePassword")));
            right.Controls.Add(_passwordHint);
            row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            row.Controls.Add(_password = Small(L.T("ProfPassSet"), 160, SetPassword));
            row.Controls.Add(_noPassword = Small(L.T("ProfPassRemove"), 100, RemovePassword));
            right.Controls.Add(row);
            right.Controls.Add(_hello);
            _hello.Click += (s, e) => SetHello();
            _lockRow.Controls.Add(new Label { Text = L.T("ProfLockAfter"), AutoSize = true, Margin = new Padding(3, 7, 6, 3) });
            foreach (int m in LockTimes) _lock.Items.Add(m == 0 ? L.T("ProfLockNever") : L.T("ProfLockMinutes", m));
            _lock.SelectedIndexChanged += (s, e) => { if (!_loading) Shown.LockMinutes = LockTimes[Math.Max(0, _lock.SelectedIndex)]; };
            _lockRow.Controls.Add(_lock);
            right.Controls.Add(_lockRow);
            _backupRow.Controls.Add(_backup = Small(L.T("ProfBackup"), 110, Backup));
            _backupRow.Controls.Add(_folder = Small(L.T("ProfBackupFolder"), 160, ChooseBackupFolder));
            right.Controls.Add(_backupRow);
            _folder.AccessibleDescription = L.T("ProfBackupHint");
            right.Controls.Add(_backupHint);
            right.Controls.Add(_open = Small(L.T("ProfileOpen"), 160, () => { Wanted = Shown.Id; DialogResult = DialogResult.OK; }));
            t.Controls.Add(right, 1, 1);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            _name.TextChanged += (s, e) => { if (_loading) return; Shown.Name = _name.Text; _loading = true; _list.Items[_list.SelectedIndex] = TitleOf(Shown); _loading = false; };
            _list.SelectedIndexChanged += (s, e) => { if (!_loading) ShowOne(); };
            FormClosing += (s, e) => Finish();
            Fill(Math.Max(0, _all.FindIndex(p => p.Id == Profiles.Current.Id)));
        }

        private static string TitleOf(Profile p) { return p.Title + (p.Id == Profiles.Current.Id ? "  ●" : ""); }

        private void Fill(int select)
        {
            _loading = true;
            _list.Items.Clear();
            _list.Items.AddRange(_all.Select(p => (object)TitleOf(p)).ToArray());
            _list.SelectedIndex = Math.Min(select, _all.Count - 1);
            _loading = false;
            ShowOne();
        }

        private void ShowOne()
        {
            _loading = true;
            Profile p = Shown;
            _name.Text = p.Title;
            _when.Bind(p.Rules, p.All, all => p.All = all);
            _remove.Enabled = p.Id.Length > 0 && p.Id != Profiles.Current.Id;
            bool here = p.Id == Profiles.Current.Id, has = Profiles.List.Items.Find(x => x.Id == p.Id)?.Secret != null;
            _open.Enabled = !here;
            _passwordHint.Text = p.Id.Length == 0 ? L.T("ProfPassNotFirst") : !here ? L.T("ProfPassOpenFirst") + (has ? " " + L.T("ProfPassHas") : "") : has ? L.T("ProfPassHas") : L.T("ProfPassHint");
            _password.Visible = here && p.Id.Length > 0; _noPassword.Visible = _hello.Visible = here && has;
            _password.Text = has ? L.T("ProfPassChange") : L.T("ProfPassSet");
            foreach (Control c in new Control[] { _lockRow, _backupRow, _backupHint }) { c.Visible = has; _open.Parent.Controls.SetChildIndex(c, _open.Parent.Controls.Count - 1); } // beim ersten Einblenden ordnet Windows Forms sonst um
            _open.Parent.Controls.SetChildIndex(_open, _open.Parent.Controls.Count - 1);
            int time = Array.IndexOf(LockTimes, p.LockMinutes);
            if (time < 0) time = Array.IndexOf(LockTimes, 15);
            _lock.SelectedIndex = time;
            _backupHint.Text = p.BackupFolder == null ? L.T("ProfBackupHint") : L.T("ProfBackupOn", p.BackupFolder);
            _folder.Text = p.BackupFolder == null ? L.T("ProfBackupFolder") : L.T("ProfBackupStop");
            _hello.Checked = here && has && Profiles.Current.Secret.HelloSeal != null;
            _loading = false;
        }

        private void Add()
        {
            // Aus einem geschützten Profil wird keine ungeschützte Kopie.
            int how = Profiles.Current.Secret != null ? 0 : ChoiceForm.Ask(this, L.T("ProfileNew"), L.T("ProfileNewQuestion", Profiles.Current.Title), L.T("ProfileEmpty"), L.T("ProfileCopy"), L.T("Cancel"));
            if (how != 0 && how != 1) return;
            try { UseWaitCursor = true; _all.Add(Profiles.Create(L.T("ProfileName", _all.Count + 1), how == 1)); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Dialogs.Error(this, ex.Message); return; }
            finally { UseWaitCursor = false; }
            Store(); // der Ordner ist schon da, also auch gleich in die Liste
            Fill(_all.Count - 1);
            _name.Focus(); _name.SelectAll();
        }

        /// <summary>Kennwörter gelten sofort, nicht erst mit OK.</summary>
        private void SetPassword()
        {
            ProfileSecret now = Profiles.Current.Secret;
            if (now == null && (!string.IsNullOrEmpty(LocalState.Current.DataFolder) || !string.IsNullOrEmpty(LocalState.Current.BackupFolder))) { Dialogs.Error(this, L.T("ProfPassFolders")); return; }
            using (var form = new ProfilePasswordForm(now != null, true))
            {
                if (form.ShowDialog(this) != DialogResult.OK) return;
                UseWaitCursor = true;
                try
                {
                    if (now != null) { if (!now.Change(form.Old, form.New)) { Dialogs.Error(this, L.T("ProfileWrong")); return; } }
                    else { Vault.Mark(Profiles.Current.Id); Profiles.Current.Secret = ProfileSecret.Create(form.New); }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.Cryptography.CryptographicException) { Dialogs.Error(this, ex.Message); return; }
                finally { UseWaitCursor = false; }
            }
            // zweimal, damit auch in der Sicherungskopie nur das neue Kennwort gilt
            if (!Profiles.Save() || !Profiles.Save() || !Profiles.KeyIsSafe(Profiles.Current))
            {
                if (now == null) Profiles.Current.Secret = null;
                Dialogs.Error(this, L.T("ProfPassNotSaved"));
            }
            ShowOne();
        }

        private void Backup()
        {
            Profile p = Profiles.List.Items.Find(x => x.Id == Shown.Id);
            using (var dialog = new SaveFileDialog { Filter = L.T("ProfBackup").TrimEnd('…') + "|*" + ProfileBackup.Extension, FileName = ProfileBackup.NameOf(p), OverwritePrompt = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                UseWaitCursor = true;
                try { ProfileBackup.Write(p, dialog.FileName); Quiet.Notice(L.T("Profiles"), L.T("ProfBackupDone", Path.GetFileName(dialog.FileName)), null, true); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.Cryptography.CryptographicException) { Dialogs.Error(this, ex.Message); }
                finally { UseWaitCursor = false; }
            }
        }

        private void ChooseBackupFolder()
        {
            Profile p = Shown;
            if (p.BackupFolder != null) { p.BackupFolder = null; ShowOne(); return; }
            using (var dialog = new FolderBrowserDialog { Description = L.T("ProfBackupHint"), UseDescriptionForTitle = true }) if (dialog.ShowDialog(this) == DialogResult.OK) p.BackupFolder = dialog.SelectedPath;
            ShowOne();
        }

        /// <summary>Kommt immer als weiteres Profil dazu; ein vorhandenes wird nie überschrieben.</summary>
        private void Restore()
        {
            string file;
            using (var dialog = new OpenFileDialog { Filter = L.T("ProfBackup").TrimEnd('…') + "|*" + ProfileBackup.Extension }) { if (dialog.ShowDialog(this) != DialogResult.OK) return; file = dialog.FileName; }
            try
            {
                Profile stored = ProfileBackup.Read(file);
                byte[] key;
                using (var form = new ProfilePasswordForm(true, false)) { if (form.ShowDialog(this) != DialogResult.OK) return; UseWaitCursor = true; key = stored.Secret.Open(form.Old); }
                if (key == null) { Dialogs.Error(this, L.T("ProfileWrong")); return; }
                Profile p;
                try { p = ProfileBackup.Restore(file, key); } finally { System.Security.Cryptography.CryptographicOperations.ZeroMemory(key); }
                _all.Add(p.Copy());
                Fill(_all.Count - 1);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException || ex is InvalidOperationException || ex is System.Security.Cryptography.CryptographicException) { ErrorLog.Write(ex); Dialogs.Error(this, L.T("ProfBackupBad")); }
            finally { UseWaitCursor = false; }
        }

        private void RemovePassword()
        {
            using (var form = new ProfilePasswordForm(true, false))
            {
                if (form.ShowDialog(this) != DialogResult.OK) return;
                byte[] key = Profiles.Current.Secret.Open(form.Old);
                if (key == null) { Dialogs.Error(this, L.T("ProfileWrong")); return; }
                System.Security.Cryptography.CryptographicOperations.ZeroMemory(key);
            }
            Profiles.Current.Secret = null;
            Profiles.Current.BackupFolder = Shown.BackupFolder = null; // ohne Kennwort gibt es keinen Behälter
            Profiles.Save();
            foreach (string f in new[] { Vault.FileOf(Profiles.Current.Id), Vault.FileOf(Profiles.Current.Id) + ".alt" })
                try { File.Delete(f); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { ErrorLog.Write(ex); }
            ShowOne();
        }

        /// <summary>Hello braucht einmal das Kennwort und zeigt gleich, ob es geht.</summary>
        private async void SetHello()
        {
            ProfileSecret now = Profiles.Current.Secret;
            if (now == null) return;
            if (now.HelloSeal != null) { now.HelloSeal = now.HelloKey = null; Profiles.Save(); ShowOne(); return; }
            if (!HelloKey.Available) { Dialogs.Error(this, L.T("HelloMissing")); ShowOne(); return; }
            byte[] secret;
            using (var form = new ProfilePasswordForm(true, false)) secret = form.ShowDialog(this) == DialogResult.OK ? now.Open(form.Old) ?? new byte[0] : null;
            if (secret == null) { ShowOne(); return; }
            if (secret.Length == 0) { Dialogs.Error(this, L.T("ProfileWrong")); ShowOne(); return; }
            IntPtr window = Handle;
            bool works = false;
            try
            {
                now.UseHello(secret, HelloKey.Seal);
                works = await System.Threading.Tasks.Task.Run(() => now.OpenHello(d => HelloKey.Open(d, window)) is byte[] back && back.AsSpan().SequenceEqual(secret));
            }
            catch (System.Security.Cryptography.CryptographicException ex) { ErrorLog.Write(ex); }
            System.Security.Cryptography.CryptographicOperations.ZeroMemory(secret);
            if (!works) now.HelloSeal = now.HelloKey = null;
            Profiles.Save();
            if (IsDisposed) return;
            if (!works) Dialogs.Error(this, L.T("HelloMissing"));
            ShowOne();
        }

        private void Remove()
        {
            Profile p = Shown;
            if (ChoiceForm.Ask(this, L.T("Profiles"), L.T("ProfileDelete", p.Title), L.T("Remove"), L.T("Cancel")) != 0) return;
            _deleted.Add(p);
            int at = _list.SelectedIndex;
            _all.RemoveAt(at);
            Fill(at);
        }

        /// <summary>Neue Profile sofort eintragen, ohne die übrigen Änderungen schon zu übernehmen.</summary>
        private void Store() { foreach (Profile p in _all) if (!Profiles.List.Items.Any(x => x.Id == p.Id)) Profiles.List.Items.Add(p.Copy()); Profiles.Save(); }

        private void Finish()
        {
            if (DialogResult != DialogResult.OK) return;
            foreach (Profile p in _deleted)
                try { Profiles.Delete(p); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Dialogs.Error(this, ex.Message); _all.Add(p); }
            foreach (Profile p in _all)
            {
                Profile old = Profiles.List.Items.Find(x => x.Id == p.Id);
                old.Name = p.Name; old.All = p.All; old.Rules = p.Rules; old.LockMinutes = p.LockMinutes; old.BackupFolder = p.BackupFolder;
            }
            Profiles.List.Items.RemoveAll(x => !_all.Any(p => p.Id == x.Id));
            Profiles.Save();
        }
    }

    internal sealed partial class DockForm
    {
        private void AddProfileEntries()
        {
            if (!Profiles.Offered || !Profiles.Many) return; // das erste legt man unter Docks an
            ToolStripItemCollection menu = AddSubmenu(L.T("Profiles")).DropDownItems;
            foreach (Profile p in Profiles.List.Items) menu.Add(Entry(p.Title, () => Profiles.Switch(p.Id, true), p == Profiles.Current));
            menu.Add(new ToolStripSeparator());
            menu.Add(Entry(L.T("ProfilesEdit"), EditProfiles));
        }

        internal void EditProfiles()
        {
            string to = null;
            RunDialog(() => { using (var form = new ProfilesForm()) if (form.ShowDialog(Visible ? this : null) == DialogResult.OK) to = form.Wanted; });
            if (to != null) Profiles.Switch(to, true);
        }
    }
}
