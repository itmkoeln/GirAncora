using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Serialization;
using Microsoft.Win32;

namespace GirAncora
{
    /// <summary>
    /// Kennwort eines Profils. Verschlossen wird mit dem öffentlichen Schlüssel, das geht also auch nach einem Absturz ohne Kennwort.
    /// Den privaten öffnet nur das Kennwort oder Windows Hello; beides steht nirgends, ein vergessenes Kennwort ist nicht zu ersetzen.
    /// </summary>
    public class ProfileSecret
    {
        private const int Work = 600000; // PBKDF2 mit SHA-256, Empfehlung der OWASP

        [XmlAttribute] public int Rounds { get; set; }
        public byte[] Salt { get; set; }
        public byte[] Public { get; set; }
        /// <summary>Privater Schlüssel, mit dem Kennwort verschlüsselt.</summary>
        public byte[] Key { get; set; }
        /// <summary>Zufallsschlüssel, den nur Windows Hello wieder öffnet, und der private Schlüssel damit verschlüsselt.</summary>
        public byte[] HelloSeal { get; set; }
        public byte[] HelloKey { get; set; }

        internal static ProfileSecret Create(string password)
        {
            using (ECDiffieHellman pair = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256))
            {
                var s = new ProfileSecret { Public = pair.ExportSubjectPublicKeyInfo() };
                byte[] secret = pair.ExportPkcs8PrivateKey();
                try { s.Protect(secret, password); } finally { CryptographicOperations.ZeroMemory(secret); }
                return s;
            }
        }

        private void Protect(byte[] secret, string password)
        {
            Rounds = Work; Salt = RandomNumberGenerator.GetBytes(32);
            Key = Wrap(Derive(password), secret);
        }

        private byte[] Derive(string password) { return Rfc2898DeriveBytes.Pbkdf2(password.Normalize(NormalizationForm.FormKC), Salt, Math.Max(100000, Rounds), HashAlgorithmName.SHA256, 32); }

        /// <summary>Privater Schlüssel; null bei falschem Kennwort.</summary>
        internal byte[] Open(string password) { return Unwrap(Derive(password), Key); }

        internal bool Change(string old, string fresh)
        {
            byte[] secret = Open(old);
            if (secret == null) return false;
            try { Protect(secret, fresh); } finally { CryptographicOperations.ZeroMemory(secret); }
            return true;
        }

        internal void UseHello(byte[] secret, Func<byte[], byte[]> seal)
        {
            byte[] key = RandomNumberGenerator.GetBytes(32);
            HelloSeal = seal(key);
            HelloKey = Wrap(key, secret);
        }
        internal byte[] OpenHello(Func<byte[], byte[]> open) { byte[] key = HelloSeal == null ? null : open(HelloSeal); return key == null || key.Length != 32 ? null : Unwrap(key, HelloKey); }

        private static byte[] Wrap(byte[] key, byte[] data)
        {
            byte[] nonce = RandomNumberGenerator.GetBytes(12), tag = new byte[16], cipher = new byte[data.Length];
            using (var aes = new AesGcm(key, 16)) aes.Encrypt(nonce, data, cipher, tag);
            CryptographicOperations.ZeroMemory(key);
            return nonce.Concat(tag).Concat(cipher).ToArray();
        }

