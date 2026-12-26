using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Serialization;
using GirAncora.Desktop.Models;
using GirAncora.Platform;

namespace GirAncora.Desktop.Services
{
    /// <summary>Aufgabenverwaltung (lokal, geteilt im Datenordner und CalDAV VTODO) mit natürlicher Schnelleingabe.</summary>
    public static class TaskService
    {
        private static string LocalTasksFile => Path.Combine(LocalState.Folder, "Tasks.xml");
        private static string SharedTasksFile => Path.Combine(ConfigStore.DataDir, "Tasks.xml");

        public static List<TaskItem> Items { get; private set; } = new List<TaskItem>();

        public static void Load()
        {
            var merged = new Dictionary<string, TaskItem>(StringComparer.Ordinal);
            foreach (string file in new[] { LocalTasksFile, SharedTasksFile })
            {
                foreach (TaskItem t in ReadFile(file))
                {
                    if (string.IsNullOrEmpty(t.Id)) t.Id = Guid.NewGuid().ToString("N");
                    if (!merged.TryGetValue(t.Id, out TaskItem existing) || t.Changed > existing.Changed)
                        merged[t.Id] = t;
                }
            }
            Items = merged.Values.Where(t => !t.Deleted).OrderBy(t => t.Done).ThenBy(t => t.Due ?? DateTime.MaxValue).ToList();
        }

        public static void Save(bool shared = false)
        {
            string file = shared ? SharedTasksFile : LocalTasksFile;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                using var writer = new StreamWriter(file, false, new UTF8Encoding(false));
                new XmlSerializer(typeof(List<TaskItem>)).Serialize(writer, Items);
            }
            catch { }
        }

        public static TaskItem QuickAdd(string input, string listId = "")
        {
            string raw = (input ?? "").Trim();
            if (raw.StartsWith('+')) raw = raw[1..].Trim();
            if (raw.Length == 0) return null;

            DateTime? due = null;
            bool hasTime = false;
            string title = raw;

            // Parse "heute" / "today" / "morgen" / "tomorrow"
            if (Regex.IsMatch(title, @"\b(morgen|tomorrow)\b", RegexOptions.IgnoreCase))
            {
                due = DateTime.Today.AddDays(1);
                title = Regex.Replace(title, @"\b(morgen|tomorrow)\b", "", RegexOptions.IgnoreCase).Trim();
            }
            else if (Regex.IsMatch(title, @"\b(heute|today)\b", RegexOptions.IgnoreCase))
            {
                due = DateTime.Today;
                title = Regex.Replace(title, @"\b(heute|today)\b", "", RegexOptions.IgnoreCase).Trim();
            }

            // Parse HH:mm
            Match tm = Regex.Match(title, @"\b(\d{1,2}):(\d{2})\b");
            if (tm.Success && int.TryParse(tm.Groups[1].Value, out int h) && int.TryParse(tm.Groups[2].Value, out int m) && h < 24 && m < 60)
            {
                DateTime baseDay = due ?? DateTime.Today;
                due = baseDay.Date.AddHours(h).AddMinutes(m);
                hasTime = true;
                title = title.Remove(tm.Index, tm.Length).Trim();
            }

            var item = new TaskItem
            {
                Id = Guid.NewGuid().ToString("N"),
                List = listId ?? "",
                Title = Regex.Replace(title, @"\s{2,}", " ").Trim(),
                Due = due,
                HasTime = hasTime,
                Changed = DateTime.UtcNow
            };
            Items.Insert(0, item);
            Save();
            return item;
        }

        public static void ToggleDone(TaskItem item)
        {
            if (item == null) return;
            item.Done = !item.Done;
            item.DoneAt = item.Done ? DateTime.UtcNow : null;
            item.Changed = DateTime.UtcNow;
            Save();
        }

        public static void Remove(TaskItem item)
        {
            if (item == null) return;
            Items.Remove(item);
            Save();
        }

        public static int DueTodayCount() => Items.Count(t => t.Pressing);

        public static async Task SyncCalDavAsync(IPlatformServices platform)
        {
            foreach (TaskListConfig cfg in LocalState.Current.TaskLists.Where(l => !string.IsNullOrWhiteSpace(l.Url)))
            {
                try
                {
                    string pwd = platform.UnprotectSecret(cfg.Secret, "task:" + cfg.Id);
                    using var client = new DavClient(cfg.Url, cfg.User ?? "", pwd ?? "", cfg.TrustedCert);
                    var resources = await client.Tasks();
                    foreach (DavResource res in resources)
                    {
                        TaskItem parsed = IcsParser.ReadTask(res.Data);
                        if (parsed == null || string.IsNullOrEmpty(parsed.Id)) continue;
                        parsed.List = cfg.Id;
                        parsed.ETag = res.ETag;
                        parsed.Address = res.Address;
                        int idx = Items.FindIndex(x => x.Id == parsed.Id);
                        if (idx >= 0) Items[idx] = parsed;
                        else Items.Add(parsed);
                    }
                }
                catch { }
            }
            Save();
        }

        private static List<TaskItem> ReadFile(string path)
        {
            try
            {
                if (!File.Exists(path)) return new List<TaskItem>();
                using var reader = new StreamReader(path, Encoding.UTF8);
                return (List<TaskItem>)new XmlSerializer(typeof(List<TaskItem>)).Deserialize(reader) ?? new List<TaskItem>();
            }
            catch { return new List<TaskItem>(); }
        }
    }
}
