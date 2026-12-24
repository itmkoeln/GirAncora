using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Threading;

namespace GirAncora
{
    internal sealed class MediaInfo
    {
        public string Title = "", Artist = "";
        public bool Playing;
        public Bitmap Cover;
        public bool SameTrack(MediaInfo o) { return o != null && Title == o.Title && Artist == o.Artist; }
    }

    /// <summary>
    /// Was gerade spielt, aus der Mediensteuerung von Windows (ab Windows 10 1809). Bleibt auf diesem PC.
    /// Die Schnittstelle wird direkt aufgerufen; das passende .NET-Paket würde die EXE um rund 25 MB vergrößern.
    /// Zahlen in Call sind die Plätze der Methoden laut Windows.Media.Control.
    /// </summary>
    internal sealed unsafe class MediaWatcher : IDisposable
    {
        private readonly SynchronizationContext _ui;
        private readonly ManualResetEvent _run = new ManualResetEvent(false);
        private volatile bool _closed;
        private IntPtr _manager;
        private long _lastPlaying = -100000;
        private const int PausedMs = 60000; // so lange bleibt Pausiertes stehen, damit man weiterhören kann

        /// <summary>null = es läuft nichts. Nur im UI-Thread lesen.</summary>
        public MediaInfo Current { get; private set; }
        public event Action Changed;

        public MediaWatcher(SynchronizationContext ui) { _ui = ui; }

        private Thread _thread;
        public void Enable(bool on)
        {
            if (on && Environment.OSVersion.Version.Build >= 17763)
            {
                if (_thread == null) { _thread = new Thread(Loop) { IsBackground = true, Name = "Medien" }; _thread.SetApartmentState(ApartmentState.MTA); _thread.Start(); }
                _run.Set();
                return;
            }
            _run.Reset();
            Current = null;
        }

        public void Dispose() { _closed = true; _run.Set(); }

        private void Loop()
        {
            MediaInfo last = null;
            int failed = 0;
            while (!_closed)
            {
                if (!_run.WaitOne(0)) { last = null; _run.WaitOne(); continue; }
                MediaInfo now = null;
                try { now = Read(last); failed = 0; }
                catch (Exception ex) when (ex is COMException || ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is InvalidOperationException || ex is ArgumentException || ex is TimeoutException)
                {
                    Debug.WriteLine("Medien: " + ex.Message);
                    Release(ref _manager); // z. B. nach einem Neustart des Mediendienstes
                    if (++failed > 5) { Post(null); return; } // gibt es hier nicht, etwa auf manchen Servern
                }
                if (now == null ? last != null : !now.SameTrack(last) || now.Playing != last.Playing || now.Cover != last.Cover) Post(now);
                last = now;
                Thread.Sleep(1000);
            }
        }

        private void Post(MediaInfo info) { _ui.Post(_ => { if (_closed || !_run.WaitOne(0)) return; Current = info; Changed?.Invoke(); }, null); }

        private MediaInfo Read(MediaInfo last)
        {
            if (_manager == IntPtr.Zero)
            {
                IntPtr name = IntPtr.Zero, factory = IntPtr.Zero;
                const string id = "Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager";
                try
                {
                    Check(WindowsCreateString(id, id.Length, out name));
                    var iid = new Guid("2050c4ee-11a0-57de-aed7-c97c70338245");
                    Check(RoGetActivationFactory(name, ref iid, out factory));
                    _manager = Await(Call(factory, 6)); // RequestAsync
                }
                finally { Release(ref factory); WindowsDeleteString(name); }
            }
            IntPtr session = Call(_manager, 6), playback = IntPtr.Zero, properties = IntPtr.Zero; // GetCurrentSession
            if (session == IntPtr.Zero) return null;
            try
            {
                playback = Call(session, 9); // GetPlaybackInfo
                int status = 0;
                Check(((delegate* unmanaged[Stdcall]<IntPtr, int*, int>)Slot(playback, 7))(playback, &status));
                bool playing = status == 4;
                long now = Environment.TickCount64;
                if (playing) _lastPlaying = now;
                else if (status != 5 && status != 2 || now - _lastPlaying > PausedMs) return null;

                properties = Await(Call(session, 7)); // TryGetMediaPropertiesAsync
                var info = new MediaInfo { Title = Text(properties, 6).Trim(), Artist = Text(properties, 9).Trim(), Playing = playing };
                if (info.Artist.Length == 0) info.Artist = Text(properties, 8).Trim(); // Interpret des Albums
                if (info.Title.Length == 0) return null;
                // Das Bild kommt oft erst kurz nach dem Titel.
                info.Cover = info.SameTrack(last) && last.Cover != null ? last.Cover : ReadCover(Call(properties, 15));
                return info;
            }
            finally { Release(ref properties); Release(ref playback); Release(ref session); }
        }

