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
            string target = item.ExpandedTarget;
            if (target.Length == 0) { onError("Für \"" + item.Name + "\" ist kein Ziel eingetragen."); return; }
            string args = Environment.ExpandEnvironmentVariables(item.Arguments ?? "");
            string dir = Environment.ExpandEnvironmentVariables(item.WorkingDirectory ?? "");
            bool admin = asAdmin || item.RunAsAdmin;
            Native.AllowSetForegroundWindow(-1);

            var thread = new Thread(() =>
            {
                try
                {
                    var info = new ProcessStartInfo(target, args) { UseShellExecute = true };
                    if (dir.Length > 0) info.WorkingDirectory = dir;
                    else if (Path.IsPathRooted(target) && File.Exists(target)) info.WorkingDirectory = Path.GetDirectoryName(target);
                    if (admin) info.Verb = "runas";
                    using (Process.Start(info)) { }
                }
                catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { /* UAC-Abfrage abgebrochen */ }
                catch (Exception ex) { onError("\"" + item.Name + "\" konnte nicht gestartet werden.\n\n" + ex.Message); }
            }) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }

        public static void ShowInExplorer(string path)
        {
            string args = Directory.Exists(path) ? "\"" + path + "\"" : "/select,\"" + path + "\"";
            using (Process.Start(new ProcessStartInfo("explorer.exe", args) { UseShellExecute = true })) { }
        }
    }
}
