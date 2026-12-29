using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GirAncora
{
    /// <summary>
    /// Lädt eine neue Version nach ausdrücklichem Klick, prüft sie gegen die Prüfsummen des Releases und tauscht sie aus:
    /// nach einer Installation mit dem Installer, sonst durch Ersetzen der EXE.
    /// </summary>
    internal static class Updater
    {
        private const string Uninstall = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\{8B2C6E0D-6B0F-4B0B-9C57-6E1B7C2F5A41}_is1";
        /// <summary>Wird gestartet, sobald diese Instanz ganz beendet ist.</summary>
        public static ProcessStartInfo AfterExit { get; private set; }
        /// <summary>Von TrayApp gesetzt.</summary>
        public static Action Exit = () => { };

        private static string Exe => Environment.ProcessPath ?? "";

        /// <summary>Hängt an der Uninstall-Angabe des Installers und nicht am Ordnernamen. null = portabel, true = für alle Benutzer.</summary>
        private static bool? InstalledForAll()
        {
            foreach (RegistryKey root in new[] { Registry.CurrentUser, Registry.LocalMachine })
                using (RegistryKey k = root.OpenSubKey(Uninstall))
                    if (k?.GetValue("InstallLocation") is string folder && folder.Length > 0 && string.Equals(folder.TrimEnd('\\'), Path.GetDirectoryName(Exe), StringComparison.OrdinalIgnoreCase)) return root == Registry.LocalMachine;
            return null;
        }

        /// <summary>null = hier nicht möglich, etwa weil der Ordner schreibgeschützt ist; dann bleibt die Download-Seite.</summary>
        public static string FileFor(Version v)
        {
            string arch = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "ARM64" : "x64";
            if (Path.GetFileName(Exe).IndexOf("GirAncora", StringComparison.OrdinalIgnoreCase) < 0) return null; // Entwicklung mit "dotnet run"
            if (InstalledForAll() != null) return "GirAncora-Setup-" + v + "-" + arch + ".exe";
            if (!CanWrite(Path.GetDirectoryName(Exe))) return null;
            bool small = arch == "x64" && new FileInfo(Exe).Length < 15 << 20; // die kleine Ausgabe braucht die .NET-Runtime und soll klein bleiben
            return "GirAncora-" + v + "-" + arch + (small ? "-klein" : "") + ".exe";
        }

        private static bool CanWrite(string folder)
        {
            try { using (File.Create(Path.Combine(folder, "GirAncora." + Guid.NewGuid().ToString("N") + ".tmp"), 1, FileOptions.DeleteOnClose)) return true; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return false; }
        }

        public static async Task<string> Download(Version v, string name, IProgress<int> progress, CancellationToken stop)
        {
            string source = "https://github.com/itmkoeln/GirAncora-Releases/releases/download/v" + v + "/"; // fest eingebaut statt aus der Antwort von GitHub
            string folder = Path.Combine(Path.GetTempPath(), "GirAncora-Update");
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
            using (var http = new HttpClient { Timeout = TimeSpan.FromMinutes(20) })
            {
                http.DefaultRequestHeaders.UserAgent.ParseAdd("GirAncora/" + Updates.Installed);
                string sums = await http.GetStringAsync(source + "SHA256SUMS.txt", stop);
                string wanted = sums.Split('\n').Select(l => l.Trim().Split(new[] { ' ', '*' }, StringSplitOptions.RemoveEmptyEntries)).Where(p => p.Length == 2 && p[1] == name && p[0].Length == 64).Select(p => p[0]).FirstOrDefault();
                if (wanted == null) throw new InvalidDataException(L.T("UpdateNoFile", name));
                try
                {
                    using (HttpResponseMessage answer = await http.GetAsync(source + name, HttpCompletionOption.ResponseHeadersRead, stop))
                    {
                        answer.EnsureSuccessStatusCode();
                        long total = answer.Content.Headers.ContentLength ?? 0, done = 0;
                        if (total > 400L << 20) throw new InvalidDataException(L.T("UpdateBroken"));
                        using (var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                        {
                            using (Stream from = await answer.Content.ReadAsStreamAsync(stop))
                            using (FileStream to = File.Create(file))
                            {
                                var buffer = new byte[81920];
                                int n;
                                while ((n = await from.ReadAsync(buffer, 0, buffer.Length, stop)) > 0)
                                {
                                    hash.AppendData(buffer, 0, n);
                                    await to.WriteAsync(buffer, 0, n, stop);
                                    done += n;
                                    if (total > 0) progress.Report((int)(done * 100 / total));
                                }
                            }
                            if (!string.Equals(Convert.ToHexString(hash.GetHashAndReset()), wanted, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(L.T("UpdateBroken"));
                        }
                    }
                    string ready = Path.Combine(folder, name);
                    File.Move(file, ready, true);
                    return ready;
                }
                finally { try { File.Delete(file); } catch (IOException) { } }
            }
        }

        /// <summary>Bereitet den Austausch vor und beendet diese Instanz.</summary>
        public static void Install(Version v, string file)
        {
            bool? all = InstalledForAll();
            if (all != null)
                AfterExit = new ProcessStartInfo(file, "/SILENT /SP- /SUPPRESSMSGBOXES /NORESTART " + (all.Value ? "/ALLUSERS" : "/CURRENTUSER") + " /UPDATE=1") { UseShellExecute = true };
            else
            {
                // Steht die Version im Dateinamen, wandert sie mit; sonst behält die Datei ihren Namen.
                string now = Exe, next = Path.Combine(Path.GetDirectoryName(now), Path.GetFileName(now).Replace(Updates.Installed.ToString(), v.ToString()));
                string old = now + ".alt";
                if (File.Exists(old)) File.Delete(old);
                File.Move(now, old); // eine laufende EXE lässt sich umbenennen, aber nicht überschreiben
                try { File.Copy(file, next, true); }
                catch { File.Move(old, now); throw; }
                try { File.Delete(file); } catch (IOException) { }
                if (Autostart.Enabled) Autostart.Set(next);
                LocalState.Current.OldExe = old;
                LocalState.Current.Save();
                AfterExit = new ProcessStartInfo(next) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(next) };
            }
            Exit();
        }

        /// <summary>Beenden und mit diesen Angaben neu starten.</summary>
        public static void Restart(string arguments) { AfterExit = new ProcessStartInfo(Exe, arguments) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(Exe) }; Exit(); }

        /// <summary>Nach einem Update: die vorige EXE wegräumen.</summary>
        public static void CleanUp()
        {
            string old = LocalState.Current.OldExe;
            if (string.IsNullOrEmpty(old)) return;
            try
            {
                if (old.EndsWith(".exe.alt", StringComparison.OrdinalIgnoreCase)) File.Delete(old);
                LocalState.Current.OldExe = null;
                LocalState.Current.Save();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } // läuft noch: beim nächsten Start
        }
    }

    /// <summary>Was ist neu, und auf Klick laden und austauschen.</summary>
    internal sealed class UpdateForm : Form
    {
        private readonly ProgressBar _bar = new ProgressBar { Width = 460, Height = 14, Visible = false, Margin = new Padding(3, 8, 3, 3) };
        private readonly Label _state = new Label { AutoSize = true, MaximumSize = new Size(460, 0), Margin = new Padding(3, 6, 3, 3) };
        private readonly CancellationTokenSource _stop = new CancellationTokenSource();
        private readonly Button _now, _later;

        public UpdateForm(Version version)
        {
            Dialogs.Setup(this, L.T("UpdateTitle"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = L.T("UpdateAvailable", version), AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 13, FontStyle.Bold), Margin = new Padding(3, 4, 3, 2) });
            t.Controls.Add(new Label { Text = L.T("UpdateInstalled", Updates.Installed), AutoSize = true, Tag = "hinweis", Margin = new Padding(3, 0, 3, 8) });
            var news = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Size = new Size(460, 190), Text = Updates.News };
            t.Controls.Add(news);
            string name = Updater.FileFor(version);
            _state.Text = name == null ? L.T("UpdateManual") : L.T("UpdateHow");
            t.Controls.Add(_state); t.Controls.Add(_bar);
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 0) };
            Button Add(string text) { var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(120, 32) }; row.Controls.Add(b); return b; }
            _now = Add(L.T("UpdateNow")); _now.Visible = name != null;
            Button page = Add(L.T("UpdatePage"));
            _later = Add(L.T("UpdateLater"));
            t.Controls.Add(row);
            Controls.Add(t);
            CancelButton = _later;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            ActiveControl = name != null ? _now : page;
            page.Click += (s, e) => { Updates.OpenPage(); Close(); };
            _later.Click += (s, e) => Close();
            _now.Click += async (s, e) => await Run(version, name);
            FormClosing += (s, e) => _stop.Cancel();
            if (Updates.News.Length == 0) Load += async (s, e) => { try { await Updates.Fetch(); if (!IsDisposed) news.Text = Updates.News; } catch (Exception ex) when (Updates.IsNetworkError(ex)) { } };
        }

        private async Task Run(Version version, string name)
        {
            _now.Enabled = false; _bar.Visible = true; _state.Text = L.T("UpdateLoading");
            try
            {
                string file = await Updater.Download(version, name, new Progress<int>(p => { if (!IsDisposed) _bar.Value = Math.Max(0, Math.Min(100, p)); }), _stop.Token);
                if (_stop.IsCancellationRequested) return;
                _state.Text = L.T("UpdateInstalling");
                Updater.Install(version, file);
                Close();
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException || Updates.IsNetworkError(ex))
            {
                if (IsDisposed || _stop.IsCancellationRequested) return;
                _state.Text = L.T("UpdateFailed") + " " + ex.Message;
                _bar.Visible = false; _now.Enabled = true;
            }
        }
    }
}
