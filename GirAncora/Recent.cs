using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace GirAncora
{
    /// <summary>
    /// Zuletzt benutzte Dateien eines Programms. Windows führt die Listen selbst (Sprunglisten der Taskleiste);
    /// GirAncora liest sie nur, wenn sie gebraucht werden, und speichert nichts davon.
    /// </summary>
    internal static class RecentFiles
    {
        public const int Count = 10;

        /// <summary>Folgt der Windows-Einstellung "Zuletzt geöffnete Elemente anzeigen".</summary>
        public static bool Allowed
        {
            get
            {
                if (!Features.On(Features.Recent)) return false;
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced"))
                    return !(key?.GetValue("Start_TrackDocs") is int on && on == 0);
            }
        }

        /// <summary>Liest im Hintergrund; done läuft dort ebenfalls.</summary>
        public static Thread Read(DockItem program, Action<List<string>> done)
        {
            var thread = new Thread(() =>
            {
                var files = new List<string>();
                try { if (Allowed) files = Read(program); }
                catch (Exception ex) { Debug.WriteLine(ex.Message); }
                done(files);
            }) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            return thread;
        }

        private static List<string> Read(DockItem program)
        {
            AppWindows.Identity id = AppWindows.Resolve(program);
            if (id == null) return new List<string>();
            string appId = IdOf(id);
            List<string> files = appId.Length > 0 ? JumpList(appId) : new List<string>();
            if (files.Count == 0 && id.Exe.Length > 0) files = ByFileType(id.Exe);
            return files.Where(f => !IsNetwork(f) || File.Exists(f)).Where(f => IsNetwork(f) || File.Exists(f) || Directory.Exists(f))
                .Distinct(StringComparer.OrdinalIgnoreCase).Take(Count).ToList();
        }

        /// <summary>Kennung, unter der Windows die Sprungliste führt; leer = unbekannt.</summary>
        internal static string IdOf(AppWindows.Identity id) { return id.AppId.Length > 0 ? id.AppId : AppIdOf(id.Exe); }

        private static bool IsNetwork(string path) { return path.StartsWith(@"\\", StringComparison.Ordinal); }

        // ---- Sprungliste ----

        private static List<string> JumpList(string appId)
        {
            var result = new List<string>();
            object lists = null;
            try
            {
                lists = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("86BEC222-30F2-47E0-9F25-60D11CD75C28"), true));
                var documents = (IApplicationDocumentLists)lists;
                if (documents.SetAppID(appId) != 0) return result;
                Guid iid = typeof(IObjectArray).GUID;
                if (documents.GetList(0, Count * 2, ref iid, out IObjectArray array) != 0 || array == null) return result; // 0 = zuletzt benutzt
                array.GetCount(out int count);
                for (int i = 0; i < count; i++)
                {
                    Guid any = new Guid("00000000-0000-0000-C000-000000000046");
                    if (array.GetAt(i, ref any, out object entry) != 0) continue;
                    string path = PathOf(entry);
                    if (path.Length > 0) result.Add(path);
                }
            }
            catch (Exception ex) when (ex is COMException || ex is InvalidCastException || ex is TypeLoadException || ex is UnauthorizedAccessException) { Debug.WriteLine(ex.Message); }
            finally { if (lists != null) Marshal.FinalReleaseComObject(lists); }
            return result;
        }

        private static string PathOf(object entry)
        {
            if (entry is IShellItem item && item.GetDisplayName(unchecked((int)0x80058000), out IntPtr name) == 0) // SIGDN_FILESYSPATH
                try { return Marshal.PtrToStringUni(name) ?? ""; }
                finally { Marshal.FreeCoTaskMem(name); }
            return "";
        }

        // ---- Ersatz: Ordner "Zuletzt verwendet", nach zugeordnetem Programm gefiltert ----

        private static List<string> ByFileType(string exe)
        {
            var result = new List<string>();
            var opens = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            object shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
            foreach (FileInfo link in new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.Recent)).GetFiles("*.lnk").OrderByDescending(f => f.LastWriteTimeUtc).Take(120))
            {
                string ext = Path.GetExtension(Path.GetFileNameWithoutExtension(link.Name));
                if (ext.Length < 2) continue;
                if (!opens.TryGetValue(ext, out bool ours)) opens[ext] = ours = Associated(ext).Equals(exe, StringComparison.OrdinalIgnoreCase);
                if (!ours) continue;
                try
                {
                    object shortcut = IconLoader.ComGet(shell, "CreateShortcut", BindingFlags.InvokeMethod, link.FullName);
                    if (IconLoader.ComGet(shortcut, "TargetPath") is string target && target.Length > 0) result.Add(target);
                }
                catch (Exception ex) when (ex is TargetInvocationException || ex is COMException) { }
                if (result.Count >= Count) break;
            }
            return result;
        }

        private static string Associated(string ext)
        {
            var path = new StringBuilder(1024);
            int length = path.Capacity;
            return Native.AssocQueryString(0, 2, ext, "open", path, ref length) == 0 ? path.ToString() : ""; // ASSOCSTR_EXECUTABLE
        }

        // ---- App-Kennung zu einer EXE ----

        private static Dictionary<string, string> _appIds;
        private static readonly object Gate = new object();

        private static string AppIdOf(string exe)
        {
            lock (Gate)
            {
                if (_appIds == null) _appIds = AppCatalog.IdsByExe();
                return _appIds.TryGetValue(exe, out string id) ? id : "";
            }
        }

        [ComImport, Guid("3c594f9f-9f30-47a1-979a-c9e83d3d0a06"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IApplicationDocumentLists
        {
            [PreserveSig] int SetAppID([MarshalAs(UnmanagedType.LPWStr)] string id);
            [PreserveSig] int GetList(int type, int count, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IObjectArray list);
        }

        [ComImport, Guid("92CA9DCD-5622-4bba-A805-5E9F541BD8C9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IObjectArray
        {
            [PreserveSig] int GetCount(out int count);
            [PreserveSig] int GetAt(int index, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object item);
        }

        [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IShellItem
        {
            [PreserveSig] int BindToHandler(IntPtr context, ref Guid handler, ref Guid iid, out IntPtr result);
            [PreserveSig] int GetParent([MarshalAs(UnmanagedType.Interface)] out IShellItem parent);
            [PreserveSig] int GetDisplayName(int form, out IntPtr name);
            [PreserveSig] int GetAttributes(int mask, out int attributes);
            [PreserveSig] int Compare([MarshalAs(UnmanagedType.Interface)] IShellItem other, int hint, out int order);
        }
    }

    /// <summary>Dateien mit einem Programm öffnen oder in einen Ordner legen.</summary>
    internal static class FileActions
    {
        /// <summary>Lässt sich darauf eine Datei ablegen? Nur Programme, keine Dokumente, Webadressen oder festen Aufrufe.</summary>
        public static bool TakesFiles(DockItem item)
        {
            if (item.Kind == ItemKind.LiveFolder) return true;
            if (item.Kind != ItemKind.Shortcut || item.IsUrl) return false;
            string target = item.ExpandedTarget, ext = Path.GetExtension(target).ToLowerInvariant();
            return target.StartsWith("shell:AppsFolder", StringComparison.OrdinalIgnoreCase) || ext == ".exe" || ext == ".lnk" || ext == ".bat" || ext == ".cmd";
        }

        /// <summary>Läuft in einem eigenen STA-Thread.</summary>
        public static void OpenWith(DockItem program, IReadOnlyList<string> files, Action<string> error)
        {
            Native.AllowSetForegroundWindow(-1);
            Sta(() =>
            {
                AppWindows.Identity id = AppWindows.Resolve(program);
                string target = id != null && id.Exe.Length > 0 ? id.Exe : program.ExpandedTarget;
                if (id != null && id.Exe.Length == 0 && id.AppId.Length > 0) { foreach (string file in files) ActivateForFile(id.AppId, file); return; }
                string args = string.Join(" ", new[] { Environment.ExpandEnvironmentVariables(program.Arguments ?? "") }.Where(a => a.Length > 0).Concat(files.Select(Quote)));
                using (Process.Start(new ProcessStartInfo(target, args) { UseShellExecute = true, Verb = program.RunAsAdmin ? "runas" : "" })) { }
            }, program.Name, error);
        }

        /// <summary>Endet ein Pfad auf \, würde \" das Anführungszeichen entwerten.</summary>
        private static string Quote(string path) { return "\"" + (path.EndsWith(@"\", StringComparison.Ordinal) ? path + @"\" : path) + "\""; }

        /// <summary>Kopiert oder verschiebt mit den gewohnten Fenstern von Windows (Fortschritt, vorhandene Dateien).</summary>
        public static void PutInto(string folder, IReadOnlyList<string> files, bool move, Action<string> error)
        {
            Sta(() =>
            {
                var op = new Native.SHFILEOPSTRUCT
                {
                    Function = move ? 1 : 2, Flags = 0x40, // FOF_ALLOWUNDO: im Explorer mit Strg+Z rückgängig
                    From = string.Join("\0", files) + "\0\0", To = folder + "\0\0"
                };
                int result = Native.SHFileOperation(ref op);
                if (result != 0 && !op.Aborted) throw new IOException(L.T("FileActionFailed", folder) + " (" + result + ")");
            }, folder, error);
        }

        private static void Sta(Action work, string name, Action<string> error)
        {
            var thread = new Thread(() =>
            {
                try { work(); }
                catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223) { }
                catch (Exception ex) { error(L.T("StartFailed", name) + "\n\n" + ex.Message); }
            }) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }

        /// <summary>Store-Apps haben keine EXE, die man mit einer Datei aufrufen könnte.</summary>
        private static void ActivateForFile(string appId, string file)
        {
            Guid itemId = typeof(RecentFiles.IShellItem).GUID, arrayId = new Guid("b63ea76d-1f85-456f-a19c-48159efa858b");
            Native.SHCreateItemFromParsingName(file, IntPtr.Zero, ref itemId, out object item);
            Native.SHCreateShellItemArrayFromShellItem(item, ref arrayId, out object array);
            var manager = (IApplicationActivationManager)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C"), true));
            Marshal.ThrowExceptionForHR(manager.ActivateForFile(appId, array, "open", out int _));
        }

        [ComImport, Guid("2e941141-7f97-4756-ba1d-9decde894a3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IApplicationActivationManager
        {
            [PreserveSig] int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string appId, [MarshalAs(UnmanagedType.LPWStr)] string args, int options, out int process);
            [PreserveSig] int ActivateForFile([MarshalAs(UnmanagedType.LPWStr)] string appId, [MarshalAs(UnmanagedType.IUnknown)] object items, [MarshalAs(UnmanagedType.LPWStr)] string verb, out int process);
        }
    }
}
