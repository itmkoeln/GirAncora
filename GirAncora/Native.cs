using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace GirAncora
{
    /// <summary>Alle Windows-API-Deklarationen an einer Stelle.</summary>
    internal static class Native
    {
        public const int WS_EX_LAYERED = 0x80000, WS_EX_TOOLWINDOW = 0x80, WS_EX_TOPMOST = 0x8;
        public const int WM_HOTKEY = 0x0312, WM_DPICHANGED = 0x02E0, WM_MBUTTONDOWN = 0x0207, WM_MBUTTONUP = 0x0208, WM_QUIT = 0x0012;
        public const int WH_MOUSE_LL = 14;
        public const int VK_LBUTTON = 1, VK_RBUTTON = 2, VK_CONTROL = 0x11;

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; public POINT(int x, int y) { X = x; Y = y; } }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int W, H; public SIZE(int w, int h) { W = w; H = h; } }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLENDFUNCTION { public byte Op, Flags, Alpha, Format; }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public int Size, Width, Height;
            public short Planes, BitCount;
            public int Compression, SizeImage, XPels, YPels, ClrUsed, ClrImportant;
            // Platz für Farbmasken, die GetDIBits je nach Format schreibt
            public int Mask0, Mask1, Mask2;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAP { public int Type, Width, Height, WidthBytes; public short Planes, BitsPixel; public IntPtr Bits; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSG { public IntPtr Hwnd; public int Message; public IntPtr WParam, LParam; public int Time; public POINT Pt; }

        // ---- Fenster ----
        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT dst, ref SIZE size, IntPtr hdcSrc, ref POINT src, int key, ref BLENDFUNCTION blend, int flags);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [StructLayout(LayoutKind.Sequential)] private struct LASTINPUTINFO { public int Size; public uint Time; }
        [DllImport("user32.dll")] private static extern bool GetLastInputInfo(ref LASTINPUTINFO info);

        /// <summary>Sekunden seit der letzten Eingabe an Maus oder Tastatur.</summary>
        public static double IdleSeconds()
        {
            var info = new LASTINPUTINFO { Size = 8 };
            return GetLastInputInfo(ref info) ? unchecked((uint)Environment.TickCount - info.Time) / 1000.0 : 0;
        }
        [DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(IntPtr hwnd, IntPtr pid);
        [DllImport("user32.dll")] public static extern bool AttachThreadInput(int from, int to, bool attach);
        [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern bool IsWindowEnabled(IntPtr hwnd);
        [DllImport("user32.dll", EntryPoint = "SendMessageW")] public static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] public static extern int GetCurrentThreadId();
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll", EntryPoint = "MapVirtualKeyW")] public static extern int MapVirtualKey(int code, int type);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, int flags);

        /// <summary>
        /// Hält ein Fenster über allen anderen, ohne ihnen den Fokus zu nehmen. 0x200 (SWP_NOOWNERZORDER): Fenster ohne Taskleistenknopf
        /// haben ein unsichtbares Besitzerfenster; soll das mit umsortiert werden, übergeht Windows den Aufruf bei "Desktop anzeigen".
        /// </summary>
        public static void KeepOnTop(IntPtr hwnd) { SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10 | 0x200); }

        public static void PlaceBelow(IntPtr hwnd, IntPtr above) { SetWindowPos(hwnd, above, 0, 0, 0, 0, 0x1 | 0x2 | 0x10 | 0x200); }

        /// <summary>Legt ein Fenster hinter alle anderen, aber vor den Desktop.</summary>
        public static void SendBehind(IntPtr hwnd)
        {
            // In einem Schritt; "nicht mehr oberstes" (-2) vorweg legte es für ein Bild vor alle normalen Fenster.
            SetWindowPos(hwnd, new IntPtr(1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10 | 0x200);
        }

        [DllImport("user32.dll", EntryPoint = "GetClassNameW", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, StringBuilder name, int length);
        [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr hwnd, int which);
        [StructLayout(LayoutKind.Sequential)] public struct WINDOWPOS { public IntPtr Hwnd, InsertAfter; public int X, Y, Width, Height, Flags; }

        public delegate bool EnumProc(IntPtr hwnd, IntPtr param);
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential, Pack = 4)] public struct PROPERTYKEY { public Guid Format; public int Id; }
        [StructLayout(LayoutKind.Sequential)] public struct PROPVARIANT { public short Type, R1, R2, R3; public IntPtr Pointer, Pointer2; }
        [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IPropertyStore
        {
            [PreserveSig] int GetCount(out int count);
            [PreserveSig] int GetAt(int index, out PROPERTYKEY key);
            [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT value);
        }
        [DllImport("shell32.dll")] public static extern int SHGetPropertyStoreForWindow(IntPtr hwnd, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore store);
        [DllImport("ole32.dll")] public static extern int PropVariantClear(ref PROPVARIANT value);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc proc, IntPtr param);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr hwnd, int affinity);
        [DllImport("dwmapi.dll")] public static extern int DwmFlush();
        /// <summary>Klang aus dem Windows-Ordner, nebenher; sonst der Standardton.</summary>
        public static void PlaySoundFile(string name) { string file = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), name); if (!System.IO.File.Exists(file) || !PlaySound(file, IntPtr.Zero, 0x20001)) MessageBeep(0x30); }
        [DllImport("winmm.dll", EntryPoint = "PlaySoundW", CharSet = CharSet.Unicode)] public static extern bool PlaySound(string file, IntPtr module, int flags);
        [DllImport("user32.dll")] public static extern bool MessageBeep(int type);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct SHFILEOPSTRUCT
        {
            public IntPtr Window; public int Function;
            [MarshalAs(UnmanagedType.LPWStr)] public string From;
            [MarshalAs(UnmanagedType.LPWStr)] public string To;
            public short Flags;
            [MarshalAs(UnmanagedType.Bool)] public bool Aborted;
            public IntPtr Mappings;
            [MarshalAs(UnmanagedType.LPWStr)] public string Title;
        }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHFileOperationW")] public static extern int SHFileOperation(ref SHFILEOPSTRUCT op);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)] public static extern void SHCreateItemFromParsingName(string path, IntPtr context, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object item);
        [DllImport("shell32.dll", PreserveSig = false)] public static extern void SHCreateShellItemArrayFromShellItem([MarshalAs(UnmanagedType.IUnknown)] object item, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object array);
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, EntryPoint = "AssocQueryStringW")] public static extern int AssocQueryString(int flags, int type, string assoc, string extra, StringBuilder result, ref int length);
        [DllImport("user32.dll")] public static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hwnd, IntPtr dc, int flags);
        [DllImport("user32.dll")] public static extern IntPtr GetMessageExtraInfo();
        [DllImport("user32.dll")] public static extern void mouse_event(int flags, int dx, int dy, int data, IntPtr extra);
        [StructLayout(LayoutKind.Sequential)] public struct XINPUT_STATE { public int Packet; public ushort Buttons; public byte LeftTrigger, RightTrigger; public short LeftX, LeftY, RightX, RightY; }
        [DllImport("xinput1_4.dll")] public static extern int XInputGetState(int index, out XINPUT_STATE state);
        [DllImport("user32.dll")] public static extern bool LockWorkStation();
        [DllImport("user32.dll")] public static extern void keybd_event(byte key, byte scan, int flags, IntPtr extra);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHEmptyRecycleBinW")] public static extern int SHEmptyRecycleBin(IntPtr hwnd, string root, int flags);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr hwnd, int command);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr hwnd, int relation);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] public static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll", EntryPoint = "GetWindowTextW", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hwnd, StringBuilder text, int length);
        [DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(IntPtr hwnd, out int process);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out RECT value, int size);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hwnd, int how);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int RegisterWindowMessage(string name);
        [DllImport("user32.dll")] public static extern bool RegisterShellHookWindow(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool DeregisterShellHookWindow(IntPtr hwnd);
        [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(int access, bool inherit, int process);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", CharSet = CharSet.Unicode)] public static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder path, ref int length);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern int GetApplicationUserModelId(IntPtr process, ref int length, StringBuilder id);

        public static string ClassOf(IntPtr hwnd)
        {
            var name = new StringBuilder(128);
            return GetClassName(hwnd, name, name.Capacity) > 0 ? name.ToString() : "";
        }

        // ---- Hotkey und Maus-Hook ----
        [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr hwnd, int id, int mods, int vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hwnd, int id);
        public delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, int thread);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] public static extern int GetMessage(out MSG msg, IntPtr hwnd, int min, int max);
        [DllImport("user32.dll")] public static extern bool PostThreadMessage(int thread, int msg, IntPtr w, IntPtr l);

        // ---- GDI ----
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER info, int usage, out IntPtr bits, IntPtr section, int offset);
        [DllImport("gdi32.dll")] public static extern int GetDIBits(IntPtr dc, IntPtr bmp, int start, int lines, byte[] bits, ref BITMAPINFOHEADER info, int usage);
        [DllImport("gdi32.dll", EntryPoint = "GetObjectW")] public static extern int GetObject(IntPtr obj, int size, out BITMAP bmp);

        [DllImport("gdi32.dll")] public static extern int SetStretchBltMode(IntPtr dc, int mode);
        [DllImport("gdi32.dll")] public static extern bool StretchBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, int sw, int sh, int rop);
        [DllImport("gdi32.dll")] public static extern bool GdiFlush();
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);

        // ---- Design ----
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] public static extern int SetWindowTheme(IntPtr hwnd, string app, string ids);

        // ---- Symbole ----
        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr hbitmap); }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern int SHCreateItemFromParsingName(string path, IntPtr ctx, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory item);

        /// <summary>Gibt es dieses Objekt der Windows-Shell, z. B. eine installierte Store-App?</summary>
        public static bool ShellItemExists(string path)
        {
            Guid iid = typeof(IShellItemImageFactory).GUID;
            if (SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out IShellItemImageFactory item) != 0 || item == null) return false;
            Marshal.ReleaseComObject(item);
            return true;
        }

        public const int LOAD_AS_DATAFILE = 0x2, LOAD_AS_IMAGE_RESOURCE = 0x20;
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern IntPtr LoadLibraryEx(string file, IntPtr reserved, int flags);
        [DllImport("kernel32.dll")] public static extern bool FreeLibrary(IntPtr module);
        public delegate bool EnumResNameProc(IntPtr module, IntPtr type, IntPtr name, IntPtr param);
        [DllImport("kernel32.dll", EntryPoint = "EnumResourceNamesW")] public static extern bool EnumResourceNames(IntPtr module, IntPtr type, EnumResNameProc proc, IntPtr param);
        [DllImport("kernel32.dll", EntryPoint = "FindResourceW")] public static extern IntPtr FindResource(IntPtr module, IntPtr name, IntPtr type);
        [DllImport("kernel32.dll")] public static extern IntPtr LoadResource(IntPtr module, IntPtr res);
        [DllImport("kernel32.dll")] public static extern IntPtr LockResource(IntPtr data);
        [DllImport("kernel32.dll")] public static extern int SizeofResource(IntPtr module, IntPtr res);
        [DllImport("user32.dll")] public static extern IntPtr CreateIconFromResourceEx(byte[] bits, int size, bool icon, int version, int w, int h, int flags);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr icon);
        [StructLayout(LayoutKind.Sequential)] public struct ICONINFO { public int IsIcon, X, Y; public IntPtr Mask, Color; }
        [DllImport("user32.dll")] public static extern bool GetIconInfo(IntPtr icon, out ICONINFO info);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct SHFILEINFO
        {
            public IntPtr Icon; public int Index, Attributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string DisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string TypeName;
        }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SHGetFileInfo(string path, int attributes, ref SHFILEINFO info, int size, int flags);
        [DllImport("shell32.dll")] public static extern int SHGetImageList(int list, ref Guid iid, out IntPtr imageList);
        [DllImport("comctl32.dll")] public static extern IntPtr ImageList_GetIcon(IntPtr imageList, int index, int flags);
        [DllImport("shell32.dll", EntryPoint = "#62", CharSet = CharSet.Unicode)]
        public static extern int PickIconDlg(IntPtr owner, StringBuilder path, int capacity, ref int index);

        // ---- Monitore ----
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DISPLAY_DEVICE
        {
            public int Size;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "EnumDisplayDevicesW")] private static extern bool EnumDisplayDevices(string device, int index, ref DISPLAY_DEVICE info, int flags);

        /// <summary>Gerätepfad des Bildschirms (Modell und Anschluss). Der Name DISPLAY1 allein wechselt beim Umstecken.</summary>
        public static string MonitorId(string display)
        {
            var info = new DISPLAY_DEVICE { Size = Marshal.SizeOf<DISPLAY_DEVICE>() };
            return EnumDisplayDevices(display, 0, ref info, 1) ? info.DeviceID : null; // 1 = Gerätepfad statt Treiberkennung
        }

        // ---- DPI ----
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(POINT pt, int flags);
        public static IntPtr GetMonitor(System.Windows.Forms.Screen s) { return MonitorFromPoint(new POINT(s.Bounds.X + s.Bounds.Width / 2, s.Bounds.Y + s.Bounds.Height / 2), 2); }
        [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(IntPtr monitor, int type, out int x, out int y);

        /// <summary>Skalierung des Monitors, auf dem der Punkt liegt (1.0 = 100 %).</summary>
        public static float ScaleAt(Point p)
        {
            try
            {
                IntPtr monitor = MonitorFromPoint(new POINT(p.X, p.Y), 2);
                if (GetDpiForMonitor(monitor, 0, out int x, out _) == 0 && x > 0) return x / 96f;
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f;
        }

        public static bool IsKeyDown(int key) { return (GetAsyncKeyState(key) & 0x8000) != 0; }

        /// <summary>Holt ein Fenster nach vorn, auch wenn der Aufruf aus dem Maus-Hook kam.</summary>
        public static void ForceForeground(IntPtr hwnd)
        {
            if (SetForegroundWindow(hwnd) && GetForegroundWindow() == hwnd) return;
            IntPtr current = GetForegroundWindow();
            int other = current == IntPtr.Zero ? 0 : GetWindowThreadProcessId(current, IntPtr.Zero);
            int me = GetCurrentThreadId();
            if (other == 0 || other == me) return;
            if (!AttachThreadInput(me, other, true)) return;
            try { SetForegroundWindow(hwnd); }
            finally { AttachThreadInput(me, other, false); }
        }
    }
}