        private static Bitmap ReadCover(IntPtr reference)
        {
            if (reference == IntPtr.Zero) return null;
            IntPtr stream = IntPtr.Zero;
            IStream reader = null;
            try
            {
                stream = Await(Call(reference, 6)); // OpenReadAsync
                var iid = new Guid("0000000c-0000-0000-C000-000000000046");
                Check(CreateStreamOverRandomAccessStream(stream, ref iid, out reader));
                using (var data = new MemoryStream())
                {
                    var buffer = new byte[65536];
                    int got = 0;
                    do { reader.Read(buffer, buffer.Length, new IntPtr(&got)); data.Write(buffer, 0, got); } while (got > 0 && data.Length < 16 << 20);
                    if (data.Length == 0) return null;
                    data.Position = 0;
                    using (var raw = new Bitmap(data))
                    {
                        // Quadrat aus der Mitte, klein genug zum schnellen Zeichnen
                        var small = new Bitmap(256, 256, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                        int side = Math.Min(raw.Width, raw.Height);
                        using (Graphics g = Graphics.FromImage(small))
                        {
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                            g.DrawImage(raw, new Rectangle(0, 0, 256, 256), new Rectangle((raw.Width - side) / 2, (raw.Height - side) / 2, side, side), GraphicsUnit.Pixel);
                        }
                        return small;
                    }
                }
            }
            catch (Exception ex) when (ex is COMException || ex is ArgumentException || ex is TimeoutException || ex is IOException || ex is UnauthorizedAccessException || ex is ExternalException) { Debug.WriteLine(ex.Message); return null; }
            finally { if (reader != null) Marshal.ReleaseComObject(reader); Release(ref stream); Release(ref reference); }
        }

        // ------------------------------------------------------------------ Aufrufe

        private static IntPtr Slot(IntPtr obj, int index) { return (*(IntPtr**)obj)[index]; }

        /// <summary>Methode ohne Eingabe, die ein Objekt liefert.</summary>
        private static IntPtr Call(IntPtr obj, int index)
        {
            IntPtr result = IntPtr.Zero;
            Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, int>)Slot(obj, index))(obj, &result));
            return result;
        }

        private static string Text(IntPtr obj, int index)
        {
            IntPtr s = Call(obj, index);
            try { IntPtr p = WindowsGetStringRawBuffer(s, out int length); return p == IntPtr.Zero ? "" : Marshal.PtrToStringUni(p, length); }
            finally { WindowsDeleteString(s); }
        }

        /// <summary>Wartet auf ein IAsyncOperation und gibt es frei.</summary>
        private static IntPtr Await(IntPtr operation)
        {
            if (operation == IntPtr.Zero) throw new InvalidOperationException();
            IntPtr info = IntPtr.Zero;
            try
            {
                var iid = new Guid("00000036-0000-0000-C000-000000000046"); // IAsyncInfo
                Check(Marshal.QueryInterface(operation, in iid, out info));
                for (int i = 0; i < 400; i++)
                {
                    int status = 0;
                    Check(((delegate* unmanaged[Stdcall]<IntPtr, int*, int>)Slot(info, 7))(info, &status));
                    if (status == 1) return Call(operation, 8); // GetResults
                    if (status != 0) throw new InvalidOperationException("Status " + status);
                    Thread.Sleep(5);
                }
                throw new TimeoutException();
            }
            finally { Release(ref info); Release(ref operation); }
        }

        private static void Check(int result) { if (result < 0) throw new COMException("0x" + result.ToString("X8"), result); }
        private static void Release(ref IntPtr p) { if (p != IntPtr.Zero) Marshal.Release(p); p = IntPtr.Zero; }

        [DllImport("combase.dll", CharSet = CharSet.Unicode)] private static extern int WindowsCreateString(string text, int length, out IntPtr result);
        [DllImport("combase.dll")] private static extern int WindowsDeleteString(IntPtr s);
        [DllImport("combase.dll")] private static extern IntPtr WindowsGetStringRawBuffer(IntPtr s, out int length);
        [DllImport("combase.dll")] private static extern int RoGetActivationFactory(IntPtr name, ref Guid iid, out IntPtr factory);
        [DllImport("shcore.dll")] private static extern int CreateStreamOverRandomAccessStream(IntPtr stream, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IStream result);
    }
}
