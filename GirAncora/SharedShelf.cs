using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace GirAncora
{
    /// <summary>
    /// Ablage auf allen PCs: Was ins Ablagefach kommt, wird in einen Ordner kopiert, den Nextcloud, OneDrive oder ein Netzlaufwerk abgleicht.
    /// Je Ablegen entsteht ein Unterordner "20261230-014000 PCNAME"; daran erkennt jeder PC das Alter. Angefasst werden nur solche Unterordner.
    /// </summary>
    internal static class SharedShelf
    {
        private const long Most = 500L << 20;
        private static readonly Regex Batch = new Regex(@"^(\d{8}-\d{6}) [\w .-]{1,40}$", RegexOptions.CultureInvariant);
        private static readonly object Gate = new object();
        private static volatile List<string> _known = new List<string>();
        private static bool _reading;
        private static DateTime _readAt, _cleanedAt;
        /// <summary>Im UI-Thread, wenn sich der Inhalt geändert hat.</summary>
        public static event Action Changed;

        public static bool Allowed => !Policy.Current.IsOff(Policy.DataFolder);
        public static string Folder => Allowed && Features.On(Features.FileTools) && !string.IsNullOrEmpty(LocalState.Current.SharedShelf) ? LocalState.Current.SharedShelf : null;
        /// <summary>Vorschlag: der Datenordner, wenn er schon woanders liegt als ab Werk.</summary>
        public static string Suggested => string.IsNullOrEmpty(LocalState.Current.DataFolder) ? null : Path.Combine(ConfigStore.DataDir, "Ablage");

        public static List<string> Known => Folder == null ? new List<string>() : _known;
        public static bool Has(string path) { string f = Folder; return f != null && path.StartsWith(f.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase); }

        public static void Use(string folder)
        {
            LocalState.Current.SharedShelf = folder;
            LocalState.Current.Save();
            _known = new List<string>(); _readAt = DateTime.MinValue;
            Refresh();
        }

        /// <summary>Alle paar Sekunden aufrufbar; liest im Hintergrund, ein fehlendes Netz hält nichts auf.</summary>
        public static void Refresh(bool now = false, Action then = null)
        {
            string folder = Folder;
            if (folder == null || _reading || !now && DateTime.UtcNow - _readAt < TimeSpan.FromSeconds(30)) { then?.Invoke(); return; }
            _reading = true;
            int days = Features.Settings().ShelfDays;
            Task.Run(() =>
            {
                var found = new List<string>();
                bool ok = false;
                try { lock (Gate) { if (Directory.Exists(folder)) { if (DateTime.UtcNow - _cleanedAt > TimeSpan.FromHours(6)) { Clean(folder, days); _cleanedAt = DateTime.UtcNow; } found = Read(folder); ok = true; } } }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { System.Diagnostics.Debug.WriteLine(ex.Message); }
                Helpers.Ui?.Post(_ =>
                {
                    _reading = false; _readAt = DateTime.UtcNow;
                    if (ok && folder == Folder && !found.SequenceEqual(_known)) { _known = found; Changed?.Invoke(); } // nicht erreichbar: den letzten Stand behalten
                    then?.Invoke();
                }, null);
            });
        }

        private static List<string> Read(string folder)
        {
            return new DirectoryInfo(folder).EnumerateDirectories().Where(d => Batch.IsMatch(d.Name)).OrderByDescending(d => d.Name, StringComparer.Ordinal)
                .SelectMany(d => d.EnumerateFileSystemInfos()).Where(f => (f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0 && !Half(f.Name)).Take(60).Select(f => f.FullName).ToList();
        }

        /// <summary>Noch im Abgleich oder eine Sperrdatei von Office.</summary>
        private static bool Half(string name) { return name.StartsWith("~$", StringComparison.Ordinal) || name.StartsWith(".", StringComparison.Ordinal) || name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".part", StringComparison.OrdinalIgnoreCase); }

        internal static bool Old(string name, int days, DateTime now)
        {
            Match m = Batch.Match(name);
            return days > 0 && m.Success && DateTime.TryParseExact(m.Groups[1].Value, "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime at) && now - at > TimeSpan.FromDays(days);
        }

        private static void Clean(string folder, int days)
        {
            foreach (DirectoryInfo d in new DirectoryInfo(folder).EnumerateDirectories().ToList())
                try
                {
                    bool stuck = d.Name.StartsWith("teil-", StringComparison.Ordinal) && d.Name.Length == 37 && DateTime.UtcNow - d.LastWriteTimeUtc > TimeSpan.FromDays(1);
                    if ((d.Attributes & FileAttributes.ReparsePoint) == 0 && (stuck || Old(d.Name, days, DateTime.UtcNow))) d.Delete(true);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
        }

        /// <summary>Kopiert im Hintergrund. done bekommt null oder den Grund, warum es nicht ging; dann bleibt es beim Merken auf diesem PC.</summary>
        public static void Add(string[] files, Action<string> done)
        {
            string folder = Folder;
            Task.Run(() =>
            {
                string wrong = null;
                try
                {
                    lock (Gate)
                    {
                        Directory.CreateDirectory(folder);
                        if (files.Sum(Size) > Most) wrong = L.T("ShelfTooBig", Most >> 20);
                        else
                        {
                            string half = Path.Combine(folder, "teil-" + Guid.NewGuid().ToString("N"));
                            Directory.CreateDirectory(half);
                            try
                            {
                                foreach (string f in files) Copy(f, Free(half, Path.GetFileName(f.TrimEnd('\\'))));
                                string pc = Regex.Replace(Environment.MachineName, @"[^\w-]", "");
                                DateTime at = DateTime.UtcNow;
                                string name; do { name = Path.Combine(folder, at.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + " " + (pc.Length == 0 ? "PC" : pc.Length > 40 ? pc.Substring(0, 40) : pc)); at = at.AddSeconds(1); } while (Directory.Exists(name));
                                Directory.Move(half, name); // erst jetzt für die anderen sichtbar
                            }
                            catch { try { Directory.Delete(half, true); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } throw; }
                        }
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { wrong = ex.Message; }
                Helpers.Ui?.Post(_ => { done(wrong); Refresh(true); }, null);
            });
        }

        private static long Size(string path) { return Directory.Exists(path) ? new DirectoryInfo(path).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint }).Sum(f => f.Length) : new FileInfo(path).Length; }

        private static string Free(string folder, string name)
        {
            string path = Path.Combine(folder, name);
            for (int n = 2; File.Exists(path) || Directory.Exists(path); n++) path = Path.Combine(folder, Path.GetFileNameWithoutExtension(name) + " (" + n + ")" + Path.GetExtension(name));
            return path;
        }

        private static void Copy(string from, string to)
        {
            if (!Directory.Exists(from)) { File.Copy(from, to); return; }
            Directory.CreateDirectory(to);
            foreach (string f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)));
            foreach (string d in Directory.GetDirectories(from)) if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) == 0) Copy(d, Path.Combine(to, Path.GetFileName(d)));
        }

        /// <summary>Löscht die Kopie, damit auf allen PCs. Nur was wirklich in einem Unterordner dieser Ablage liegt.</summary>
        public static void Remove(IEnumerable<string> paths)
        {
            string folder = Folder;
            if (folder == null) return;
            List<string> gone = paths.Where(p => Path.GetDirectoryName(p) is string batch && Batch.IsMatch(Path.GetFileName(batch)) && string.Equals(Path.GetDirectoryName(batch), folder.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)).ToList();
            _known = _known.Except(gone).ToList();
            Task.Run(() =>
            {
                lock (Gate)
                    foreach (string p in gone)
                        try
                        {
                            if (Directory.Exists(p)) Directory.Delete(p, true); else if (File.Exists(p)) File.Delete(p);
                            string batch = Path.GetDirectoryName(p);
                            if (Directory.Exists(batch) && !Directory.EnumerateFileSystemEntries(batch).Any()) Directory.Delete(batch);
                        }
                        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { System.Diagnostics.Debug.WriteLine(ex.Message); }
            });
        }
    }
}
