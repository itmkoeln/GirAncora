using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace GirAncora
{
    /// <summary>Alle Aufgabenlisten: auf diesem PC, im Datenordner und auf CalDAV-Servern. Nur im UI-Thread benutzen.</summary>
    internal static class TaskStore
    {
        private static TaskFile _local, _shared = new TaskFile();
        private static string _sharedPath;
        private static DateTime _sharedTime;
        private static readonly Dictionary<string, List<TaskItem>> Dav = new Dictionary<string, List<TaskItem>>();
        private static readonly HashSet<string> Reminded = new HashSet<string>();
        private static readonly List<KeyValuePair<DateTime, string>> Snoozed = new List<KeyValuePair<DateTime, string>>();
        private static DateTime _davNext = DateTime.MinValue, _checked, _saved;
        private static bool _busy;
        private static readonly object FileGate = new object();

        public static event Action Changed;
        public static bool Allowed => Features.On(Features.Tasks);
        private static string LocalPath => Path.Combine(LocalState.Folder, "LocalTasks.xml");
        private static TaskFile Local => _local ?? (_local = Safe(() => TaskFile.Read(LocalPath)) ?? new TaskFile());

        private static T Safe<T>(Func<T> read) where T : class
        {
            try { return read(); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return null; }
        }

        public static List<TaskList> Lists => Allowed ? Local.Lists.Concat(_shared.Lists).Where(l => !l.Deleted).Concat(LocalState.Current.TaskLists).ToList() : new List<TaskList>();
        public static TaskList ListOf(TaskItem t) { return Lists.FirstOrDefault(l => l.Id == t.List); }

        public static List<TaskItem> Items(TaskList list)
        {
            if (list.Place == TaskPlace.Dav) return Dav.TryGetValue(list.Id, out List<TaskItem> found) ? found.ToList() : new List<TaskItem>();
            return (list.Place == TaskPlace.Shared ? _shared : Local).Items.Where(t => t.List == list.Id && !t.Deleted).ToList();
        }

        /// <summary>Offene Aufgaben aller Listen: erst Überfälliges und nach Termin, dann ohne Termin.</summary>
        public static List<TaskItem> Open() { return Sort(Lists.SelectMany(Items).Where(t => !t.Done)); }
        public static List<TaskItem> Sort(IEnumerable<TaskItem> items) { return items.OrderBy(t => t.Done).ThenBy(t => t.Due ?? DateTime.MaxValue).ThenBy(t => t.Priority == 0 ? 6 : t.Priority).ThenBy(t => t.Title, StringComparer.CurrentCultureIgnoreCase).ToList(); }
        public static int Pressing => Allowed && !Presenting.On ? Lists.SelectMany(Items).Count(t => t.Pressing) : 0;

        /// <summary>Zuletzt benutzte Liste; gibt es noch keine, entsteht eine auf diesem PC.</summary>
        public static TaskList DefaultList()
        {
            List<TaskList> all = Lists;
            return all.FirstOrDefault(l => l.Id == LocalState.Current.TaskList && !l.ReadOnly) ?? all.FirstOrDefault(l => !l.ReadOnly) ?? AddList(L.T("HelperTasks"), TaskPlace.Local);
        }

        public static TaskList AddList(string name, TaskPlace place)
        {
            var list = new TaskList { Id = Guid.NewGuid().ToString("N"), Name = name, Place = place, Changed = DateTime.UtcNow };
            (place == TaskPlace.Shared ? _shared : Local).Lists.Add(list);
            Use(list);
            Save(place);
            return list;
        }

        public static void Use(TaskList list) { if (LocalState.Current.TaskList == list.Id) return; LocalState.Current.TaskList = list.Id; LocalState.Current.Save(); }

        public static void Paint(TaskList list, int color)
        {
            list.Color = color; list.Changed = DateTime.UtcNow;
            if (list.Place == TaskPlace.Dav) LocalState.Current.Save();
            Save(list.Place);
        }

        public static void Rename(TaskList list, string name)
        {
            list.Name = name; list.Changed = DateTime.UtcNow;
            if (list.Place == TaskPlace.Dav) LocalState.Current.Save(); // heißt nur hier so
            Save(list.Place);
        }

        /// <summary>CalDAV-Listen werden nur vom Dock getrennt, auf dem Server bleibt alles.</summary>
        public static void RemoveList(TaskList list)
        {
            if (list.Place == TaskPlace.Dav) { LocalState.Current.TaskLists.Remove(list); Dav.Remove(list.Id); LocalState.Current.Save(); }
            else
            {
                foreach (TaskItem t in (list.Place == TaskPlace.Shared ? _shared : Local).Items.Where(t => t.List == list.Id)) { t.Deleted = true; t.Changed = DateTime.UtcNow; }
                list.Deleted = true; list.Changed = DateTime.UtcNow;
            }
            Save(list.Place);
        }

        // ------------------------------------------------------------------ Ändern; Rückgabe: Fehlertext oder null

        public static Task<string> Add(TaskList list, string title, DateTime? due, bool hasTime, string rule = null)
        {
            Use(list);
            return Store(list, new TaskItem { Id = Guid.NewGuid().ToString(), List = list.Id, Title = title, Due = due, HasTime = hasTime, Rule = due == null ? null : rule });
        }

        /// <summary>Abhaken; bei Wiederholungen rückt stattdessen der nächste Termin nach.</summary>
        public static Task<string> Toggle(TaskItem task)
        {
            TaskItem t = task.Copy();
            if (!t.Done && !string.IsNullOrEmpty(t.Rule) && t.Due is DateTime due)
            {
                string rule = t.Rule;
                DateTime after = t.HasTime ? DateTime.Now : DateTime.Today;
                DateTime? next = IcsParser.Next(ref rule, due, t.HasTime, after > due ? after : due);
                if (next != null) { t.Due = next; t.Rule = rule; t.Notes = t.Notes == null ? null : string.Join("\n", t.Notes.Split('\n').Select(l => TaskItem.IsStep(l.Trim()) ? l.Replace("[x]", "[ ]").Replace("[X]", "[ ]") : l)); return Store(ListOf(t), t); }
            }
            t.Done = !t.Done;
            t.DoneAt = t.Done ? DateTime.UtcNow : (DateTime?)null;
            return Store(ListOf(t), t);
        }

        public static async Task<string> Store(TaskList list, TaskItem t)
        {
            if (list == null) return L.T("TaskListGone");
            if (list.ReadOnly) return L.T("DavReadOnly");
            t.Changed = DateTime.UtcNow;
            // Ein Tag ohne Uhrzeit bleibt in jeder Zeitzone derselbe.
            if (t.Due is DateTime d) t.Due = DateTime.SpecifyKind(d, t.HasTime ? DateTimeKind.Local : DateTimeKind.Unspecified);
            if (list.Place != TaskPlace.Dav)
            {
                List<TaskItem> items = (list.Place == TaskPlace.Shared ? _shared : Local).Items;
                items.RemoveAll(x => x.Id == t.Id);
                items.Add(t);
                Save(list.Place);
                return null;
            }
            // Sofort anzeigen und im Hintergrund senden; scheitert es, holt das Neuladen den Stand des Servers zurück.
            if (!Dav.TryGetValue(list.Id, out List<TaskItem> cache)) Dav[list.Id] = cache = new List<TaskItem>();
            cache.RemoveAll(x => x.Id == t.Id);
            cache.Add(t);
            Changed?.Invoke();
            return await Send(list, (client, collection) => client.Put(t.Address ?? new Uri(collection, Uri.EscapeDataString(t.Id) + ".ics"), IcsParser.WriteTask(t), t.ETag));
        }

        public static async Task<string> Delete(TaskItem t)
        {
            TaskList list = ListOf(t);
            if (list == null) return null;
            if (list.ReadOnly) return L.T("DavReadOnly");
            if (list.Place != TaskPlace.Dav)
            {
                TaskItem own = (list.Place == TaskPlace.Shared ? _shared : Local).Items.FirstOrDefault(x => x.Id == t.Id);
                if (own != null) { own.Deleted = true; own.Changed = DateTime.UtcNow; }
                Save(list.Place);
                return null;
            }
            Dav[list.Id].RemoveAll(x => x.Id == t.Id);
            Changed?.Invoke();
            return t.Address == null ? null : await Send(list, (client, collection) => client.Delete(t.Address, t.ETag));
        }

        private static async Task<string> Send(TaskList list, Func<DavClient, Uri, Task> action)
        {
            string error = null;
            try
            {
                string password = Protector.Open(list.Secret);
                if (password == null) return L.T("CalendarOtherPc");
                using (var client = new DavClient(list.Address, list.User, password, list.Trusted)) await action(client, new Uri(list.Address.TrimEnd('/') + "/"));
            }
            catch (DavException ex) { error = ex.Message; }
            await LoadDav(list);
            Changed?.Invoke();
            return error;
        }

        private static async Task LoadDav(TaskList list)
        {
            try
            {
                string password = Protector.Open(list.Secret);
                if (password == null) { list.Problem = L.T("CalendarOtherPc"); return; }
                using (var client = new DavClient(list.Address, list.User, password, list.Trusted))
                {
                    var items = new List<TaskItem>();
                    foreach (DavResource r in await client.Tasks())
                        if (IcsParser.ReadTask(r.Data) is TaskItem t && t.Id.Length > 0 && !(t.Done && t.DoneAt < DateTime.UtcNow.AddDays(-90))) { t.List = list.Id; t.Address = r.Address; t.ETag = r.ETag; items.Add(t); }
                    Dav[list.Id] = items;
                }
                list.Problem = null;
            }
            catch (DavException ex) { list.Problem = ex.Message; } // der letzte Stand bleibt sichtbar
            catch (Exception ex) when (ex is FormatException || ex is ArgumentException || ex is OverflowException) { ErrorLog.Write(ex); list.Problem = L.T("CalendarUnreachable"); }
        }

        // ------------------------------------------------------------------ Dateien

        private static void Save(TaskPlace place)
        {
            if (place == TaskPlace.Local) { try { Local.Write(LocalPath); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { ErrorLog.Write(ex); } }
            else if (place == TaskPlace.Shared) _ = Sync(true);
            Changed?.Invoke();
        }

        /// <summary>Datenordner lesen, zusammenführen und bei eigenen Änderungen schreiben; im Hintergrund wegen langsamer Netzlaufwerke.</summary>
        private static async Task Sync(bool write)
        {
            string path = Path.Combine(ConfigStore.DataDir, "Tasks.xml");
            if (path != _sharedPath) { _sharedPath = path; _sharedTime = DateTime.MinValue; if (!write) _shared = new TaskFile(); }
            TaskFile mine = Copy(_shared);
            DateTime seen = _sharedTime;
            (TaskFile File, DateTime Time) result = await Task.Run(() =>
            {
                lock (FileGate)
                    try
                    {
                        DateTime time = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
                        if (!write && time == seen) return (null, seen);
                        if (!write && time == DateTime.MinValue && mine.Lists.Count > 0) return (null, seen); // Ordner gerade nicht erreichbar
                        TaskFile merged = TaskFile.Merge(mine, TaskFile.Read(path));
                        if (write && Directory.Exists(Path.GetDirectoryName(path))) { merged.Write(path); time = File.GetLastWriteTimeUtc(path); }
                        return (merged, time);
                    }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return (null, DateTime.MinValue); } // nächster Versuch beim nächsten Abgleich
            });
            if (result.File == null) return;
            _shared = TaskFile.Merge(_shared, result.File); // inzwischen kann hier weiter geändert worden sein
            _sharedTime = result.Time;
            Changed?.Invoke();
        }

        private static TaskFile Copy(TaskFile f) { return new TaskFile { Lists = f.Lists.ToList(), Items = f.Items.Select(t => t.Copy()).ToList() }; }

        // ------------------------------------------------------------------ Takt

        public static async Task Tick(bool force = false)
        {
            if (!Allowed) return;
            if (_busy) return;
            _busy = true;
            try
            {
                await Sync(false);
                if (LocalState.Current.TaskLists.Count > 0 && (force || DateTime.UtcNow >= _davNext))
                {
                    _davNext = DateTime.UtcNow.AddMinutes(10);
                    foreach (TaskList list in LocalState.Current.TaskLists.ToList()) await LoadDav(list);
                    Changed?.Invoke();
                }
            }
            finally { _busy = false; }
            Remind();
        }

        public static void Later(TaskItem t, TimeSpan wait) { Snoozed.Add(new KeyValuePair<DateTime, string>(DateTime.Now + wait, t.Id)); }

        /// <summary>Fälliges melden, auch was fällig wurde, während der PC aus war (höchstens zwölf Stunden zurück). Ohne Uhrzeit um 9 Uhr.</summary>
        private static void Remind()
        {
            LocalState local = LocalState.Current;
            DateTime now = DateTime.Now;
            if (_checked == default(DateTime)) _checked = local.TasksChecked == default(DateTime) ? now.AddMinutes(-1) : local.TasksChecked.ToLocalTime();
            DateTime from = _checked > now.AddHours(-12) ? _checked : now.AddHours(-12);
            if (local.TaskReminders)
            {
                List<TaskItem> open = Open();
                foreach (TaskItem t in open.Where(t => t.Due != null))
                {
                    DateTime at = t.HasTime ? t.Due.Value : t.Due.Value.Date.AddHours(9);
                    if (at > from.AddMinutes(-1) && at <= now && Reminded.Add(t.Id + at.Ticks)) { if (Quiet.Active) Quiet.Notice(L.T("TaskReminders"), at.ToString("t", L.Culture), () => TaskForm.Open()); else TaskReminderForm.Show(t); }
                }
                foreach (KeyValuePair<DateTime, string> s in Snoozed.Where(s => s.Key <= now).ToList()) { Snoozed.Remove(s); if (open.FirstOrDefault(t => t.Id == s.Value) is TaskItem t) TaskReminderForm.Show(t); }
            }
            _checked = now;
            if (now - _saved > TimeSpan.FromMinutes(10)) { _saved = now; local.TasksChecked = now.ToUniversalTime(); local.Save(); }
        }

        public static string When(TaskItem t)
        {
            if (!(t.Due is DateTime d)) return "";
            string day = d.Date == DateTime.Today ? L.T("Today") : d.Date == DateTime.Today.AddDays(1) ? L.T("Tomorrow") : d.ToString(d.Year == DateTime.Today.Year ? "ddd d. MMM" : "d", L.Culture);
            return t.HasTime ? day + ", " + d.ToString("t") : day;
        }

        public static QuickTask Quick(string text) { return QuickTask.Parse(text, DateTime.Now, L.T("Today"), L.T("Tomorrow"), L.Culture); }
    }
}
