using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace GirAncora
{
    /// <summary>
    /// Startet mehrere Einträge nacheinander: eine Gruppe ("Alle starten") oder einen Ablauf mit Pausen.
    /// Was schon läuft, wird auf Wunsch ausgelassen. Ein zweiter Start bricht einen laufenden Ablauf ab.
    /// </summary>
    internal sealed class SequenceRunner
    {
        private volatile bool _cancel;
        private Thread _thread;

        public bool Running => _thread != null && _thread.IsAlive;
        public void Cancel() { _cancel = true; }

        /// <summary>progress(Schritt, Anzahl) und error laufen im Hintergrund-Thread.</summary>
        public void Start(IReadOnlyList<DockItem> steps, bool skipRunning, Action<int, int> progress, Action<string> error, Action done)
        {
            if (Running || steps.Count == 0) return;
            _cancel = false;
            Native.AllowSetForegroundWindow(-1);
            _thread = new Thread(() =>
            {
                try
                {
                    for (int i = 0; i < steps.Count && !_cancel; i++)
                    {
                        DockItem step = steps[i];
                        progress(i + 1, steps.Count);
                        if (!Wait(Math.Max(step.Delay * 1000, i == 0 ? 0 : 250))) break; // kurze Lücke, damit die Fenster in der Reihenfolge erscheinen
                        if (step.Kind == ItemKind.System)
                        {
                            try { SystemActions.Run(step.Target, null); }
                            catch (Exception ex) when (ex is System.IO.IOException || ex is System.ComponentModel.Win32Exception) { error(ex.Message); }
                            continue;
                        }
                        if (skipRunning && step.Kind == ItemKind.Shortcut && IsRunning(step, out IntPtr window))
                        {
                            if (step.Place != null) WindowPlacer.Apply(window, step.Place); // läuft schon: nur an seinen Platz
                            continue;
                        }
                        Launcher.Run(step, false, error);
                    }
                }
                catch (Exception ex) { ErrorLog.Write(ex); error(ex.Message); }
                finally { done(); }
            }) { IsBackground = true, Name = "Ablauf" };
            _thread.SetApartmentState(ApartmentState.STA);
            _thread.Start();
        }

        private static bool IsRunning(DockItem step, out IntPtr window)
        {
            window = IntPtr.Zero;
            try { window = AppWindows.Find(step).Select(w => w.Handle).FirstOrDefault(); return window != IntPtr.Zero; }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.Message); return false; }
        }

        private bool Wait(int ms)
        {
            for (int left = ms; left > 0 && !_cancel; left -= 100) Thread.Sleep(Math.Min(100, left));
            return !_cancel;
        }
    }
}