        private static byte[] Unwrap(byte[] key, byte[] all)
        {
            if (all == null || all.Length < 29) return null;
            var data = new byte[all.Length - 28];
            try { using (var aes = new AesGcm(key, 16)) aes.Decrypt(all.AsSpan(0, 12), all.AsSpan(28), all.AsSpan(12, 16), data); return data; }
            catch (CryptographicException) { return null; }
            finally { CryptographicOperations.ZeroMemory(key); }
        }
    }

    /// <summary>
    /// Verschlossenes Profil: ein Zip, in Blöcken mit AES-256-GCM verschlüsselt. Solange das Profil offen ist, liegen seine Dateien gewöhnlich im Ordner;
    /// beim Wechseln, Sperren und Beenden wandern sie in den Behälter.
    /// </summary>
    internal static class Vault
    {
        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("GIRPROF1");
        private const int Block = 1 << 20;
        private const string Complete = "Vollstaendig";
        public static string FileOf(string id) { return Path.Combine(Profiles.Base, "Profiles", id + ".dock"); }
        /// <summary>Nur ein vollständiger Ordner darf den Behälter ersetzen. Ohne Marke ist es ein Rest, etwa ein Fehlerprotokoll, das nach dem Verschließen noch geschrieben wurde.</summary>
        public static bool IsOpen(string id) { return File.Exists(Path.Combine(Profiles.FolderOf(id), Complete)); }
        private static FileStream _held;
        private static string _heldFor;

        /// <summary>Ein offenes Profil gehört genau einer laufenden Instanz, auch über mehrere Windows-Sitzungen hinweg.</summary>
        public static bool Hold(string id)
        {
            if (_heldFor == id) return true;
            try { FileStream mine = new FileStream(Profiles.FolderOf(id) + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose); _held?.Dispose(); _held = mine; _heldFor = id; return true; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return false; }
        }
        public static void Release() { _held?.Dispose(); _held = null; _heldFor = null; }

        public static void Mark(string id) { File.WriteAllText(Path.Combine(Profiles.FolderOf(id), Complete), "1"); }

        private static byte[] Agree(ECDiffieHellman mine, byte[] other, byte[] salt, string id)
        {
            using (ECDiffieHellman pub = ECDiffieHellman.Create())
            {
                pub.ImportSubjectPublicKeyInfo(other, out _);
                using (ECDiffieHellmanPublicKey key = pub.PublicKey) return HKDF.DeriveKey(HashAlgorithmName.SHA256, mine.DeriveKeyFromHash(key, HashAlgorithmName.SHA256), 32, salt, Encoding.UTF8.GetBytes("GirAncora Profil " + id));
            }
        }

        private static byte[] Nonce(long n) { var b = new byte[12]; BitConverter.TryWriteBytes(b.AsSpan(4), n); return b; }

        internal static void Encrypt(Stream from, Stream to, byte[] publicKey, string id)
        {
            using (ECDiffieHellman once = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256))
            {
                byte[] mine = once.ExportSubjectPublicKeyInfo(), key = Agree(once, publicKey, mine, id);
                to.Write(Magic); to.Write(BitConverter.GetBytes(mine.Length)); to.Write(mine);
                byte[] now = new byte[Block], next = new byte[Block], cipher = new byte[Block], tag = new byte[16];
                using (var aes = new AesGcm(key, 16))
                {
                    int have = from.ReadAtLeast(now, Block, false);
                    for (long n = 0; ; n++)
                    {
                        int after = have < Block ? 0 : from.ReadAtLeast(next, Block, false);
                        bool last = after == 0;
                        aes.Encrypt(Nonce(n), now.AsSpan(0, have), cipher.AsSpan(0, have), tag, new[] { last ? (byte)1 : (byte)0 }); // ein abgeschnittener Behälter fällt so auf
                        to.Write(BitConverter.GetBytes(have)); to.Write(tag); to.Write(cipher, 0, have);
                        if (last) break;
                        (now, next) = (next, now); have = after;
                    }
                }
                CryptographicOperations.ZeroMemory(key);
            }
        }

        internal static void Decrypt(Stream from, Stream to, byte[] privateKey, string id)
        {
            byte[] Take(int count) { var b = new byte[count]; from.ReadExactly(b); return b; }
            if (!Take(8).AsSpan().SequenceEqual(Magic)) throw new InvalidDataException();
            int size = BitConverter.ToInt32(Take(4));
            if (size < 32 || size > 500) throw new InvalidDataException();
            byte[] other = Take(size), key;
            using (ECDiffieHellman mine = ECDiffieHellman.Create()) { mine.ImportPkcs8PrivateKey(privateKey, out _); key = Agree(mine, other, other, id); }
            using (var aes = new AesGcm(key, 16))
            {
                int have = BitConverter.ToInt32(Take(4));
                for (long n = 0; ; n++)
                {
                    if (have < 0 || have > Block) throw new InvalidDataException();
                    byte[] tag = Take(16), cipher = Take(have), plain = new byte[have], length = new byte[4];
                    bool last = from.ReadAtLeast(length, 4, false) == 0;
                    aes.Decrypt(Nonce(n), cipher, tag, plain, new[] { last ? (byte)1 : (byte)0 });
                    to.Write(plain);
                    if (last) break;
                    have = BitConverter.ToInt32(length);
                }
            }
            CryptographicOperations.ZeroMemory(key);
        }

        /// <summary>Ordner in den Behälter und danach löschen. Erst wenn der Behälter sicher auf der Platte liegt, geht der Ordner weg.</summary>
        public static void Seal(Profile p)
        {
            string folder = Profiles.FolderOf(p.Id), box = FileOf(p.Id);
            if (p.Secret == null || !Directory.Exists(folder)) return;
            if (!IsOpen(p.Id)) { if (File.Exists(box)) Remove(folder); return; }
            if (!Profiles.KeyIsSafe(p) && !(Profiles.Save() && Profiles.KeyIsSafe(p))) throw new IOException("Schlüssel nicht gespeichert"); // dann lieber offen als verloren
            string temp = box + ".tmp";
            try
            {
                using (FileStream to = File.Create(temp)) { Pack(p, to); to.Flush(true); }
                if (File.Exists(box)) File.Replace(temp, box, box + ".alt", true); else File.Move(temp, box);
            }
            finally { try { File.Delete(temp); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } }
            Remove(folder);
            ProfileBackup.AfterSeal(p);
        }

        /// <summary>Der ganze Ordner als verschlüsseltes Zip.</summary>
        internal static void Pack(Profile p, Stream to)
        {
            string folder = Profiles.FolderOf(p.Id), zip = FileOf(p.Id) + ".zip.tmp";
            try
            {
                using (FileStream z = File.Create(zip)) using (var archive = new ZipArchive(z, ZipArchiveMode.Create))
                    foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
                    {
                        if (file.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) continue;
                        ZipArchiveEntry entry = archive.CreateEntry(Path.GetRelativePath(folder, file).Replace('\\', '/'), CompressionLevel.Fastest);
                        entry.LastWriteTime = File.GetLastWriteTime(file);
                        using (var from = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (Stream into = entry.Open()) from.CopyTo(into);
                    }
                using (FileStream z = File.OpenRead(zip)) Encrypt(z, to, p.Secret.Public, p.Id);
            }
            finally { try { File.Delete(zip); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } }
        }

        /// <summary>Erst umbenennen, dann löschen: Bricht das Löschen ab, hält beim nächsten Start niemand den halben Ordner für den ganzen Stand.</summary>
        private static void Remove(string folder)
        {
            string gone = folder + ".weg";
            for (int attempt = 0; ; attempt++)
                try { if (Directory.Exists(gone)) Directory.Delete(gone, true); Directory.Move(folder, gone); break; }
                catch (Exception ex) when (attempt < 5 && (ex is IOException || ex is UnauthorizedAccessException)) { Thread.Sleep(200); } // Virenscanner
            try { Directory.Delete(gone, true); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } // räumt der nächste Start auf
        }

        public static void Open(Profile p, byte[] privateKey)
        {
            string folder = Profiles.FolderOf(p.Id), fresh = folder + ".neu", zip = FileOf(p.Id) + ".zip.tmp";
            if (!Hold(p.Id)) throw new IOException(L.T("ProfileElsewhere"));
            if (IsOpen(p.Id)) return; // Verschließen war zuletzt nicht möglich: Der Ordner ist der neueste Stand
            try
            {
                using (FileStream from = File.OpenRead(FileOf(p.Id))) using (FileStream to = File.Create(zip)) Decrypt(from, to, privateKey, p.Id);
                if (Directory.Exists(fresh)) Directory.Delete(fresh, true);
                ZipFile.ExtractToDirectory(zip, fresh);
                if (Directory.Exists(folder)) Remove(folder);
                Directory.Move(fresh, folder);
            }
            finally { try { File.Delete(zip); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } }
        }

        /// <summary>Beim Start: Reste wegräumen und verschließen, was ein Absturz oder das Herunterfahren offen ließ.</summary>
        public static void CleanUp(Profile keepOpen)
        {
            string all = Path.Combine(Profiles.Base, "Profiles");
            if (!Directory.Exists(all)) return;
            foreach (string f in Directory.GetDirectories(all, "*.weg").Concat(Directory.GetDirectories(all, "*.neu"))) try { Directory.Delete(f, true); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
            foreach (string f in Directory.GetFiles(all, "*.tmp")) try { File.Delete(f); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
            foreach (Profile p in Profiles.List.Items.Where(p => p.Secret != null && p != keepOpen && Directory.Exists(Profiles.FolderOf(p.Id))))
                if (keepOpen == null) { if (Hold(p.Id)) { TrySeal(p); Release(); } }
                else if (!File.Exists(Profiles.FolderOf(p.Id) + ".lock")) TrySeal(p);
        }

        public static bool TrySeal(Profile p)
        {
            try { Seal(p); return true; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is CryptographicException) { Debug(ex); return false; }
        }

        /// <summary>Nicht ErrorLog: Das läge im Ordner des Profils.</summary>
        internal static void Debug(Exception ex) { try { File.AppendAllText(Path.Combine(Profiles.Base, "Profile.log"), DateTime.Now.ToString("s") + " " + ex + "\r\n"); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { } }
    }

    /// <summary>
    /// Windows Hello als Schlüssel: Der von Windows Hello angelegte Schlüssel des Benutzers öffnet nur nach Gesicht, Finger oder PIN.
    /// Fehlt etwas davon, bleibt es beim Kennwort.
    /// </summary>
    internal static class HelloKey
    {
        private const string Provider = "Microsoft Passport Key Storage Provider";

        private static IntPtr OpenKey(out IntPtr provider)
        {
            provider = IntPtr.Zero;
            string sid; using (WindowsIdentity me = WindowsIdentity.GetCurrent()) sid = me.User.Value;
            Check(NgcGetDefaultDecryptionKeyName(sid, 0, 0, out string name));
            if (string.IsNullOrEmpty(name)) throw new CryptographicException("Hello");
            Check(NCryptOpenStorageProvider(out provider, Provider, 0));
            Check(NCryptOpenKey(provider, out IntPtr key, name, 0, 0x40));
            return key;
        }
        private static void Check(int result) { if (result != 0) throw new CryptographicException(result); }

        public static bool Available
        {
            get
            {
                IntPtr provider = IntPtr.Zero, key = IntPtr.Zero;
                try { key = OpenKey(out provider); return key != IntPtr.Zero; }
                catch (Exception ex) when (ex is CryptographicException || ex is DllNotFoundException || ex is EntryPointNotFoundException) { return false; }
                finally { Free(key); Free(provider); }
            }
        }

        public static byte[] Seal(byte[] data)
        {
            IntPtr provider = IntPtr.Zero, key = IntPtr.Zero;
            try
            {
                key = OpenKey(out provider);
                Check(NCryptEncrypt(key, data, data.Length, IntPtr.Zero, null, 0, out int size, 2));
                var sealed1 = new byte[size];
                Check(NCryptEncrypt(key, data, data.Length, IntPtr.Zero, sealed1, size, out size, 2));
                return sealed1.AsSpan(0, size).ToArray();
            }
            finally { Free(key); Free(provider); }
        }

        /// <summary>Fragt nach Gesicht, Finger oder PIN; null, wenn abgebrochen oder nicht möglich. Außerhalb des UI-Threads aufrufen.</summary>
        public static byte[] Open(byte[] data, IntPtr window)
        {
            IntPtr provider = IntPtr.Zero, key = IntPtr.Zero;
            try
            {
                key = OpenKey(out provider);
                byte[] owner = IntPtr.Size == 8 ? BitConverter.GetBytes(window.ToInt64()) : BitConverter.GetBytes(window.ToInt32());
                NCryptSetProperty(key, "HWND Handle", owner, owner.Length, 0);
                Check(NCryptSetProperty(key, "PinCacheIsGestureRequired", BitConverter.GetBytes(1), 4, 0)); // sonst genügte eine frühere Bestätigung
                var plain = new byte[data.Length * 2];
                Check(NCryptDecrypt(key, data, data.Length, IntPtr.Zero, plain, plain.Length, out int size, 2));
                return plain.AsSpan(0, size).ToArray();
            }
            catch (Exception ex) when (ex is CryptographicException || ex is DllNotFoundException || ex is EntryPointNotFoundException) { return null; }
            finally { Free(key); Free(provider); }
        }

        private static void Free(IntPtr handle) { if (handle != IntPtr.Zero) NCryptFreeObject(handle); }

        [DllImport("cryptngc.dll", CharSet = CharSet.Unicode)] private static extern int NgcGetDefaultDecryptionKeyName(string sid, int a, int b, [MarshalAs(UnmanagedType.LPWStr)] out string name);
        [DllImport("ncrypt.dll", CharSet = CharSet.Unicode)] private static extern int NCryptOpenStorageProvider(out IntPtr provider, string name, int flags);
        [DllImport("ncrypt.dll", CharSet = CharSet.Unicode)] private static extern int NCryptOpenKey(IntPtr provider, out IntPtr key, string name, int spec, int flags);
        [DllImport("ncrypt.dll", CharSet = CharSet.Unicode)] private static extern int NCryptSetProperty(IntPtr handle, string name, byte[] value, int size, int flags);
        [DllImport("ncrypt.dll")] private static extern int NCryptEncrypt(IntPtr key, byte[] input, int size, IntPtr padding, byte[] output, int room, out int used, int flags);
        [DllImport("ncrypt.dll")] private static extern int NCryptDecrypt(IntPtr key, byte[] input, int size, IntPtr padding, byte[] output, int room, out int used, int flags);
        [DllImport("ncrypt.dll")] private static extern int NCryptFreeObject(IntPtr handle);
    }

    /// <summary>GirAncora mit verschlossenem Profil: nur ein Symbol im Infobereich und das Fenster zum Entsperren.</summary>
    internal sealed class LockedApp : ApplicationContext
    {
        private readonly NotifyIcon _tray;
        private readonly SynchronizationContext _ui;
        private readonly RegisteredWaitHandle _show, _quit;
        private readonly System.Windows.Forms.Timer _tick = new System.Windows.Forms.Timer { Interval = 1000 };
        private readonly DateTime _start = DateTime.UtcNow;
        private readonly ProfileWatch _watch;
        private UnlockForm _form;
        private bool _asked, _away;

        /// <summary>wait: erst fragen, wenn wieder jemand am PC ist.</summary>
        public LockedApp(EventWaitHandle show, EventWaitHandle quit, bool wait)
        {
            if (!(SynchronizationContext.Current is WindowsFormsSynchronizationContext)) SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            _ui = SynchronizationContext.Current;
            L.Apply(Profiles.List.Language ?? "");
            ThemedControls.Current = Palette.Read(new Settings());
            Helpers.Ui = _ui;
            Updater.Exit = () => _ui.Post(_ => ExitThread(), null);
            var menu = new ContextMenuStrip();
            ThemedControls.Style(menu);
            menu.Items.Add(L.T("ProfileUnlock"), null, (s, e) => Ask());
            foreach (Profile p in Profiles.List.Items.Where(p => p != Profiles.Current)) menu.Items.Add(L.T("ProfileGoTo", p.Title).Replace("&", "&&"), null, (s, e) => Profiles.Leave(p));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(L.T("Exit"), null, (s, e) => ExitThread());
            string text = "GirAncora: " + L.T("ProfileLocked", Profiles.Current.Title);
            _tray = new NotifyIcon { Icon = TrayApp.AppIcon, Visible = true, ContextMenuStrip = menu, Text = text.Length < 64 ? text : "GirAncora" };
            _tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) Ask(); };
            _show = ThreadPool.RegisterWaitForSingleObject(show, (s, t) => _ui.Post(_ => Ask(), null), null, Timeout.Infinite, false);
            _quit = ThreadPool.RegisterWaitForSingleObject(quit, (s, t) => _ui.Post(_ => ExitThread(), null), null, Timeout.Infinite, true);
            SystemEvents.SessionSwitch += Session;
            if (Profiles.Offered) _watch = new ProfileWatch(_ui, to => { if (_form != null && _form.Busy) return false; return Profiles.Leave(to); });
            _tick.Tick += (s, e) => Tick();
            _tick.Start();
            if (!wait) _ui.Post(_ => Ask(), null);
        }

        private void Session(object sender, SessionSwitchEventArgs e) { _away = e.Reason == SessionSwitchReason.SessionLock || _away && e.Reason != SessionSwitchReason.SessionUnlock; }

        private void Tick()
        {
            DateTime now = DateTime.UtcNow;
            foreach (Alarm a in Profiles.List.Timers.Where(a => a.Due <= now).ToList())
            {
                Profiles.List.Timers.Remove(a);
                Profiles.Save();
                if (now - a.Due > TimeSpan.FromHours(12)) continue;
                Native.PlaySoundFile(@"Media\Windows Notify Calendar.wav");
                _tray.ShowBalloonTip(15000, L.T("HelperTimer"), a.Text.Length > 0 ? a.Text : a.Due.ToLocalTime().ToString("t"), ToolTipIcon.Info);
            }
            if (_asked || _away || now - _start < TimeSpan.FromSeconds(3) || Native.IdleSeconds() > 2) return;
            IntPtr front = Native.GetForegroundWindow();
            if (front == IntPtr.Zero || AppWindows.IsFullscreen(front, Screen.FromHandle(front).Bounds)) return; // nicht über einen Film
            Ask();
        }

        private void Ask()
        {
            _asked = true;
            if (_form == null) { _form = new UnlockForm(); _form.FormClosed += (s, e) => _form = null; _form.Show(); }
            _form.Activate();
        }

        protected override void ExitThreadCore()
        {
            SystemEvents.SessionSwitch -= Session;
            _show.Unregister(null); _quit.Unregister(null);
            _watch?.Dispose(); _tick.Dispose();
            _tray.Visible = false; _tray.Dispose();
            base.ExitThreadCore();
        }
    }

    internal sealed class UnlockForm : MiniForm
    {
        private readonly TextBox _password = new TextBox { Width = 300, UseSystemPasswordChar = true, MaxLength = 200, AccessibleName = L.T("ProfilePassword") };
        private readonly Label _note = new Label { AutoSize = true, MaximumSize = new Size(300, 0), Margin = new Padding(3, 4, 3, 4), Text = " " };
        private readonly Button _open, _hello;
        private bool _working;
        private static int _wrong;
        private static DateTime _notBefore;

        public bool Busy => _working || _password.TextLength > 0;

        public UnlockForm() : base(L.T("ProfileLocked", Profiles.Current.Title))
        {
            ShowInTaskbar = true;
            T.Controls.Add(new Label { Text = L.T("ProfilePassword"), AutoSize = true, Margin = new Padding(3, 0, 3, 2) });
            T.Controls.Add(_password);
            T.Controls.Add(_note);
            _open = Btn(L.T("ProfileUnlock"), () => Try(() => Profiles.Current.Secret.Open(_password.Text), true));
            _hello = Btn("Windows Hello", Hello);
            _hello.Visible = Profiles.Current.Secret.HelloSeal != null;
            T.Controls.Add(Row(_open, _hello));
            foreach (Profile p in Profiles.List.Items.Where(p => p != Profiles.Current).Take(5)) { Button b = Btn(L.T("ProfileGoTo", p.Title).Replace("&", "&&"), () => Profiles.Leave(p)); b.MinimumSize = new Size(300, 30); T.Controls.Add(b); }
            Finish();
            AcceptButton = _open;
            ActiveControl = _password;
            if (_hello.Visible) Shown += (s, e) => Hello();
        }

        private void Hello() { IntPtr window = Handle; Try(() => Profiles.Current.Secret.OpenHello(data => HelloKey.Open(data, window)), false); }

        private void Try(Func<byte[]> key, bool typed)
        {
            if (_working || typed && _password.TextLength == 0) return;
            if (typed && DateTime.UtcNow < _notBefore) { _note.Text = L.T("ProfileWait", (int)Math.Ceiling((_notBefore - DateTime.UtcNow).TotalSeconds)); return; }
            _working = true; _open.Enabled = _hello.Enabled = false; _note.Text = L.T("ProfileOpening"); UseWaitCursor = true;
            Profile p = Profiles.Current;
            Task.Run(() =>
            {
                byte[] secret = key();
                if (secret == null) return false;
                try { Vault.Open(p, secret); return true; } finally { CryptographicOperations.ZeroMemory(secret); }
            }).ContinueWith(done => Helpers.Ui.Post(_ =>
            {
                if (IsDisposed) return;
                _working = false; _open.Enabled = _hello.Enabled = true; UseWaitCursor = false;
                if (done.Status == TaskStatus.RanToCompletion && done.Result) { _wrong = 0; Profiles.Opened(); return; }
                if (done.Exception != null) { _note.Text = L.T("ProfileBroken") + " " + done.Exception.InnerException.Message; return; }
                if (typed && ++_wrong >= 5) _notBefore = DateTime.UtcNow.AddSeconds(Math.Min(300, 15 * (1 << Math.Min(5, _wrong - 5))));
                _note.Text = typed ? L.T("ProfileWrong") : " ";
                _password.Focus(); _password.SelectAll();
            }, null));
        }
    }

    /// <summary>Kennwort festlegen, ändern oder bestätigen.</summary>
    internal sealed class ProfilePasswordForm : Form
    {
        private readonly TextBox _old = Box(), _new = Box(), _again = Box();
        private static TextBox Box() { return new TextBox { Width = 300, UseSystemPasswordChar = true, MaxLength = 200 }; }
        public string Old => _old.Text;
        public string New => _new.Text;

        public ProfilePasswordForm(bool askOld, bool askNew)
        {
            Dialogs.Setup(this, L.T("ProfilePassword"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            CheckBox sure = null;
            void Put(string text, TextBox box) { t.Controls.Add(new Label { Text = text, AutoSize = true, Margin = new Padding(3, 6, 3, 2) }); box.AccessibleName = text; t.Controls.Add(box); }
            if (askOld) Put(askNew ? L.T("ProfPassOld") : L.T("ProfilePassword"), _old);
            if (askNew)
            {
                Put(L.T("ProfPassNew"), _new); Put(L.T("ProfPassAgain"), _again);
                t.Controls.Add(new Label { Text = L.T("ProfPassWarning"), AutoSize = true, MaximumSize = new Size(330, 0), Margin = new Padding(3, 10, 3, 4) });
                if (!askOld) t.Controls.Add(sure = new Toggle { Text = L.T("ProfPassSure"), AutoSize = true });
            }
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            FormClosing += (s, e) =>
            {
                if (DialogResult != DialogResult.OK) return;
                string wrong = !askNew ? null : _new.TextLength < 8 ? L.T("ProfPassShort") : _new.Text != _again.Text ? L.T("ProfPassDiffers") : sure != null && !sure.Checked ? L.T("ProfPassSureFirst") : null;
                if (wrong != null) { Dialogs.Error(this, wrong); e.Cancel = true; }
            };
        }
    }
}
