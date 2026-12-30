using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;

namespace GirAncora
{
    /// <summary>
    /// Verschlüsselte Sicherung eines geschützten Profils in einer Datei, auch für einen anderen PC. Vorn stehen Name und der mit dem Kennwort verschlüsselte Schlüssel,
    /// dahinter derselbe Behälter wie beim Verschließen. Zugangsdaten zu Kalendern und Servern hängen am Windows-Konto und gelten nur auf dem alten PC.
    /// </summary>
    internal static class ProfileBackup
    {
        public const string Extension = ".girprofil";
        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("GIRSICH1");
        private const int Kept = 7;

        public static string NameOf(Profile p)
        {
            string name = new string(p.Title.Where(c => !Path.GetInvalidFileNameChars().Contains(c)).Take(60).ToArray()).Trim(' ', '.');
            return "GirAncora " + (name.Length == 0 ? p.Id : name) + " " + DateTime.Now.ToString("yyyy-MM-dd") + Extension;
        }

        /// <summary>Offenes Profil: der Stand von jetzt. Verschlossenes: sein Behälter.</summary>
        public static void Write(Profile p, string file)
        {
            bool open = p == Profiles.Current && !Profiles.Locked;
            if (open) { LocalState.Current.Save(); NoteStore.Save(); }
            else if (!File.Exists(Vault.FileOf(p.Id))) throw new IOException(L.T("ProfPassOpenFirst"));
            string temp = file + ".tmp";
            try
            {
                using (FileStream to = File.Create(temp))
                {
                    Head(p, to);
                    if (open) Vault.Pack(p, to); else using (FileStream from = File.OpenRead(Vault.FileOf(p.Id))) from.CopyTo(to);
                    to.Flush(true);
                }
                File.Move(temp, file, true);
            }
            finally { try { File.Delete(temp); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } }
        }

        private static void Head(Profile p, Stream to)
        {
            ProfileSecret s = p.Secret;
            var plain = new Profile { Id = p.Id, Name = p.Title, LockMinutes = p.LockMinutes, Secret = new ProfileSecret { Rounds = s.Rounds, Salt = s.Salt, Public = s.Public, Key = s.Key } }; // Windows Hello gilt nur hier
            byte[] head;
            using (var memory = new MemoryStream()) { using (var writer = new StreamWriter(memory, new UTF8Encoding(false), 1024, true)) Xml.Save(writer, plain); head = memory.ToArray(); }
            to.Write(Magic); to.Write(BitConverter.GetBytes(head.Length)); to.Write(head);
        }

        private static Profile Head(Stream from)
        {
            byte[] Take(int count) { var b = new byte[count]; from.ReadExactly(b); return b; }
            if (!Take(8).AsSpan().SequenceEqual(Magic)) throw new InvalidDataException();
            int size = BitConverter.ToInt32(Take(4));
            if (size < 50 || size > 1 << 16) throw new InvalidDataException();
            using (var reader = new StreamReader(new MemoryStream(Take(size)), Encoding.UTF8))
            {
                var p = Xml.Load<Profile>(reader);
                if (p?.Id == null || p.Id.Length == 0 || p.Id.Length > 40 || !p.Id.All(char.IsAsciiLetterOrDigit) || p.Secret?.Key == null || p.Secret.Salt == null || p.Secret.Public == null || p.Secret.Rounds > 10000000) throw new InvalidDataException();
                return p;
            }
        }

        public static Profile Read(string file) { using (FileStream from = File.OpenRead(file)) return Head(from); }

        /// <summary>Als weiteres Profil anlegen, verschlossen. key: mit dem Kennwort geöffneter privater Schlüssel.</summary>
        public static Profile Restore(string file, byte[] key)
        {
            string all = Path.Combine(Profiles.Base, "Profiles");
            Directory.CreateDirectory(all);
            Profile p;
            string zip = Path.Combine(all, Guid.NewGuid().ToString("N") + ".zip.tmp");
            try
            {
                string id;
                using (FileStream from = File.OpenRead(file)) { p = Head(from); id = p.Id; using (FileStream to = File.Create(zip)) Vault.Decrypt(from, to, key, id); }
                p.Id = Guid.NewGuid().ToString("N").Substring(0, 10);
                string name = p.Name;
                for (int n = 2; Profiles.List.Items.Any(x => x.Title.Equals(p.Title, StringComparison.CurrentCultureIgnoreCase)); n++) p.Name = name + " " + n;
                string folder = Profiles.FolderOf(p.Id);
                try
                {
                    ZipFile.ExtractToDirectory(zip, folder); // prüft selbst, dass nichts daneben landet
                    string local = Path.Combine(folder, "Local", "Local.xml");
                    if (File.Exists(local)) LocalState.Rewrite(local, s => { s.DataFolder = null; s.BackupFolder = null; s.SharedShelf = null; s.OldExe = null; s.Aside.Clear(); });
                    Vault.Mark(p.Id);
                    Profiles.List.Items.Add(p);
                    if (!Profiles.Save()) throw new IOException(L.T("ProfPassNotSaved"));
                    Vault.Seal(p);
                }
                catch
                {
                    Profiles.List.Items.Remove(p);
                    Profiles.Save();
                    try { if (Directory.Exists(folder)) Directory.Delete(folder, true); File.Delete(Profiles.KeyFile(p.Id)); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
                    throw;
                }
                return p;
            }
            finally { try { File.Delete(zip); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } }
        }

        /// <summary>Nach dem Verschließen in den gewählten Ordner: eine Datei je Tag, die letzten sieben bleiben. Ein fehlender Ordner hält das Beenden höchstens kurz auf.</summary>
        internal static void AfterSeal(Profile p)
        {
            if (string.IsNullOrEmpty(p.BackupFolder)) return;
            var thread = new Thread(() =>
            {
                try
                {
                    if (!Directory.Exists(p.BackupFolder)) throw new DirectoryNotFoundException(p.BackupFolder);
                    string file = Path.Combine(p.BackupFolder, NameOf(p)), temp = file + ".tmp";
                    using (FileStream to = File.Create(temp)) { Head(p, to); using (FileStream from = File.OpenRead(Vault.FileOf(p.Id))) from.CopyTo(to); }
                    File.Move(temp, file, true);
                    string start = Path.GetFileName(file); start = start.Substring(0, start.Length - Extension.Length - 10);
                    foreach (string old in Directory.GetFiles(p.BackupFolder, start + "????-??-??" + Extension).OrderByDescending(f => f, StringComparer.Ordinal).Skip(Kept)) File.Delete(old);
                }
                catch (Exception ex) { Vault.Debug(ex); }
            }) { IsBackground = true, Name = "Sicherung" };
            thread.Start();
            thread.Join(15000);
        }
    }
}
