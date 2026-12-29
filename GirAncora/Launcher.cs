using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace GirAncora
{
    /// <summary>Startet Einträge außerhalb des UI-Threads, damit langsame Netzlaufwerke das Dock nicht blockieren.</summary>
    internal static class Launcher
    {
        public static void Start(DockItem item, bool asAdmin, Action<string> onError, int monitor = 0)
        {
            Native.AllowSetForegroundWindow(-1);
            var thread = new Thread(() => { try { Run(item, asAdmin, onError, monitor); } catch (Exception ex) { ErrorLog.Write(ex); onError(L.T("StartFailed", item.Name) + "\n\n" + ex.Message); } }) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }

        /// <summary>Startet im aufrufenden Thread (STA).</summary>
        public static void Run(DockItem item, bool asAdmin, Action<string> onError, int monitor = 0)
        {
            Journal.Write("Starten " + item.Kind + " " + Path.GetExtension(item.ExpandedTarget.Split('?')[0]).ToLowerInvariant());
            string target = item.ExpandedTarget;
            if (!asAdmin && Browsers.Open(item)) return;
            if (target.Length == 0) { onError(L.T("NoTarget", item.Name)); return; }
            string args = Environment.ExpandEnvironmentVariables(item.Arguments ?? "");
            string dir = Environment.ExpandEnvironmentVariables(item.WorkingDirectory ?? "");
            bool admin = asAdmin || item.RunAsAdmin;
            var before = item.Place == null && monitor == 0 ? null : new System.Collections.Generic.HashSet<IntPtr>(System.Linq.Enumerable.Select(AppWindows.All(), w => w.Handle));
            try
            {
                var info = new ProcessStartInfo(target, args) { UseShellExecute = true };
                if (dir.Length > 0) info.WorkingDirectory = dir;
                else if (Path.IsPathRooted(target) && File.Exists(target)) info.WorkingDirectory = Path.GetDirectoryName(target);
                if (admin) info.Verb = "runas"; else if (item.AsUser) info.Verb = "runasuser";
                using (Process.Start(info)) { }
                if (before != null) WindowPlacer.PlaceNew(item, before, monitor);
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { /* UAC-Abfrage abgebrochen */ }
            catch (Exception ex) { Journal.Write("Starten gescheitert: " + ex.GetType().Name + " " + ex.HResult.ToString("X8")); onError(L.T("StartFailed", item.Name) + "\n\n" + ex.Message); }
        }

        public static void ShowInExplorer(string path)
        {
            string args = Directory.Exists(path) ? "\"" + path + "\"" : "/select,\"" + path + "\"";
            using (Process.Start(new ProcessStartInfo("explorer.exe", args) { UseShellExecute = true })) { }
        }
    }
}
