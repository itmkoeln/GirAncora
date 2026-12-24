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
        public static void Start(DockItem item, bool asAdmin, Action<string> onError)
        {
            Native.AllowSetForegroundWindow(-1);
            var thread = new Thread(() => Run(item, asAdmin, onError)) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }

        /// <summary>Startet im aufrufenden Thread (STA).</summary>
        public static void Run(DockItem item, bool asAdmin, Action<string> onError)
        {
            string target = item.ExpandedTarget;
            if (target.Length == 0) { onError(L.T("NoTarget", item.Name)); return; }
            string args = Environment.ExpandEnvironmentVariables(item.Arguments ?? "");
            string dir = Environment.ExpandEnvironmentVariables(item.WorkingDirectory ?? "");
            bool admin = asAdmin || item.RunAsAdmin;
            var before = item.Place == null ? null : new System.Collections.Generic.HashSet<IntPtr>(System.Linq.Enumerable.Select(AppWindows.All(), w => w.Handle));
            try
            {
                var info = new ProcessStartInfo(target, args) { UseShellExecute = true };
                if (dir.Length > 0) info.WorkingDirectory = dir;
                else if (Path.IsPathRooted(target) && File.Exists(target)) info.WorkingDirectory = Path.GetDirectoryName(target);
                if (admin) info.Verb = "runas";
                using (Process.Start(info)) { }
                if (before != null) WindowPlacer.PlaceNew(item, before);
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { /* UAC-Abfrage abgebrochen */ }
            catch (Exception ex) { onError(L.T("StartFailed", item.Name) + "\n\n" + ex.Message); }
        }

        public static void ShowInExplorer(string path)
        {
            string args = Directory.Exists(path) ? "\"" + path + "\"" : "/select,\"" + path + "\"";
            using (Process.Start(new ProcessStartInfo("explorer.exe", args) { UseShellExecute = true })) { }
        }
    }
}
