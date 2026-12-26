using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;
using GirAncora.Desktop.Models;
using GirAncora.Platform;

namespace GirAncora.Desktop.Services
{
    /// <summary>Notizzettel (Lokal, Datenordner und Nextcloud Notes über GirAncora.Core).</summary>
    public static class NoteService
    {
        private static string LocalNotesFile => Path.Combine(LocalState.Folder, "Notes.xml");
        private static string SharedNotesFile => Path.Combine(ConfigStore.DataDir, "Notes.xml");

        public static List<Note> Notes { get; private set; } = new List<Note>();

        public static void Load()
        {
            var list = new List<Note>();
            list.AddRange(ReadFile(LocalNotesFile));
            foreach (Note n in ReadFile(SharedNotesFile))
            {
                if (!list.Any(x => x.Id == n.Id)) list.Add(n);
            }
            Notes = list;
        }

        public static void Save()
        {
            WriteFile(LocalNotesFile, Notes.Where(n => n.Place == GirAncora.NotePlace.Local).ToList());
            WriteFile(SharedNotesFile, Notes.Where(n => n.Place == GirAncora.NotePlace.Shared).ToList());
        }

        public static Note AddNote(string text = "", GirAncora.NotePlace place = GirAncora.NotePlace.Local)
        {
            var note = new Note
            {
                Id = Guid.NewGuid().ToString("N")[..8],
                Text = text,
                Place = place,
                Width = 260,
                Height = 200
            };
            Notes.Insert(0, note);
            Save();
            return note;
        }

        public static void RemoveNote(Note note)
        {
            if (note == null) return;
            Notes.Remove(note);
            Save();
        }

        public static async Task SyncNextcloudAsync(IPlatformServices platform)
        {
            LocalState local = LocalState.Current;
            if (string.IsNullOrWhiteSpace(local.NoteServer) || string.IsNullOrWhiteSpace(local.NoteUser)) return;
            try
            {
                string pwd = platform.UnprotectSecret(local.NoteSecret, "notes:cloud");
                using var cloud = new NoteServer(local.NoteServer, local.NoteUser, pwd ?? "", local.NoteTrusted);
                var remote = await cloud.List();
                foreach (var r in remote)
                {
                    Note existing = Notes.FirstOrDefault(n => n.Remote == r.Id);
                    if (existing == null)
                    {
                        Notes.Add(new Note
                        {
                            Id = "nc-" + r.Id,
                            Remote = r.Id,
                            ETag = r.ETag,
                            Text = r.Text,
                            Base = r.Text,
                            Place = GirAncora.NotePlace.Cloud
                        });
                    }
                    else if (!existing.Dirty && existing.ETag != r.ETag)
                    {
                        existing.Text = r.Text;
                        existing.Base = r.Text;
                        existing.ETag = r.ETag;
                    }
                }
                Save();
            }
            catch { }
        }

        private static List<Note> ReadFile(string path)
        {
            try
            {
                if (!File.Exists(path)) return new List<Note>();
                using var reader = new StreamReader(path, Encoding.UTF8);
                var nf = (NoteFile)new XmlSerializer(typeof(NoteFile)).Deserialize(reader);
                return nf?.Notes ?? new List<Note>();
            }
            catch { return new List<Note>(); }
        }

        private static void WriteFile(string path, List<Note> notes)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                using var writer = new StreamWriter(path, false, new UTF8Encoding(false));
                new XmlSerializer(typeof(NoteFile)).Serialize(writer, new NoteFile { Notes = notes });
            }
            catch { }
        }
    }
}
