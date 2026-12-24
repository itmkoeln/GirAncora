using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Systemweite Tastenkombinationen, unterschieden nach einer Nummer.</summary>
    internal sealed class HotkeyWindow : NativeWindow, IDisposable
    {
        public event Action<int> Pressed;
        private readonly System.Collections.Generic.HashSet<int> _registered = new System.Collections.Generic.HashSet<int>();

        public HotkeyWindow() { CreateHandle(new CreateParams()); }

        public bool Register(int id, Shortcut shortcut)
        {
            if (_registered.Remove(id)) Native.UnregisterHotKey(Handle, id);
            if (shortcut.IsEmpty) return true;
            int mods = 0x4000; // MOD_NOREPEAT
            if ((shortcut.Keys & Keys.Alt) != 0) mods |= 1;
            if ((shortcut.Keys & Keys.Control) != 0) mods |= 2;
            if ((shortcut.Keys & Keys.Shift) != 0) mods |= 4;
            if (shortcut.Win) mods |= 8;
            if (!Native.RegisterHotKey(Handle, id, mods, (int)shortcut.Key)) return false;
            _registered.Add(id);
            return true;
        }

        public void Unregister()
        {
            foreach (int id in _registered) Native.UnregisterHotKey(Handle, id);
            _registered.Clear();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY) Pressed?.Invoke((int)m.WParam);
            base.WndProc(ref m);
        }

        public void Dispose() { Unregister(); DestroyHandle(); }
    }

    /// <summary>
    /// Mittlere Maustaste systemweit. Der Hook läuft in einem eigenen Thread,
    /// damit die Maus auch dann flüssig bleibt, wenn das Dock gerade zeichnet.
    /// </summary>
    internal sealed class MiddleMouseHook : IDisposable
    {
        private static readonly IntPtr Own = new IntPtr(0x47414E43); // selbst erzeugte Klicks nicht noch einmal abfangen
        private const int HoldMs = 220;
        private readonly bool _needCtrl, _gesture;
        private readonly Action _pressed, _released;
        private System.Threading.Timer _hold;
        private volatile bool _holding;
        private readonly SynchronizationContext _ui;
        private readonly Thread _thread;
        private int _threadId;
        private IntPtr _hook;
        private bool _swallowUp;

        /// <summary>Mit released: pressed erst nach kurzem Halten, released beim Loslassen; ein kurzer Klick geht normal weiter.</summary>
        public MiddleMouseHook(bool needCtrl, SynchronizationContext ui, Action pressed, Action released = null)
        {
            _needCtrl = needCtrl; _ui = ui; _pressed = pressed; _released = released; _gesture = released != null;
            using (var ready = new ManualResetEvent(false))
            {
                _thread = new Thread(() => Run(ready)) { IsBackground = true, Name = "Maus-Hook" };
                _thread.Start();
                ready.WaitOne();
            }
        }

        private void Run(ManualResetEvent ready)
        {
            _threadId = Native.GetCurrentThreadId();
            Native.HookProc proc = OnMouse;
            _hook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, proc, Native.GetModuleHandle(null), 0);
            ready.Set();
            while (Native.GetMessage(out _, IntPtr.Zero, 0, 0) > 0) { }
            if (_hook != IntPtr.Zero) Native.UnhookWindowsHookEx(_hook);
            GC.KeepAlive(proc);
        }

        private IntPtr OnMouse(int code, IntPtr wParam, IntPtr lParam)
        {
            if (code >= 0 && Marshal.ReadIntPtr(lParam, 24 - (IntPtr.Size == 4 ? 4 : 0)) != Own)
            {
                int msg = (int)wParam;
                if (msg == Native.WM_MBUTTONDOWN && (!_needCtrl || Native.IsKeyDown(Native.VK_CONTROL)))
                {
                    _swallowUp = true;
                    if (_gesture)
                    {
                        _holding = false;
                        _hold?.Dispose();
                        _hold = new System.Threading.Timer(_ => { if (!_swallowUp) return; _holding = true; _ui.Post(x => _pressed(), null); }, null, HoldMs, Timeout.Infinite);
                        return new IntPtr(1);
                    }
                    _ui.Post(_ => _pressed(), null);
                    return new IntPtr(1);
                }
                if (msg == Native.WM_MBUTTONUP && _swallowUp) 
                {
                    _swallowUp = false;
                    if (_gesture)
                    {
                        _hold?.Dispose();
                        if (_holding) _ui.Post(_ => _released(), null);
                        else ThreadPool.QueueUserWorkItem(_ => { Native.mouse_event(0x20, 0, 0, 0, Own); Native.mouse_event(0x40, 0, 0, 0, Own); }); // war ein gewöhnlicher Mittelklick
                    }
                    return new IntPtr(1);
                }
            }
            return Native.CallNextHookEx(_hook, code, wParam, lParam);
        }

        public void Dispose()
        {
            Native.PostThreadMessage(_threadId, Native.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
            _thread.Join(1000);
        }
    }

    /// <summary>Löst aus, wenn der Mauszeiger kurz am Bildschirmrand verweilt.</summary>
    internal sealed class EdgeWatcher : IDisposable
    {
        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 80 };
        private readonly EdgeMode _mode;
        private int _ticks;

        public EdgeWatcher(EdgeMode mode, Action reached)
        {
            _mode = mode;
            _timer.Tick += (s, e) =>
            {
                if (!AtEdge(Cursor.Position)) { _ticks = 0; return; }
                if (++_ticks == 4) reached(); // etwa 0,3 s; danach erst wieder nach Verlassen des Rands
            };
            _timer.Start();
        }

        private bool AtEdge(Point p)
        {
            Rectangle r = SystemInformation.VirtualScreen;
            bool any = _mode == EdgeMode.Any;
            return (any || _mode == EdgeMode.Left) && p.X <= r.Left
                || (any || _mode == EdgeMode.Right) && p.X >= r.Right - 1
                || (any || _mode == EdgeMode.Top) && p.Y <= r.Top
                || (any || _mode == EdgeMode.Bottom) && p.Y >= r.Bottom - 1;
        }

        public void Dispose() { _timer.Dispose(); }
    }
}
