using System;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

// Windows-Bibliotheken nur aus dem Systemordner: Neben einer heruntergeladenen EXE könnte sonst eine untergeschobene liegen.
[assembly: System.Runtime.InteropServices.DefaultDllImportSearchPaths(System.Runtime.InteropServices.DllImportSearchPath.System32)]

namespace GirAncora
{
    internal static class Program
    {
        private const string MutexName = @"Local\GirAncora.Instanz";
        private const string ShowEventName = @"Local\GirAncora.Anzeigen";
        private const string QuitEventName = @"Local\GirAncora.Beenden";

        [STAThread]
        private static void Main(string[] args)
        {
            // "--licenses datei": Lizenzhinweise dieser EXE ausgeben (benutzt der Release-Bau)
            if (args.Length == 2 && args[0] == "--licenses")
            {
                System.IO.File.WriteAllText(args[1], Licenses.ReadAll());
                return;
            }

            // "--quit": laufende Instanz dieser Sitzung beenden (benutzt der Installer bei Update und Deinstallation)
            if (args.Length == 1 && args[0] == "--quit")
            {
                if (EventWaitHandle.TryOpenExisting(QuitEventName, out EventWaitHandle running))
                    using (running)
                    {
                        running.Set();
                        for (int i = 0; i < 50 && Mutex.TryOpenExisting(MutexName, out Mutex still); i++) { still.Dispose(); Thread.Sleep(100); }
                    }
                return;
            }

            // "--disks auftrag": derselbe Aufruf mit Administratorrechten fragt smartctl und endet wieder
            if (args.Length > 0 && args[0] == Disks.Order) { Environment.ExitCode = Disks.Run(args.Skip(1).ToArray()); return; }
            if (args.Length == 1 && args[0] == "--disks-uninstall") { Disks.Uninstall(); return; }

            StartClock.Mark("Main");
            string order = Door.FromArguments(args);
            using (var mutex = new Mutex(true, MutexName, out bool isFirst))
            using (var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
            using (var quitEvent = new EventWaitHandle(false, EventResetMode.AutoReset, QuitEventName))
            {
                if (!isFirst)
                {
                    // Läuft bereits in dieser Sitzung: die vorhandene Instanz soll das Dock zeigen.
                    if (order == null || !Door.Send(order)) showEvent.Set();
                    return;
                }

                StartClock.WarmUp();
                Profiles.Begin(args); // erst jetzt: Eine zweite Instanz darf ein offenes Profil nicht verschließen
                Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => { if (e.ExceptionObject is Exception ex) ErrorLog.Write(ex); if (!Profiles.Locked) SafeStart.Crashed(); };
                bool telling = false;
                Application.ThreadException += (s, e) =>
                {
                    ErrorLog.Write(e.Exception);
                    if (telling) return; // ein Fehler im Takt eines Zeitgebers soll nicht Fenster um Fenster öffnen
                    telling = true;
                    Dialogs.Error(null, L.T("UnexpectedError") + "\n" + e.Exception.Message + "\n\n" + L.T("ReportWhere"));
                    telling = false;
                };

                if (Profiles.Locked)
                {
                    using (var locked = new LockedApp(showEvent, quitEvent, args.Contains("--wait") || args.Contains("--tray"))) Application.Run(locked);
                    Profiles.End();
                    GC.KeepAlive(mutex);
                }
                else
                {
                    StartClock.Mark("Profil");
                    NetLog.Start();
                    Journal.Load();
                    Journal.Write("Start " + typeof(Program).Assembly.GetName().Version);
                    bool startHidden = args.Any(a => a.Equals("--tray", StringComparison.OrdinalIgnoreCase));
                    if (startHidden) StartClock.Gentle();
                    using (var app = new TrayApp(showEvent, quitEvent, startHidden, order))
                        Application.Run(app);
                    Profiles.End();
                    GC.KeepAlive(mutex);
                }
            }
            // Erst jetzt ist die Sperre für eine zweite Instanz frei.
            if (Updater.AfterExit != null)
                try { using (System.Diagnostics.Process.Start(Updater.AfterExit)) { } }
                catch (System.ComponentModel.Win32Exception ex)
                {
                    ErrorLog.Write(ex);
                    // Windows-Abfrage abgelehnt: dann eben mit der bisherigen Version weiter
                    try { if (Environment.ProcessPath is string me) using (System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(me, "--tray") { UseShellExecute = true })) { } }
                    catch (System.ComponentModel.Win32Exception) { }
                }
        }
    }
}
