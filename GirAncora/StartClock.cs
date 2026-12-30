using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace GirAncora
{
    /// <summary>Wie lange der Start dauert, gemessen ab dem Augenblick, in dem Windows den Prozess angelegt hat. Steht im Fehlerbericht.</summary>
    internal static class StartClock
    {
        private static readonly List<(string Name, int Ms)> Marks = new List<(string, int)>();
        private static readonly DateTime Born = Birth();
        /// <summary>true: von Windows bei der Anmeldung gestartet; dann hat alles andere Vorrang.</summary>
        public static bool WithWindows { get; private set; }

        private static DateTime Birth() { try { using (Process p = Process.GetCurrentProcess()) return p.StartTime; } catch (System.ComponentModel.Win32Exception) { return DateTime.Now; } }

        /// <summary>Der teuerste Teil des Starts ist, dass .NET sich das Lesen der drei Dateien zurechtlegt. Das geht nebenher, während Fenster und Farben entstehen.</summary>
        public static void WarmUp()
        {
            new Thread(() => { foreach (Type t in new[] { typeof(ProfileList), typeof(LocalState), typeof(DockConfig) }) new System.Xml.Serialization.XmlSerializer(t); }) { IsBackground = true, Name = "Vorbereiten" }.Start();
        }

        public static void Mark(string name) { if (Marks.Count < 20) Marks.Add((name, (int)(DateTime.Now - Born).TotalMilliseconds)); }
        public static string Text => string.Join(", ", Marks.Select(m => m.Name + " " + m.Ms));

        /// <summary>Beim Anmelden drängeln sich alle Programme. GirAncora stellt sich hinten an und holt Wetter, Termine und Updates erst später.</summary>
        public static void Gentle()
        {
            WithWindows = true;
            try { using (Process p = Process.GetCurrentProcess()) p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (System.ComponentModel.Win32Exception) { return; }
            var later = new System.Windows.Forms.Timer { Interval = 30000 };
            later.Tick += (s, e) => { later.Dispose(); try { using (Process p = Process.GetCurrentProcess()) p.PriorityClass = ProcessPriorityClass.Normal; } catch (System.ComponentModel.Win32Exception) { } };
            later.Start();
        }

        /// <summary>Das Dock steht. Was der Start an Speicher brauchte, geht jetzt zurück an Windows.</summary>
        public static void Done()
        {
            Mark("Dock");
            Journal.Write("Startzeiten in ms: " + Text);
            if (Environment.GetEnvironmentVariable("GIRANCORA_STARTLOG") is string file && file.Length > 0) try { File.WriteAllText(file, Text); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
            Rest(8000);
        }

        private static System.Windows.Forms.Timer _rest;
        /// <summary>Nach einer ruhigen Weile einmal gründlich aufräumen, im Hintergrund. Beim nächsten Anlass zählt die Zeit neu.</summary>
        public static void Rest(int ms)
        {
            if (_rest == null) { _rest = new System.Windows.Forms.Timer(); _rest.Tick += (s, e) => { _rest.Stop(); ThreadPool.QueueUserWorkItem(_ => { GC.Collect(2, GCCollectionMode.Aggressive, true, true); }); }; }
            _rest.Stop(); _rest.Interval = ms; _rest.Start();
        }
    }
}
