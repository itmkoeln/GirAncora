using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Alle Zettel dieses PCs samt den abgeglichenen; so sind sie auch ohne Netz da. Nur im UI-Thread benutzen.</summary>
    internal static class NoteStore
    {
        private static NoteFile _file;
        private static readonly List<NoteForm> Open = new List<NoteForm>();
        private static readonly Timer Later = new Timer { Interval = 800 }, Soon = new Timer { Interval = 2000 };
        private static readonly object Gate = new object();
        private static string _folderPath;
        private static DateTime _folderTime, _cloudNext;
        private static bool _busy, _again;
        private static readonly string[] Problems = new string[3];

        private static string FilePath => Path.Combine(LocalState.Folder, "Notes.xml");
        public static bool Shares => !Policy.Current.IsOff(Policy.NoteSharing);
        public static bool Connected => !string.IsNullOrEmpty(LocalState.Current.NoteServer);
        public static string Problem(NotePlace place) { return Problems[(int)place]; }

        private static NoteFile File_
        {
            get
            {
                if (_file != null) return _file;
                _file = new NoteFile();
                foreach (string path in new[] { FilePath, FilePath + ".bak" })
                    try { if (File.Exists(path)) using (var r = new StreamReader(path, Encoding.UTF8)) { _file = Xml.Load<NoteFile>(r); break; } }
                    catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is UnauthorizedAccessException)
                    {
                        ErrorLog.Write(ex);
                        if (ex is InvalidOperationException) try { File.Copy(path, path + ".defekt", true); } catch (Exception no) when (no is IOException || no is UnauthorizedAccessException) { }
                    }
                foreach (Note n in _file.Notes) { n.Text = Note.Lines(n.Text); if (n.Base != null) n.Base = Note.Lines(n.Base); if (n.Id == null) n.Id = Guid.NewGuid().ToString("N"); }
                return _file;
            }
        }

        public static void Start()
        {
            Later.Tick += (s, e) => { Later.Stop(); Save(); };
            Soon.Tick += (s, e) => { Soon.Stop(); _ = Tick(true); };
            Apply();
        }

        /// <summary>Nach dem Start und nach geänderten Einstellungen: Abgeschaltet verschwinden die Zettel und der Abgleich ruht; wieder an, ist alles wie vorher.</summary>
        public static void Apply()
        {
            bool on = Features.On(Features.Helpers);
            if (!on) { foreach (NoteForm f in Open.ToList()) f.Close(); return; }
            if (File_.Visible && Open.Count == 0) ShowAll(false);
            _ = Tick(true);
        }

        /// <summary>Beim Vorführen: Zettel nur verdecken, ihr Zustand bleibt.</summary>
        private static bool _covered;
        public static void Cover(bool hide) { _covered = hide; foreach (NoteForm f in Open.ToList()) if (f.Visible == hide) f.Visible = !hide; }

        /// <summary>Zettel zu einem Programm: nur zu sehen, wenn es vorn ist. Alle zwei Sekunden.</summary>
        public static void Follow()
        {
            if (_covered || !Open.Any(f => f.Note.Program != null)) return;
            string front = AppWindows.ForegroundProgram();
            if (front == null && Form.ActiveForm == null) return; // Desktop, Taskleiste oder das Dock: nichts ändern
            foreach (NoteForm f in Open.Where(f => f.Note.Program != null).ToList())
            {
                bool show = f == Form.ActiveForm || front != null && string.Equals(System.IO.Path.GetFileName(front), f.Note.Program, StringComparison.OrdinalIgnoreCase);
                if (front != null && f.Visible != show) f.Visible = show;
            }
        }
        /// <summary>Zettel mit diesem Text, für die Suche im Dock.</summary>
        public static List<Note> Find(string text) { return Features.On(Features.Helpers) && text.Length > 2 ? File_.Notes.Where(n => n.Text.Contains(text, StringComparison.CurrentCultureIgnoreCase)).Take(4).ToList() : new List<Note>(); }
        public static void Reveal(Note n) { NoteForm f = Open.Find(o => o.Note == n); if (f == null) { File_.Visible = true; ShowAll(false); f = Open.Find(o => o.Note == n); } if (f == null) return; f.Visible = true; Native.ForceForeground(f.Handle); f.Activate(); }

        /// <summary>Klick auf das Symbol: alle zeigen, alle verstecken oder den ersten Zettel anlegen.</summary>
        public static void Toggle()
        {
            if (File_.Notes.Count == 0) { Add(null); return; }
            if (Open.Count > 0) { foreach (NoteForm f in Open.ToList()) f.Close(); File_.Visible = false; Save(); }
            else { ShowAll(true); File_.Visible = true; Save(); _ = Tick(true); }
        }

        private static void ShowAll(bool activate)
        {
            foreach (Note n in File_.Notes) Show(n, quiet: !activate);
            if (activate) Open.LastOrDefault()?.Activate();
        }

        private static NoteForm Show(Note n, bool fresh = false, bool quiet = false)
        {
            var f = new NoteForm(n, fresh, quiet);
            Open.Add(f);
            f.FormClosed += (s, e) => Open.Remove(f);
            f.Show();
            return f;
        }

        private static void Settle(Note n, Note beside)
        {
            Rectangle work = Screen.FromPoint(beside == null ? Cursor.Position : new Point(beside.X, beside.Y)).WorkingArea;
            int step = File_.Notes.Count(o => o != n) % 8 * 30; // vom Abgleich gebrachte Zettel gestaffelt oben rechts, nicht unter dem Dock
            n.X = beside == null ? work.Right - 300 - step : beside.X + 30;
            n.Y = beside == null ? work.Top + 40 + step : beside.Y + 30;
            if (beside != null) { n.Width = beside.Width; n.Height = beside.Height; }
        }

        public static void Add(Note beside, string text = "")
        {
            NotePlace place = beside?.Place ?? LocalState.Current.NotePlace;
            if (!Shares || place == NotePlace.Cloud && !Connected) place = NotePlace.Local;
            var n = new Note { Id = Guid.NewGuid().ToString("N"), Color = beside?.Color ?? 0, Place = place, Text = text };
            Settle(n, beside); n.Width = n.Height = 0;
            File_.Notes.Add(n);
            File_.Visible = true;
            NoteForm f = Show(n, beside == null);
            Native.ForceForeground(f.Handle); // gleich lostippen, auch wenn der Klick aus dem Dock kam, das nie den Fokus hat
            f.Activate();
            SaveSoon();
        }

        public static void Delete(Note note) { NoteForm.Forget(note); Drop(note); File_.Notes.Remove(note); Save(); }

        /// <summary>Merkt vor, dass der Zettel am bisherigen Ort verschwinden soll.</summary>
        private static void Drop(Note n)
        {
            if (n.Place != NotePlace.Local && (n.Base != null || n.Remote != 0)) File_.Gone.Add(new Note { Id = n.Id, Place = n.Place, Remote = n.Remote, ETag = n.ETag, Rev = n.Rev, Past = n.Past });
        }

        public static void Move(Note n, NotePlace place)
        {
            LocalState.Current.NotePlace = place; LocalState.Current.Save(); // gilt auch für den nächsten neuen Zettel
            if (n.Place == place) return;
            Drop(n);
            n.Id = Guid.NewGuid().ToString("N"); n.Place = place; n.Base = null; n.Remote = 0; n.ETag = null; n.Rev = n.Past = null; n.ReadOnly = false;
            Save(); Refresh();
        }

        public static void Connect(string server, string user, string password, string trusted)
        {
            LocalState s = LocalState.Current;
            if (Connected && (s.NoteServer != server || s.NoteUser != user)) Forget();
            s.NoteServer = server; s.NoteUser = user; s.NoteSecret = Protector.Lock(password); s.NoteTrusted = trusted;
            s.Save();
            Problems[(int)NotePlace.Cloud] = null; _cloudNext = default(DateTime);
            Soon.Stop(); Soon.Start();
        }

        /// <summary>Auf dem Server bleibt alles; was noch nicht übertragen ist, bleibt als Zettel nur auf diesem PC.</summary>
        public static void Disconnect()
        {
            Forget();
            LocalState s = LocalState.Current;
            s.NoteServer = s.NoteUser = s.NoteSecret = s.NoteTrusted = null;
            if (s.NotePlace == NotePlace.Cloud) s.NotePlace = NotePlace.Local;
            s.Save();
            Problems[(int)NotePlace.Cloud] = null;
            Save(); Refresh();
        }

        private static void Forget()
        {
            File_.Gone.RemoveAll(g => g.Place == NotePlace.Cloud);
            foreach (Note n in File_.Notes.Where(n => n.Place == NotePlace.Cloud).ToList())
                if (n.Dirty || n.Remote == 0) { n.Place = NotePlace.Local; n.Base = null; n.Remote = 0; n.ETag = null; n.ReadOnly = false; }
                else File_.Notes.Remove(n);
        }

        public static void SaveSoon() { Later.Stop(); Later.Start(); }

        public static void Save()
        {
            if (_file == null) return;
            Write();
            if (_file.Gone.Count > 0 || _file.Notes.Any(n => n.Dirty)) { Soon.Stop(); Soon.Start(); }
        }

        private static void Write()
        {
            try
            {
                Directory.CreateDirectory(LocalState.Folder);
                string temp = FilePath + ".tmp";
                using (var w = new StreamWriter(temp, false, new UTF8Encoding(false))) Xml.Save<NoteFile>(w, _file);
                if (File.Exists(FilePath)) File.Copy(FilePath, FilePath + ".bak", true);
                File.Move(temp, FilePath, true);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { ErrorLog.Write(ex); }
        }

        // ------------------------------------------------------------------ Abgleich

        public static async Task Tick(bool now = false)
        {
            if (_file == null || !Shares || !Features.On(Features.Helpers)) return;
            if (_busy) { _again |= now; return; }
            _busy = true;
            try
            {
                await Folder();
                if (Connected && (now || DateTime.UtcNow >= _cloudNext)) await Cloud();
            }
            finally { _busy = false; }
            if (_again) { _again = false; Soon.Stop(); Soon.Start(); }
        }

        private static async Task Folder()
        {
            string path = Path.Combine(ConfigStore.DataDir, "SharedNotes.xml");
            if (path != _folderPath) { _folderPath = path; _folderTime = DateTime.MinValue; }
            bool own = File_.Notes.Any(n => n.Place == NotePlace.Shared && n.Dirty) || File_.Gone.Any(g => g.Place == NotePlace.Shared);
            DateTime seen = _folderTime;
            (SharedNotes Notes, DateTime Time, string Error) read = await Task.Run(() =>
            {
                lock (Gate)
                    try
                    {
                        if (!Directory.Exists(Path.GetDirectoryName(path))) return ((SharedNotes)null, seen, L.T("NoteNoFolder"));
                        DateTime time = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
                        return !own && time == seen ? (null, seen, null) : (SharedNotes.Read(path), time, null);
                    }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return (null, DateTime.MinValue, L.T("NoteNoFolder")); }
            });
            SetProblem(NotePlace.Shared, read.Error);
            if (read.Notes == null) { if (read.Error != null) _folderTime = DateTime.MinValue; return; }
            bool write = NoteSync.Merge(File_, read.Notes, DateTime.UtcNow, Copy);
            _folderTime = read.Time;
            if (write)
            {
                (bool Done, DateTime Time) saved = await Task.Run(() =>
                {
                    lock (Gate)
                        try { read.Notes.Write(path); return (true, File.GetLastWriteTimeUtc(path)); }
                        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return (false, DateTime.MinValue); }
                });
                // Nicht geschrieben: Beim nächsten Lesen ist der Stand im Ordner älter als unserer und wird ersetzt.
                _folderTime = saved.Time;
                SetProblem(NotePlace.Shared, saved.Done ? null : L.T("NoteNoFolder"));
            }
            Refresh();
            Write();
        }

        private static async Task Cloud()
        {
            _cloudNext = DateTime.UtcNow.AddMinutes(2);
            LocalState s = LocalState.Current;
            string address = s.NoteServer, user = s.NoteUser;
            string password = Protector.Open(s.NoteSecret);
            if (password == null) { SetProblem(NotePlace.Cloud, L.T("CalendarOtherPc")); _cloudNext = DateTime.MaxValue; return; }
            string problem = null;
            try
            {
                using (var server = new NoteServer(address, user, password, s.NoteTrusted))
                    await NoteSync.Cloud(File_, server, Copy, () => s.NoteServer != address || s.NoteUser != user);
            }
            catch (DavException ex)
            {
                problem = ex.Message;
                if (ex.Login) _cloudNext = DateTime.UtcNow.AddHours(1); // Nextcloud bremst nach falschen Anmeldungen aus
            }
            SetProblem(NotePlace.Cloud, problem);
            Refresh();
            Write();
        }

        private static void SetProblem(NotePlace place, string text)
        {
            if (Problems[(int)place] == text) return;
            Problems[(int)place] = text;
            foreach (NoteForm f in Open) f.ShowPlace();
        }

        /// <summary>Hier und woanders geändert: Die eigene Fassung bleibt als Zettel auf diesem PC, der andere Stand ersetzt das Original.</summary>
        private static void Copy(Note n)
        {
            var own = new Note { Id = Guid.NewGuid().ToString("N"), Color = n.Color, Text = L.T("NoteConflict") + "\n\n" + n.Text };
            Settle(own, n);
            File_.Notes.Add(own);
        }

        /// <summary>Fenster an den abgeglichenen Stand anpassen.</summary>
        private static void Refresh()
        {
            foreach (NoteForm f in Open.ToList()) if (!File_.Notes.Contains(f.Note)) f.Close(); else f.Reload();
            foreach (Note n in File_.Notes.Where(n => n.Width == 0 && n.X == 0 && n.Y == 0)) Settle(n, null);
            if (File_.Visible) foreach (Note n in File_.Notes.Where(n => Open.All(f => f.Note != n)).ToList()) Show(n, quiet: true);
        }
    }

    /// <summary>Mit der App Notizen auf dem eigenen Nextcloud verbinden.</summary>
    internal sealed class NoteCloudForm : Form
    {
        private readonly TextBox _address = new TextBox { Width = 360 }, _user = new TextBox { Width = 360 }, _password = new TextBox { Width = 360, UseSystemPasswordChar = true };
        private readonly Label _state = new Label { AutoSize = true, MaximumSize = new Size(360, 0), MinimumSize = new Size(0, 32), Margin = new Padding(3, 6, 3, 4) };
        private string _trusted;
        private bool _busy, _done;

        public static bool Connect(IWin32Window owner) { using (var f = new NoteCloudForm()) return f.ShowDialog(owner) == DialogResult.OK; }

        private NoteCloudForm()
        {
            Dialogs.Setup(this, L.T("NoteCloudTitle"));
            StartPosition = FormStartPosition.CenterParent;
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = L.T("NoteCloudHint"), AutoSize = true, MaximumSize = new Size(360, 0), Margin = new Padding(3, 0, 3, 6) });
            t.Controls.Add(Dialogs.Caption(L.T("DavServer"))); t.Controls.Add(_address);
            t.Controls.Add(Dialogs.Caption(L.T("DavUser"))); t.Controls.Add(_user);
            t.Controls.Add(Dialogs.Caption(L.T("DavPassword"))); t.Controls.Add(_password);
            t.Controls.Add(_state);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            // Ist dasselbe Nextcloud schon für Kalender oder Aufgaben verbunden, sind die Angaben bekannt.
            LocalState s = LocalState.Current;
            TaskList list = s.TaskLists.Find(l => l.Address?.Contains("/remote.php/") == true);
            _address.Text = "https://";
            if (NoteStore.Connected) { _address.Text = s.NoteServer; _user.Text = s.NoteUser; _trusted = s.NoteTrusted; }
            else if (list != null) { _address.Text = NoteServer.Root(list.Address); _user.Text = list.User; _password.Text = Protector.Open(list.Secret) ?? ""; _trusted = list.Trusted; }
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            Shown += (a, e) => { _address.Focus(); _address.SelectionStart = _address.TextLength; };
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK || _done) return;
            e.Cancel = true;
            if (!_busy) Test();
        }

        private async void Test()
        {
            _busy = true; _state.Text = L.T("DavSearching");
            try
            {
                string root = NoteServer.Root(_address.Text), user = _user.Text.Trim(), password = _password.Text;
                using (var server = new NoteServer(root, user, password, _trusted)) await server.List();
                if (IsDisposed || !Visible) return;
                NoteStore.Connect(root, user, password, _trusted);
                _done = true; DialogResult = DialogResult.OK; Close();
                return;
            }
            catch (DavException ex)
            {
                if (IsDisposed || !Visible) return;
                _state.Text = ex.Message;
                if (ex.Login) { _password.Focus(); _password.SelectAll(); }
                if (ex.Certificate != null && MessageForm.Ask(this, Text, L.T("DavTrustQuestion", DavForm.Fingerprint(ex.Certificate)))) { _trusted = ex.Certificate; Test(); return; }
            }
            _busy = false;
        }
    }
}
