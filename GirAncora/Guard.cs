using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>
    /// Fragt, ob wirklich der angemeldete Benutzer davorsitzt: Windows Hello, sonst das Windows-Kennwort im Fenster von Windows.
    /// GirAncora merkt sich nichts davon. Schützt vor neugierigen Klicks, nicht vor jemandem, der Programme beenden oder Dateien lesen darf.
    /// </summary>
    internal static class Verify
    {
        private static bool _busy;

        /// <summary>Im UI-Thread aufrufen; done läuft ebenfalls dort.</summary>
        public static void Ask(IWin32Window owner, string why, Action done)
        {
            if (_busy) return;
            _busy = true;
            IntPtr window = owner?.Handle ?? IntPtr.Zero;
            var thread = new Thread(() =>
            {
                bool ok = false;
                try { ok = Hello(window, why) ?? Password(window, why); }
                catch (Exception ex) { ErrorLog.Write(ex); } // sonst reißt ein Fehler hier das ganze Dock mit
                Helpers.Ui.Post(_ => { _busy = false; if (ok) done(); }, null);
            }) { IsBackground = true, Name = "Anmeldung" };
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
        }

        /// <summary>null: Hello ist nicht eingerichtet oder nicht erreichbar.</summary>
        private static unsafe bool? Hello(IntPtr window, string why)
        {
            if (Environment.OSVersion.Version.Build < 14393) return null;
            IntPtr verifier = IntPtr.Zero, text = IntPtr.Zero;
            try
            {
                verifier = WinRt.Factory("Windows.Security.Credentials.UI.UserConsentVerifier", new Guid("39E050C3-4E74-441A-8DC0-B81104DF949C")); // IUserConsentVerifierInterop
                Marshal.ThrowExceptionForHR(WindowsCreateString(why, why.Length, out text));
                var iid = new Guid("FD596FFD-2318-558F-9DBE-D21DF43764A5"); // IAsyncOperation<UserConsentVerificationResult>
                IntPtr operation;
                int hr = ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, Guid*, IntPtr*, int>)WinRt.Slot(verifier, 6))(verifier, window, text, &iid, &operation);
                if (hr < 0) return null;
                int result = (int)(long)WinRt.Await(operation, 120000) & 0xFF;
                return result == 0 ? true : result == 6 ? false : (bool?)null; // 0 bestätigt, 6 abgebrochen, sonst nicht verfügbar
            }
            catch (Exception ex) when (ex is COMException || ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is InvalidOperationException) { return null; }
            catch (TimeoutException) { return false; }
            finally { if (text != IntPtr.Zero) WindowsDeleteString(text); WinRt.Release(ref verifier); }
        }

        private static bool Password(IntPtr window, string why)
        {
            var info = new CREDUI_INFO { Size = Marshal.SizeOf<CREDUI_INFO>(), Parent = window, Message = why, Caption = "GirAncora" };
            int error = 0;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                int package = 0; bool save = false;
                if (CredUIPromptForWindowsCredentialsW(ref info, error, ref package, IntPtr.Zero, 0, out IntPtr blob, out int size, ref save, 0x200) != 0) return false; // nur der angemeldete Benutzer
                var user = new char[514]; var domain = new char[338]; var password = new char[514];
                try
                {
                    int u = user.Length, d = domain.Length, p = password.Length;
                    if (!CredUnPackAuthenticationBufferW(1, blob, size, user, ref u, domain, ref d, password, ref p)) { error = Marshal.GetLastWin32Error(); continue; }
                    string name = Text(user), at = Text(domain);
                    int cut = name.IndexOf('\\');
                    if (cut > 0) { at = name.Substring(0, cut); name = name.Substring(cut + 1); }
                    if (!LogonUserW(name, at.Length == 0 ? null : at, password, 3, 0, out IntPtr token)) { error = Marshal.GetLastWin32Error(); continue; }
                    try { using (var who = new WindowsIdentity(token)) using (WindowsIdentity me = WindowsIdentity.GetCurrent()) if (who.User == me.User) return true; }
                    finally { Native.CloseHandle(token); }
                    error = 1326; // gültig, aber jemand anderes
                }
                finally
                {
                    Array.Clear(password, 0, password.Length);
                    for (int i = 0; i < size; i++) Marshal.WriteByte(blob, i, 0);
                    Marshal.FreeCoTaskMem(blob);
                }
            }
            return false;
        }
        private static string Text(char[] c) { int n = Array.IndexOf(c, '\0'); return new string(c, 0, n < 0 ? c.Length : n); }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] private struct CREDUI_INFO { public int Size; public IntPtr Parent; public string Message, Caption; public IntPtr Banner; }
        [DllImport("credui.dll", CharSet = CharSet.Unicode)] private static extern int CredUIPromptForWindowsCredentialsW(ref CREDUI_INFO info, int error, ref int package, IntPtr input, int inputSize, out IntPtr output, out int outputSize, ref bool save, int flags);
        [DllImport("credui.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool CredUnPackAuthenticationBufferW(int flags, IntPtr buffer, int size, [Out] char[] user, ref int userSize, [Out] char[] domain, ref int domainSize, [Out] char[] password, ref int passwordSize);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool LogonUserW(string user, string domain, char[] password, int type, int provider, out IntPtr token);
        [DllImport("combase.dll", CharSet = CharSet.Unicode)] private static extern int WindowsCreateString(string text, int length, out IntPtr result);
        [DllImport("combase.dll")] private static extern int WindowsDeleteString(IntPtr s);
    }

    /// <summary>Gäste- und Kindermodus: Das Dock zeigt nur freigegebene Symbole, Menüs und Einstellungen sind zu. Bleibt über einen Neustart an.</summary>
    internal static class GuestMode
    {
        public static event Action Changed;
        public static bool On => ToolBox.Flag("Guest");
        /// <summary>Freigegeben ist, was selbst oder dessen Gruppe das Häkchen trägt.</summary>
        public static bool Hides(DockItem item, bool root) { return root && On && !item.ForGuests; }

        public static void Toggle(IWin32Window owner, Func<bool> any)
        {
            if (!On && !any()) { Helpers.Say(L.T("GuestNone"), 7); return; }
            // Auch beim Einschalten bestätigen: So ist sicher, dass der Rückweg funktioniert.
            Verify.Ask(owner, On ? L.T("GuestLeave") : L.T("GuestEnter"), () => { ToolBox.Write("Guest", On ? null : "1"); Changed?.Invoke(); Helpers.Say(On ? L.T("GuestOn") : L.T("GuestOff"), 4); });
        }
    }

    /// <summary>Gruppen, die sich erst nach einer Bestätigung öffnen; danach fünf Minuten lang ohne.</summary>
    internal static class Locks
    {
        private static readonly Dictionary<DockItem, DateTime> Open = new Dictionary<DockItem, DateTime>();
        public static bool Closed(DockItem item) { return item.Locked && !(Open.TryGetValue(item, out DateTime until) && DateTime.UtcNow < until); }
        public static void Ask(IWin32Window owner, DockItem item, Action done) { Verify.Ask(owner, L.T("LockOpen", item.Name), () => { Open[item] = DateTime.UtcNow.AddMinutes(5); done(); }); }
        public static void Forget() { Open.Clear(); }
    }
}
