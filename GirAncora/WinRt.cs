using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace GirAncora
{
    /// <summary>
    /// Direkte Aufrufe neuerer Windows-Schnittstellen über die Plätze ihrer Methoden.
    /// Das passende .NET-Paket würde die EXE um rund 25 MB vergrößern. Nur in MTA-Threads benutzen.
    /// </summary>
    internal static unsafe class WinRt
    {
        public static IntPtr Factory(string type, Guid iid)
        {
            IntPtr name = IntPtr.Zero;
            try
            {
                Check(WindowsCreateString(type, type.Length, out name));
                Check(RoGetActivationFactory(name, ref iid, out IntPtr factory));
                return factory;
            }
            finally { WindowsDeleteString(name); }
        }

        public static double Number(IntPtr obj, int index)
        {
            double value = 0;
            Check(((delegate* unmanaged[Stdcall]<IntPtr, double*, int>)Slot(obj, index))(obj, &value));
            return value;
        }

        public static IntPtr Slot(IntPtr obj, int index) { return (*(IntPtr**)obj)[index]; }

        /// <summary>Methode ohne Eingabe, die ein Objekt liefert.</summary>
        public static IntPtr Call(IntPtr obj, int index)
        {
            IntPtr result = IntPtr.Zero;
            Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, int>)Slot(obj, index))(obj, &result));
            return result;
        }

        public static string Text(IntPtr obj, int index)
        {
            IntPtr s = Call(obj, index);
            try { IntPtr p = WindowsGetStringRawBuffer(s, out int length); return p == IntPtr.Zero ? "" : Marshal.PtrToStringUni(p, length); }
            finally { WindowsDeleteString(s); }
        }

        /// <summary>Wartet auf ein IAsyncAction und gibt es frei.</summary>
        public static void Finish(IntPtr action, int ms = 2000) { Await(action, ms, false); }

        /// <summary>Neues Objekt mit der gewünschten Schnittstelle.</summary>
        public static IntPtr Make(string type, Guid iid)
        {
            IntPtr name = IntPtr.Zero, made = IntPtr.Zero;
            try { Check(WindowsCreateString(type, type.Length, out name)); Check(RoActivateInstance(name, out made)); Check(Marshal.QueryInterface(made, in iid, out IntPtr right)); return right; }
            finally { WindowsDeleteString(name); Release(ref made); }
        }

        /// <summary>Wartet auf ein IAsyncOperation und gibt es frei.</summary>
        public static IntPtr Await(IntPtr operation, int ms = 2000, bool result = true)
        {
            if (operation == IntPtr.Zero) throw new InvalidOperationException();
            IntPtr info = IntPtr.Zero;
            try
            {
                var iid = new Guid("00000036-0000-0000-C000-000000000046"); // IAsyncInfo
                Check(Marshal.QueryInterface(operation, in iid, out info));
                for (int i = 0; i < ms / 5; i++)
                {
                    int status = 0;
                    Check(((delegate* unmanaged[Stdcall]<IntPtr, int*, int>)Slot(info, 7))(info, &status));
                    if (status == 1) return result ? Call(operation, 8) : IntPtr.Zero; // GetResults
                    if (status != 0) throw new InvalidOperationException("Status " + status);
                    Thread.Sleep(5);
                }
                throw new TimeoutException();
            }
            finally { Release(ref info); Release(ref operation); }
        }

        public static void Check(int result) { if (result < 0) throw new COMException("0x" + result.ToString("X8"), result); }
        public static void Release(ref IntPtr p) { if (p != IntPtr.Zero) Marshal.Release(p); p = IntPtr.Zero; }

        [DllImport("combase.dll", CharSet = CharSet.Unicode)] private static extern int WindowsCreateString(string text, int length, out IntPtr result);
        [DllImport("combase.dll")] private static extern int WindowsDeleteString(IntPtr s);
        [DllImport("combase.dll")] private static extern IntPtr WindowsGetStringRawBuffer(IntPtr s, out int length);
        [DllImport("combase.dll")] private static extern int RoActivateInstance(IntPtr name, out IntPtr made);
        [DllImport("combase.dll")] private static extern int RoGetActivationFactory(IntPtr name, ref Guid iid, out IntPtr factory);
    }
}
