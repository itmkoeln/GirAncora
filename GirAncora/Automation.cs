using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GirAncora
{
    // Schnittstellen aus UIAutomationCore.h; WinForms hat sie auch, gibt sie aber nicht für gezeichnete Unterelemente frei.
    [ComImport, Guid("d6dd68d1-86fd-4332-8666-9abedea2d24c"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IUiaSimple
    {
        int GetProviderOptions();
        [return: MarshalAs(UnmanagedType.IUnknown)] object GetPatternProvider(int pattern);
        [return: MarshalAs(UnmanagedType.Struct)] object GetPropertyValue(int property);
        IUiaSimple GetHostProvider();
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct UiaRect { public double Left, Top, Width, Height; }

    [ComImport, Guid("f7063da8-8359-439c-9297-bbc5299a7d87"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IUiaFragment
    {
        IUiaFragment Navigate(int direction);
        [return: MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_I4)] int[] GetRuntimeId();
        UiaRect GetBoundingRectangle();
        [return: MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_UNKNOWN)] object[] GetEmbeddedFragmentRoots();
        void SetFocus();
        IUiaRoot GetFragmentRoot();
    }

    [ComImport, Guid("620ce2a5-ab8f-40a9-86cb-de3c75599b58"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IUiaRoot
    {
        IUiaFragment ElementProviderFromPoint(double x, double y);
        IUiaFragment GetFocus();
    }

    [ComImport, Guid("54fcb24b-e18e-47a2-b4d3-eccbe77599a2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IUiaInvoke { void Invoke(); }

    [ComImport, Guid("2acad808-b2d4-452d-a407-91ff1ad167b2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IUiaSelectionItem
    {
        void Select();
        void AddToSelection();
        void RemoveFromSelection();
        [return: MarshalAs(UnmanagedType.Bool)] bool GetIsSelected();
        IUiaSimple GetSelectionContainer();
    }

    /// <summary>Das Dock für Screenreader. Inhalt und Aktionen kommen aus den AccessibleObjects des Docks (Kind 0 = Mitte).</summary>
    internal sealed class UiaDock : IUiaSimple, IUiaFragment, IUiaRoot
    {
        private readonly Control _window;
        private readonly Func<int, object> _keyOf;

        public UiaDock(Control window, Func<int, object> keyOf) { _window = window; _keyOf = keyOf; }

        public AccessibleObject Source => _window.AccessibilityObject;
        public UiaEntry Entry(int index) { return index >= 0 && index < Source.GetChildCount() ? new UiaEntry(this, index, _keyOf(index)) : null; }
        public UiaEntry Entry(AccessibleObject child)
        {
            if (child != null) for (int i = 0; i < Source.GetChildCount(); i++) if (Source.GetChild(i).Bounds == child.Bounds) return Entry(i);
            return null;
        }
        public bool Contains(int index, object key) { return index < Source.GetChildCount() && Equals(_keyOf(index), key); }

        public int GetProviderOptions() { return 1 | 0x20; } // im Programm selbst, Aufrufe im Fenster-Thread
        public object GetPatternProvider(int pattern) { return null; }
        public object GetPropertyValue(int property)
        {
            switch (property)
            {
                case Uia.ControlType: return 50008; // Liste
                case Uia.Name: return Source.Name;
                case Uia.HelpText: return Source.Description;
                case Uia.IsKeyboardFocusable: case Uia.IsControlElement: case Uia.IsContentElement: return true;
                default: return null;
            }
        }
        public IUiaSimple GetHostProvider() { return Uia.UiaHostProviderFromHwnd(_window.Handle, out IUiaSimple host) == 0 ? host : null; }

        public IUiaFragment Navigate(int direction) { return direction == 3 ? Entry(0) : direction == 4 ? Entry(Source.GetChildCount() - 1) : null; }
        public int[] GetRuntimeId() { return null; } // liefert das Fenster
        public UiaRect GetBoundingRectangle() { return default(UiaRect); }
        public object[] GetEmbeddedFragmentRoots() { return null; }
        public void SetFocus() { }
        public IUiaRoot GetFragmentRoot() { return this; }

        public IUiaFragment ElementProviderFromPoint(double x, double y)
        {
            AccessibleObject hit = Source.HitTest((int)x, (int)y);
            return hit == null || hit == Source ? (IUiaFragment)this : Entry(hit);
        }
        public IUiaFragment GetFocus() { return Native.GetForegroundWindow() == _window.Handle ? Entry(Source.GetFocused()) : null; }

        /// <summary>Antwort auf WM_GETOBJECT; false: nicht zuständig.</summary>
        public bool Answer(ref Message m)
        {
            if (m.Msg != 0x3D || unchecked((int)(long)m.LParam) != -25) return false;
            m.Result = Uia.UiaReturnRawElementProvider(m.HWnd, m.WParam, m.LParam, this);
            return true;
        }

        public void FocusChanged(int index)
        {
            if (Uia.UiaClientsAreListening() && Entry(index) is UiaEntry entry) Uia.UiaRaiseAutomationEvent(entry, 20005);
        }

        /// <summary>Vorlesen lassen; gibt es ab Windows 10 1709.</summary>
        public void Say(string text)
        {
            if (!Uia.UiaClientsAreListening()) return;
            try { Uia.UiaRaiseNotificationEvent(this, 4, 3, text, "GirAncora"); }
            catch (EntryPointNotFoundException) { }
        }
    }

    internal sealed class UiaEntry : IUiaSimple, IUiaFragment, IUiaInvoke, IUiaSelectionItem
    {
        private readonly UiaDock _dock;
        private readonly int _index;
        private readonly object _key; // Eintrag, zu dem das Element gehört; nach einem Umbau des Docks ist es ungültig

        public UiaEntry(UiaDock dock, int index, object key) { _dock = dock; _index = index; _key = key; }

        private AccessibleObject Source
        {
            get
            {
                if (!_dock.Contains(_index, _key)) throw new COMException("", unchecked((int)0x80040201)); // UIA_E_ELEMENTNOTAVAILABLE
                return _dock.Source.GetChild(_index);
            }
        }
        private bool IsHub => _index == 0;

        public int GetProviderOptions() { return 1 | 0x20; }
        public object GetPatternProvider(int pattern) { return pattern == 10000 || pattern == 10010 && !IsHub ? this : null; }
        public object GetPropertyValue(int property)
        {
            AccessibleObject s = Source;
            switch (property)
            {
                case Uia.ControlType: return IsHub ? 50000 : 50007;
                case Uia.Name: return s.Name;
                case Uia.HelpText: return IsHub ? s.Value : s.Description;
                case Uia.HasKeyboardFocus: return (s.State & AccessibleStates.Focused) != 0;
                case Uia.IsEnabled: case Uia.IsKeyboardFocusable: case Uia.IsControlElement: case Uia.IsContentElement: return true;
                case Uia.IsOffscreen: return false;
                default: return null;
            }
        }
        public IUiaSimple GetHostProvider() { return null; }

        public IUiaFragment Navigate(int direction)
        {
            switch (direction)
            {
                case 0: return _dock;
                case 1: return _dock.Entry(_index + 1);
                case 2: return _dock.Entry(_index - 1);
                default: return null;
            }
        }
        public int[] GetRuntimeId() { return new[] { 3, IsHub ? 0 : RuntimeHelpers.GetHashCode(_key) }; } // 3 = an die Kennung des Fensters anhängen
        public UiaRect GetBoundingRectangle() { Rectangle r = Source.Bounds; return new UiaRect { Left = r.X, Top = r.Y, Width = r.Width, Height = r.Height }; }
        public object[] GetEmbeddedFragmentRoots() { return null; }
        public void SetFocus() { Source.Select(AccessibleSelection.TakeFocus); }
        public IUiaRoot GetFragmentRoot() { return _dock; }

        public void Invoke() { Source.DoDefaultAction(); }
        public void Select() { Source.Select(AccessibleSelection.TakeSelection); }
        public void AddToSelection() { Select(); }
        public void RemoveFromSelection() { }
        public bool GetIsSelected() { return (Source.State & AccessibleStates.Selected) != 0; }
        public IUiaSimple GetSelectionContainer() { return _dock; }
    }

    internal static class Uia
    {
        public const int ControlType = 30003, Name = 30005, HasKeyboardFocus = 30008, IsKeyboardFocusable = 30009, IsEnabled = 30010, HelpText = 30013, IsControlElement = 30016, IsContentElement = 30017, IsOffscreen = 30022;

        [DllImport("UIAutomationCore.dll")] public static extern IntPtr UiaReturnRawElementProvider(IntPtr window, IntPtr w, IntPtr l, [MarshalAs(UnmanagedType.Interface)] IUiaSimple provider);
        [DllImport("UIAutomationCore.dll")] public static extern int UiaHostProviderFromHwnd(IntPtr window, [MarshalAs(UnmanagedType.Interface)] out IUiaSimple provider);
        [DllImport("UIAutomationCore.dll")] public static extern bool UiaClientsAreListening();
        [DllImport("UIAutomationCore.dll")] public static extern int UiaRaiseAutomationEvent([MarshalAs(UnmanagedType.Interface)] IUiaSimple provider, int id);
        [DllImport("UIAutomationCore.dll")] public static extern int UiaRaiseNotificationEvent([MarshalAs(UnmanagedType.Interface)] IUiaSimple provider, int kind, int processing, [MarshalAs(UnmanagedType.BStr)] string text, [MarshalAs(UnmanagedType.BStr)] string activity);
    }
}
