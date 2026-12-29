using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace GirAncora
{
    internal sealed class AppWindow { public System.Drawing.Bitmap Preview; public IntPtr Handle; public string Title = ""; }

    /// <summary>Findet offene Fenster zu einem Dockeintrag, damit ein Klick dorthin wechselt statt neu zu starten.</summary>
    internal static class AppWindows
    {
        internal sealed class Identity { public string Exe = "", AppId = ""; }

        /// <summary>Muss in einem STA-Thread laufen (Shell-Objekte).</summary>
        public static List<AppWindow> Find(DockItem item)
        {
            var result = new List<AppWindow>();
            Identity id = Resolve(item);
            if (id == null) return result;
            bool explorer = Path.GetFileName(id.Exe).Equals("explorer.exe", StringComparison.OrdinalIgnoreCase);
            int self = Environment.ProcessId;
            Native.EnumWindows((window, _) =>
            {
                if (!IsAppWindow(window)) return true;
                Native.GetWindowThreadProcessId(window, out int process);
                if (process == self) return true;
                if (explorer && Native.ClassOf(window) != "CabinetWClass") return true;
                bool match = id.Exe.Length > 0 && ProcessPath(process).Equals(id.Exe, StringComparison.OrdinalIgnoreCase)
                    || id.AppId.Length > 0 && (AppIdOfWindow(window).Equals(id.AppId, StringComparison.OrdinalIgnoreCase) || AppIdOfProcess(process).Equals(id.AppId, StringComparison.OrdinalIgnoreCase));
                if (match) result.Add(new AppWindow { Handle = window, Title = TitleOf(window) });
                return true;
            }, IntPtr.Zero);
            return result;
        }

        private static readonly Dictionary<string, Identity> Known = new Dictionary<string, Identity>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Alle Programmfenster wie in der Taskleiste, ohne GirAncora selbst.</summary>
        public static List<AppWindow> All()
        {
            var result = new List<AppWindow>();
            int self = Environment.ProcessId;
            Native.EnumWindows((window, _) =>
            {
                Native.GetWindowThreadProcessId(window, out int process);
                if (process != self && IsAppWindow(window)) result.Add(new AppWindow { Handle = window, Title = TitleOf(window) });
                return true;
            }, IntPtr.Zero);
            return result;
        }

        /// <summary>Eintrag, der das Programm dieses Fensters startet; null, wenn es sich nicht zuordnen lässt.</summary>
        public static DockItem ItemOf(IntPtr window)
        {
            Native.GetWindowThreadProcessId(window, out int process);
            string exe = ProcessPath(process), file = Path.GetFileName(exe);
            if (exe.Length == 0) return null; // läuft mit höheren Rechten
            if (file.Equals("explorer.exe", StringComparison.OrdinalIgnoreCase) && Native.ClassOf(window) != "CabinetWClass") return null;
            string appId = AppIdOfProcess(process); // nur bei Store-Apps
            if (file.Equals("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase)) appId = AppIdOfWindow(window);
            if (appId.Contains("!")) return new DockItem { Name = AppCatalog.NameOf(appId) ?? TitleOf(window), Target = @"shell:AppsFolder\" + appId };
            return ItemFactory.FromFile(exe);
        }

        /// <summary>Zahl der offenen Fenster je Eintrag. Ein Durchgang über alle Fenster; läuft in einem STA-Thread.</summary>
        public static Dictionary<DockItem, RunInfo> CountWindows(IEnumerable<DockItem> items)
        {
            var wanted = new List<KeyValuePair<DockItem, Identity>>();
            lock (Known)
                foreach (DockItem item in items.Where(i => i.Kind == ItemKind.Shortcut && !i.IsUrl && !i.Foreign))
                {
                    string key = item.ExpandedTarget + "|" + item.Arguments;
                    if (!Known.TryGetValue(key, out Identity id)) Known[key] = id = Resolve(item); // Verknüpfungen nur einmal auflösen
                    if (id != null) wanted.Add(new KeyValuePair<DockItem, Identity>(item, id));
                }
            var result = new Dictionary<DockItem, RunInfo>();
            if (wanted.Count == 0) return result;
            bool byId = wanted.Any(w => w.Value.Exe.Length == 0);
            int self = Environment.ProcessId;
            Native.EnumWindows((window, _) =>
            {
                if (!Native.IsWindowVisible(window)) return true;
                Native.GetWindowThreadProcessId(window, out int process);
                if (process == self || !IsAppWindow(window)) return true;
                string exe = ProcessPath(process), appId = byId ? AppIdOfWindow(window) : "";
                if (byId && appId.Length == 0) appId = AppIdOfProcess(process);
                if (Path.GetFileName(exe).Equals("explorer.exe", StringComparison.OrdinalIgnoreCase) && Native.ClassOf(window) != "CabinetWClass") return true;
                foreach (KeyValuePair<DockItem, Identity> w in wanted)
                    if (w.Value.Exe.Length > 0 && w.Value.Exe.Equals(exe, StringComparison.OrdinalIgnoreCase) || w.Value.AppId.Length > 0 && w.Value.AppId.Equals(appId, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!result.TryGetValue(w.Key, out RunInfo info)) result[w.Key] = info = new RunInfo();
                        info.Count++;
                        info.Windows.Add(window);
                        info.Unread = Math.Max(info.Unread, RunInfo.UnreadIn(TitleOf(window)));
                    }
                return true;
            }, IntPtr.Zero);
            return result;
        }

        public static string ProgramOf(IntPtr window) { if (window == IntPtr.Zero) return null; Native.GetWindowThreadProcessId(window, out int process); return process == Environment.ProcessId ? null : ProcessPath(process); }

        /// <summary>EXE des aktiven Fensters; null bei Desktop, Taskleiste und GirAncora selbst (dann gilt das vorige weiter).</summary>
        public static string ForegroundProgram()
        {
            IntPtr window = Native.GetForegroundWindow();
            if (window == IntPtr.Zero) return null;
            Native.GetWindowThreadProcessId(window, out int process);
            string name = Native.ClassOf(window);
            if (process == Environment.ProcessId || name == "Progman" || name == "WorkerW" || name == "Shell_TrayWnd" || name == "Shell_SecondaryTrayWnd") return null;
            string path = ProcessPath(process);
            return path.Length == 0 ? null : path;
        }

        /// <summary>Fenster dieses Programms, dessen Titel so beginnt, etwa "server01 - Remotedesktopverbindung".</summary>
        public static IntPtr FindTitled(string exe, string title)
        {
            IntPtr found = IntPtr.Zero;
            Native.EnumWindows((window, _) =>
            {
                string text = IsAppWindow(window) ? TitleOf(window) : "";
                if (!text.StartsWith(title + " -", StringComparison.CurrentCultureIgnoreCase) && !text.StartsWith(title + " \u2013", StringComparison.CurrentCultureIgnoreCase)) return true;
                Native.GetWindowThreadProcessId(window, out int process);
                if (!Path.GetFileName(ProcessPath(process)).Equals(exe, StringComparison.OrdinalIgnoreCase)) return true;
                found = window;
                return false;
            }, IntPtr.Zero);
            return found;
        }

        public static void Activate(IntPtr window)
        {
            Aside.Back(window);
            if (Native.IsIconic(window)) Native.ShowWindowAsync(window, 9); // SW_RESTORE
            Native.ForceForeground(window);
        }

        /// <summary>null: Eintrag ohne eigenes Programmfenster (Dokument, Webadresse, Aufruf mit Argumenten).</summary>
        internal static Identity Resolve(DockItem item)
        {
            string target = item.ExpandedTarget;
            // Mit Argumenten ist ein bestimmter Aufruf gemeint, nicht "irgendein Fenster dieses Programms".
            if (item.Kind != ItemKind.Shortcut || item.IsUrl || !string.IsNullOrWhiteSpace(item.Arguments)) return null;
            try
            {
                const string apps = @"shell:AppsFolder\";
                if (target.StartsWith(apps, StringComparison.OrdinalIgnoreCase))
                {
                    string appId = target.Substring(apps.Length);
                    return new Identity { AppId = appId, Exe = ExeOfApp(appId) };
                }
                string ext = Path.GetExtension(target).ToLowerInvariant();
                if (ext == ".exe") return new Identity { Exe = Path.GetFullPath(target) };
                if (ext != ".lnk") return null;
                object shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
                object link = IconLoader.ComGet(shell, "CreateShortcut", BindingFlags.InvokeMethod, target);
                string exe = Environment.ExpandEnvironmentVariables((string)IconLoader.ComGet(link, "TargetPath") ?? "");
                string args = (string)IconLoader.ComGet(link, "Arguments") ?? "";
                return exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && args.Trim().Length == 0 ? new Identity { Exe = exe } : null;
            }
            catch (Exception ex) when (ex is TargetInvocationException || ex is COMException || ex is ArgumentException || ex is TypeLoadException || ex is IOException || ex is NotSupportedException) { return null; }
        }

        /// <summary>Klassische Programme in der App-Liste kennen ihre EXE, Store-Apps nicht.</summary>
        internal static string ExeOfApp(string appId)
        {
            try
            {
                object shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true));
                object folder = IconLoader.ComGet(shell, "NameSpace", BindingFlags.InvokeMethod, "shell:AppsFolder");
                object app = folder == null ? null : IconLoader.ComGet(folder, "ParseName", BindingFlags.InvokeMethod, appId);
                string exe = app == null ? null : IconLoader.ComGet(app, "ExtendedProperty", BindingFlags.InvokeMethod, "System.Link.TargetParsingPath") as string;
                string args = app == null ? null : IconLoader.ComGet(app, "ExtendedProperty", BindingFlags.InvokeMethod, "System.Link.Arguments") as string;
                return exe != null && exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(args) ? exe : "";
            }
            catch (Exception ex) when (ex is TargetInvocationException || ex is COMException || ex is MissingMethodException || ex is TypeLoadException) { return ""; }
        }

        /// <summary>Dieselben Regeln wie für die Taskleiste.</summary>
        internal static bool IsAppWindow(IntPtr window)
        {
            if (!Native.IsWindowVisible(window)) return false;
            int style = Native.GetWindowLong(window, -20);
            bool forced = (style & 0x40000) != 0; // WS_EX_APPWINDOW
            if (!forced && ((style & Native.WS_EX_TOOLWINDOW) != 0 || Native.GetWindow(window, 4) != IntPtr.Zero)) return false;
            if (Native.DwmGetWindowAttribute(window, 14, out int cloaked, 4) == 0 && cloaked != 0) return false; // anderer Desktop, angehaltene Store-App
            return TitleOf(window).Length > 0;
        }

        internal static string TitleOf(IntPtr window)
        {
            var text = new StringBuilder(300);
            return Native.GetWindowText(window, text, text.Capacity) > 0 ? text.ToString() : "";
        }

        internal static string ProcessPath(int process)
        {
            IntPtr handle = Native.OpenProcess(0x1000, false, process); // PROCESS_QUERY_LIMITED_INFORMATION
            if (handle == IntPtr.Zero) return "";
            try
            {
                var path = new StringBuilder(1024);
                int length = path.Capacity;
                return Native.QueryFullProcessImageName(handle, 0, path, ref length) ? path.ToString() : "";
            }
            finally { Native.CloseHandle(handle); }
        }

        private static string AppIdOfProcess(int process)
        {
            IntPtr handle = Native.OpenProcess(0x1000, false, process);
            if (handle == IntPtr.Zero) return "";
            try
            {
                var id = new StringBuilder(512);
                int length = id.Capacity;
                return Native.GetApplicationUserModelId(handle, ref length, id) == 0 ? id.ToString() : "";
            }
            catch (EntryPointNotFoundException) { return ""; }
            finally { Native.CloseHandle(handle); }
        }

        private static string AppIdOfWindow(IntPtr window)
        {
            Guid iid = typeof(Native.IPropertyStore).GUID;
            if (Native.SHGetPropertyStoreForWindow(window, ref iid, out Native.IPropertyStore store) != 0 || store == null) return "";
            var key = new Native.PROPERTYKEY { Format = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), Id = 5 }; // System.AppUserModel.ID
            try
            {
                if (store.GetValue(ref key, out Native.PROPVARIANT value) != 0) return "";
                string id = value.Type == 31 ? Marshal.PtrToStringUni(value.Pointer) : ""; // VT_LPWSTR
                Native.PropVariantClear(ref value);
                return id ?? "";
            }
            finally { Marshal.ReleaseComObject(store); }
        }

        /// <summary>Füllt dieses Fenster den ganzen Bildschirm (Präsentation, Video, Spiel)?</summary>
        public static bool IsFullscreen(IntPtr window, System.Drawing.Rectangle screen)
        {
            if (PointerForm.Is(window)) return false;
            if (window == IntPtr.Zero || !Native.IsWindowVisible(window)) return false;
            switch (Native.ClassOf(window))
            {
                case "#32769": // der Desktop selbst, z. B. nach dem Minimieren des letzten Fensters
                case "Progman": case "WorkerW": case "Shell_TrayWnd": case "Shell_SecondaryTrayWnd": case "": return false;
                // Startmenü, Suche und Umschalter legen sich ebenfalls bildschirmfüllend darüber
                case "Windows.UI.Core.CoreWindow": case "XamlExplorerHostIslandWindow": case "MultitaskingViewFrame": case "ForegroundStaging": return false;
            }
            if (!Native.GetWindowRect(window, out Native.RECT r)) return false;
            if (r.Left > screen.Left || r.Top > screen.Top || r.Right < screen.Right || r.Bottom < screen.Bottom) return false;
            const int caption = 0xC00000;
            return !(Native.IsZoomed(window) && (Native.GetWindowLong(window, -16) & caption) == caption); // nur maximiert
        }
    }

    /// <summary>Alle installierten Programme einschließlich Store-Apps, im Hintergrund gelesen und zwischengespeichert.</summary>
    internal static class AppCatalog
    {
        private static List<DockItem> _apps;
        private static DateTime _read;
        private static bool _busy;

        /// <summary>Bisher bekannte Apps; leer, solange noch nichts gelesen wurde.</summary>
        public static IReadOnlyList<DockItem> Known => (IReadOnlyList<DockItem>)_apps ?? Array.Empty<DockItem>();

        public static string NameOf(string appId) { return Known.FirstOrDefault(a => (a.Target ?? "").EndsWith("\\" + appId, StringComparison.OrdinalIgnoreCase))?.Name; }

        /// <summary>Liest bei Bedarf neu und meldet sich danach; der Aufruf kommt aus dem UI-Thread.</summary>
        public static void Refresh(Action<Action> toUi, Action done)
        {
            if (_busy || _apps != null && DateTime.UtcNow - _read < TimeSpan.FromMinutes(10)) return;
            _busy = true;
            var thread = new System.Threading.Thread(() =>
            {
                List<DockItem> apps = Read();
                toUi(() => { _apps = apps; _read = DateTime.UtcNow; _busy = false; done(); });
            }) { IsBackground = true, Name = "App-Liste" };
            thread.SetApartmentState(System.Threading.ApartmentState.STA);
            thread.Start();
        }

        /// <summary>EXE zu App-Kennung für klassische Programme; dauert, deshalb nur im Hintergrund.</summary>
        public static Dictionary<string, string> IdsByExe()
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            object shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true));
            object folder = IconLoader.ComGet(shell, "NameSpace", BindingFlags.InvokeMethod, "shell:AppsFolder");
            object items = folder == null ? null : IconLoader.ComGet(folder, "Items", BindingFlags.InvokeMethod);
            int count = items == null ? 0 : (int)IconLoader.ComGet(items, "Count");
            for (int i = 0; i < count; i++)
                try
                {
                    object app = IconLoader.ComGet(items, "Item", BindingFlags.InvokeMethod, i);
                    if (!(IconLoader.ComGet(app, "Path") is string id)) continue;
                    if (!(IconLoader.ComGet(app, "ExtendedProperty", BindingFlags.InvokeMethod, "System.Link.TargetParsingPath") is string exe) || !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
                    if (IconLoader.ComGet(app, "ExtendedProperty", BindingFlags.InvokeMethod, "System.Link.Arguments") is string args && args.Trim().Length > 0) continue;
                    if (!map.ContainsKey(exe)) map[exe] = id;
                }
                catch (Exception ex) when (ex is TargetInvocationException || ex is COMException) { }
            return map;
        }

        public static List<DockItem> Read()
        {
            var result = new List<DockItem>();
            object shell = null;
            try
            {
                shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true));
                object folder = IconLoader.ComGet(shell, "NameSpace", BindingFlags.InvokeMethod, "shell:AppsFolder");
                if (folder == null) return result;
                object items = IconLoader.ComGet(folder, "Items", BindingFlags.InvokeMethod);
                int count = (int)IconLoader.ComGet(items, "Count");
                for (int i = 0; i < count; i++)
                {
                    object app = IconLoader.ComGet(items, "Item", BindingFlags.InvokeMethod, i);
                    if (app == null) continue;
                    var name = (string)IconLoader.ComGet(app, "Name");
                    var id = (string)IconLoader.ComGet(app, "Path");
                    if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(id))
                        result.Add(new DockItem { Name = name, Target = DockItem.IsWebAddress(id) ? id : @"shell:AppsFolder\" + id });
                    Marshal.ReleaseComObject(app);
                }
            }
            catch (Exception ex) // eigener Faden: was hier durchginge, beendete das Programm
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
            finally { if (shell != null) Marshal.ReleaseComObject(shell); }
            return result.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
    }
}
