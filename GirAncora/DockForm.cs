using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Das Dockfenster: Anzeige, Navigation, Animation und Eingaben.</summary>
    internal sealed partial class DockForm : Form
    {
        private const int MaxLiveEntries = 60;
        private const float ClickMs = 620;

        private sealed class Cell
        {
            public float Appear = 1; // 0..1 beim Auffächern
            public DockItem Item;
            public PointF Pos;   // relativ zur Dockmitte, wie gezeichnet
            public PointF Home;  // ohne Ausweichen; danach richtet sich die Maus, sonst würde das Symbol unter ihr flackern
            public Spring Zoom;  // Vergrößerung unter dem Mauszeiger; 1 = ganz, federt kurz darüber hinaus
            public Spring Near;  // 0..1, wie sehr es seine Nachbarn verdrängt
            public float Press;  // 0..1, eingedrückt
            public long Moved = -1;   // seit wann der Zeiger darauf steht, für die kleine Bewegung
            public long Clicked = -1; // Zeitpunkt des Klicks für Federn und Ring
        }

        private readonly DockConfig _config;
        private readonly IconLoader _icons;
        private readonly FramePacer _anim;
        private readonly Timer _watch = new Timer { Interval = 60 };
        private readonly ContextMenuStrip _menu = new ContextMenuStrip();
        private readonly Stopwatch _clock = Stopwatch.StartNew();

        private readonly List<DockItem> _path = new List<DockItem>();
        private readonly List<Cell> _cells = new List<Cell>();
        private DockLayout _layout;
        private LayeredSurface _surface;
        private Bitmap _background;
        private float _dpi = 1, _scale = 1;
        private Point _center;
        private double _rotation, _targetRotation, _turnSpeed;
        private Cell _labelFor;      // Beschriftung, die gerade einschwebt
        private float _labelIn = 1;
        private float _open;         // 0..1, Dock erscheint
        private float _enter = 1;    // 0..1, neuer Inhalt erscheint, während die Fläche stehen bleibt
        private SizeF _fromExtent;   // vorige Größe der Fläche
        private long _lastTick;

        private Cell _hot;          // unter der Maus oder per Tastatur gewählt
        private bool _hubHot, _keyboardFocus;
        private Point _mouseAtKey; // Mauszeiger bei der letzten Auswahl per Tastatur
        private readonly BackdropProbe _probe = new BackdropProbe();
        private Palette _colors;
        private float _opacity;      // Deckkraft der Dockfläche, genau wie eingestellt
        private float _hubOpacity;   // Mitte: mindestens so deckend, dass Text lesbar bleibt
        private bool _labelPlates;   // dauerhafte Beschriftungen brauchen eine eigene Fläche
        private Color[] _visibleBack = new Color[0]; // hellste und dunkelste sichtbare Farbe der Dockfläche
        private int? _previewOpacity;
        private bool _opacityChanged;
        private string _hint;
        private DateTime _hintUntil;
        private bool _strongBorder;  // Rand muss sich deutlicher vom Hintergrund abheben
        private bool _menuOpen, _buttonWasDown;
        private Point _anchor;       // gewünschte Mitte; _center kann abweichen, damit alles auf den Bildschirm passt
        private ShortcutMap _shortcuts;
        private IntPtr _lastForeground;
        private DateTime _probeAt = DateTime.MaxValue;
        private bool _hideWhenDone;
        private string _search = "";
        private bool _suspended;          // wegen Vollbild ausgeblendet
        private IntPtr _allowedOver;      // Vollbildfenster, über dem das Dock ausdrücklich geöffnet wurde
        private DockItem _offer;          // zuletzt gestartete App, die noch nicht im Dock liegt
        private DateTime _offerUntil;
        private DateTime _searchTime;

        private Cell _pressed, _dropTarget;
        private bool _pressedHub, _dragging, _movingDock;
        private Point _pressPoint, _pressCenter;
        private PointF _ghost;

        public event Action SettingsRequested;
        /// <summary>Einstellungen gleich auf dieser Seite öffnen.</summary>
        public event Action<string> SettingsPageRequested;
        public event Action ExitRequested;
        public bool DialogOpen => _dialogOpen;
        private static bool _dialogOpen; // gilt für alle Docks gemeinsam

        public DockForm(DockConfig config, IconLoader icons, System.Threading.SynchronizationContext ui)
        {
            _config = config;
            _icons = icons;
            _icons.Loaded += Redraw;
            _dockId = Local.ActiveDock ?? "";
            if (!_config.DockIds().Contains(_dockId)) _dockId = _config.DefaultId; // gelöscht, oder es gibt nur Firmen-Docks
            _path.Add(Root);
            _shortcuts = new ShortcutMap(S.Shortcuts);
            ReadColors();
            ThemedControls.Style(_menu);

            Text = "GirAncora";
            Icon = TrayApp.AppIcon;
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            AllowDrop = true;

            _anim = new FramePacer(ui);
            _anim.Tick += Animate;
            _watch.Tick += (s, e) => { WatchOutsideClick(); WatchPointer(); TickLive(); };
            _liveTimer.Tick += (s, e) => { TickLive(); if (_liveOn && !_anim.Enabled) Render(); };
            _longPress.Tick += (s, e) => OnLongPress();
            _fan.Tick += (s, e) => OpenFan();
            _attention.Changed += AttentionChanged;
            _media = _media ?? new MediaWatcher(ui);
            _media.Changed += Redraw;
            DriveWatch.Changed += DrivesChanged;
            DriveWatch.Arrived += DriveArrived;
            ServerWatch.Changed += ReachChanged;
            SharedShelf.Changed += Redraw; Times.Changed += Redraw;
            DisplaysOn(true);
            Storms.Changed += AgendaChanged; NewsTools.Changed += Redraw;
            ItemRules.Changed += ItemRulesChanged;
            Alarms.Tick += TimerTick;
            Weather.Changed += AgendaChanged;
            Agenda.Changed += AgendaChanged;
            TaskStore.Changed += AgendaChanged;
            _menu.Closed += (s, e) => { _menuOpen = false; _menuClosed = DateTime.UtcNow; _giveBackAt = DateTime.UtcNow.AddMilliseconds(400); };
            IntPtr force = Handle; // Fenster sofort anlegen, damit Post/Invoke von Anfang an funktionieren
        }

        private Settings S => _previewSettings ?? _config.Settings;
        private Settings _previewSettings;
        private string _dockId;          // gezeigtes Dock, "" = Standard-Dock
        private string _nextDock;        // Wunsch der Automatik, solange das Dock gerade benutzt wird
        private int _wheel;
        private readonly SequenceRunner _runner = new SequenceRunner();
        private DateTime _resumeAt;      // Bildschirmfoto: so lange ausgeblendet bleiben
        private DockItem Root => _config.RootOf(_dockId);
        private bool ManyDocks => _config.DockIds().Count > 1;
        private static LocalState Local => LocalState.Current;
        private DockItem Current => _path[_path.Count - 1];
        private bool InLiveFolder => Current.Kind == ItemKind.LiveFolder;
        private bool Searching => _search.Length > 0;
        private bool _searchMode;        // Suche ist geöffnet; erst dann zählen getippte Zeichen
        /// <summary>Beim dauerhaft offenen Dock öffnet die Mitte die Suche, sonst schließt sie das Dock.</summary>
        private bool HubSearches => S.AlwaysOpen && _path.Count == 1;
        private bool HasFocus => Native.GetForegroundWindow() == Handle;
        private IntPtr _giveBack;        // Fenster, das nach dem Menü wieder aktiv wird
        private DateTime _giveBackAt;
        /// <summary>Ansichten, deren Einträge nicht zum Dock gehören: Ordnerinhalt, Suchtreffer, Fensterliste.</summary>
        private bool ReadOnlyView => S.DockLocked || GuestMode.On || InLiveFolder || Searching || Managed || Current.Kind == ItemKind.WindowList || Current.Kind == ItemKind.InfoList;
        // Terminlisten nennen Titel nur unter der Maus, auch wenn Beschriftungen sonst immer an sind.
        private LabelMode Labels => Current.Kind == ItemKind.InfoList && !Searching ? LabelMode.Hover : Current.Kind == ItemKind.WindowList && !Searching ? LabelMode.Always : Presenting.On && S.Labels == LabelMode.Always ? LabelMode.Hover : S.Labels;
        // Über Remotedesktop kostet jede Animation Bandbreite, deshalb dort aus.
        private bool UseAnimation => S.Animations && !States.Saving && !SystemInformation.TerminalServerSession;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_TOPMOST
                    | 0x08000000; // WS_EX_NOACTIVATE: Windows gibt dem Dock nie von sich aus den Fokus, etwa wenn ein anderes Fenster schließt
                return p;
            }
        }

        // ------------------------------------------------------------------ Design und Glas

        private DockDesign? _previewDesign;
        private DockDesign Design => _colors != null && _colors.HighContrast ? DockDesign.Standard : _previewDesign ?? OwnLook?.Design ?? (Mood.NightLook ? S.NightDesign : S.Design);
        /// <summary>Design, auf dem ein selbst gestaltetes beruht; sonst dasselbe wie Design.</summary>
        private DockDesign Basis => OwnDesigns.BaseOf(Design);
        /// <summary>Das gezeigte Dock, falls es ein eigenes Design hat.</summary>
        public DockPage OwnLook => _config.Pages.FirstOrDefault(d => d.Id == _dockId && d.Design != null);
        /// <summary>Firmen-Dock: ansehen und starten, aber nicht ändern.</summary>
        private bool Managed => Policy.Current.Docks.Any(d => d.Id == _dockId) || Policy.Current.IsOff(Policy.CustomItems);
        private static bool IsManaged(DockItem item) { return Policy.Current.IsOff(Policy.CustomItems) || Policy.Current.Docks.Any(d => AllItems(d.Root).Contains(item)); }
        private int Opacity100
        {
            get => _previewOpacity ?? OwnLook?.EffectiveOpacity ?? (Mood.NightLook ? S.NightOpacity : S.BackOpacity);
            set { if (OwnLook != null) OwnLook.Opacity = value; else if (Mood.NightLook) S.NightOpacity = value; else S.BackOpacity = value; }
        }
        private Backdrop _backdrop;   // unscharfer Bildschirm hinter dem Dock; null = ohne Glas
        private DateTime _backdropAt;
        private bool _backdropBusy;
        private bool Magnifies => Designs.Magnifies(Design);

        private void ReadColors()
        {
            Palette p = Palette.Read(S);
            StartFade();
            _colors = p; // Design fragt den Kontrastmodus ab
            ThemedControls.Current = p.HighContrast || S.PlainWindows ? p : Designs.IsXp(Design) ? Xp.Of(Design).Windows() : WindowSkin.For(Design, p.Dark) ?? p;
            _colors = Designs.Colors(p, Design);
        }

        private const float FadeMs = 420;
        private Bitmap _fadeFrom;
        private long _fadeAt;
        private DockDesign? _drawn;

        /// <summary>Hält das letzte Bild fest, wenn gleich ein anderes Design kommt; Render blendet es aus.</summary>
        private void StartFade()
        {
            bool changed = _drawn is DockDesign before && before != Design;
            _drawn = Design;
            if (!changed || !S.DesignFade || !UseAnimation || !Visible || _open < 1 || _surface == null) return;
            _fadeFrom?.Dispose();
            _fadeFrom = _surface.Copy();
            _fadeAt = _clock.ElapsedMilliseconds;
            StartAnimation();
        }

        private void DrawFade(Graphics g)
        {
            if (_fadeFrom == null) return;
            float t = (_clock.ElapsedMilliseconds - _fadeAt) / FadeMs;
            if (t >= 1) { _fadeFrom.Dispose(); _fadeFrom = null; return; }
            using (var attr = new ImageAttributes())
            {
                attr.SetColorMatrix(new ColorMatrix { Matrix33 = (1 - t) * (1 - t) });
                int w = _fadeFrom.Width, h = _fadeFrom.Height;
                g.ResetTransform();
                g.DrawImage(_fadeFrom, new Rectangle((_surface.Size.Width - w) / 2, (_surface.Size.Height - h) / 2, w, h), 0, 0, w, h, GraphicsUnit.Pixel, attr);
            }
        }

        /// <summary>Glas bleibt nur aktuell, wenn Windows das Dock aus der Aufnahme heraushält; sonst nur für ein Dock, das kurz erscheint.</summary>
        private bool WantsGlass => Designs.IsGlass(Design) && Backdrop.Possible && (Backdrop.Live || !S.AlwaysOpen);

        /// <summary>Vor dem Anzeigen: einfache Aufnahme, das Dock ist ja noch nicht zu sehen.</summary>
        private void CaptureBeforeShow(Point center)
        {
            _backdrop?.Dispose();
            _backdrop = WantsGlass && !Visible ? Backdrop.Capture(Screen.FromPoint(center).Bounds, IntPtr.Zero) : null;
            _backdropAt = DateTime.UtcNow.AddMilliseconds(500);
        }

        /// <summary>Während das Dock zu sehen ist: im Hintergrund neu aufnehmen; gezeichnet wird nur bei Änderungen.</summary>
        private void RefreshBackdrop(bool now = false)
        {
            if (!WantsGlass) { if (_backdrop != null) { _backdrop.Dispose(); _backdrop = null; CheckVisibility(); Render(); } return; }
            if (!Backdrop.Live || _backdropBusy || !Visible || !now && DateTime.UtcNow < _backdropAt || _anim.Enabled && !_movingDock && !now) return;
            _backdropBusy = true;
            Rectangle area;
            if (_movingDock) area = SystemInformation.VirtualScreen; // beim Verschieben alles, damit nichts nachhängt
            else
            {
                Rectangle near = DockBounds;
                near.Inflate((int)(80 * _scale), (int)(80 * _scale));
                area = Rectangle.Intersect(near, SystemInformation.VirtualScreen);
            }
            IntPtr self = Handle;
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                Backdrop fresh = null;
                try { fresh = Backdrop.Capture(area, self); }
                catch (Exception ex) { Debug.WriteLine(ex.Message); }
                Post(() =>
                {
                    _backdropBusy = false;
                    _backdropAt = DateTime.UtcNow.AddMilliseconds(SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline ? 2500 : 700);
                    if (fresh == null) return;
                    if (fresh.SameAs(_backdrop) || _movingDock && !fresh.Area.Contains(SystemInformation.VirtualScreen)) { fresh.Dispose(); return; }
                    _backdrop?.Dispose();
                    _backdrop = fresh;
                    CheckVisibility();
                    Render();
                });
            });
        }

        /// <summary>Vorher und nachher: zeigt das Dock mit Werten aus dem offenen Einstellungsfenster; null = gespeicherter Stand.</summary>
        public void PreviewSettings(Settings settings)
        {
            if (_previewSettings == settings) return;
            _previewSettings = settings;
            SettingsChanged();
        }

        /// <summary>Zeigt ein Design an, ohne es zu übernehmen; null stellt das gespeicherte wieder her.</summary>
        public void PreviewDesign(DockDesign? design)
        {
            _previewDesign = design;
            ReadColors();
            if (!Visible) return;
            CheckVisibility();
            RefreshBackdrop(true);
            Render();
            StartAnimation();
        }

        protected override bool ShowWithoutActivation => true;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_DPICHANGED) return; // Größe wird hier selbst berechnet
            if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } // WM_MOUSEACTIVATE: Klick ausführen, ohne dem anderen Programm den Fokus zu nehmen
            if (m.Msg == 0x46 && !_mayRise && IsHandleCreated && OnDesktop) // WM_WINDOWPOSCHANGING
            {
                var pos = System.Runtime.InteropServices.Marshal.PtrToStructure<Native.WINDOWPOS>(m.LParam);
                if ((pos.Flags & 0x4) == 0 && pos.InsertAfter != new IntPtr(1)) { pos.InsertAfter = new IntPtr(1); System.Runtime.InteropServices.Marshal.StructureToPtr(pos, m.LParam, false); }
            }
            if (m.Msg == 0x219) DriveWatch.Touch(); // WM_DEVICECHANGE
            if (Automation.Answer(ref m)) return;
            base.WndProc(ref m);
            if (m.Msg == 0x47 && !_mayRise && !_guarding && Visible && OnDesktop) GuardLayer(m.LParam); // WM_WINDOWPOSCHANGED
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _anim.Dispose(); _fan.Dispose(); _liveTimer.Dispose(); _dwell.Dispose(); _watch.Dispose(); _longPress.Dispose(); _menu.Dispose(); _attention.Dispose(); _media.Changed -= Redraw; ServerWatch.Changed -= ReachChanged; SharedShelf.Changed -= Redraw; Times.Changed -= Redraw; DisplaysOn(false); Storms.Changed -= AgendaChanged; ItemRules.Changed -= ItemRulesChanged; DriveWatch.Changed -= DrivesChanged; DriveWatch.Arrived -= DriveArrived; _icons.Loaded -= Redraw; Alarms.Tick -= TimerTick; Weather.Changed -= AgendaChanged; Agenda.Changed -= AgendaChanged; TaskStore.Changed -= AgendaChanged;
                _surface?.Dispose(); _background?.Dispose(); _backdrop?.Dispose(); _fadeFrom?.Dispose(); DropLeaf();
                foreach (Bitmap glow in _glows.Values) glow.Dispose();
            }
            base.Dispose(disposing);
        }

        // ------------------------------------------------------------------ Anzeigen und Verbergen

        public void Toggle()
        {
            if (DialogOpen) return;
            if (_suspended) _allowedOver = Native.GetForegroundWindow(); // bewusst über dem Vollbild geöffnet
            if (!Visible) ShowDock(true);
            else if (!OnDesktop) HideDock();
            // Auf der Desktop-Ebene holt der Auslöser das Dock nach vorn und schickt es wieder nach hinten.
            else if (_raised) { SendBehind(); Native.SetForegroundWindow(_previousWindow); } // Fokus zurückgeben
            else BringToFront();
        }

        private bool OnDesktop => S.AlwaysOpen && S.Layer == DockLayer.Desktop;

        private bool _raised;            // Desktop-Ebene: gerade nach vorn geholt
        private IntPtr _previousWindow;  // Fenster, das davor aktiv war

        private bool _guarding;

        /// <summary>Hat Windows das Dock ungefragt angehoben, kommt es noch vor dem nächsten Bild zurück. Ins Protokoll nur Fensterklassen, keine Titel.</summary>
        private void GuardLayer(IntPtr info)
        {
            if ((Native.GetWindowLong(Handle, -20) & 0x8) == 0 && !CoversProgram()) return;
            _guarding = true;
            try
            {
                Native.SendBehind(Handle);
                var pos = System.Runtime.InteropServices.Marshal.PtrToStructure<Native.WINDOWPOS>(info);
                LayerLog.Write($"angehoben: Flags {pos.Flags:X}, nach {pos.InsertAfter} {Native.ClassOf(pos.InsertAfter)}, aktiv {Native.ClassOf(Native.GetForegroundWindow())}, Monitor {Monitors.NumberOf(Screen.FromPoint(_center))}");
            }
            finally { _guarding = false; }
        }

        private void SendBehind()
        {
            _raised = _mayRise = false;
            // Liegt es schon hinten, nichts anfassen: Jedes Umsortieren kann es kurz aufblitzen lassen.
            if ((Native.GetWindowLong(Handle, -20) & 0x8) != 0 || CoversProgram()) Native.SendBehind(Handle);
        }

        /// <summary>Liegt unter dem Dock, noch vor dem Desktop, ein Programmfenster?</summary>
        private bool CoversProgram()
        {
            int left = 3000;
            for (IntPtr h = Native.GetWindow(Handle, 2); h != IntPtr.Zero && left-- > 0; h = Native.GetWindow(h, 2))
            {
                if (!Native.IsWindowVisible(h) || Native.IsIconic(h)) continue;
                if (IsDesktop(h)) return false;
                if (AppWindows.IsAppWindow(h)) return true;
            }
            return false;
        }

        private bool _mayRise = true; // Desktop-Ebene: sonst hebt Windows das Dock bei jedem ungefragten Fokuswechsel nach oben

        private void BringToFront(bool force = true)
        {
            IntPtr front = Native.GetForegroundWindow();
            if (front != Handle) _previousWindow = front;
            _raised = true;
            StayOnTop();
            if (force) TakeFocus();
            _lastForeground = Native.GetForegroundWindow();
        }

        /// <summary>
        /// Der Desktop ist aktiv. Hoch muss das Dock nur, wenn der Desktop es wirklich verdeckt (Win+D); aktiv wird er auch kurz,
        /// wenn eine Benachrichtigung oder ein Fenster verschwindet, und dann läge das Dock sonst über allen Programmen.
        /// </summary>
        private void FollowDesktop()
        {
            // Auch ein schon angehobenes Dock: Windows legt den Desktop bei Win+D mitunter erst danach darüber.
            if (DesktopAbove() && IsDesktop(TopAt(_center))) { StayOnTop(); return; }
            if (!_mayRise || _raised) return;
            // Sind rund ums Dock wieder Programme zu sehen, gehört es dahinter.
            Rectangle b = DockBounds;
            foreach (Point corner in new[] { new Point(b.Left + 2, b.Top + 2), new Point(b.Right - 3, b.Top + 2), new Point(b.Left + 2, b.Bottom - 3), new Point(b.Right - 3, b.Bottom - 3) })
            {
                IntPtr top = TopAt(corner);
                if (top != IntPtr.Zero && top != Handle && !IsDesktop(top) && AppWindows.IsAppWindow(top)) { SendBehind(); return; }
            }
        }

        /// <summary>Liegt der Desktop in der Fensterreihenfolge über dem Dock?</summary>
        private bool DesktopAbove()
        {
            int left = 3000;
            for (IntPtr h = Native.GetWindow(Handle, 3); h != IntPtr.Zero && left-- > 0; h = Native.GetWindow(h, 3))
                if (Native.IsWindowVisible(h) && IsDesktop(h) && Native.GetWindowRect(h, out Native.RECT r) && Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom).Contains(_center)) return true;
            return false;
        }

        private static IntPtr TopAt(Point p) { return Native.GetAncestor(Native.WindowFromPoint(new Native.POINT(p.X, p.Y)), 2); }
        private static bool IsDesktop(IntPtr window) { if (window == IntPtr.Zero) return false; string name = Native.ClassOf(window); return name == "Progman" || name == "WorkerW"; }

        /// <summary>
        /// Ordnet das Dock passend zum gerade aktiven Fenster ein. Auf der Desktop-Ebene liegt es
        /// hinter allem; zeigt Windows den Desktop (Win+D), muss es kurz "oberstes" sein, weil
        /// Windows sonst den Desktop darüberlegt.
        /// </summary>
        private void ApplyLayer(IntPtr front)
        {
            if (!OnDesktop) { StayOnTop(); return; }
            if (front == Handle) return; // wird gerade benutzt
            switch (Native.ClassOf(front))
            {
                case "Progman": case "WorkerW": FollowDesktop(); break;
                case "Shell_TrayWnd": case "Shell_SecondaryTrayWnd": case "": break; // Taskleiste: Zustand beibehalten
                default: SendBehind(); break;
            }
        }

        /// <summary>
        /// atMouse: Der Auslöser kam von Tastatur oder Maus, nicht aus dem Infobereich.
        /// quiet: Start mit Windows; anzeigen, ohne anderen Programmen den Fokus zu nehmen.
        /// </summary>
        public void ShowDock(bool atMouse = false, bool quiet = false)
        {
            if (DialogOpen) return;
            if (Visible) { BringToFront(); return; }
            ShowAt(InitialCenter(atMouse), quiet);
        }

        public void ShowDockAt(Point center, Rectangle beside = default) { if (DialogOpen || Visible) return; _visiting = true; _besideNext = beside; ShowAt(center, false); _visiting = false; }
        private Rectangle _beside, _besideNext; // Mini-Dock, das frei bleiben soll
        private bool _visiting; // am Griff geöffnet: Der gewohnte Platz bleibt gemerkt

        private Point InitialCenter(bool atMouse)
        {
            Point mouse = Cursor.Position;
            if (Slot != null) return S.OpenAt == OpenPosition.Mouse && atMouse && Screen.FromPoint(mouse).DeviceName == Home.DeviceName ? mouse : SlotCenter();
            if (S.OpenAt == OpenPosition.Mouse && atMouse) return mouse;
            if (S.OpenAt == OpenPosition.Last && Local.LastX.HasValue && Local.LastY.HasValue)
            {
                var last = new Point(Local.LastX.Value, Local.LastY.Value);
                if (Screen.AllScreens.Any(s => s.Bounds.Contains(last))) return last; // Monitor noch da?
            }
            Rectangle r = (S.OpenAt == OpenPosition.Last ? Screen.PrimaryScreen : Screen.FromPoint(mouse)).WorkingArea;
            return new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
        }

        // ------------------------------------------------------------------ Fester Monitor

        /// <summary>Gesetzt, wenn Docks auf mehreren Monitoren liegen; null = das eine, frei bewegliche Dock.</summary>
        public MonitorDock Slot { get; private set; }
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public DockGroup Group { get; set; }
        public string DockId => _dockId;
        public Point Center => _anchor;
        public bool IsGuest => Slot != null && Slot.Guest;
        /// <summary>Monitor, zu dem dieses Dock gehört.</summary>
        public Screen Home => Slot == null ? Screen.FromPoint(_anchor) : Slot.Guest ? Screen.PrimaryScreen : Monitors.Find(Slot.Key) ?? Screen.PrimaryScreen;

        private Point SlotCenter() { return IsGuest && Group != null ? Group.GuestCenter(this) : Slot.Center(Home.Bounds); }

        public void Assign(MonitorDock slot)
        {
            if (Slot == slot) return;
            Slot = slot;
            _dockId = slot?.Dock ?? Local.ActiveDock ?? "";
            ReloadDock();
        }

        /// <summary>In den Einstellungen wurde diesem Monitor ein anderes Dock zugeteilt.</summary>
        public void SyncSlot()
        {
            string id = Slot?.Dock ?? Local.ActiveDock ?? "";
            if (Slot == null || id == _dockId || !_config.DockIds().Contains(id)) return;
            _dockId = id;
            ReloadDock();
        }

        public void GoHome() { if (Slot == null) return; _anchor = SlotCenter(); if (Visible) { Rebuild(); RefreshBackdrop(true); Render(); } }

        /// <summary>Ein anderes Dock hat den gemeinsamen Inhalt geändert.</summary>
        public void ContentChanged()
        {
            if (!_config.DockIds().Contains(_dockId) || _path[0] != Root) { ReloadDock(); return; }
            if (_path.Count > 1 || Searching || _dragging) return;
            if (!Visible) return;
            ReadColors();
            Rebuild();
            Render();
        }

        private void RememberPosition()
        {
            if (Slot != null)
            {
                Screen now = Screen.FromPoint(_anchor);
                if (now.DeviceName != Home.DeviceName) { Group?.Moved(this, _anchor); return; }
                if (IsGuest || S.OpenAt == OpenPosition.Mouse) return;
                double x = Slot.X, y = Slot.Y;
                Slot.Remember(_anchor, now.Bounds);
                if (Slot.X != x || Slot.Y != y) Local.Save();
                return;
            }
            if (Local.LastX == _anchor.X && Local.LastY == _anchor.Y) return;
            Local.LastX = _anchor.X;
            Local.LastY = _anchor.Y;
            Local.Save();
        }

        /// <summary>Auflösung, Taskleiste oder Monitore haben sich geändert.</summary>
        public void ScreensChanged()
        {
            if (!Visible) return;
            if (Slot != null) { GoHome(); return; }
            // Ist der Monitor weg, auf den Hauptmonitor; kommt er wieder, zurück an den alten Platz.
            bool here = Screen.AllScreens.Any(s => s.Bounds.Contains(_anchor)), away = _away;
            _away = !here || away && !Screen.AllScreens.Any(s => Local.LastX.HasValue && Local.LastY.HasValue && s.Bounds.Contains(new Point(Local.LastX.Value, Local.LastY.Value)));
            if (!here || away && !_away) _anchor = InitialCenter(false);
            Rebuild();
            RefreshBackdrop(true);
            Render();
        }

        private bool _away; // Monitor des Docks ist abgesteckt

        private void ShowAt(Point center, bool quiet)
        {
            if (Slot != null) { string own = Slot.Dock ?? Local.ActiveDock ?? ""; if (own != _dockId && _config.DockIds().Contains(own)) { _dockId = own; _path.Clear(); _path.Add(Root); } }
            _path.RemoveRange(1, _path.Count - 1);
            _rotation = _targetRotation = _turnSpeed = 0;
            _search = "";
            _hot = null; _hubHot = false;
            _center = _anchor = center;
            _beside = _besideNext; _besideNext = Rectangle.Empty;
            _hideWhenDone = false;
            _searchMode = false;
            _byFinger = Touch.Finger;
            RememberWork();
            ReadColors();
            if (!Visible) CaptureBeforeShow(center);
            if (!Visible && S.CheckContrast) _probe.Capture(Screen.FromPoint(center).Bounds);
            _open = UseAnimation ? 0 : 1;
            _seasonFor = UseAnimation ? SeasonSeconds : 0;
            if (!quiet) Sounds.Play(Sounds.Kind.Open, Design);
            Rebuild();
            _suspended = false;
            if (!Visible) Show();
            // Während eines Ziehvorgangs nicht den Fokus nehmen, sonst bricht er ab.
            _buttonWasDown = Native.IsKeyDown(Native.VK_LBUTTON);
            if (quiet) { _lastForeground = Native.GetForegroundWindow(); ApplyLayer(_lastForeground); }
            else BringToFront(!_buttonWasDown);
            if (!_visiting) RememberPosition();
            _watch.Start();
            StartAnimation();
        }

        internal DateTime HiddenAt { get; private set; }

        public void HideDock()
        {
            _anim.Stop(); _watch.Stop();
            if (Visible && !_suspended) Sounds.Play(Sounds.Kind.Close, Design);
            PlayClosing();
            FanForm.Shut();
            _suspended = false;
            if (Visible) { HiddenAt = DateTime.UtcNow; StartClock.Rest(30000); }
            CancelDrag();
            _hint = null;
            Hide();
            SaveTransparency();
        }

        private DateTime _focusWanted;
        private void TakeFocus()
        {
            _focusWanted = DateTime.UtcNow.AddSeconds(1);
            Native.ForceForeground(Handle);
        }

        /// <summary>Kommt der Fokus ungefragt, geht er sofort weiter: an das zuletzt benutzte Fenster, sonst an den Desktop.</summary>
        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            if (DateTime.UtcNow > _focusWanted && !_menuOpen && !DialogOpen)
            {
                BeginInvoke(new Action(() =>
                {
                    if (!HasFocus || DateTime.UtcNow <= _focusWanted || _menuOpen || DialogOpen) return;
                    IntPtr next = _lastForeground != Handle && Native.IsWindowVisible(_lastForeground) && !Native.IsIconic(_lastForeground) ? _lastForeground : Native.GetShellWindow();
                    Native.SetForegroundWindow(next);
                }));
                return;
            }
            if (Visible) Render();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (Visible && !Disposing && !Searching) { _searchMode = false; Render(); }
            if (!Visible || Disposing) return;
            // Erst nach den anstehenden Nachrichten entscheiden: Ein Menüpunkt öffnet evtl. gerade einen Dialog.
            BeginInvoke(new Action(() =>
            {
                if (Visible && CanAutoHide && Native.GetForegroundWindow() != Handle) HideDock();
            }));
        }

        private bool CanAutoHide => S.HideOnFocusLoss && !DialogOpen && !_menuOpen && !_dragging;

        /// <summary>Falls Windows dem Dock den Fokus verweigert hat, trotzdem auf Klicks daneben reagieren.</summary>
        private void WatchOutsideClick()
        {
            if (_hint != null && DateTime.UtcNow > _hintUntil) 
            {
                _hint = null;
                Render();
                SaveTransparency();
            }
            if (_giveBack != IntPtr.Zero && DateTime.UtcNow > _giveBackAt && !_menuOpen && !DialogOpen)
            {
                if (HasFocus) Native.SetForegroundWindow(_giveBack);
                _giveBack = IntPtr.Zero;
            }
            if (_gesture) { UpdateHot(PointToDock(Cursor.Position)); return; }
            FollowForeground();
            RememberWork();
            if (_suspended) return;
            TrySwitch();
            RefreshInfo();
            RefreshBackdrop();
            if (_offer != null && DateTime.UtcNow > _offerUntil) { _offer = null; Render(); }
            if (Searching && (DateTime.UtcNow - _searchTime).TotalSeconds > 12 && Native.GetForegroundWindow() != Handle) CloseSearch();
            _watch.Interval = S.HideOnFocusLoss || _hint != null || S.MiddleMouse == MiddleMouseMode.Gesture ? 60 : Native.IdleSeconds() > 60 ? 1000 : 200; // dauerhaft offen: Prozessor schonen, erst recht, wenn niemand da ist
            bool down = Native.IsKeyDown(Native.VK_LBUTTON) || Native.IsKeyDown(Native.VK_RBUTTON);
            bool pressedNow = down && !_buttonWasDown;
            _buttonWasDown = down;
            if (pressedNow && CanAutoHide && Native.GetForegroundWindow() != Handle && !IsOverDock(Cursor.Position) && !FanForm.Covers(Cursor.Position)) HideDock();
        }

        /// <summary>
        /// Nach jedem Fensterwechsel wieder in die eingestellte Ebene (ohne den Fokus zu nehmen) und kurz darauf
        /// die Erkennbarkeit neu prüfen, denn hinter dem Dock liegt jetzt etwas anderes.
        /// </summary>
        private void FollowForeground()
        {
            IntPtr front = Native.GetForegroundWindow();
            if (_suspended)
            {
                if (DateTime.UtcNow < _resumeAt) return;
                if (S.HideInFullscreen && CoversDock(front)) return;
                _suspended = false;
                Render();
                Show();
                _lastForeground = IntPtr.Zero; // Ebene unten neu setzen
            }
            else if (S.HideInFullscreen && !OnDesktop && front != Handle && !DialogOpen && !_menuOpen && !_dragging && !_movingDock && front != _allowedOver && CoversDock(front))
            {
                _suspended = true;
                _anim.Stop();
                Hide();
                return;
            }
            if (front != _allowedOver && front != Handle) _allowedOver = IntPtr.Zero;
            // "Desktop anzeigen" hebt den Desktop oft erst nach dem Fokuswechsel, und danach kommen Fenster auch ohne Fokus zurück.
            if (OnDesktop && front == _lastForeground && !DialogOpen && !_menuOpen && Native.ClassOf(front) is string shell && (shell == "Progman" || shell == "WorkerW")) FollowDesktop();
            if (front != _lastForeground)
            {
                _lastForeground = front;
                if (!DialogOpen && !_menuOpen) ApplyLayer(front);
                _probeAt = DateTime.UtcNow.AddMilliseconds(700);
            }
            if (DateTime.UtcNow < _probeAt || _dragging || _movingDock || _anim.Enabled) return;
            _probeAt = DateTime.MaxValue;
            if (!S.CheckContrast || _backdrop != null) return;
            // Liegt ein Fenster über dem Dock, gäbe es dort nichts Sinnvolles zu messen.
            if (Native.WindowFromPoint(new Native.POINT(_center.X, _center.Y)) != Handle) return;
            _probe.Capture(Screen.FromPoint(_center).Bounds, DockBounds);
            CheckVisibility();
            Render();
        }

        private static IntPtr _workWindow; // womit zuletzt gearbeitet wurde, bevor das Dock an der Reihe war
        private static void RememberWork()
        {
            IntPtr front = Native.GetForegroundWindow();
            if (front == IntPtr.Zero || front == _workWindow) return;
            Native.GetWindowThreadProcessId(front, out int process);
            if (process != Environment.ProcessId) _workWindow = front;
        }

        private bool CoversDock(IntPtr window) { return AppWindows.IsFullscreen(window, Screen.FromPoint(_center).Bounds); }

        public bool IsOverDock(Point screen)
        {
            if (!Visible || _layout == null) return false;
            return _layout.Contains(PointToDock(screen));
        }

        public void RunDialog(Action dialog)
        {
            if (DialogOpen) return;
            _dialogOpen = true;
            IntPtr before = _giveBack != IntPtr.Zero ? _giveBack : Native.GetForegroundWindow();
            _giveBack = IntPtr.Zero;
            try { dialog(); }
            finally { _dialogOpen = false; }
            if (IsDisposed) return; // nach einem Update beendet sich das Programm aus dem Dialog heraus
            // Fokus dorthin zurück, wo er vorher war; ans Dock nur, wenn es ihn schon hatte.
            if (before == Handle) { if (Visible) TakeFocus(); }
            else if (before != IntPtr.Zero && Native.IsWindowVisible(before)) Native.ForceForeground(before);
        }

        /// <summary>Neue Vorgaben der Organisation übernehmen.</summary>
        public void PolicyChanged()
        {
            Policy.Current.ApplyTo(S, false);
            Policy.Current.ApplyToMachine(Local, false);
            ReloadDock();
            Group?.ContentChanged(this);
            Replaced?.Invoke();
        }

        // ------------------------------------------------------------------ Mehrere Docks

        /// <summary>Reihenfolge, Tasten oder Bedingungen der Docks wurden geändert.</summary>
        public event Action DocksChanged;

        /// <summary>Eigene Taste eines Docks: zeigen; ist es schon zu sehen, wie die normale Taste umschalten.</summary>
        public void ToggleDock(string id)
        {
            if (DialogOpen) return;
            if (Visible && id == _dockId) { Toggle(); return; }
            SwitchDock(id, false);
            if (Visible) BringToFront();
            else { if (_suspended) _allowedOver = Native.GetForegroundWindow(); ShowDock(true); }
        }

        /// <summary>keep: auf diesem Monitor dauerhaft, sonst nur bis zum nächsten Öffnen.</summary>
        private void SwitchDock(string id, bool keep = true)
        {
            _nextDock = null;
            if (!_config.DockIds().Contains(id)) id = _config.DefaultId;
            if (Slot != null && keep) Slot.Dock = id;
            if (id == _dockId) { if (Slot != null && keep) Local.Save(); return; }
            List<string> order = _config.DockIds();
            int way = order.IndexOf(id) - order.IndexOf(_dockId);
            StartLeaf(order.Count > 2 && Math.Abs(way) == order.Count - 1 ? -way : way); // vom letzten zum ersten geht es vorwärts
            _dockId = id;
            if (Slot == null) Local.ActiveDock = id;
            Local.Save();
            ReloadDock();
            Group?.DockReached(id);
        }

        private void ReloadDock()
        {
            if (!_config.DockIds().Contains(_dockId)) _dockId = _config.DefaultId;
            CancelDrag();
            _offer = null;
            _path.Clear();
            _path.Add(Root);
            ReadColors(); // Design kann je Dock verschieden sein
            if (!Visible) { _search = ""; return; }
            AfterNavigate();
            RefreshBackdrop(true);
        }

        private void StepDock(int step)
        {
            List<string> ids = _config.DockIds();
            if (ids.Count < 2) return;
            SwitchDock(ids[(Math.Max(0, ids.IndexOf(_dockId)) + step + ids.Count) % ids.Count]);
        }

        /// <summary>Wechsel durch die Automatik; stört nie, während jemand das Dock benutzt.</summary>
        public void SwitchWhenIdle(string id)
        {
            if (Slot != null && Slot.Dock != null) return; // hier fest gewählt
            _nextDock = id;
            TrySwitch();
        }

        private void TrySwitch()
        {
            if (_nextDock == null) return;
            if (Visible && (DialogOpen || _menuOpen || _pressed != null || _dragging || _movingDock || Searching || _path.Count > 1 || _runner.Running || IsOverDock(Cursor.Position))) return;
            SwitchDock(_nextDock, false);
        }

        /// <summary>Dieses Dock als Datei zum Weitergeben speichern.</summary>
        private void ShareDock()
        {
            DockPage page = _config.Pages.FirstOrDefault(p => p.Id == _dockId) ?? new DockPage { Root = Root };
            string name = string.Concat(_config.NameOf(_dockId).Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
            RunDialog(() =>
            {
                using (var dialog = new SaveFileDialog { FileName = name + DockFile.Extension, Filter = DockFile.Filter, InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) })
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    try { DockFile.Write(dialog.FileName, page); }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Dialogs.Error(this, ex.Message); return; }
                    Launcher.ShowInExplorer(dialog.FileName);
                }
            });
        }

        /// <summary>file null = fragen. Das neue Dock erscheint gleich hier.</summary>
        private void ImportDock(string file)
        {
            DockPage page = null;
            RunDialog(() =>
            {
                if (file == null)
                    using (var dialog = new OpenFileDialog { Filter = DockFile.Filter })
                    {
                        if (dialog.ShowDialog(this) != DialogResult.OK) return;
                        file = dialog.FileName;
                    }
                page = DockImportForm.Ask(this, file);
            });
            if (page == null) return;
            _config.Docks.Add(page);
            SaveConfig();
            SwitchDock(page.Id);
            DocksChanged?.Invoke();
        }

        private void EditDocks(bool addNew)
        {
            bool ok = false;
            RunDialog(() => { using (var form = new DocksForm(_config, _dockId, addNew)) ok = form.ShowDialog(Visible ? this : null) == DialogResult.OK; });
            if (!ok) return;
            if (addNew && _config.Docks.Count > 0) { _dockId = _config.Docks[_config.Docks.Count - 1].Id; if (Slot != null) Slot.Dock = _dockId; else Local.ActiveDock = _dockId; Local.Save(); }
            SaveConfig();
            ReloadDock();
            DocksChanged?.Invoke();
        }

        public void SaveConfig()
        {
            Group?.ContentChanged(this);
            try { if (ConfigStore.Save(_config) == SaveResult.Conflict) _conflict = true; } // Rückfrage kommt über Synchronize
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                ErrorLog.Write(ex);
                Post(() => RunDialog(() => Dialogs.Error(this, L.T("ConfigSaveFailed") + "\n\n" + ex.Message)));
            }
        }

        public Bitmap Picture() { return Visible && _surface != null && _path.Count == 1 && !Searching ? _surface.Copy(160) : null; }

        /// <summary>Verlauf der letzten Änderungen; ein gewählter Stand ersetzt den jetzigen und kommt selbst als neuer Eintrag dazu.</summary>
        public void ShowHistory()
        {
            History.Flush();
            HistoryEntry chosen = null;
            RunDialog(() => { using (var form = new HistoryForm(e => chosen = e)) form.ShowDialog(Visible ? this : null); });
            if (chosen == null) return;
            DockConfig other = Transfer.Read(History.PathOf(chosen));
            if (other == null) { RunDialog(() => Dialogs.Error(this, L.T("HistoryBroken"))); return; }
            try
            {
                Transfer.ExtractFiles(History.PathOf(chosen));
                ReplaceWith(other);
                ConfigStore.Save(_config, true);
                History.Saved(ConfigStore.Serialize(_config), L.T("HistoryBack", chosen.Time.ToLocalTime().ToString("g", L.Culture)));
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException) { RunDialog(() => Dialogs.Error(this, ex.Message)); }
        }

        /// <summary>Einrichtung beim ersten Start; Abbrechen heißt "später in den Einstellungen".</summary>
        public void RunSetup(bool newUser)
        {
            RunDialog(() =>
            {
                using (var form = new SetupForm(S, newUser))
                {
                    form.DesignChanged += d => { PreviewTransparency(Designs.Transparency(d)); PreviewDesign(d); };
                    form.Load += (s, e) => PlaceBeside(form);
                    if (form.ShowDialog(Visible ? this : null) == DialogResult.OK) { Policy.Current.ApplyTo(S, false); Policy.Current.ApplyToMachine(Local, false); SaveConfig(); }
                }
            });
            PreviewTransparency(null);
            PreviewDesign(null);
            Local.SetupDone = true;
            Local.Save();
            if (Visible) { if (OnDesktop) SendBehind(); else StayOnTop(); Render(); }
        }

        private void ShowUpdate() { if (Updates.Available is Version v) RunDialog(() => { using (var form = new UpdateForm(v)) form.ShowDialog(Visible ? this : null); }); }

        private void ShowAbout(bool news) { RunDialog(() => { using (var form = new AboutForm(news)) form.ShowDialog(Visible ? this : null); }); }

        public void ShowTour()
        {
            bool news = false;
            RunDialog(() =>
            {
                using (var form = new TourForm(_shortcuts))
                {
                    form.Load += (s, e) => PlaceBeside(form);
                    form.ShowDialog(Visible ? this : null);
                    news = form.WantsNews;
                }
            });
            Local.TourSeen = TourForm.Edition;
            Local.Save();
            if (news) ShowAbout(true);
        }

        private static bool _conflict;
        private static DateTime _askAgain;
        private DateTime _menuClosed;

        /// <summary>Dock wurde durch ein anderes ersetzt (Import, Ordnerwechsel, anderer PC).</summary>
        public event Action Replaced;

        public void ReplaceWith(DockConfig other)
        {
            other.Upgrade();
            Policy.Current.ApplyTo(other.Settings, false);
            _config.Settings = other.Settings;
            _config.Root = other.Root;
            _config.Docks = other.Docks;
            _config.MainShortcut = other.MainShortcut;
            if (!_config.DockIds().Contains(_dockId)) _dockId = _config.DefaultId;
            _path.Clear();
            _path.Add(Root);
            _search = "";
            _offer = null;
            Group?.ContentChanged(this);
            Replaced?.Invoke();
        }

        /// <summary>
        /// Regelmäßiger Abgleich mit dem Datenordner. changed: Dort steht ein Stand, den dieser PC nicht kennt.
        /// Ohne eigene Änderungen wird er still übernommen, sonst entscheidet der Benutzer; der andere
        /// Stand landet in der Sicherung.
        /// </summary>
        public void Synchronize(bool changed)
        {
            if (DialogOpen || _menuOpen || _dragging || DateTime.UtcNow < _askAgain || DateTime.UtcNow < _menuClosed.AddSeconds(2)) return; // der gewählte Menüpunkt wird erst nach dem Schließen ausgeführt
            if (!_conflict && changed && Local.Unsaved) { SaveConfig(); if (!_conflict) return; } // offline Geändertes nachtragen
            if (!_conflict)
            {
                if (!changed) return;
                DockConfig other = ConfigStore.ReadCurrent();
                if (other != null) ReplaceWith(other);
                return;
            }

            byte[] file = ConfigStore.CurrentFile();
            DockConfig theirs = file == null ? null : ConfigStore.Parse(file);
            if (theirs == null) return; // wird gerade geschrieben
            string pc = string.IsNullOrEmpty(theirs.SavedBy) ? "?" : theirs.SavedBy;
            int answer = -1;
            RunDialog(() => answer = ChoiceForm.Ask(Visible ? this : null, L.T("ConflictTitle"), L.T("ConflictText", pc, theirs.SavedAtLocal), L.T("ConflictMine", Environment.MachineName), L.T("ConflictTheirs", pc)));
            if (answer < 0) { _askAgain = DateTime.UtcNow.AddMinutes(5); return; }
            _conflict = false;
            try
            {
                if (answer == 0) { Backups.Store(file, true); ConfigStore.Save(_config, true); }
                else { Backups.Store(ConfigStore.Serialize(_config), true); DockConfig other = ConfigStore.ReadCurrent(); if (other != null) ReplaceWith(other); }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { RunDialog(() => Dialogs.Error(this, ex.Message)); }
        }

        public void ThemeChanged()
        {
            ReadColors();
            if (Visible) { CheckVisibility(); Render(); }
        }

        /// <summary>
        /// Prüft das Dock gegen das, was tatsächlich dahinter liegt. Die eingestellte Transparenz
        /// bleibt dabei unangetastet; nachgebessert wird an den einzelnen Teilen:
        /// Text unter 4,5:1 bekommt eine eigene Fläche, Symbole eine Kachel, die Mitte wird deckender,
        /// und eine Dockfläche unter 3:1 einen doppelten Rand (hell und dunkel).
        /// </summary>
        private void CheckVisibility()
        {
            _background?.Dispose(); _background = null;
            _opacity = _colors.HighContrast ? 1 : Opacity100 / 100f;
            _hubOpacity = _opacity;
            _strongBorder = _colors.HighContrast;
            _labelPlates = HasImage || HasLive;
            _visibleBack = new[] { _colors.Back };
            if (!S.CheckContrast) return;

            Color[] behind = _backdrop != null ? _backdrop.Extremes(DockBounds) : _probe.Extremes(DockBounds);
            Color hub = HubColor(false);
            while (_hubOpacity < 1 && behind.Any(c => Contrast.Ratio(TextColor, Contrast.Over(hub, _hubOpacity, c)) < Contrast.Text))
                _hubOpacity = Math.Min(1, _hubOpacity + 0.02f);
            if (HasImage) { _hubOpacity = 1; return; }
            _visibleBack = behind.Select(c => Contrast.Over(_colors.Back, _opacity, c)).ToArray();
            _labelPlates = HasLive || _visibleBack.Any(c => Contrast.Ratio(TextColor, c) < Contrast.Text);
            _strongBorder |= _visibleBack.Zip(behind, Contrast.Ratio).Any(ratio => ratio < Contrast.Graphic);
        }

        private Rectangle DockBounds { get { RectangleF b = _layout.Body; b.Offset(_center); return Rectangle.Ceiling(b); } }

        private Color HubColor(bool hot) { return Contrast.Mix(_colors.Back, TextColor, hot ? 0.14f : 0.07f); }
        private bool NeedsPlate(IconImage icon) { return S.CheckContrast && !HasImage && _visibleBack.Any(icon.NeedsPlate); }

        /// <summary>Zeigt eine Transparenz an, ohne sie zu übernehmen; null stellt die gespeicherte wieder her.</summary>
        public void PreviewTransparency(int? percent)
        {
            _previewOpacity = percent == null ? (int?)null : 100 - percent.Value;
            if (Visible) { CheckVisibility(); Render(); }
        }

        private void SaveTransparency()
        {
            if (!_opacityChanged) return;
            _opacityChanged = false;
            SaveConfig();
        }

        /// <summary>Strg + Mausrad: Transparenz direkt am Dock ändern.</summary>
        private void ChangeTransparency(int delta)
        {
            if (Policy.Current.IsLocked("BackOpacity")) return;
            Opacity100 = Math.Max(0, Math.Min(100, Opacity100 - delta));
            _opacityChanged = true;
            _hint = L.T("Transparency") + "\n" + (100 - Opacity100) + " %";
            _hintUntil = DateTime.UtcNow.AddSeconds(1.5);
            CheckVisibility();
            Render();
        }

        public void SettingsChanged()
        {
            ReadColors();
            _shortcuts = new ShortcutMap(S.Shortcuts);
            _background?.Dispose(); _background = null;
            _icons.Clear();
            if (!Visible) return;
            Rebuild();
            ApplyLayer(IntPtr.Zero == _lastForeground ? Native.GetForegroundWindow() : _lastForeground);
        }

        // ------------------------------------------------------------------ Inhalt und Layout

        private void Rebuild()
        {
            _cells.Clear();
            _hot = null; _dropTarget = null;
            IEnumerable<DockItem> items = Searching ? FindMatches() : InLiveFolder ? LiveItems(Current) : VisibleChildren();
            foreach (DockItem item in items) _cells.Add(new Cell { Item = item });
            if (_pressed != null) _pressed = _cells.Find(c => c.Item == _pressed.Item) ?? _pressed; // sonst ginge ein Klick verloren, während sich das Dock neu aufbaut
            _scanAt = DateTime.MinValue; // laufende Programme gleich nachsehen
            AccessibilityChanged();

            _center = _anchor;
            Rectangle area = MiniDock.Leave(Screen.FromPoint(_center).WorkingArea, _beside);
            _dpi = _scale = Native.ScaleAt(_center) * (_byFinger ? Math.Max(100, Math.Min(250, S.TouchPercent)) / 100f : 1) * (States.LivingRoom ? 1.7f : 1); // für Finger auf Wunsch größer
            Size size = Size.Empty;
            Settings look = Labels == S.Labels ? S : S.WithLabels();
            if (_cells.Any(c => c.Item.Preview != null)) { look = look.Clone(); look.IconSize = Math.Min(200, look.IconSize * 2); look.InnerRadius = Math.Max(look.InnerRadius, 130 + look.IconSize / 2); }
            for (int pass = 0; pass < 3; pass++)
            {
                _layout = new DockLayout(_cells.Count, look, _scale);
                int margin = (int)(34 * _scale);
                size = new Size(((int)_layout.Window.Width + margin) * 2, ((int)_layout.Window.Height + margin) * 2);
                float fit = Math.Min(area.Width / (_layout.Body.Width + margin * 2), area.Height / (_layout.Body.Height + margin * 2));
                if (fit >= 1) break;
                _scale *= fit * 0.98f; // sehr volle Docks auf den Bildschirm verkleinern
            }

            if (S.KeepOnScreen || !_beside.IsEmpty)
            {
                // Die gerade Seite eines Halbkreises darf bis an den Bildschirmrand
                RectangleF body = _layout.Body;
                float Room(float side) => side + (_layout.Cut > 0 && S.Shape != DockShape.Bar && Math.Abs(side - _layout.Cut) < 0.5f ? 1 : 34 * _scale);
                _center.X = (int)Math.Max(area.Left + Room(-body.Left), Math.Min(area.Right - Room(body.Right), _center.X));
                _center.Y = (int)Math.Max(area.Top + Room(-body.Top), Math.Min(area.Bottom - Room(body.Bottom), _center.Y));
            }
            _fitSize = size;
            if (_leafFrom != null) size = LeafRoom(size);
            if (_surface == null || _surface.Size != size)
            {
                _surface?.Dispose();
                _surface = new LayeredSurface(size);
            }
            CheckVisibility();
            PointF[] positions = _layout.Positions(_rotation, 1); // Trefferprüfung braucht gültige Positionen
            for (int i = 0; i < _cells.Count; i++) _cells[i].Pos = _cells[i].Home = positions[i];
            UpdateHot(PointToDock(Cursor.Position), false);
            Render();
        }

        /// <summary>Ordner im Hintergrund lesen. Kurz warten genügt fast immer; ein nicht erreichbares Netzlaufwerk hält das Dock nicht auf.</summary>
        private List<DockItem> LiveItems(DockItem folder)
        {
            if (folder.Loaded != null) return folder.Loaded;
            System.Threading.Tasks.Task<List<DockItem>> read = System.Threading.Tasks.Task.Run(() => ReadLiveFolder(folder));
            if (read.Wait(Paths.IsNetwork(folder.ExpandedTarget) ? 250 : 1500)) return folder.Loaded = read.Result;
            ShowHint(L.T("FolderLoading"), 60);
            read.ContinueWith(done => Post(() =>
            {
                _hint = null;
                if (folder.Loaded != null || Current != folder) return;
                folder.Loaded = done.Status == System.Threading.Tasks.TaskStatus.RanToCompletion ? done.Result : new List<DockItem>();
                Rebuild(); StartAnimation();
            }));
            return new List<DockItem>();
        }

        private static List<DockItem> ReadLiveFolder(DockItem folder)
        {
            var result = new List<DockItem>();
            try
            {
                var dir = new DirectoryInfo(folder.ExpandedTarget);
                IEnumerable<FileSystemInfo> entries = dir.EnumerateFileSystemInfos()
                    .Where(f => (f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0)
                    .OrderBy(f => f is DirectoryInfo ? 0 : 1).ThenBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase)
                    .Take(MaxLiveEntries + 1);
                foreach (FileSystemInfo f in entries)
                {
                    bool isDir = f is DirectoryInfo;
                    bool hideExt = f.Extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase) || f.Extension.Equals(".url", StringComparison.OrdinalIgnoreCase);
                    // Prozentzeichen im Dateinamen dürfen nicht als Umgebungsvariable gelten.
                    result.Add(new DockItem
                    {
                        Kind = isDir ? ItemKind.LiveFolder : ItemKind.Shortcut,
                        Name = hideExt ? Path.GetFileNameWithoutExtension(f.Name) : f.Name,
                        Target = f.FullName
                    });
                }
                if (result.Count > MaxLiveEntries)
                {
                    result.RemoveRange(MaxLiveEntries - 1, result.Count - MaxLiveEntries + 1);
                    result.Add(new DockItem { Name = L.T("ShowAllInExplorer"), Target = dir.FullName });
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
            {
                Debug.WriteLine(ex.Message);
            }
            return result;
        }

        private void Navigate(DockItem folder)
        {
            if (ComesOut) { _comeOutUntil = DateTime.MinValue; if (Slot != null) ShowDock(); else ShowDockAt(_comeOut, MiniDock.Area); if (!Visible) return; }
            _path.Add(folder);
            AfterNavigate();
        }

        private void GoBack()
        {
            if (_path.Count == 1) { HideDock(); return; }
            _path.RemoveAt(_path.Count - 1);
            AfterNavigate();
        }

        private void AfterNavigate()
        {
            Current.Loaded = null; // beim Öffnen immer neu lesen
            _search = "";
            _rotation = _targetRotation = _turnSpeed = 0;
            _searchMode = false;
            _enter = UseAnimation ? 0 : 1;
            _fromExtent = _layout == null ? SizeF.Empty : _layout.Extent;
            Rebuild();
            StartAnimation();
        }

        /// <summary>Starten mit Klick-Animation, egal ob per Maus oder Tastatur.</summary>
        private void ClickCell(Cell cell, bool asAdmin = false)
        {
            Sounds.Play(Sounds.Kind.Click, Design);
            if (UseAnimation) { cell.Clicked = _clock.ElapsedMilliseconds; StartAnimation(); }
            if (Searching) SearchRank.Chosen(cell.Item);
            Activate(cell.Item, asAdmin);
        }

        internal void Activate(DockItem item, bool asAdmin = false, bool forceNew = false)
        {
            if (Locks.Closed(item)) { Locks.Ask(this, item, () => Activate(item, asAdmin, forceNew)); return; }
            if (item.Kind == ItemKind.Window) { AppWindows.Activate(item.Window); GoBackTo(item); AfterLaunch(null); return; }
            if (item.Kind == ItemKind.Gap) return;
            if (item.AsList && (item.Kind == ItemKind.Group || item.Kind == ItemKind.LiveFolder)) { OpenAsList(item); return; }
            if (item.Kind == ItemKind.Answer) { UseAnswer(item); return; }
            if (item.Kind == ItemKind.Info) { OpenInfo(item); return; }
            if (item.Kind == ItemKind.System && item.Target == Drives.Ring) { if (DrivesOn) OpenDrives(); else ShowHint(L.T("Managed"), 3); return; }
            if (Drives.Is(item)) { OpenDrive(item, S.DriveClick); return; }
            if (item.Kind == ItemKind.System && item.Target == Helpers.Tasks) { OpenTasks(S.AgendaRing); return; }
            if (item.Kind == ItemKind.System && (item.Target == Helpers.Weather || item.Target == Helpers.Calendar)) { OpenAgenda(item.Target, S.AgendaRing); return; }
            if (item.OpenWith != null)
            {
                FileActions.OpenWith(item.OpenWith, new[] { item.Target }, ShowError);
                GoBackTo(item);
                AfterLaunch(null);
                return;
            }
            if (ActivateFileTool(item) || ActivateRing(item)) return;
            if (item.Kind == ItemKind.System && Countdown.Is(item.Target)) { EditCountdown(item); return; }
            if (item.Kind == ItemKind.System && Layouts.Is(item.Target)) { ApplyLayout(Layouts.Of(item.Target)); return; }
            if (item.Kind == ItemKind.System) { RunSystem(item); return; }
            if (item.Kind == ItemKind.Sequence) { StartAll(item.Children, !item.StartAgain, item.Name); return; }
            if (item.Kind == ItemKind.LiveFolder && item.Foreign) { item.Foreign = false; if (InDock(item)) SaveConfig(); }
            if (item.Kind != ItemKind.Shortcut) { Navigate(item); return; }
            MostUsed.Count(item);
            Suited.Count(item, AppWindows.ProgramOf(_workWindow));
            if (item.Foreign) { item.Foreign = false; if (InDock(item)) SaveConfig(); } // bewusst gestartet
            if (S.SwitchToWindow && !asAdmin && !forceNew && !item.ForceNew && (ModifierKeys & Keys.Shift) == 0 && Servers.OpenSession(item) is IntPtr session && session != IntPtr.Zero)
            {
                AppWindows.Activate(session); GoBackTo(item); AfterLaunch(null);
                return;
            }
            if (!S.SwitchToWindow || asAdmin || forceNew || item.ForceNew || item.RunAsAdmin || item.IsUrl || (ModifierKeys & Keys.Shift) != 0) { Launch(item, asAdmin); return; }

            // Offene Fenster suchen; außerhalb des UI-Threads, weil Verknüpfungen auf Netzlaufwerken liegen können.
            string here = S.RunningHere ? Screen.FromPoint(_center).DeviceName : null;
            Native.AllowSetForegroundWindow(-1);
            var thread = new System.Threading.Thread(() =>
            {
                var windows = new List<AppWindow>();
                try
                {
                    windows = AppWindows.Find(item);
                    if (here != null && windows.Where(w => Screen.FromHandle(w.Handle).DeviceName == here).ToList() is List<AppWindow> near && near.Count > 0) windows = near;
                    if (S.ShowPreviews && windows.Count > 1) foreach (AppWindow w in windows.Take(20)) w.Preview = WindowPreview.Capture(w.Handle, 320);
                }
                catch (Exception ex) { Debug.WriteLine(ex.Message); } // dann eben neu starten
                IntPtr aside = windows.Count == 0 ? Aside.Of(item) : IntPtr.Zero;
                Post(() =>
                {
                    if (aside != IntPtr.Zero) { AppWindows.Activate(aside); AfterLaunch(null); }
                    else if (windows.Count == 0) Launch(item, false);
                    else if (windows.Count == 1) { AppWindows.Activate(windows[0].Handle); AfterLaunch(null); }
                    else ShowWindows(item, windows);
                });
            }) { IsBackground = true };
            thread.SetApartmentState(System.Threading.ApartmentState.STA);
            thread.Start();
        }

        /// <summary>Wetter oder Kalender als Ring oder Fenster; ohne Ort und Kalender gleich zur Einrichtung.</summary>
        private void OpenAgenda(string what, bool ring)
        {
            bool weather = what == Helpers.Weather;
            if (weather ? !Weather.On : !Agenda.On)
            {
                if (weather ? Weather.Allowed : Agenda.Allowed) SettingsPageRequested?.Invoke(L.T("PageAgenda"));
                else ShowHint(L.T("Managed"), 3);
                return;
            }
            List<DockItem> items = weather
                ? Weather.Upcoming().Select(d => new DockItem { Kind = ItemKind.Info, Data = d, Name = (d.Date == DateTime.Today ? L.T("Today") : d.Date.ToString("dddd", L.Culture)) + ", " + Weather.Name(d.Symbol) }).ToList()
                : Agenda.Upcoming().Take(16).Select(e => new DockItem { Kind = ItemKind.Info, Data = e, Name = e.Title.Length > 0 ? e.Title : Agenda.When(e) }).ToList();
            if (!ring || items.Count == 0) { if (weather) WeatherForm.Open(); else CalendarForm.Open(); AfterLaunch(null); return; }
            bool byKey = _keyboardFocus;
            var list = new DockItem { Kind = ItemKind.InfoList, Name = weather ? Local.Place.Name.Split(',')[0] : L.T("HelperCalendar") };
            list.Children.AddRange(items);
            Navigate(list);
            if (byKey) MoveSelection(1);
        }

        /// <summary>Offene Aufgaben als Ring: ein Klick hakt ab. Der letzte Eintrag öffnet das Fenster.</summary>
        /// <summary>start: fehlende Programme öffnen; von selbst (neue Monitore) wird nur geordnet, was offen ist.</summary>
        public void ApplyLayout(WindowLayout layout, bool start = true, bool bySelf = false)
        {
            if (layout == null) { ShowHint(L.T("LayoutMissing"), 4); return; }
            Layouts.Apply(layout, start, text => Post(() => { if (Visible) ShowHint(text, 3); }));
            if (start && !bySelf) AfterLaunch(null);
        }

        private void EditLayouts(bool addNew)
        {
            List<DockItem> items = null;
            bool canPlace = !Managed && !ReadOnlyView;
            LayoutsChanging?.Invoke(true);
            RunDialog(() => { using (var form = new LayoutsForm(_config, addNew, canPlace)) if (form.ShowDialog(Visible ? this : null) == DialogResult.OK) items = form.ForDock; });
            LayoutsChanging?.Invoke(false);
            if (items != null && items.Count > 0) AddItems(items);
        }

        /// <summary>true vor, false nach dem Bearbeiten: Solange sind die Tasten frei, damit sie sich eingeben lassen.</summary>
        public event Action<bool> LayoutsChanging;

        private void OpenTasks(bool ring)
        {
            if (!TaskStore.Allowed) { ShowHint(L.T("Managed"), 3); return; }
            List<TaskItem> open = TaskStore.Open();
            if (!ring || open.Count == 0) { TaskForm.Open(); AfterLaunch(null); return; }
            bool byKey = _keyboardFocus;
            var list = new DockItem { Kind = ItemKind.InfoList, Name = L.T("HelperTasks") };
            list.Children.AddRange(open.Take(15).Select(t => new DockItem { Kind = ItemKind.Info, Data = t, Name = t.Title + (t.Due == null ? "" : ", " + TaskStore.When(t)) }));
            list.Children.Add(new DockItem { Kind = ItemKind.Info, Data = "+", Name = L.T("TaskWindow") });
            Navigate(list);
            if (byKey) MoveSelection(1);
        }

        private async void CheckTask(DockItem item, TaskItem task)
        {
            bool repeats = !task.Done && !string.IsNullOrEmpty(task.Rule);
            TaskItem shown = task.Copy(); shown.Done = !task.Done; // ganze Kopie: Ein zweiter Klick speichert genau diese, samt Notiz und Unterpunkten
            item.Data = shown;
            Render();
            Announce(task.Title + ", " + L.T("TaskDone"));
            string error = await TaskStore.Toggle(task);
            if (IsDisposed) return;
            // Der Eintrag bleibt stehen, bis man zurückgeht: So lässt sich ein Versehen gleich zurücknehmen.
            TaskItem now = TaskStore.ListOf(task) is TaskList l ? TaskStore.Items(l).FirstOrDefault(t => t.Id == task.Id) : null;
            if (now != null && !repeats) item.Data = now;
            if (error != null) { item.Data = now ?? task; ShowHint(error, 4); }
            else if (repeats && now != null) ShowHint(L.T("TaskNext", TaskStore.When(now)), 2.5);
            else if (Visible) Render();
        }

        private void OpenInfo(DockItem item)
        {
            if (item.Data is TaskItem task) { if (!(task.Done && !string.IsNullOrEmpty(task.Rule))) CheckTask(item, task); return; }
            if (item.Data as string == DriveMore) { ShowHiddenDrives(); return; }
            if (item.Data is string) { TaskForm.Open(); AfterLaunch(null); return; }
            if (item.Data is WeatherDay day) WeatherForm.Open(day.Date);
            else if (item.Data is CalendarEvent e)
            {
                // Kurz vor dem Beginn und währenddessen ist Beitreten gemeint.
                if (e.Join != null && DateTime.Now > e.Start.AddMinutes(-15) && DateTime.Now < e.End) Agenda.Join(e); else CalendarForm.Open();
            }
            AfterLaunch(null);
        }

        private void AgendaChanged() { if (Visible && !_anim.Enabled) Render(); }

        private void RunSystem(DockItem item)
        {
            string action = item.Target;
            if (action == SystemActions.Screenshot) { if (Group == null) SuspendFor(1.5); else Group.Each(d => d.SuspendFor(1.5)); }
            try
            {
                SystemActions.Run(action, a =>
                {
                    int answer = -1;
                    RunDialog(() => answer = ChoiceForm.Ask(Visible ? this : null, SystemActions.Name(a), L.T("SysQuestion"), L.T("Cancel"), SystemActions.Name(a)));
                    return answer == 1;
                });
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is IOException) { RunDialog(() => Dialogs.Error(Visible ? this : null, ex.Message)); }
            if (!SystemActions.Repeats(action) && !_suspended) AfterLaunch(action.StartsWith(WindowsSettings.Prefix, StringComparison.Ordinal) ? item : null);
        }

        /// <summary>Kurz verschwinden, damit das Dock nicht mit aufs Bildschirmfoto kommt.</summary>
        private void SuspendFor(double seconds)
        {
            if (!Visible) return;
            _resumeAt = DateTime.UtcNow.AddSeconds(seconds);
            _anim.Stop();
            Hide();
            if (S.AlwaysOpen) _suspended = true; else HideDock();
        }

        /// <summary>Mehrere Einträge nacheinander starten; ein zweiter Aufruf bricht ab.</summary>
        private void StartAll(List<DockItem> items, bool skipRunning, string name)
        {
            if (_runner.Running) { _runner.Cancel(); return; }
            List<DockItem> steps = items.Where(i => i.Kind == ItemKind.Shortcut || i.Kind == ItemKind.LiveFolder || i.Kind == ItemKind.System && !SystemActions.NeedsQuestion(i.Target)).Select(i => i.Copy()).ToList();
            if (steps.Count == 0) return;
            if (steps.Count > 10)
            {
                int answer = -1;
                RunDialog(() => answer = ChoiceForm.Ask(Visible ? this : null, name, L.T("StartAllQuestion", steps.Count), L.T("StartAll"), L.T("Cancel")));
                if (answer != 0) return;
            }
            void OnUi(Action action) { Post(action); }
            var errors = new List<string>();
            _runner.Start(steps, skipRunning,
                (at, count) => OnUi(() => { _hint = name + "\n" + at + " / " + count; _hintUntil = DateTime.UtcNow.AddSeconds(2); if (Visible) Render(); }),
                error => { lock (errors) errors.Add(error.Replace("\n\n", ": ")); },
                () => OnUi(() => { lock (errors) if (errors.Count > 0) RunDialog(() => Dialogs.Error(Visible ? this : null, string.Join("\n\n", errors))); }));
            AfterLaunch(null);
        }

        private void ShowError(string message)
        {
            Post(() => RunDialog(() => Dialogs.Error(Visible ? this : null, message)));
        }

        public void ShowHint(string text, double seconds = 1.8)
        {
            if (ComesOut) { Quiet.Notice("GirAncora", text, null, true); return; } // aus dem Mini-Dock: Es gibt keine Mitte, in der etwas stehen könnte
            _hint = text;
            _hintUntil = DateTime.UtcNow.AddSeconds(seconds);
            Announce(text);
            Render();
        }

        internal void OpenSettingsPage(string page) { SettingsPageRequested?.Invoke(page); }

        /// <summary>Ergebnis in die Zwischenablage; bei Währungen ohne Kurse zuerst um Erlaubnis fragen.</summary>
        private async void UseAnswer(DockItem answer)
        {
            if (answer.Data is SearchAction action)
            {
                CloseSearch();
                string said = action.Run(this);
                if (IsDisposed) return;
                if (said != null) ShowHint(said, said.Length > 40 ? 4 : 1.8);
                if (action.Again) { RefreshRing(); if (Gadgets.Of(Current.Data as string)?.Feature == Features.Tech) RefreshLater(3); } else if (Current.Kind == ItemKind.WindowList && Gadgets.Of(Current.Data as string) != null) AfterLaunch(null);
                return;
            }
            if (answer.Data is QuickTask quick)
            {
                CloseSearch();
                TaskList list = TaskStore.DefaultList();
                string error = await TaskStore.Add(list, quick.Title, quick.Due, quick.HasTime);
                if (!IsDisposed) ShowHint(error ?? L.T("TaskAdded", list.Name), error == null ? 1.8 : 4);
                return;
            }
            if (!string.IsNullOrEmpty(answer.Target))
            {
                try { Clipboard.SetText(answer.Target); }
                catch (System.Runtime.InteropServices.ExternalException) { return; } // gerade von einem anderen Programm belegt
                CloseSearch();
                ShowHint(L.T("Copied"));
                return;
            }
            int choice = -1;
            RunDialog(() => choice = ChoiceForm.Ask(this, L.T("RatesTitle"), L.T("RatesQuestion"), L.T("RatesYes"), L.T("Cancel")));
            if (choice != 0) return;
            Local.CurrencyRates = true;
            Local.Save();
            bool ok = await Currency.Refresh();
            if (IsDisposed) return;
            if (ok && Searching) SetSearch(_search);
            else if (!ok) ShowHint(L.T("RatesFailed"), 3);
        }

        /// <summary>Rechenergebnis zur Suche oder null.</summary>
        private DockItem FindAnswer()
        {
            string text = Answers.For(_search, Currency.Rates, out bool needsRates);
            if (needsRates)
            {
                if (Policy.Current.IsOff(Policy.Currency) || Policy.Current.IsLocked("CurrencyRates") && Local.CurrencyRates != true) return null;
                if (Local.CurrencyRates != true) return new DockItem { Kind = ItemKind.Answer, Name = L.T("RatesOffer") };
                RefreshRates();
                return null;
            }
            if (text == null)
            {
                // "+ Milch kaufen morgen" trägt eine Aufgabe ein
                if (!_search.TrimStart().StartsWith("+", StringComparison.Ordinal) || !TaskStore.Allowed) return null;
                QuickTask q = TaskStore.Quick(_search.Trim().TrimStart('+'));
                if (string.IsNullOrEmpty(q.Title)) return null;
                return new DockItem { Kind = ItemKind.Answer, Data = q, Name = q.Title + (q.Due == null ? "" : ", " + TaskStore.When(new TaskItem { Due = q.Due, HasTime = q.HasTime })) };
            }
            if (Currency.Rates != null) RefreshRates();
            return new DockItem { Kind = ItemKind.Answer, Name = "= " + text, Target = text };
        }

        private async void RefreshRates()
        {
            if (await Currency.Refresh() && !IsDisposed && Searching) SetSearch(_search);
        }

        // ------------------------------------------------------------------ Laufende Programme, Uhr und Status

        private Dictionary<DockItem, RunInfo> _running = new Dictionary<DockItem, RunInfo>();
        private HubStatus _status = new HubStatus();
        private DateTime _scanAt;
        private bool _scanning;
        private DateTime _wantAt;
        private int _minute = -1;
        private bool HubInfo => Pomodoro.Now != Pomodoro.Phase.Off || Times.Now != null || HubDevice || S.HubClock || S.HubDate || S.HubTask && !Presenting.On && !GuestMode.On && NextTask() != null || S.HubBattery || S.HubNetwork || S.HubVolume || S.HubWeather && Weather.Now != null || S.HubEvent && !GuestMode.On && Agenda.Next() != null;

        /// <summary>Alle paar Sekunden im Hintergrund nachsehen; gezeichnet wird nur bei Änderungen.</summary>
        private void RefreshInfo()
        {
            _media.Enable((S.HubMedia || S.LiveBack == LiveBack.Cover));
            WatchDisplays();
            if ((S.HubClock || S.HubDate || Weather.On || Agenda.On) && DateTime.Now.Minute != _minute) { _minute = DateTime.Now.Minute; Render(); }
            bool watch = S.ShowRunning || S.BadgeWindows || S.BadgeUnread || S.BadgeAttention;
            bool status = S.HubBattery || S.HubNetwork || S.HubVolume;
            if (Visible && DateTime.UtcNow >= _wantAt)
            {
                _wantAt = DateTime.UtcNow.AddSeconds(1);
                if (NeedsDrives) DriveWatch.Want();
                ServerWatch.Want(_cells.SelectMany(c => c.Item.Kind == ItemKind.Group ? AllItems(c.Item) : new[] { c.Item }).Select(i => i.Check));
            }
            if (_scanning || DateTime.UtcNow < _scanAt || !watch && !status) return;
            _scanning = true;
            List<DockItem> items = watch && Current.Kind != ItemKind.WindowList ? _cells.SelectMany(c => c.Item.Kind == ItemKind.Group ? AllItems(c.Item) : new[] { c.Item }).Distinct().ToList() : new List<DockItem>();
            string here = S.RunningHere ? Screen.FromPoint(_center).DeviceName : null;
            bool battery = S.HubBattery, network = S.HubNetwork, volume = S.HubVolume;
            var thread = new System.Threading.Thread(() =>
            {
                var running = new Dictionary<DockItem, RunInfo>();
                HubStatus now = null;
                try { running = AppWindows.CountWindows(items); if (here != null) foreach (RunInfo run in running.Values) run.Count = run.Windows.Count(w => Screen.FromHandle(w).DeviceName == here); now = HubStatus.Read(battery, network, volume); }
                catch (Exception ex) { Debug.WriteLine(ex.Message); }
                Post(() =>
                {
                    _scanning = false;
                    _scanAt = DateTime.UtcNow.AddSeconds(2);
                    bool same = running.Count == _running.Count && running.All(r => _running.TryGetValue(r.Key, out RunInfo old) && old.SameAs(r.Value)) && (now == null || now.SameAs(_status));
                    _running = running;
                    if (now != null) _status = now;
                    if (!same && Visible) Render();
                });
            }) { IsBackground = true, Name = "Status" };
            thread.SetApartmentState(System.Threading.ApartmentState.STA);
            thread.Start();
        }

        private static MediaWatcher _media; // einer für alle Docks, lebt bis zum Programmende
        private void Redraw() { if (Visible) Render(); }
        public void YearTick() { if (Visible && !_anim.Enabled) Render(); }
        /// <summary>Feuerwerk auf dem Monitor des Docks; year nur zum Ansehen.</summary>
        public void Celebrate(int year = 0) { NewYear.Celebrate(Screen.FromPoint(_center), UseAnimation, year); }

        /// <summary>Kommt aus einem Hintergrund-Thread.</summary>
        private void ReachChanged()
        {
            try { if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(Redraw)); }
            catch (InvalidOperationException) { } // das Dock schließt gerade
        }

        private int _mediaHot = -1; // 0 = zurück, 1 = Pause, 2 = weiter
        private string _timerText = Alarms.Remaining();
        private static readonly string[] MediaActions = { SystemActions.PreviousTrack, SystemActions.PlayPause, SystemActions.NextTrack };

        private void TimerTick()
        {
            string text = Alarms.Remaining();
            if (text == _timerText) return;
            _timerText = text;
            if (Visible && !_anim.Enabled && _cells.Any(c => c.Item.Kind == ItemKind.System && c.Item.Target == Helpers.Timer)) Render();
        }

        /// <summary>Medien stehen nur auf der obersten Ebene in der Mitte und weichen allem, was gerade wichtiger ist.</summary>
        private MediaInfo MediaShown => S.HubMedia && _path.Count == 1 && !Searching && !_searchMode && _hint == null && _offer == null && !_dragging && _cells.Count > 0 ? _media.Current : null;

        private PointF MediaButton(int i) { return new PointF((i - 1) * _layout.HubRadius * 0.46f, _layout.HubRadius * 0.44f); }

        private int MediaButtonAt(PointF p)
        {
            if (MediaShown == null) return -1;
            for (int i = 0; i < 3; i++) if (Distance(p, MediaButton(i)) <= _layout.HubRadius * (i == 1 ? 0.25f : 0.20f)) return i;
            return -1;
        }

        private void DrawMedia(Graphics g, float r, MediaInfo media, Color color)
        {
            if (media.Cover != null)
            {
                // Titelbild als Fläche, darüber die Farbe der Mitte, damit der Text lesbar bleibt
                using (var brush = new TextureBrush(media.Cover))
                {
                    brush.TranslateTransform(-r, -r); brush.ScaleTransform(r * 2 / media.Cover.Width, r * 2 / media.Cover.Height);
                    g.FillEllipse(brush, -r * 0.97f, -r * 0.97f, r * 1.94f, r * 1.94f);
                }
                using (var veil = new SolidBrush(Color.FromArgb(_colors.HighContrast ? 255 : 190, HubColor(false)))) g.FillEllipse(veil, -r * 0.97f, -r * 0.97f, r * 1.94f, r * 1.94f);
            }
            bool clock = S.HubClock;
            if (clock) DrawLine(g, DateTime.Now.ToString("t"), new RectangleF(-r * 0.6f, -r * 0.86f, r * 1.2f, r * 0.26f), r * 0.17f, color, false);
            float y = clock ? -r * 0.55f : -r * 0.60f;
            DrawLine(g, media.Title, new RectangleF(-r * 0.80f, y, r * 1.60f, r * 0.34f), r * 0.22f, color, true);
            DrawLine(g, media.Artist, new RectangleF(-r * 0.86f, y + r * 0.33f, r * 1.72f, r * 0.28f), r * 0.175f, color, false);
            for (int i = 0; i < 3; i++)
            {
                PointF at = MediaButton(i);
                float s = r * (i == 1 ? 0.21f : 0.17f), k = s * 0.42f;
                bool hot = i == _mediaHot;
                if (i == 1 || hot) using (var back = new SolidBrush(i == 1 ? Accent(hot ? 255 : 225) : Color.FromArgb(50, color))) g.FillEllipse(back, at.X - s, at.Y - s, s * 2, s * 2);
                using (var b = new SolidBrush(i == 1 ? _colors.OnAccent : color))
                {
                    if (i == 1 && media.Playing) { g.FillRectangle(b, at.X - k * 0.85f, at.Y - k, k * 0.6f, k * 2); g.FillRectangle(b, at.X + k * 0.25f, at.Y - k, k * 0.6f, k * 2); }
                    else if (i == 1) g.FillPolygon(b, new[] { new PointF(at.X - k * 0.7f, at.Y - k), new PointF(at.X + k * 1.1f, at.Y), new PointF(at.X - k * 0.7f, at.Y + k) });
                    else
                    {
                        float d = i == 0 ? -1 : 1;
                        g.FillPolygon(b, new[] { new PointF(at.X - d * k, at.Y - k), new PointF(at.X + d * k * 0.6f, at.Y), new PointF(at.X - d * k, at.Y + k) });
                        g.FillRectangle(b, at.X + d * k * 0.6f + (d < 0 ? -k * 0.4f : 0), at.Y - k, k * 0.4f, k * 2);
                    }
                }
            }
        }

        private static void DrawLine(Graphics g, string text, RectangleF box, float px, Color color, bool bold, float fit = 0)
        {
            if (fit > 0) // lieber kleiner als abgeschnitten, etwa bei "11:54 PM"
                using (var test = new Font(FontName, Math.Max(8, px), bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel)) px *= Math.Min(1, fit / g.MeasureString(text, test).Width);
            using (var font = new Font(FontName, Math.Max(8, px), bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(color))
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                g.DrawString(text, font, brush, box, format);
        }

        private readonly AttentionWatcher _attention = new AttentionWatcher();
        private long _attentionSince = -10000;
        private const int PulseMs = 4500;

        private void AttentionChanged()
        {
            _scanAt = DateTime.MinValue;
            if (!S.BadgeAttention || Quiet.Active) return;
            _attentionSince = _clock.ElapsedMilliseconds;
            if (Visible) { Render(); StartAnimation(); }
        }

        private bool Flashes(DockItem item) { return S.BadgeAttention && !Quiet.Active && _running.TryGetValue(item, out RunInfo run) && run.Windows.Any(_attention.IsFlashing); }

        /// <summary>Punkte oder Zahl für offene Fenster unten, Ungelesenes und Aufmerksamkeit oben rechts.</summary>
        private void DrawRunning(Graphics g, Cell c, float size)
        {
            if (_dragging) return;
            // Gruppen fassen zusammen, was in ihnen ansteht.
            IEnumerable<DockItem> inside = c.Item.Kind == ItemKind.Group ? AllItems(c.Item) : new[] { c.Item };
            int unread = S.BadgeUnread && !Quiet.Active ? inside.Sum(i => _running.TryGetValue(i, out RunInfo r) ? r.Unread : 0) : 0;
            bool flashes = inside.Any(Flashes);
            DrawReach(g, c, size, ReachOf(c.Item));
            if (c.Item.Kind == ItemKind.System && c.Item.Target == Helpers.Weather && Storms.Now.FirstOrDefault() is StormWarning storm)
                DrawBadge(g, new PointF(c.Pos.X + size / 2 - 4 * _scale, c.Pos.Y - size / 2 + 4 * _scale), "!", Math.Max(14, 19 * _scale), _colors.HighContrast ? _colors.Accent : Storms.ColorOf(storm.Level), _colors.HighContrast ? _colors.OnAccent : storm.Level < 3 ? Color.Black : Color.White);
            if (c.Item.Kind == ItemKind.System && c.Item.Target == Helpers.Timer && _timerText != null)
                DrawBadge(g, new PointF(c.Pos.X, c.Pos.Y + size / 2 + 3 * _scale), _timerText, 14 * _scale, _colors.Accent, _colors.OnAccent);
            if (c.Item.Kind == ItemKind.System && c.Item.Target == Helpers.Tasks && !Quiet.Active && TaskStore.Pressing is int due1 && due1 > 0)
                DrawBadge(g, new PointF(c.Pos.X + size / 2 - 4 * _scale, c.Pos.Y - size / 2 + 4 * _scale), due1 > 99 ? "99+" : due1.ToString(), Math.Max(14, 19 * _scale), _colors.Accent, _colors.OnAccent);
            if (c.Item.Kind == ItemKind.System && c.Item.Target == Shelf.Action && Shelf.Count > 0)
                DrawBadge(g, new PointF(c.Pos.X + size / 2 - 4 * _scale, c.Pos.Y - size / 2 + 4 * _scale), Shelf.Count.ToString(), Math.Max(14, 19 * _scale), _colors.Accent, _colors.OnAccent);
            if (c.Item.Kind == ItemKind.System && c.Item.Target == Helpers.Calendar && Agenda.Next() is CalendarEvent due && due.Start.Date == DateTime.Today)
                DrawBadge(g, new PointF(c.Pos.X, c.Pos.Y + size / 2 + 3 * _scale), due.Start.ToString("t"), 14 * _scale, _colors.Accent, _colors.OnAccent);
            if (c.Item.Kind == ItemKind.System && Gadgets.Of(c.Item.Target) is Gadget gadget)
            {
                if (gadget.Badge?.Invoke() is string sign) DrawBadge(g, new PointF(c.Pos.X + size / 2 - 4 * _scale, c.Pos.Y - size / 2 + 4 * _scale), sign, Math.Max(14, 19 * _scale), _colors.Accent, _colors.OnAccent);
                if (gadget.Under?.Invoke() is string under) DrawBadge(g, new PointF(c.Pos.X, c.Pos.Y + size / 2 + 3 * _scale), under, 14 * _scale, _colors.Accent, _colors.OnAccent);
            }
            if (_running.TryGetValue(c.Item, out RunInfo run))
            {
                float d = Math.Max(3, 5 * _scale), gap = d * 1.6f, y = c.Pos.Y + _layout.Icon * (0.5f + ZoomMax * c.Zoom * 0.5f) + d * 0.9f;
                if (S.BadgeWindows && !Quiet.Active && run.Count > 1) DrawBadge(g, new PointF(c.Pos.X, y), run.Count > 99 ? "99+" : run.Count.ToString(), 13 * _scale, _colors.Accent, _colors.OnAccent);
                else if (S.ShowRunning)
                    for (int i = 0, count = Math.Min(3, run.Count); i < count; i++)
                    {
                        float x = c.Pos.X + (i - (count - 1) / 2f) * gap;
                        // heller und dunkler Ring darum: auf jedem Hintergrund zu sehen
                        using (var ring = new SolidBrush(Color.FromArgb((int)(150 * _contentOpacity), _colors.Back))) g.FillEllipse(ring, x - d * 0.75f, y - d * 0.75f, d * 1.5f, d * 1.5f);
                        using (var dot = new SolidBrush(Accent((int)(255 * _contentOpacity)))) g.FillEllipse(dot, x - d / 2, y - d / 2, d, d);
                    }
            }
            if (unread == 0 && !flashes) return;
            float px = Math.Max(14, 19 * _scale), half = size / 2;
            var at = new PointF(c.Pos.X + half - px * 0.22f, c.Pos.Y - half + px * 0.22f);
            Color red = _colors.HighContrast ? _colors.Accent : Color.FromArgb(0xC4, 0x2B, 0x1C), orange = _colors.HighContrast ? _colors.Accent : Color.FromArgb(0xB3, 0x4A, 0x00);
            if (flashes)
            {
                // Ein paar sanfte Wellen, danach bleibt nur das Zeichen stehen.
                float t = (_clock.ElapsedMilliseconds - _attentionSince) / 900f;
                if (UseAnimation && t < PulseMs / 900f)
                {
                    t -= (float)Math.Floor(t);
                    float r = px * (0.5f + 0.7f * t);
                    using (var pen = new Pen(Color.FromArgb((int)(200 * (1 - t) * _contentOpacity), orange), 2.5f * _scale)) g.DrawEllipse(pen, at.X - r, at.Y - r, r * 2, r * 2);
                }
            }
            DrawBadge(g, at, unread > 99 ? "99+" : unread > 0 ? unread.ToString() : "!", px, unread > 0 ? red : orange, _colors.HighContrast ? _colors.OnAccent : Color.White);
        }

        /// <summary>Eine Gruppe meldet nur, wenn in ihr etwas nicht erreichbar ist.</summary>
        private static Reach ReachOf(DockItem item)
        {
            if (Drives.Is(item)) return Drives.Of(item) is Volume v && v.Kind == VolumeKind.Network ? v.Ready ? Reach.Up : Reach.Down : Reach.Unknown;
            if (item.Kind != ItemKind.Group) return ServerWatch.Of(item.Check);
            return AllItems(item).Any(i => ServerWatch.Of(i.Check) == Reach.Down) ? Reach.Down : Reach.Unknown;
        }

        /// <summary>Unten rechts am Symbol: Haken auf Grün oder Kreuz auf Rot, also auch ohne Farben zu unterscheiden.</summary>
        private void DrawReach(Graphics g, Cell c, float size, Reach reach)
        {
            if (reach == Reach.Unknown) return;
            float d = Math.Max(11, 15 * _scale), half = size / 2, x = c.Pos.X + half - d * 0.35f, y = c.Pos.Y + half - d * 0.35f, u = d * 0.2f;
            bool up = reach == Reach.Up;
            int alpha = (int)(255 * _contentOpacity);
            Color fill = _colors.HighContrast ? _colors.Accent : up ? Color.FromArgb(0x10, 0x7C, 0x41) : Color.FromArgb(0xC4, 0x2B, 0x1C), sign = _colors.HighContrast ? _colors.OnAccent : Color.White;
            using (var ring = new SolidBrush(Color.FromArgb(alpha, _colors.Back))) g.FillEllipse(ring, x - d * 0.62f, y - d * 0.62f, d * 1.24f, d * 1.24f);
            using (var b = new SolidBrush(Color.FromArgb(alpha, fill))) g.FillEllipse(b, x - d / 2, y - d / 2, d, d);
            using (var pen = new Pen(Color.FromArgb(alpha, sign), d * 0.14f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                if (up) g.DrawLines(pen, new[] { new PointF(x - u * 1.1f, y + u * 0.1f), new PointF(x - u * 0.25f, y + u * 0.95f), new PointF(x + u * 1.2f, y - u * 0.8f) });
                else { g.DrawLine(pen, x - u, y - u, x + u, y + u); g.DrawLine(pen, x - u, y + u, x + u, y - u); }
        }

        private void DrawBadge(Graphics g, PointF at, string text, float height, Color back, Color front)
        {
            using (var font = new Font(FontName, height * 0.66f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                float w = Math.Max(height, g.MeasureString(text, font).Width + height * 0.12f);
                var box = new RectangleF(at.X - w / 2, at.Y - height / 2, w, height);
                int alpha = (int)(255 * _contentOpacity);
                RectangleF rim = box; rim.Inflate(1.5f * _scale, 1.5f * _scale);
                using (GraphicsPath path = RoundRect(rim, rim.Height / 2)) using (var brush = new SolidBrush(Color.FromArgb(alpha, _colors.Back))) g.FillPath(brush, path);
                using (GraphicsPath path = RoundRect(box, height / 2)) using (var brush = new SolidBrush(Color.FromArgb(alpha, back))) g.FillPath(brush, path);
                box.Offset(0, height * 0.03f);
                box.Inflate(height, 0);
                using (var brush = new SolidBrush(Color.FromArgb(alpha, front))) g.DrawString(text, font, brush, box, format);
            }
        }

        /// <summary>Zeilen der Mitte: Uhr, Datum, Wetter mit nächstem Termin, Status. Es erscheint nur, was es gibt.</summary>
        private void DrawHubInfo(Graphics g, float r, Color color)
        {
            bool status = S.HubNetwork || S.HubVolume && _status.Volume >= 0 || S.HubBattery && _status.Battery >= 0;
            DateTime now = DateTime.Now;
            WeatherHour weather = S.HubWeather ? Weather.Now : null;
            CalendarEvent next = S.HubEvent && !GuestMode.On ? Agenda.Next() : null;
            var rows = new List<KeyValuePair<float, Action<float, float>>>(); // Höhe und Zeichnen(Mitte, Höhe)
            void Row(float h, Action<float, float> draw) => rows.Add(new KeyValuePair<float, Action<float, float>>(h, draw));
            if (S.HubClock) Row(0.50f, (y, h) => DrawLine(g, now.ToString("t"), new RectangleF(-r, y - h * 0.62f, r * 2, h * 1.24f), h * 0.88f, color, false, Chord(r, Math.Abs(y) + h * 0.34f) * 0.88f)); // mit "AM" sonst breiter als die Mitte
            if (S.HubDate) Row(S.HubClock ? 0.25f : 0.34f, (y, h) => DrawLine(g, now.ToString("ddd d. MMM", L.Culture), new RectangleF(-r * 0.95f, y - h * 0.7f, r * 1.9f, h * 1.4f), h * 0.78f, Color.FromArgb(200, color), false));
            AddHubRows(g, r, color, Row);
            if (S.HubTask && !Presenting.On && !GuestMode.On && NextTask() is TaskItem task) Row(0.28f, (y, h) => DrawLine(g, "☐ " + task.Title, new RectangleF(-r * 0.95f, y - h * 0.7f, r * 1.9f, h * 1.4f), h * 0.66f, Color.FromArgb(210, color), true, Chord(r, Math.Abs(y) + h * 0.34f) * 0.9f));
            if (weather != null || next != null) Row(rows.Count > 0 ? 0.30f : 0.44f, (y, h) => DrawAgendaRow(g, r, y, h, weather, next, color));
            if (status) Row(0.27f, (y, h) => _status.Draw(g, y, h * 0.74f, color, S));
            const float gap = 0.05f;
            float sum = rows.Sum(x => x.Key) + gap * (rows.Count - 1), room = ManyDocks ? 1.34f : 1.50f, k = Math.Min(rows.Count == 1 ? 1.15f : 1, room / Math.Max(0.1f, sum));
            float at = -sum * k / 2 - (ManyDocks ? 0.10f : 0);
            foreach (KeyValuePair<float, Action<float, float>> row in rows) { row.Value((at + row.Key * k / 2) * r, row.Key * k * r); at += (row.Key + gap) * k; }
        }

        private void DrawAgendaRow(Graphics g, float r, float y, float h, WeatherHour weather, CalendarEvent next, Color color)
        {
            string degrees = weather == null ? "" : Weather.Degrees(weather.Temp), time = next == null ? "" : (next.Start.Date == DateTime.Today ? "" : next.Start.ToString("ddd ", L.Culture)) + next.Start.ToString("t");
            using (var font = new Font(FontName, h * 0.66f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(color))
            using (var pen = new Pen(color, Math.Max(1, h * 0.07f)))
            {
                float w1 = weather == null ? 0 : h * 1.02f + g.MeasureString(degrees, font).Width, w2 = next == null ? 0 : h * 0.80f + g.MeasureString(time, font).Width, gap = w1 > 0 && w2 > 0 ? h * 0.2f : 0;
                float fit = Math.Min(1, r * 1.78f / (w1 + gap + w2));
                GraphicsState state = g.Save();
                g.TranslateTransform(0, y); g.ScaleTransform(fit, fit);
                float x = -(w1 + gap + w2) / 2, top = -g.MeasureString("0", font).Height / 2;
                if (weather != null)
                {
                    WeatherArt.Draw(g, weather.Symbol, new RectangleF(x, -h * 0.5f, h, h), Contrast.Luminance(HubColor(false)) < 0.3);
                    g.DrawString(degrees, font, brush, x + h * 1.02f, top);
                    x += w1 + gap;
                }
                if (next != null)
                {
                    float s = h * 0.56f, l = x + h * 0.10f; // kleines Kalenderblatt
                    g.DrawRectangle(pen, l, -s * 0.42f, s, s * 0.92f); g.DrawLine(pen, l, -s * 0.10f, l + s, -s * 0.10f);
                    g.DrawLine(pen, l + s * 0.28f, -s * 0.62f, l + s * 0.28f, -s * 0.34f); g.DrawLine(pen, l + s * 0.72f, -s * 0.62f, l + s * 0.72f, -s * 0.34f);
                    g.DrawString(time, font, brush, x + h * 0.78f, top);
                }
                g.Restore(state);
            }
        }

        private void DrawTile(Graphics g, RectangleF box, float opacity)
        {
            if (!_colors.HighContrast && StyleIcons.Tile(g, SystemIcons.StyleFor(S, Design), box, _colors.Back, TextColor, opacity)) return;
            using (GraphicsPath path = IconShapes.Path(RectangleF.Inflate(box, -box.Width * 0.02f, -box.Width * 0.02f), box.Width * 0.2f))
            using (var b = new SolidBrush(Color.FromArgb((int)(255 * opacity), Contrast.Mix(_colors.Back, TextColor, 0.12f)))) g.FillPath(b, path);
        }

        private void DrawWeatherTile(Graphics g, RectangleF box, float opacity)
        {
            DrawTile(g, box, opacity);
            float s = box.Width;
            WeatherHour now = Weather.Now;
            WeatherArt.Draw(g, now?.Symbol ?? "partlycloudy_day", new RectangleF(box.X + s * 0.20f, box.Y + s * (now == null ? 0.18f : 0.07f), s * 0.60f, s * 0.60f), _colors.Dark, opacity);
            if (now != null) DrawLine(g, Weather.Degrees(now.Temp), new RectangleF(box.X, box.Y + s * 0.65f, s, s * 0.30f), s * 0.25f, Color.FromArgb((int)(255 * opacity), TextColor), true);
        }

        private void DrawCalendarTile(Graphics g, RectangleF box, float opacity)
        {
            DrawTile(g, box, opacity);
            float s = box.Width; int a = (int)(255 * opacity);
            Color red = Color.FromArgb(a, Contrast.Ensure(_colors.Dark ? Color.FromArgb(0xFF, 0x7B, 0x72) : Color.FromArgb(0xC4, 0x2B, 0x1C), _colors.Back, _colors.Text, Contrast.Graphic));
            DrawLine(g, DateTime.Today.ToString("ddd", L.Culture).ToUpper(L.Culture), new RectangleF(box.X, box.Y + s * 0.07f, s, s * 0.26f), s * 0.19f, red, true);
            DrawLine(g, DateTime.Today.Day.ToString(), new RectangleF(box.X, box.Y + s * 0.27f, s, s * 0.62f), s * 0.50f, Color.FromArgb(a, TextColor), false);
        }

        private static readonly int[] CalendarColors = { 0x2F8FE0, 0xE0702F, 0x2FA85A, 0xA05FD0, 0xD04F7F, 0x9A8A20 };

        /// <summary>Symbol im Ring: Tag der Vorhersage oder Uhrzeit eines Termins. Der Titel steht nur in der Beschriftung unter der Maus.</summary>
        private void DrawInfo(Graphics g, object data, RectangleF box, float opacity)
        {
            DrawTile(g, box, opacity);
            float s = box.Width; int a = (int)(255 * opacity);
            Color text = Color.FromArgb(a, TextColor), soft = Color.FromArgb(a * 7 / 10, TextColor);
            if (data is WeatherDay day)
            {
                DrawLine(g, day.Date.ToString("ddd", L.Culture), new RectangleF(box.X, box.Y + s * 0.03f, s, s * 0.26f), s * 0.19f, day.Date == DateTime.Today ? Color.FromArgb(a, _colors.Accent) : soft, true);
                WeatherArt.Draw(g, day.Symbol, new RectangleF(box.X + s * 0.27f, box.Y + s * 0.24f, s * 0.46f, s * 0.46f), _colors.Dark, opacity);
                DrawLine(g, Weather.Degrees(day.Max) + " " + Weather.Degrees(day.Min), new RectangleF(box.X - s * 0.1f, box.Y + s * 0.69f, s * 1.2f, s * 0.26f), s * 0.20f, text, true);
            }
            else if (data as string == DriveMore)
            {
                float d = s * 0.13f;
                using (var dots = new SolidBrush(text)) for (int i = -1; i <= 1; i++) g.FillEllipse(dots, box.X + s / 2 + i * s * 0.22f - d / 2, box.Y + (s - d) / 2, d, d);
            }
            else if (data is string) // "+"
            {
                using (var pen = new Pen(text, s * 0.07f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                { float x = box.X + s / 2, y = box.Y + s / 2, k = s * 0.18f; g.DrawLine(pen, x - k, y, x + k, y); g.DrawLine(pen, x, y - k, x, y + k); }
            }
            else if (data is TaskItem task)
            {
                float d = s * 0.30f, x = box.X + (s - d) / 2, y = box.Y + s * 0.10f;
                Color line = task.Overdue ? Color.FromArgb(a, Contrast.Ensure(_colors.Dark ? Color.FromArgb(0xFF, 0x7B, 0x72) : Color.FromArgb(0xC4, 0x2B, 0x1C), _colors.Back, _colors.Text, Contrast.Graphic)) : Color.FromArgb(a, _colors.Accent);
                if (task.Done)
                {
                    using (var b = new SolidBrush(line)) g.FillEllipse(b, x, y, d, d);
                    using (var pen = new Pen(_colors.OnAccent, s * 0.045f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) g.DrawLines(pen, new[] { new PointF(x + d * 0.28f, y + d * 0.52f), new PointF(x + d * 0.44f, y + d * 0.68f), new PointF(x + d * 0.72f, y + d * 0.34f) });
                }
                else using (var pen = new Pen(line, s * 0.045f)) g.DrawEllipse(pen, x, y, d, d);
                using (var font = new Font(FontName, Math.Max(7.5f, s * 0.155f), task.Done ? FontStyle.Strikeout : FontStyle.Regular, GraphicsUnit.Pixel))
                using (var brush = new SolidBrush(task.Done ? soft : text))
                using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.LineLimit })
                    g.DrawString(task.Title, font, brush, new RectangleF(box.X + s * 0.03f, box.Y + s * 0.47f, s * 0.94f, s * 0.48f), format);
            }
            else if (data is CalendarEvent e)
            {
                bool today = e.Start.Date <= DateTime.Today;
                string time = e.AllDay ? L.T("AllDayShort") : e.Start.ToString("t");
                if (!today) DrawLine(g, e.Start.ToString("ddd", L.Culture), new RectangleF(box.X, box.Y + s * 0.08f, s, s * 0.26f), s * 0.19f, soft, true);
                DrawLine(g, time, new RectangleF(box.X - s * 0.1f, box.Y + s * (today ? 0.28f : 0.33f), s * 1.2f, s * 0.36f), s * (time.Length > 5 ? 0.19f : 0.27f), text, true);
                using (GraphicsPath path = RoundRect(new RectangleF(box.X + s * 0.22f, box.Y + s * 0.78f, s * 0.56f, s * 0.07f), s * 0.035f))
                using (var b = new SolidBrush(Color.FromArgb(a, Palette.Rgb(CalendarColors[e.Color % CalendarColors.Length])))) g.FillPath(b, path);
                if (e.Join != null) using (var b = new SolidBrush(Color.FromArgb(a, _colors.Accent))) g.FillEllipse(b, box.X + s * 0.80f, box.Y + s * 0.07f, s * 0.13f, s * 0.13f); // Besprechung mit Link
            }
        }

        // ------------------------------------------------------------------ Mausgeste

        private bool _gesture;
        private Point? _gestureBack;  // Ort eines dauerhaft offenen Docks, zu dem es zurückkehrt

        /// <summary>Mittlere Taste wird gehalten: Dock an den Mauszeiger holen.</summary>
        public void StartGesture()
        {
            if (DialogOpen || _menuOpen || _gesture || _dragging) return;
            Point mouse = Cursor.Position;
            _gestureBack = Visible ? _anchor : (Point?)null;
            _gesture = true;
            if (Visible) { _path.RemoveRange(1, _path.Count - 1); _anchor = mouse; if (_raised || !OnDesktop) StayOnTop(); AfterNavigate(); RefreshBackdrop(true); }
            else ShowAt(mouse, true);
            StayOnTop();
            _hot = null;
            Render();
        }

        /// <summary>Losgelassen: starten, was in dieser Richtung liegt. In der Mitte losgelassen heißt abbrechen.</summary>
        public void EndGesture()
        {
            if (!_gesture) return;
            _gesture = false;
            Cell chosen = Nearest(PointToDock(Cursor.Position));
            Point? back = _gestureBack;
            if (chosen != null && (chosen.Item.Kind == ItemKind.Group || chosen.Item.Kind == ItemKind.LiveFolder)) { ClickCell(chosen); return; } // Gruppe bleibt offen, dort normal klicken
            if (chosen != null) ClickCell(chosen);
            if (back == null) { if (_anim.Enabled && chosen != null) _hideWhenDone = true; else HideDock(); return; }
            var timer = new Timer { Interval = chosen == null ? 1 : 420 }; // erst die Klick-Animation zeigen
            timer.Tick += (s, e) => { timer.Dispose(); if (IsDisposed || !Visible || _path.Count > 1) return; _anchor = back.Value; Rebuild(); RefreshBackdrop(true); if (OnDesktop) SendBehind(); };
            timer.Start();
        }

        private Cell Nearest(PointF p) { return OverHub(p) || _cells.Count == 0 ? null : _cells.OrderBy(c => Distance(c.Pos, p)).First(); }

        // ------------------------------------------------------------------ Gamepad

        public void OnGamepad(GamepadWatcher.Button button)
        {
            if (DialogOpen || _menuOpen) return;
            if (button == GamepadWatcher.Button.Toggle) { if (Visible && HasFocus && !S.AlwaysOpen) HideDock(); else if (Visible) BringToFront(); else ShowDock(true); return; }
            if (!Visible || !HasFocus) return; // nie in ein Spiel hineinfunken
            switch (button)
            {
                case GamepadWatcher.Button.Left: MoveSelection(-1); break;
                case GamepadWatcher.Button.Right: MoveSelection(1); break;
                case GamepadWatcher.Button.Start: Run(DockAction.Start); break;
                case GamepadWatcher.Button.Back: if (_path.Count > 1) GoBack(); else if (S.AlwaysOpen) Native.SetForegroundWindow(_previousWindow); else HideDock(); break;
                case GamepadWatcher.Button.NextDock: StepDock(1); break;
                case GamepadWatcher.Button.PreviousDock: StepDock(-1); break;
                case GamepadWatcher.Button.Menu: ShowMenuAtSelection(); break;
            }
        }

        // ------------------------------------------------------------------ Touch und Stift

        private bool _touch, _spinning;
        private bool _byFinger; // zuletzt mit dem Finger bedient
        private double _spinAngle, _spinSpeed;
        private long _spinTime;

        /// <summary>Windows schickt für Finger und Stift Mausnachrichten mit dieser Kennung.</summary>
        private static bool FromTouch => ((long)Native.GetMessageExtraInfo() & 0xFFFFFF00) == 0xFF515700;

        private double AngleOf(PointF p) { return IsFlow ? FlowAngle(p) : Math.Atan2(p.Y, p.X); }

        /// <summary>Wischen auf dem Ring dreht ihn mit dem Finger.</summary>
        private void Spin(PointF p)
        {
            double angle = AngleOf(p), step = angle - _spinAngle;
            if (IsFlow) { } else if (step > Math.PI) step -= Math.PI * 2; else if (step < -Math.PI) step += Math.PI * 2;
            long now = _clock.ElapsedMilliseconds;
            if (now > _spinTime) _spinSpeed = _spinSpeed * 0.6 + step / (now - _spinTime) * 0.4;
            _spinTime = now; _spinAngle = angle;
            _rotation = _targetRotation = _layout.Bounded(_rotation + step);
            _turnSpeed = 0;
            Render();
        }

        /// <summary>Mit Schwung ausrollen und auf einem Symbol einrasten.</summary>
        private void EndSpin()
        {
            double coast = _clock.ElapsedMilliseconds - _spinTime > 80 ? 0 : _spinSpeed * 220;
            _targetRotation = _layout.Bounded(Math.Round((_rotation + coast) / _layout.Step) * _layout.Step);
            _turnSpeed = coast == 0 ? 0 : Math.Max(-12, Math.Min(12, _spinSpeed * 1000));
            StartAnimation();
        }

        // ------------------------------------------------------------------ Zuletzt benutzte Dateien

        private readonly Timer _longPress = new Timer { Interval = 550 };

        private static bool HasRecent(DockItem item) { return item.Kind == ItemKind.Shortcut && !item.HideRecent && item.OpenWith == null && FileActions.TakesFiles(item) && !GuestMode.On && !Presenting.On && RecentFiles.Allowed; }

        /// <summary>Langer Druck auf ein Programm: seine zuletzt benutzten Dateien als Ring.</summary>
        private void OnLongPress()
        {
            _longPress.Stop();
            Cell cell = _pressed;
            if (cell == null || _dragging || !HasRecent(cell.Item) || HitTest(PointToDock(Cursor.Position)) != cell) return;
            Capture = false;
            CancelDrag();
            StartAnimation();
            ShowRecent(cell.Item);
        }

        private void ShowRecent(DockItem item)
        {
            RecentFiles.Read(item, files =>
            {
                Post(() =>
                {
                    if (files.Count == 0) { ShowHint(L.T("RecentNone"), 2.5); return; }
                    var list = new DockItem { Kind = ItemKind.WindowList, Name = item.Name };
                    list.Children.AddRange(files.Select(f => new DockItem { Name = Path.GetFileName(f.TrimEnd('\\')), Target = f, OpenWith = item }));
                    bool byKey = _keyboardFocus;
                    Navigate(list);
                    if (byKey) MoveSelection(1);
                });
            });
        }

        /// <summary>Mehrere Fenster offen: als eigener Ring zur Auswahl, dazu "Neues Fenster".</summary>
        private void ShowWindows(DockItem item, List<AppWindow> windows)
        {
            var list = new DockItem { Kind = ItemKind.WindowList, Name = item.Name };
            foreach (AppWindow w in windows.Take(20))
                list.Children.Add(new DockItem { Kind = ItemKind.Window, Name = w.Title, Window = w.Handle, Preview = w.Preview, Target = item.Target, IconPath = item.IconPath });
            list.Children.Add(new DockItem { Name = L.T("NewWindow"), Target = item.Target, WorkingDirectory = item.WorkingDirectory, IconPath = item.IconPath, ForceNew = true });
            bool byKey = _keyboardFocus;
            Navigate(list);
            if (byKey) MoveSelection(1); // gleich das erste Fenster anbieten
        }

        /// <summary>Nach der Auswahl aus der Fensterliste zurück zur vorigen Ansicht.</summary>
        private void GoBackTo(DockItem chosen)
        {
            if (Current.Kind != ItemKind.WindowList) return;
            _path.RemoveAt(_path.Count - 1);
            AfterNavigate();
        }

        private void Launch(DockItem item, bool asAdmin)
        {
            Launcher.Start(item, asAdmin, message =>
                Post(() => RunDialog(() => Dialogs.Error(Visible ? this : null, message))), S.OpenHere ? Monitors.NumberOf(Screen.FromPoint(_center)) : 0);
            if (item.ForceNew) GoBackTo(item);
            AfterLaunch(item);
        }

        private void AfterLaunch(DockItem started)
        {
            // Über die Suche gestartet und noch nicht im Dock: Anheften anbieten
            if (started != null && Searching && !InDock(started) && !Managed) { _offer = started; _offerUntil = DateTime.UtcNow.AddSeconds(12); }
            _searchMode = false;
            if (Searching) { _search = ""; Rebuild(); }
            if (!S.HideAfterLaunch) { Render(); return; }
            if (_offer != null) _offerUntil = DateTime.UtcNow.AddMinutes(10); // beim nächsten Öffnen zeigen
            if (UseAnimation && _anim.Enabled) _hideWhenDone = true; // erst die Klick-Animation zeigen
            else HideDock();
        }

        private void AcceptOffer()
        {
            DockItem item = _offer;
            _offer = null;
            if (item == null || InDock(item)) return;
            _path.RemoveRange(1, _path.Count - 1);
            AddItems(new List<DockItem> { new DockItem { Kind = item.Kind, Name = item.Name, Target = item.Target } });
        }

        // ------------------------------------------------------------------ Suche

        private static DockItem FindParent(DockItem root, DockItem item)
        {
            if (root.Children.Contains(item)) return root;
            return root.Children.Select(c => FindParent(c, item)).FirstOrDefault(p => p != null);
        }

        /// <summary>Ohne die Schritte von Abläufen: Sie sind keine eigenen Einträge.</summary>
        internal static IEnumerable<DockItem> AllItems(DockItem root) { return root.Kind == ItemKind.Sequence ? Enumerable.Empty<DockItem>() : root.Children.SelectMany(c => new[] { c }.Concat(AllItems(c))); }
        /// <summary>Einträge aller Docks, die des gezeigten zuerst.</summary>
        private IEnumerable<DockItem> Everything => AllItems(Root).Concat(_config.VisibleRoots.Where(r => r != Root).SelectMany(AllItems));

        private DockItem ParentOf(DockItem item) { return _config.Roots.Select(r => FindParent(r, item)).FirstOrDefault(p => p != null); }

        private static bool UsesLink(DockItem root, DockItem removed)
        {
            bool Same(DockItem a, DockItem b) => !string.IsNullOrEmpty(a.Target) && string.Equals(a.Target, b.Target, StringComparison.OrdinalIgnoreCase) || b.Children.Any(c => Same(a, c));
            return root.Children.Any(c => Same(c, removed) || UsesLink(c, removed));
        }

        private bool InDock(DockItem item)
        {
            return Everything.Any(i => i == item || i.Kind == ItemKind.System && item.Kind == ItemKind.System && i.Target == item.Target || i.Kind == ItemKind.Shortcut && !string.IsNullOrEmpty(i.Target) && string.IsNullOrEmpty(i.Arguments) && i.Target.Equals(item.Target, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Treffer aus dem ganzen Dock (auch aus Gruppen) und aus allen installierten Apps, beste zuerst.</summary>
        private List<DockItem> FindMatches()
        {
            AppCatalog.Refresh(Post, () => { if (Searching && Visible) SetSearch(_search); });
            bool inside = ContentSearch.Is(_search);
            string text = ContentSearch.Text(_search);
            int Rank(DockItem item)
            {
                string target = item.Target ?? "";
                bool noFile = target.StartsWith("shell:", StringComparison.OrdinalIgnoreCase) || item.Kind == ItemKind.System;
                return SearchRank.Of(item.Name, noFile ? null : target.Substring(target.LastIndexOfAny(new[] { '\\', '/' }) + 1), text);
            }
            List<DockItem> mine = Everything.Except(_config.VisibleRoots.SelectMany(AllItems).Where(Locks.Closed).SelectMany(AllItems)).ToList();
            var names = new HashSet<string>(mine.Select(i => i.Name ?? ""), StringComparer.CurrentCultureIgnoreCase);
            IEnumerable<DockItem> others = Layouts.Active.Select(Layouts.Item).Concat(AppCatalog.Known).Concat(WindowsSettings.All()).Where(a => !names.Contains(a.Name ?? ""));
            // Bei gleichem Rang zählt, was oft gewählt wird, dann was schon im Dock liegt.
            DockItem answer = FindAnswer();
            List<DockItem> actions = Commands.For(text, S).Take(12).ToList();
            if (S.SearchEmoji && text.TrimStart().StartsWith(":", StringComparison.Ordinal) && actions.Count > 0) return actions;
            List<DockItem> hits = (answer == null ? Enumerable.Empty<DockItem>() : new[] { answer }).Concat(actions).Concat(
                mine.Select(i => new { Item = i, Rank = Rank(i), Foreign = 0 }).Concat(others.Select(i => new { Item = i, Rank = Rank(i), Foreign = 1 })).Where(x => x.Rank >= 0)
                .OrderBy(x => x.Rank).ThenByDescending(x => SearchRank.Habit(x.Item)).ThenBy(x => x.Foreign).ThenBy(x => (x.Item.Name ?? "").Length).Take(inside ? 4 : Math.Max(4, 12 - actions.Count)).Select(x => x.Item)).ToList();
            if (inside && text.Trim().Length > 0) hits.AddRange(FileHits(text.Trim()).Where(f => !hits.Any(h => string.Equals(h.Target, f.Target, StringComparison.OrdinalIgnoreCase))).Take(12));
            return hits;
        }

        /// <summary>Vollständiger Name des gewählten Treffers, wenn er mit der Eingabe beginnt.</summary>
        private string Completion
        {
            get
            {
                string name = _hot?.Item.Name ?? "";
                return Searching && name.StartsWith(_search, StringComparison.CurrentCultureIgnoreCase) ? name : "";
            }
        }

        // ------------------------------------------------------------------ Animation

        private float Strength => S.AnimationLevel == AnimationLevel.Subtle ? 0.6f : S.AnimationLevel == AnimationLevel.Lively ? 1.3f : 1;
        private double Damping(double subtle, double normal, double lively) { return S.AnimationLevel == AnimationLevel.Subtle ? subtle : S.AnimationLevel == AnimationLevel.Lively ? lively : normal; }
        private float ZoomMax => S.HoverShrinks ? -0.10f * Strength : Designs.Zoom(Design) * Strength;

        // Öffnen und Schließen: t läuft von 0 nach 1, beim Schließen zurück.
        private struct Pose { public float Spread, X, Y, Turn, Alpha, Rise; public bool Fan, Swirl; public float SX, SY; }
        private OpenStyle Opening => S.Opening;
        private bool Fans => Opening == OpenStyle.Fan || Opening == OpenStyle.Design && Basis == DockDesign.Aqua;
        private float OpenSeconds => (Swirls ? 0.62f : Opening == OpenStyle.Iris ? 0.4f : Fans ? 0.46f : Opening != OpenStyle.Design ? 0.22f : Basis == DockDesign.Liquid || Basis == DockDesign.LiquidPhone ? 0.5f : Basis == DockDesign.Glow || Basis == DockDesign.Aero || Aperture || Basis == DockDesign.Tube || Basis == DockDesign.Teletext || Basis == DockDesign.DosText || Basis == DockDesign.TubeRadio || Basis == DockDesign.SciFi || Basis == DockDesign.PixelArt || Basis == DockDesign.Arcade || Designs.IsXp(Basis) ? 0.34f : 0.22f) * (S.AnimationLevel == AnimationLevel.Subtle ? 0.8f : 1);

        private static float Ease(float t) { t = 1 - Math.Max(0, Math.Min(1, t)); return 1 - t * t * t; }
        /// <summary>Schießt ein wenig über das Ziel hinaus.</summary>
        private static float Back(float t, float amount) { t = Math.Max(0, Math.Min(1, t)) - 1; return 1 + (amount + 1) * t * t * t + amount * t * t; }

        private Pose PoseAt(float t)
        {
            float e = Ease(t);
            if (ClosingPose(t) is Pose going) return going;
            if (Swirls) { float quick = Ease(t * 1.8f); return new Pose { Spread = 1, X = 0.55f + 0.45f * quick, Y = 0.55f + 0.45f * quick, Alpha = quick, Swirl = t < 1 }; }
            if (Opening == OpenStyle.Iris || Aperture) return new Pose { Spread = 1, X = 1, Y = 1, Alpha = Ease(t * 3), Turn = -(1 - e) * 0.25f };
            if (Fans) { float quick = Ease(t * 1.8f); return new Pose { Spread = 1, X = 0.5f + 0.5f * quick, Y = 0.5f + 0.5f * quick, Alpha = quick, Fan = t < 1 }; }
            var p = new Pose { Spread = 0.6f + 0.4f * e, Turn = -(1 - e) * 0.5f, Alpha = e };
            if (Opening == OpenStyle.Design)
                switch (Basis)
                {
                    case DockDesign.Windows11: p.Spread = 0.94f + 0.06f * e; p.Turn = 0; p.Rise = (1 - e) * 22 * _scale; break; // steigt auf wie das Startmenü
                    case DockDesign.Luna: case DockDesign.LunaOlive: case DockDesign.LunaSilver: case DockDesign.Royale: case DockDesign.RoyaleNoir: case DockDesign.Zune: case DockDesign.Plex: case DockDesign.Slate: case DockDesign.Jade:
                    case DockDesign.Aero: p.Spread = 0.75f + 0.25f * Back(t, 1.4f * Strength); p.Turn = 0; p.Alpha = Ease(t * 1.8f); break;
                    case DockDesign.Win31: case DockDesign.Win95: case DockDesign.Win2000: case DockDesign.Platinum: case DockDesign.BeOS: case DockDesign.NextStep: case DockDesign.Amiga: case DockDesign.Win1: case DockDesign.System7: case DockDesign.Rhapsody: case DockDesign.OS2:
                    case DockDesign.Flat: p.Spread = 1; p.Turn = 0; break; // blendet nur ein
                    case DockDesign.Win8: case DockDesign.Win10: case DockDesign.Phone7: case DockDesign.Phone8: p.Spread = 0.9f + 0.1f * e; p.Turn = (1 - e) * 0.35f * Strength; break; // schwenkt herein wie die Kacheln
                    case DockDesign.Tube: case DockDesign.Teletext: case DockDesign.DosText: case DockDesign.TubeRadio: case DockDesign.SciFi: // wie eine Bildröhre: erst ein Strich, dann das Bild
                        p.Spread = p.X = p.Y = 1; p.Turn = 0; p.Alpha = Ease(t * 3); p.SX = 0.25f + 0.75f * Ease(t * 2.4f); p.SY = 0.02f + 0.98f * Ease((t - 0.35f) / 0.65f); return p;
                    case DockDesign.PixelArt: case DockDesign.Arcade: // in groben Stufen
                        p.Spread = 0.4f + 0.6f * (float)Math.Ceiling(t * 5) / 5; p.Turn = 0; p.Alpha = 1; break;
                    case DockDesign.Vinyl: case DockDesign.Compass: case DockDesign.Roulette: case DockDesign.Clockwork: case DockDesign.Rotary: case DockDesign.Disco:
                    case DockDesign.Synthwave:
                    case DockDesign.Glow: p.Spread = 0.7f + 0.3f * e; p.Turn = -(1 - e) * 1.8f * Strength; break; // wirbelt herein
                    case DockDesign.Liquid: case DockDesign.LiquidPhone: // Tropfen, der nachschwingt
                        float wobble = t >= 1 ? 0 : (float)(Math.Exp(-4.5 * t) * Math.Cos(t * 13)) * 0.14f * Strength;
                        p.Spread = 0.5f + 0.5f * Ease(t * 1.7f); p.Turn = 0; p.Alpha = Ease(t * 2.2f);
                        p.X = p.Spread * (1 + wobble); p.Y = p.Spread * (1 - wobble); return p;
                }
            p.X = p.Y = p.Spread;
            return p;
        }

        /// <summary>Beim Auffächern kommen die Symbole nacheinander aus der Mitte.</summary>
        private float FanAt(int index) { return (_open - 0.5f * index / Math.Max(1, _cells.Count)) / 0.5f; }

        /// <summary>Kurzes Ausblenden vor dem Schließen; danach ist das Fenster wirklich zu.</summary>
        private void PlayClosing()
        {
            if (!Visible || !UseAnimation || _suspended || _open < 1 || _surface == null) return;
            _hot = null; _hubHot = false; _labelFor = null;
            DropLeaf();
            float seconds = ClosingSeconds;
            _closing = true;
            long start = _clock.ElapsedMilliseconds;
            try
            {
            while (true)
            {
                float t = 1 - (_clock.ElapsedMilliseconds - start) / 1000f / seconds;
                if (t <= 0) break;
                _open = t;
                Render();
                try { if (Native.DwmFlush() != 0) System.Threading.Thread.Sleep(8); }
                catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException) { System.Threading.Thread.Sleep(8); }
            }
            }
            finally { _closing = false; }
        }
        private bool _closing;

        private void StartAnimation()
        {
            if (!UseAnimation)
            {
                _open = _enter = _labelIn = 1; _rotation = _targetRotation; _turnSpeed = 0; _labelFor = _hot;
                foreach (Cell c in _cells) { c.Zoom.Set(ZoomGoal(c)); c.Near.Set(NearGoal(c)); }
                Render();
                return;
            }
            if (_anim.Enabled) return;
            _lastTick = _clock.ElapsedMilliseconds;
            _anim.Start();
        }

        private void Animate()
        {
            long now = _clock.ElapsedMilliseconds;
            float dt = Math.Min(60, now - _lastTick) / 1000f;
            _lastTick = now;
            bool busy = false;

            if (_open < 1) { _open = Math.Min(1, _open + dt / OpenSeconds); busy = true; }
            if (_enter < 1) { _enter = Math.Min(1, _enter + dt / 0.24f); busy = true; }
            if (!S.AnimateTurn) { _rotation = _targetRotation; _turnSpeed = 0; }
            double diff = _targetRotation - _rotation;
            // Gedämpfte Feder: nimmt Schwung mit, schwingt etwa 6 % über und rastet weich ein.
            if (Math.Abs(diff) > 0.0008 || Math.Abs(_turnSpeed) > 0.01) { Spring.Step(ref _rotation, ref _turnSpeed, _targetRotation, 13, Damping(1, 0.66, 0.42), dt); busy = true; }
            else { _rotation = _targetRotation; _turnSpeed = 0; }
            if (_swing != 0 || _swingSpeed != 0) { Spring.Step(ref _swing, ref _swingSpeed, 0, 9, .28, dt); if (Math.Abs(_swing) < .05 && Math.Abs(_swingSpeed) < .5) _swing = _swingSpeed = 0; else busy = true; }
            if (_labelFor != _hot) { _labelFor = _hot; _labelIn = 0; if (_hot != null) _hot.Moved = now; }
            if (_labelIn < 1 && _hot != null) { _labelIn = Math.Min(1, _labelIn + dt / 0.16f); busy = true; }
            foreach (Cell c in _cells)
            {
                // Wachsen federt, Schrumpfen gleitet ruhig zurück.
                busy |= c.Zoom.Move(ZoomGoal(c), c == _hot ? 24 : 18, c == _hot ? Damping(1, 0.5, 0.34) : 1, dt);
                busy |= c.Near.Move(NearGoal(c), 18, c == _hot ? 0.7 : 1, dt);

                float press = c == _pressed && !_dragging ? 1 : 0;
                if (Math.Abs(press - c.Press) > 0.01f) { c.Press += (press - c.Press) * (1 - (float)Math.Exp(-dt * 38)); busy = true; }
                else c.Press = press;
                if (c.Moved >= 0) { if (S.HoverMotion == HoverMotion.None || now - c.Moved > MotionMs) c.Moved = -1; else busy = true; }
                if (c.Clicked >= 0) { if (now - c.Clicked > ClickMs) c.Clicked = -1; else busy = true; }
            }
            if (_clock.ElapsedMilliseconds - _attentionSince < PulseMs && _cells.Any(c => c.Item.Kind == ItemKind.Group ? AllItems(c.Item).Any(Flashes) : Flashes(c.Item))) busy = true;
            if (_hideWhenDone && !_cells.Any(c => c.Clicked >= 0 && now - c.Clicked < ClickMs * 0.6f)) { HideDock(); return; }
            if (Arriving || _fadeFrom != null || _leafFrom != null) busy = true;
            if (_seasonFor > 0) { _seasonFor -= dt; _seasonTime += dt * Math.Min(1, _seasonFor); if (Seasons.Today() != Occasion.None) busy = true; else _seasonFor = 0; }
            if (!busy) _anim.Stop();
            // Unter dem ruhenden Zeiger steht nach dem Blättern ein anderes Cover.
            if (IsFlow && !_keyboardFocus && !_dragging && !_spinning && !_menuOpen && Bounds.Contains(Cursor.Position)) UpdateHot(PointToDock(Cursor.Position), false);
            Render();
            if (_leafFrom == null && _surface != null && _fitSize.Width > 0 && _surface.Size != _fitSize) { _surface.Dispose(); _surface = new LayeredSurface(_fitSize); Render(); } // nach dem Wechsel wieder so klein wie nötig
        }

        /// <summary>1 für das gewählte Symbol; bei den macOS-Designs wachsen auch die Nachbarn mit.</summary>
        private float ZoomGoal(Cell c)
        {
            if (!S.AnimateHover && !S.HoverShrinks || IsFlow) return 0;
            if (c == _hot) return 1;
            if (_hot == null || _dragging || S.HoverShrinks) return 0;
            float near = 1 - Distance(c.Home, _hot.Home) / (_layout.Icon * 2.6f);
            return near <= 0 ? 0 : (Magnifies ? 0.75f : 0.4f) * near;
        }

        private float NearGoal(Cell c) { return c == _hot && !_dragging ? 1 : 0; }

        /// <summary>Nachbarn machen dem gewählten Symbol Platz.</summary>
        private void MakeRoom()
        {
            foreach (Cell c in _cells) c.Pos = c.Home;
            if (!S.AnimateRoom || S.HoverShrinks || IsFlow) return; // kleiner werden braucht keinen Platz
            float reach = _layout.Icon * 2.6f;
            foreach (Cell big in _cells)
            {
                if (big.Near.Value <= 0.005f) continue;
                foreach (Cell c in _cells)
                {
                    float d = Distance(c.Home, big.Home);
                    if (c == big || d >= reach || d < 1) continue;
                    float push = _layout.Icon * (Magnifies ? 0.20f : 0.13f) * Strength * big.Near.Value * (1 - d / reach) * 1.6f;
                    c.Pos = new PointF(c.Pos.X + (c.Home.X - big.Home.X) / d * push, c.Pos.Y + (c.Home.Y - big.Home.Y) / d * push);
                }
            }
        }

        private void Rotate(double steps)
        {
            Sounds.Play(Sounds.Kind.Turn, Design);
            _targetRotation = _layout.Bounded(_targetRotation + steps * _layout.Step);
            StartAnimation();
        }

        // ------------------------------------------------------------------ Zeichnen

        private void Render()
        {
            if (_surface == null || _layout == null) return;
            long started = Stopwatch.GetTimestamp();
            IconShapes.Current = OwnDesigns.Of(Design)?.Icons ?? IconShape.Original;
            Graphics g = _surface.Graphics;
            g.ResetTransform();
            g.Clear(Color.Transparent);
            float cx = _surface.Size.Width / 2, cy = _surface.Size.Height / 2, rx = cx - 2 - Math.Abs(_layout.Shift.X), ry = cy - 2 - Math.Abs(_layout.Shift.Y);
            g.TranslateTransform(cx, cy);
            if (_swing != 0) { g.RotateTransform((float)_swing); g.ScaleTransform(1 - (float)Math.Abs(_swing) * .006f, 1 + (float)Math.Abs(_swing) * .003f); } // pendelt und gibt etwas nach

            Pose pose = PoseAt(_open);
            float ease = pose.Alpha;
            if (pose.SX > 0) g.ScaleTransform(pose.SX, pose.SY);
            if (pose.Rise > 0) g.TranslateTransform(0, Math.Min(pose.Rise, 30 * _scale));
            float enter = 1 - (1 - _enter) * (1 - _enter) * (1 - _enter);
            // Die Fläche gleitet von der alten zur neuen Größe, höchstens so weit, wie das Fenster reicht.
            float Size0(float from, float to, float room) => from <= 0 || _enter >= 1 ? 1 : Math.Min(room / to, 1 + (from / to - 1) * (1 - enter));
            float bx, by;
            (bx, by) = (Math.Min(rx / _layout.Extent.Width, pose.X * Size0(_fromExtent.Width, _layout.Extent.Width, rx)), Math.Min(ry / _layout.Extent.Height, pose.Y * Size0(_fromExtent.Height, _layout.Extent.Height, ry)));
            GraphicsPath blades = Aperture && _open < 1 && !(_closing && S.Closing > CloseStyle.Reverse) ? Blades(Ease(_open), Math.Max(_layout.Extent.Width + Math.Abs(_layout.Shift.X), _layout.Extent.Height + Math.Abs(_layout.Shift.Y))) : null;
            GraphicsState whole = null;
            if (blades != null) { whole = g.Save(); g.SetClip(blades); }
            DrawBackground(g, bx, by);
            DrawLive(g, bx, by);

            Occasion season = _colors.HighContrast ? Occasion.None : Seasons.Today();
            if (season != Occasion.None) InsideDisc(g, () => { g.TranslateTransform(_layout.Shift.X, _layout.Shift.Y); Seasons.Draw(g, season, _layout.Extent.Width * pose.X - 2, _layout.Extent.Height * pose.Y - 2, S.SeasonStrength, _seasonTime, _scale, _colors.Dark); });

            _shownRotation = _rotation + pose.Turn - (1 - enter) * 0.22;
            PointF[] positions = _layout.Positions(_shownRotation, pose.Spread * (0.82f + 0.18f * enter));
            _contentOpacity = enter;
            bool still = _rotation == _targetRotation && _open >= 1 && _enter >= 1;
            for (int i = 0; i < _cells.Count; i++)
            {
                float out1 = pose.Fan ? Back(FanAt(i), 1.6f * Strength) : 1;
                _cells[i].Home = pose.Swirl ? Swirl(positions, i) : new PointF(positions[i].X * out1, positions[i].Y * out1);
                _cells[i].Appear = pose.Fan ? Ease(FanAt(i)) : pose.Swirl ? Ease(SwirlAt(i) * 1.6f) : 1;
            }
            MakeRoom();
            if (IsFlow) DrawFlow(g);
            else
            {
            foreach (Cell c in _cells) if (c.Near.Value > 0.01f && !_dragging) InsideDisc(g, () => DrawGlow(g, c, _layout.Icon * (1 + ZoomMax * c.Zoom)));
            foreach (Cell c in _cells) if (c.Zoom <= 0.01f && c.Clicked < 0) DrawCell(g, c, still);
            foreach (Cell c in _cells.Where(c => c.Zoom > 0.01f || c.Clicked >= 0).OrderBy(c => c.Zoom.Value)) DrawCell(g, c, still);
            }

            DrawHub(g);
            if (IsFlow) DrawFlowTitle(g);
            else if (Labels == LabelMode.Always) foreach (Cell c in _cells) if (c != _hot) DrawLabel(g, c, false);
            if (_hot != null && Labels != LabelMode.Never && !_dragging && !IsFlow) DrawLabel(g, _hot, true);
            if (_dragging && _pressed != null) DrawIcon(g, _pressed.Item, _ghost, _layout.Icon * 1.05f, false, 0.85f);

            if (blades != null)
            {
                g.Restore(whole);
                using (blades) using (var edge = new Pen(Accent((int)(210 * (1 - _open))), Math.Max(2, 2.2f * _scale)) { LineJoin = LineJoin.Round }) InsideDisc(g, () => g.DrawPath(edge, blades));
            }
            DrawFade(g);
            DrawLeaf(g);
            _surface.Present(Handle, new Point(_center.X - _surface.Size.Width / 2, _center.Y - _surface.Size.Height / 2), (byte)(255 * ease));
            double ms = (Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency;
            FrameTime = FrameTime == 0 ? ms : FrameTime * 0.95 + ms * 0.05;
        }

        /// <summary>Schnee, Blätter und Co. bewegen sich nach dem Öffnen eine Weile und bleiben dann stehen; das spart Strom.</summary>
        private const float SeasonSeconds = 12;
        private float _seasonFor;
        private double _seasonTime;
        private float _contentOpacity = 1;
        /// <summary>Mittlere Zeichenzeit eines Bildes in Millisekunden, für den Fehlerbericht.</summary>
        public static double FrameTime { get; private set; }
        private static readonly string FontName = FontFamily.Families.Any(f => f.Name == "Segoe UI Variable Text") ? "Segoe UI Variable Text" : "Segoe UI";
        private Color TextColor => _colors.Text;
        private Color Accent(int alpha) { return Color.FromArgb(alpha, _colors.Accent); }
        private bool HasImage => !string.IsNullOrEmpty(S.BackgroundImage);

        private void DrawBackground(Graphics g, float sx, float sy)
        {
            if (_background == null) _background = CreateBackground();
            float mx = _layout.Shift.X * sx, my = _layout.Shift.Y * sy;
            if (sx == 1 && sy == 1) { g.DrawImage(_background, (int)mx - _background.Width / 2, (int)my - _background.Height / 2, _background.Width, _background.Height); return; }
            float w = _background.Width * sx, h = _background.Height * sy;
            InterpolationMode old = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.Bilinear;
            g.DrawImage(_background, mx - w / 2, my - h / 2, w, h);
            g.InterpolationMode = old;
        }

        private Bitmap CreateBackground()
        {
            Bitmap disc = CreateDisc();
            if (_layout.Cut <= 0) return disc;
            // Halbkreis: jenseits der geraden Kante wegnehmen und dort eine Linie ziehen
            RectangleF body = _layout.Body;
            var half = new Bitmap(disc.Width, disc.Height, PixelFormat.Format32bppPArgb);
            using (disc) using (Graphics g = Graphics.FromImage(half))
            {
                g.TranslateTransform(half.Width / 2, half.Height / 2);
                float far = disc.Width + disc.Height, c = _layout.Cut;
                RectangleF keep = RectangleF.FromLTRB(-far, -far, far, far);
                foreach (PointF n in _layout.Edges) keep.Intersect(n.Y > 0 ? RectangleF.FromLTRB(-far, -far, far, c) : n.Y < 0 ? RectangleF.FromLTRB(-far, -c, far, far) : n.X > 0 ? RectangleF.FromLTRB(-far, -far, c, far) : RectangleF.FromLTRB(-c, -far, far, far));
                g.SetClip(keep);
                g.DrawImage(disc, -half.Width / 2, -half.Height / 2, disc.Width, disc.Height);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float e = _layout.Extent.Width, f = _layout.Extent.Height, line = Math.Max(1, _scale) * (_strongBorder ? 1.5f : 1);
                foreach (PointF n in _layout.Edges)
                {
                bool upright = n.X != 0;
                float reach = (upright ? f * (float)Math.Sqrt(Math.Max(0, 1 - c * c / (e * e))) : e * (float)Math.Sqrt(Math.Max(0, 1 - c * c / (f * f)))) - 1, at = (n.X + n.Y > 0 ? 1 : -1) * (c - line / 2);
                using (var pen = new Pen(_strongBorder ? Color.FromArgb(230, TextColor) : Color.FromArgb((int)(90 * Math.Min(1, _opacity * 5)), TextColor), line))
                    if (upright) g.DrawLine(pen, at, -reach, at, reach); else g.DrawLine(pen, -reach, at, reach, at);
                }
            }
            return half;
        }

        private Bitmap CreateDisc()
        {
            float pad = Designs.Margin(Design) * _scale, a = _layout.Extent.Width, b = _layout.Extent.Height;
            var bmp = new Bitmap(((int)(a + pad) + 1) * 2, ((int)(b + pad) + 1) * 2, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TranslateTransform(bmp.Width / 2, bmp.Height / 2);
                var rect = new RectangleF(-a + 1, -b + 1, a * 2 - 2, b * 2 - 2);

                if (TryDrawBackgroundImage(g, rect)) return bmp;
                if (_backdrop != null && !HasImage) DrawGlass(g, rect);

                // mind. 1, damit Mausrad und Klicks auch zwischen den Symbolen ankommen
                int alpha = Math.Max(1, (int)Math.Round(_opacity * 255));
                using (var brush = new SolidBrush(Color.FromArgb(alpha, _colors.Back))) g.FillEllipse(brush, rect);

                float line = Math.Max(1, _scale);
                float fade = Math.Min(1, _opacity * 5); // unter 20 % Deckkraft blendet auch der Rand aus
                if (Design != DockDesign.Standard) Designs.Surface(g, Design, rect, _colors, _opacity, _scale);
                if (_strongBorder && Basis != DockDesign.Glow && _backdrop == null)
                {
                    // Wie der Fokusrahmen von Windows 11: zwei Linien, von denen eine immer kontrastiert
                    using (var outer = new Pen(Color.FromArgb((int)(230 * fade), _colors.Dark ? Color.White : Color.FromArgb(0x1A, 0x1A, 0x1A)), line * 1.5f))
                        g.DrawEllipse(outer, rect);
                    rect.Inflate(-line * 1.5f, -line * 1.5f);
                    using (var inner = new Pen(Color.FromArgb((int)(200 * fade), _colors.Dark ? Color.Black : Color.White), line)) g.DrawEllipse(inner, rect);
                }
                else if (alpha > 1 && Design == DockDesign.Standard)
                    using (var pen = new Pen(Color.FromArgb((int)(40 * fade), TextColor), line)) g.DrawEllipse(pen, rect);
            }
            return bmp;
        }

        /// <summary>Unscharfer Bildschirmausschnitt als runde Fläche; beim Glastropfen am Rand wie durch eine Linse gebogen.</summary>
        private void DrawGlass(Graphics g, RectangleF rect)
        {
            void Fill(RectangleF ellipse, float zoom)
            {
                using (var layer = new Bitmap(Math.Max(1, (int)Math.Ceiling(rect.Width)), Math.Max(1, (int)Math.Ceiling(rect.Height)), PixelFormat.Format32bppPArgb))
                {
                    using (Graphics lg = Graphics.FromImage(layer))
                    {
                        float w = rect.Width / zoom, h = rect.Height / zoom;
                        _backdrop.Draw(lg, new RectangleF(_center.X + _layout.Shift.X - w / 2, _center.Y + _layout.Shift.Y - h / 2, w, h), new RectangleF(0, 0, layer.Width, layer.Height));
                    }
                    using (var brush = new TextureBrush(layer, WrapMode.TileFlipXY)) // als Textur gefüllt ist der Rand geglättet
                    {
                        brush.TranslateTransform(rect.X, rect.Y);
                        g.FillEllipse(brush, ellipse);
                    }
                }
            }
            if (Basis == DockDesign.Liquid || Basis == DockDesign.LiquidPhone)
            {
                Fill(rect, 0.80f);
                Fill(Designs.Grow(rect, -7 * _scale), 0.92f);
                Fill(Designs.Grow(rect, -15 * _scale), 1);
            }
            else Fill(rect, 1);
        }

        private string _netImage;
        private byte[] _netData;

        /// <summary>Bild von einer Freigabe: im Hintergrund holen, bis dahin gilt der normale Hintergrund.</summary>
        private byte[] FromNetwork(string file)
        {
            if (_netImage == file) return _netData;
            _netImage = file; _netData = null;
            System.Threading.Tasks.Task.Run(() =>
            {
                byte[] data;
                try { data = File.ReadAllBytes(file); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return; }
                Post(() => { if (_netImage != file) return; _netData = data; _background?.Dispose(); _background = null; StartAnimation(); });
            });
            return null;
        }

        private bool TryDrawBackgroundImage(Graphics g, RectangleF rect)
        {
            string file = Environment.ExpandEnvironmentVariables(S.BackgroundImage ?? "");
            if (file.Length == 0) return false;
            try
            {
                byte[] data = Paths.IsNetwork(file) ? FromNetwork(file) : File.Exists(file) ? File.ReadAllBytes(file) : null;
                if (data == null) return false;
                using (var stream = new MemoryStream(data))
                using (var img = new Bitmap(stream))
                using (var path = new GraphicsPath())
                using (var attr = new ImageAttributes())
                {
                    path.AddEllipse(rect);
                    // Bild füllt die Dockfläche und wird mittig beschnitten; PNGs mit Transparenz behalten ihre Form.
                    float f = Math.Max(rect.Width / img.Width, rect.Height / img.Height);
                    float w = rect.Width / f, h = rect.Height / f;
                    attr.SetColorMatrix(new ColorMatrix { Matrix33 = Math.Max(0.01f, _opacity) });
                    attr.SetWrapMode(WrapMode.TileFlipXY);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    using (var layer = new Bitmap((int)rect.Width, (int)rect.Height, PixelFormat.Format32bppPArgb))
                    {
                        using (Graphics lg = Graphics.FromImage(layer))
                        {
                            lg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            lg.DrawImage(img, new[] { new PointF(0, 0), new PointF(layer.Width, 0), new PointF(0, layer.Height) },
                                new RectangleF((img.Width - w) / 2, (img.Height - h) / 2, w, h), GraphicsUnit.Pixel, attr);
                        }
                        // Als Textur gefüllt ist der runde Rand geglättet, ein Clip wäre gezackt.
                        using (var brush = new TextureBrush(layer, WrapMode.TileFlipXY))
                        {
                            brush.TranslateTransform(rect.X, rect.Y);
                            g.FillPath(brush, path);
                        }
                    }
                }
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is OutOfMemoryException)
            {
                return false; // unlesbares Bild: normaler Hintergrund
            }
        }

        private void DrawCell(Graphics g, Cell c, bool still)
        {
            float size = _layout.Icon * (1 + ZoomMax * c.Zoom);
            float half = size * (c == _hot && _keyboardFocus ? 0.57f : 0.66f); // Fokusrahmen eng ums Symbol, damit er im Kreis bleibt
            var tile = new RectangleF(c.Pos.X - half, c.Pos.Y - half, half * 2, half * 2);
            if (c == _dropTarget || c.Near.Value > 0.1f && (!Glows || c == _hot && (_keyboardFocus || !Magnifies)))
                using (GraphicsPath path = RoundRect(tile, size * 0.18f))
                {
                    if (c == _dropTarget || _keyboardFocus || !Glows) // sonst genügt das Leuchten
                    using (var brush = new SolidBrush(c == _dropTarget ? Accent(120) : Color.FromArgb((int)(28 * Math.Max(0, Math.Min(1, c.Near.Value))), TextColor)))
                        InsideDisc(g, () => g.FillPath(brush, path));
                    if (c == _dropTarget)
                        using (var pen = new Pen(Accent(255), 2 * _scale)) g.DrawPath(pen, path);
                    else if (c == _hot && _keyboardFocus) DrawFocus(g, tile, size * 0.18f);
                    else if (c == _hot && !Glows)
                        // kurzer Akzentstrich wie bei der aktiven App in der Taskleiste
                        using (GraphicsPath mark = RoundRect(new RectangleF(c.Pos.X - 9 * _scale, tile.Bottom - 4 * _scale, 18 * _scale, 3 * _scale), 1.5f * _scale))
                        using (var brush = new SolidBrush(Accent((int)(255 * Math.Max(0, Math.Min(1, c.Near.Value))))))
                            g.FillPath(brush, mark);
                }

            if (c.Appear <= 0.01f) return;
            float opacity = (_dragging && c == _pressed ? 0.25f : _contentOpacity) * c.Appear;
            size *= (0.5f + 0.5f * c.Appear) * (1 - 0.17f * c.Press);
            if (c.Clicked >= 0 && !_dragging)
            {
                float t = Math.Min(1, (_clock.ElapsedMilliseconds - c.Clicked) / ClickMs);
                DrawClick(g, c, t, ref size);
            }
            if (c.Moved >= 0 && !_dragging && UseAnimation) DrawMoving(g, c, size, opacity);
            else DrawIcon(g, c.Item, c.Pos, size, still && c.Zoom <= 0.01f && c.Press <= 0.01f && c.Clicked < 0, opacity);
            if (c.Appear >= 1) { DrawRunning(g, c, size); DrawArrival(g, c, size); }
        }

        private const float MotionMs = 720;

        /// <summary>Wackeln, hüpfen oder einmal drehen, sobald der Zeiger auf das Symbol kommt.</summary>
        private void DrawMoving(Graphics g, Cell c, float size, float opacity)
        {
            float t = Math.Min(1, (_clock.ElapsedMilliseconds - c.Moved) / MotionMs), fade = 1 - t;
            GraphicsState state = g.Save();
            PointF at = c.Pos;
            if (S.HoverMotion == HoverMotion.Bounce) at.Y -= (float)Math.Abs(Math.Sin(t * Math.PI * 2)) * fade * size * 0.20f * Strength;
            else
            {
                float turn = S.HoverMotion == HoverMotion.Turn ? 360 * Ease(t) : (float)Math.Sin(t * Math.PI * 5) * fade * 11 * Strength;
                g.TranslateTransform(at.X, at.Y); g.RotateTransform(turn); g.TranslateTransform(-at.X, -at.Y);
            }
            DrawIcon(g, c.Item, at, size, false, opacity);
            g.Restore(state);
        }

        /// <summary>Markierungen enden am Rand der Fläche, statt darüber hinauszuragen.</summary>
        private void InsideDisc(Graphics g, Action draw)
        {
            GraphicsState state = g.Save();
            float a = _layout.Extent.Width - 1.5f * _scale, b = _layout.Extent.Height - 1.5f * _scale;
            using (var disc = new GraphicsPath()) { disc.AddEllipse(_layout.Shift.X - a, _layout.Shift.Y - b, a * 2, b * 2); g.SetClip(disc, CombineMode.Intersect); }
            if (_layout.Cut > 0) g.SetClip(_layout.Body, CombineMode.Intersect);
            draw();
            g.Restore(state);
        }

        private bool Glows => S.AnimateGlow && !_colors.HighContrast;

        /// <summary>Weiches Leuchten hinter dem gewählten Symbol, in dessen eigener Farbe.</summary>
        private void DrawGlow(Graphics g, Cell c, float size)
        {
            if (!Glows) return;
            bool drawn = string.IsNullOrWhiteSpace(c.Item.IconPath) && c.Item.Kind != ItemKind.Shortcut && c.Item.Kind != ItemKind.LiveFolder && c.Item.Kind != ItemKind.Window;
            Color color = (drawn ? null : _icons.Get(c.Item).GlowColor) ?? _colors.Accent;
            float r = size * 1.15f, amount = Math.Max(0, Math.Min(1, c.Near.Value)) * _contentOpacity;
            using (var attr = new ImageAttributes())
            {
                attr.SetColorMatrix(new ColorMatrix { Matrix33 = Math.Min(1, amount * (_colors.Dark ? 0.9f : 0.75f) * (S.AnimationLevel == AnimationLevel.Subtle ? 0.6f : 1)) });
                Bitmap glow = GlowFor(color);
                g.DrawImage(glow, new Rectangle((int)(c.Pos.X - r), (int)(c.Pos.Y - r), (int)(r * 2), (int)(r * 2)), 0, 0, glow.Width, glow.Height, GraphicsUnit.Pixel, attr);
            }
        }

        private readonly Dictionary<int, Bitmap> _glows = new Dictionary<int, Bitmap>();

        /// <summary>Runder Verlauf, einmal je Farbe berechnet; beim Zeichnen nur noch skaliert.</summary>
        private Bitmap GlowFor(Color color)
        {
            if (_glows.TryGetValue(color.ToArgb(), out Bitmap glow)) return glow;
            if (_glows.Count > 60) { foreach (Bitmap old in _glows.Values) old.Dispose(); _glows.Clear(); }
            const int n = 96;
            glow = new Bitmap(n, n, PixelFormat.Format32bppArgb);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    double d = Math.Sqrt((x - n / 2 + 0.5) * (x - n / 2 + 0.5) + (y - n / 2 + 0.5) * (y - n / 2 + 0.5)) / (n / 2);
                    double a = d >= 1 ? 0 : (1 - d * d) * (1 - d * d);
                    glow.SetPixel(x, y, Color.FromArgb((int)(255 * a), color));
                }
            return _glows[color.ToArgb()] = glow;
        }

        /// <summary>Fokusrahmen von Windows 11: außen 2 px kräftig, innen 1 px in Gegenfarbe.</summary>
        private void DrawFocus(Graphics g, RectangleF tile, float radius)
        {
            using (GraphicsPath path = RoundRect(tile, radius))
            using (var pen = new Pen(TextColor, 2 * _scale)) g.DrawPath(pen, path);
            tile.Inflate(-1.5f * _scale, -1.5f * _scale);
            using (GraphicsPath path = RoundRect(tile, radius))
            using (var pen = new Pen(_colors.Back, _scale)) g.DrawPath(pen, path);
        }

        /// <summary>Helle bzw. dunkle Kachel hinter Symbolen, die auf der Dockfläche nicht zu erkennen wären.</summary>
        private static void DrawPlate(Graphics g, IconImage icon, RectangleF box, float opacity)
        {
            Color light = Color.FromArgb(0xF3, 0xF3, 0xF3), dark = Color.FromArgb(0x2D, 0x2D, 0x2D);
            Color plate = icon.VisibleShare(light) >= icon.VisibleShare(dark) ? light : dark;
            box.Inflate(box.Width * 0.08f, box.Height * 0.08f);
            using (GraphicsPath path = RoundRect(box, box.Width * 0.18f))
            using (var brush = new SolidBrush(Color.FromArgb((int)(255 * opacity), plate)))
                g.FillPath(brush, path);
        }

        private void DrawIcon(Graphics g, DockItem item, PointF pos, float size, bool crisp, float opacity)
        {
            var box = new RectangleF(pos.X - size / 2, pos.Y - size / 2, size, size);
            if (item.Kind == ItemKind.Gap) { DrawGap(g, item, pos, size, opacity); return; }
            if (item.Badge != null) { string badge = item.Badge; item.Badge = null; try { DrawIcon(g, item, pos, size, crisp, opacity); } finally { item.Badge = badge; } DrawSign(g, badge, box, opacity); return; }
            bool ownIcon = !string.IsNullOrWhiteSpace(item.IconPath);
            if (Drives.Is(item))
            {
                Volume v = Drives.Of(item);
                if (v == null || !v.Ready) opacity *= 0.45f;
                else if (v.Total > 0) { DrawFreeSpace(g, v, box, opacity); size *= 0.66f; box = new RectangleF(pos.X - size / 2, pos.Y - size / 2, size, size); crisp = false; }
            }
            if (item.Preview != null) { DrawPreview(g, item, box, opacity); return; }
            if (!ownIcon && DrawBuiltIn(g, item, box, opacity)) return;

            IconImage icon = _icons.Get(item);
            if (!ownIcon && !Drives.Is(item) && DrawPacked(g, item, icon, box, opacity)) return;
            if (icon.Source == null) { DrawLetterIcon(g, item, box, opacity); return; }
            if (IconShapes.Current != IconShape.Original) { IconShapes.Draw(g, icon, box, (int)Math.Round(_layout.Icon), opacity); return; }
            if (NeedsPlate(icon)) DrawPlate(g, icon, box, opacity);
            if (opacity < 1)
            {
                Bitmap faded = icon.Scaled((int)Math.Round(_layout.Icon));
                using (var attr = new ImageAttributes())
                {
                    attr.SetColorMatrix(new ColorMatrix { Matrix33 = opacity });
                    g.DrawImage(faded, Rectangle.Round(box), 0, 0, faded.Width, faded.Height, GraphicsUnit.Pixel, attr);
                }
            }
            else if (crisp)
            {
                Bitmap exact = icon.Scaled((int)Math.Round(size));
                // Ganzzahlig und 1:1, dadurch keine zweite Glättung
                g.DrawImage(exact, (int)Math.Round(box.X), (int)Math.Round(box.Y), exact.Width, exact.Height);
            }
            else if (size > _layout.Icon * 1.005f) g.DrawImage(icon.Zoomed((int)Math.Ceiling(_layout.Icon * (1 + ZoomMax))), box); // einmal fein verkleinert, dann nur noch leicht skaliert
            else g.DrawImage(icon.Scaled((int)Math.Round(_layout.Icon)), box);
        }

        /// <summary>Fensterbild mit abgerundeten Ecken, das Programmsymbol klein in der Ecke.</summary>
        private void DrawPreview(Graphics g, DockItem item, RectangleF box, float opacity)
        {
            float f = Math.Min(box.Width / item.Preview.Width, box.Height / item.Preview.Height), w = item.Preview.Width * f, h = item.Preview.Height * f;
            var r = new RectangleF(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
            using (GraphicsPath path = RoundRect(r, 5 * _scale))
            using (var attr = new ImageAttributes())
            {
                attr.SetColorMatrix(new ColorMatrix { Matrix33 = opacity });
                using (var brush = new TextureBrush(item.Preview, new Rectangle(0, 0, item.Preview.Width, item.Preview.Height), attr))
                {
                    brush.TranslateTransform(r.X, r.Y);
                    brush.ScaleTransform(f, f);
                    g.FillPath(brush, path);
                }
                using (var pen = new Pen(Color.FromArgb((int)(90 * opacity), TextColor), Math.Max(1, _scale))) g.DrawPath(pen, path);
            }
            IconImage icon = _icons.Get(item);
            float s = box.Width * 0.26f;
            if (icon.Source != null && opacity >= 1) IconImage.Draw(g, icon.Source, new RectangleF(r.Right - s * 0.8f, r.Bottom - s * 0.8f, s, s));
        }

        /// <summary>Selbst gezeichnete Symbole für Gruppen, Abläufe und Systemaktionen.</summary>
        private bool DrawBuiltIn(Graphics g, DockItem item, RectangleF box, float opacity)
        {
            switch (item.Kind)
            {
                case ItemKind.Group: DrawGroupIcon(g, item, box, opacity); return true;
                case ItemKind.Sequence:
                    DrawGroupIcon(g, item, box, opacity);
                    DrawPlayBadge(g, box, opacity);
                    return true;
                case ItemKind.WindowList when item.IconPath == null: SystemIcons.Draw(g, "App:Folder", SystemIcons.StyleFor(S, Design), box, _colors.Accent, opacity); return true;
                case ItemKind.Info: DrawInfo(g, item.Data, box, opacity); return true;
                case ItemKind.System when DrawDisplay(g, item, box, opacity): return true;
                case ItemKind.System when Drives.Is(item.Target): SystemIcons.Draw(g, Drives.Glyph(item), SystemIcons.StyleFor(S, Design), box, _colors.Accent, opacity); return true;
                case ItemKind.System when item.Target == Helpers.Weather: DrawWeatherTile(g, box, opacity); return true;
                case ItemKind.System when item.Target == Helpers.Calendar: DrawCalendarTile(g, box, opacity); return true;
                case ItemKind.Answer when item.Data is QuickTask: SystemIcons.Draw(g, Helpers.Tasks, SystemIcons.StyleFor(S, Design), box, _colors.Accent, opacity); return true;
                case ItemKind.Answer when item.Data is SearchAction own && own.Glyph == null && own.Emoji == null: return false; // Symbol des Programms
                case ItemKind.Answer when item.Data is SearchAction found:
                    if (found.Emoji == null) SystemIcons.Draw(g, found.Glyph, SystemIcons.StyleFor(S, Design), box, _colors.Accent, opacity);
                    else
                    {
                        DrawTile(g, box, opacity);
                        using (var font = new Font("Segoe UI Emoji", box.Width * 0.56f, GraphicsUnit.Pixel)) using (var ink = new SolidBrush(Color.FromArgb((int)(255 * opacity), TextColor))) using (var f = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                            g.DrawString(found.Emoji, font, ink, box, f);
                    }
                    return true;
                case ItemKind.Answer: SystemIcons.Draw(g, SystemIcons.Answer, SystemIcons.StyleFor(S, Design), box, _colors.Accent, opacity); return true;
                case ItemKind.System when (S.IconPack == IconPack.Lines || S.IconPack == IconPack.Flat) && !_colors.HighContrast: IconPacks.Draw(g, S.IconPack, item.Target, item.Name, _colors.Accent, box, TextColor, opacity); return true;
                case ItemKind.System: SystemIcons.Draw(g, item.Target, SystemIcons.StyleFor(S, Design), box, _colors.Accent, opacity); return true;
                default: return false;
            }
        }

        private void DrawPlayBadge(Graphics g, RectangleF box, float opacity)
        {
            float d = box.Width * 0.44f, x = box.Right - d * 0.86f, y = box.Bottom - d * 0.86f;
            using (var ring = new SolidBrush(Color.FromArgb((int)(255 * opacity), _colors.Back))) g.FillEllipse(ring, x - d * 0.09f, y - d * 0.09f, d * 1.18f, d * 1.18f);
            using (var back = new SolidBrush(Accent((int)(255 * opacity)))) g.FillEllipse(back, x, y, d, d);
            using (var play = new SolidBrush(Color.FromArgb((int)(255 * opacity), _colors.OnAccent)))
                g.FillPolygon(play, new[] { new PointF(x + d * 0.37f, y + d * 0.26f), new PointF(x + d * 0.37f, y + d * 0.74f), new PointF(x + d * 0.76f, y + d * 0.5f) });
        }

        /// <summary>Gruppe: Kachel mit Vorschau der ersten vier Symbole.</summary>
        private void DrawGroupIcon(Graphics g, DockItem group, RectangleF box, float opacity)
        {
            using (GraphicsPath path = IconShapes.Path(box, box.Width * 0.24f))
            using (var brush = new SolidBrush(TintOf(group) is Color tint ? Color.FromArgb((int)(200 * opacity), tint) : Color.FromArgb((int)(46 * opacity), TextColor)))
            using (var pen = new Pen(Color.FromArgb((int)(90 * opacity), TextColor), Math.Max(1, box.Width / 56)))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }
            if (Locks.Closed(group))
            {
                float u = box.Width, x = box.X + u / 2, y = box.Y + u / 2;
                using (var pen = new Pen(Color.FromArgb((int)(220 * opacity), TextColor), u * .06f)) using (var body = new SolidBrush(Color.FromArgb((int)(220 * opacity), TextColor))) { g.DrawArc(pen, x - u * .12f, y - u * .25f, u * .24f, u * .26f, 180, 180); g.FillRectangle(body, x - u * .19f, y - u * .1f, u * .38f, u * .3f); }
                return;
            }
            float pad = box.Width * 0.13f, cell = (box.Width - pad * 2.6f) / 2;
            for (int i = 0; i < Math.Min(4, group.Children.Count); i++)
            {
                DockItem child = group.Children[i];
                var r = new RectangleF(box.X + pad + (i % 2) * (cell + pad * 0.6f), box.Y + pad + (i / 2) * (cell + pad * 0.6f), cell, cell);
                if (child.Kind == ItemKind.System && string.IsNullOrWhiteSpace(child.IconPath)) { DrawBuiltIn(g, child, r, opacity); continue; }
                bool childGroup = (child.Kind == ItemKind.Group || child.Kind == ItemKind.Sequence) && string.IsNullOrWhiteSpace(child.IconPath);
                IconImage icon = childGroup ? null : _icons.Get(child);
                if (icon?.Source == null || opacity < 1)
                    using (GraphicsPath p = RoundRect(r, cell * 0.25f))
                    using (var b = new SolidBrush(Accent((int)(90 * opacity))))
                        g.FillPath(b, p);
                else
                {
                    if (NeedsPlate(icon)) DrawPlate(g, icon, r, 1);
                    IconImage.Draw(g, icon.Source, r);
                }
            }
        }

        /// <summary>Platzhalter und Symbol für Webadressen.</summary>
        private void DrawLetterIcon(Graphics g, DockItem item, RectangleF box, float opacity)
        {
            string name = item.Name.Length > 0 ? item.Name : "?";
            uint hash = 17;
            foreach (char ch in name) hash = hash * 31 + ch;
            Color[] colors = { Color.FromArgb(38, 110, 190), Color.FromArgb(28, 128, 112), Color.FromArgb(176, 82, 48), Color.FromArgb(140, 62, 120), Color.FromArgb(92, 104, 40), Color.FromArgb(70, 84, 160) };
            using (GraphicsPath path = IconShapes.Path(box, box.Width * 0.24f))
            using (var brush = new SolidBrush(Color.FromArgb((int)(255 * opacity), colors[hash % (uint)colors.Length])))
                g.FillPath(brush, path);
            using (var font = new Font(FontName, box.Width * 0.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(Color.FromArgb((int)(255 * opacity), Color.White)))
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                g.DrawString(name.Substring(0, 1).ToUpper(), font, brush, new RectangleF(box.X - box.Width, box.Y, box.Width * 3, box.Height), format);
        }

        /// <summary>Wie breit ist ein Kreis in diesem Abstand von seiner Mitte?</summary>
        private static float Chord(float radius, float at) { return at >= radius ? 0 : 2 * (float)Math.Sqrt(radius * radius - at * at); }

        private void DrawHub(Graphics g)
        {
            Palette hub = Designs.HubColors(Design);
            if (hub == null) { DrawHubIn(g); return; }
            // Die Mitte hat hier eine andere Farbe als das Dock, also auch eigene lesbare Schriftfarben.
            Palette dock = _colors;
            _colors = hub;
            try { DrawHubIn(g); }
            finally { _colors = dock; }
        }

        private void DrawHubIn(Graphics g)
        {
            float r = _layout.HubRadius;
            bool deep = _path.Count > 1;
            bool trash = _dragging && !deep && !ReadOnlyView, dropOut = _dragging && deep && _hubHot || trash && _hubHot;
            Color back = Color.FromArgb((int)Math.Round(_hubOpacity * 255), HubColor(_hubHot));
            bool offer = _offer != null && !Searching && _hint == null;
            Color text2 = dropOut || offer ? _colors.OnAccent : TextColor;
            using (var brush = new SolidBrush(dropOut || offer ? Accent(255) : back))
                g.FillEllipse(brush, -r, -r, r * 2, r * 2);
            Designs.Hub(g, Design, r, _colors, _scale, dropOut || offer);
            if (HasFocus && !dropOut && !offer) using (var focus = new Pen(Accent(255), 2 * _scale)) g.DrawEllipse(focus, -r, -r, r * 2, r * 2); // Tasten gehen gerade ans Dock

            if (Updates.Available != null && !offer) DrawUpdateDot(g, r);
            bool named = ManyDocks && !deep && !_hubHot && _cells.Count > 0;
            string text;
            if (_hint != null) text = _hint;
            else if (Searching) { DrawSearchText(g, r, text2); return; }
            else if (_searchMode) { DrawFittedText(g, L.T("TypeToSearch"), new RectangleF(-r * 0.86f, -r * 0.5f, r * 1.72f, r), 13 * _scale, Color.FromArgb(170, text2)); return; }
            else if (_offer != null) text = L.T("PinOffer", _offer.Name);
            else if (!deep && !_dragging && !_hubHot && NewYear.Left is string left) { DrawNewYear(g, r, left, text2); if (ManyDocks) DrawDockDots(g, r, text2); return; }
            else if (_dragging && deep) text = L.T("OneLevelUp");
            else if (trash) { DrawTrash(g, r, text2); return; }
            else if (deep) text = Current.Name;
            else if (_cells.Count == 0) text = L.T("DropFilesHere");
            else if (!_hubHot && HubPicture() is Bitmap logo) { DrawHubPicture(g, logo, r); if (ManyDocks) DrawDockDots(g, r, text2); return; }
            else if (MediaShown is MediaInfo media) { DrawMedia(g, r, media, text2); if (ManyDocks) DrawDockDots(g, r, text2); return; }
            else if (HubInfo && !_hubHot) { DrawHubInfo(g, r, text2); if (ManyDocks) DrawDockDots(g, r, text2); return; }
            else if (_hubHot && S.HubEvent && !GuestMode.On && Agenda.Next() is CalendarEvent soon) text = soon.Start.ToString("t") + "\n" + soon.Title; // Titel nur unter der Maus
            else if (named) text = _config.NameOf(_dockId);
            else text = null;

            if (text == null || (deep && !offer && _hint == null)) DrawHubSymbol(g, r, deep, text != null, text2);
            if (text != null)
            {
                bool arrow = deep && !offer && _hint == null;
                var box = new RectangleF(-r * 0.86f, arrow ? r * 0.02f : -r * 0.5f, r * 1.72f, arrow ? r * 0.6f : r);
                DrawFittedText(g, text, box, 13 * _scale, text2);
            }
            if (ManyDocks && !deep && !offer && _hint == null) DrawDockDots(g, r, text2);
        }

        /// <summary>Ein Punkt je Dock, der gezeigte in Akzentfarbe.</summary>
        private void DrawDockDots(Graphics g, float r, Color color)
        {
            List<string> ids = _config.DockIds();
            float d = Math.Min(r * 0.10f, r * 1.1f / ids.Count * 0.6f), gap = d * 1.75f, y = r * (HubInfo ? 0.76f : 0.66f);
            for (int i = 0; i < ids.Count; i++)
            {
                bool on = ids[i] == _dockId;
                float x = (i - (ids.Count - 1) / 2f) * gap, s = on ? d * 1.15f : d * 0.8f;
                using (var brush = new SolidBrush(on ? Accent(255) : Color.FromArgb(110, color))) g.FillEllipse(brush, x - s / 2, y - s / 2, s, s);
            }
        }

        public void ShowUpdateDot() { if (Visible && Updates.Available != null) Render(); }

        /// <summary>Kleiner Punkt oben rechts an der Mitte: neue Version, Näheres im Menü.</summary>
        private void DrawUpdateDot(Graphics g, float r)
        {
            float d = Math.Max(4, 6 * _scale), at = r * 0.72f;
            using (var ring = new SolidBrush(_colors.Back)) g.FillEllipse(ring, at - d - 2 * _scale, -at - d - 2 * _scale, (d + 2 * _scale) * 2, (d + 2 * _scale) * 2);
            using (var dot = new SolidBrush(Accent(255))) g.FillEllipse(dot, at - d, -at - d, d * 2, d * 2);
        }

        /// <summary>Eingabe kräftig, der vorgeschlagene Rest blass dahinter.</summary>
        private void DrawSearchText(Graphics g, float r, Color color)
        {
            string full = Completion.Length > 0 ? Completion : _search, typed = full.Substring(0, _search.Length);
            Color faint = Contrast.Mix(HubColor(false), color, 0.55f);
            using (var format = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoClip })
            {
                float px = 15 * _scale, max = r * 1.66f;
                SizeF size;
                while (true)
                {
                    using (var font = new Font(FontName, px, FontStyle.Bold, GraphicsUnit.Pixel)) size = g.MeasureString(full, font, PointF.Empty, format);
                    if (size.Width <= max || px <= 8.5f * _scale) break;
                    px *= 0.93f;
                }
                // Passt es auch klein nicht, zählt das Ende der Eingabe mehr als der Vorschlag.
                using (var font = new Font(FontName, px, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var strong = new SolidBrush(color))
                using (var weak = new SolidBrush(faint))
                {
                    if (size.Width > max) { full = typed; size = g.MeasureString(full, font, PointF.Empty, format); }
                    float x = size.Width <= max ? -size.Width / 2 : max / 2 - size.Width, y = -size.Height / 2;
                    GraphicsState state = g.Save();
                    g.SetClip(new RectangleF(-max / 2 - 2, y - 2, max + 4, size.Height + 4), CombineMode.Intersect);
                    if (full.Length > typed.Length) g.DrawString(full, font, weak, x, y, format);
                    g.DrawString(typed, font, strong, x, y, format);
                    g.Restore(state);
                }
                if (_cells.Count == 0) DrawFittedText(g, L.T("NothingFound"), new RectangleF(-r * 0.8f, r * 0.25f, r * 1.6f, r * 0.5f), 11 * _scale, faint);
            }
        }

        /// <summary>Beim Ziehen eines Symbols wird die Mitte zum Papierkorb.</summary>
        private void DrawTrash(Graphics g, float r, Color color)
        {
            float u = r * 0.034f;
            using (var pen = new Pen(color, Math.Max(1.5f, r * 0.05f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                float y = -r * 0.16f;
                g.DrawLine(pen, -9 * u, y - 7 * u, 9 * u, y - 7 * u);
                g.DrawLines(pen, new[] { new PointF(-3 * u, y - 7 * u), new PointF(-3 * u, y - 10 * u), new PointF(3 * u, y - 10 * u), new PointF(3 * u, y - 7 * u) });
                g.DrawLines(pen, new[] { new PointF(-7 * u, y - 7 * u), new PointF(-6 * u, y + 9 * u), new PointF(6 * u, y + 9 * u), new PointF(7 * u, y - 7 * u) });
                g.DrawLine(pen, -2 * u, y - 2 * u, -2 * u, y + 5 * u); g.DrawLine(pen, 2 * u, y - 2 * u, 2 * u, y + 5 * u);
            }
            DrawFittedText(g, L.T("Remove"), new RectangleF(-r * 0.8f, r * 0.26f, r * 1.6f, r * 0.4f), 12 * _scale, color);
        }

        private void DrawHubSymbol(Graphics g, float r, bool back, bool raised, Color color)
        {
            float y = raised ? -r * 0.32f : 0, s = r * 0.26f;
            using (var pen = new Pen(color, Math.Max(1.5f, r * 0.055f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                if (back)
                {
                    g.DrawLine(pen, -s, y, s, y);
                    g.DrawLines(pen, new[] { new PointF(-s * 0.35f, y - s * 0.65f), new PointF(-s, y), new PointF(-s * 0.35f, y + s * 0.65f) });
                }
                else if (_hubHot && HubSearches)
                {
                    // Lupe: Ein Klick holt das Dock und öffnet die Suche.
                    g.DrawEllipse(pen, -s * 0.95f, -s * 0.95f, s * 1.35f, s * 1.35f);
                    g.DrawLine(pen, s * 0.22f, s * 0.22f, s * 0.9f, s * 0.9f);
                }
                else if (_hubHot)
                {
                    g.DrawLine(pen, -s * 0.7f, -s * 0.7f, s * 0.7f, s * 0.7f);
                    g.DrawLine(pen, -s * 0.7f, s * 0.7f, s * 0.7f, -s * 0.7f);
                }
                else
                    using (var brush = new SolidBrush(color))
                        for (int i = 0; i < 8; i++)
                        {
                            double a = Math.PI * 2 * i / 8;
                            float d = r * 0.075f;
                            g.FillEllipse(brush, (float)Math.Cos(a) * r * 0.42f - d, (float)Math.Sin(a) * r * 0.42f - d, d * 2, d * 2);
                        }
            }
        }

        private static void DrawFittedText(Graphics g, string text, RectangleF box, float px, Color color)
        {
            using (var font = new Font(FontName, Math.Max(8, px), FontStyle.Regular, GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(color))
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                g.DrawString(text, font, brush, box, format);
        }

        private void DrawLabel(Graphics g, Cell c, bool hot)
        {
            if (string.IsNullOrEmpty(c.Item.Name)) return;
            string text = LabelOf(c.Item, hot);
            float px = Math.Max(9, (hot ? 13 : 11) * _scale * Math.Clamp(S.LabelPercent, 80, 200) / 100f), half = _surface.Size.Width / 2f;
            float max = hot ? half * 1.6f : _layout.LabelWidth;
            using (var font = new Font(FontName, px, hot ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                SizeF t = g.MeasureString(text, font);
                float w = Math.Min(max, t.Width + (hot ? 14 * _scale : 2)), h = t.Height + (hot ? 5 * _scale : 0);
                float y = c.Pos.Y + _layout.Icon * (hot ? 0.90f + Math.Max(0, ZoomMax - 0.24f) * 0.5f : 0.60f);
                y = Math.Min(y, _surface.Size.Height / 2f - h - 1);
                float show = hot && c == _labelFor && UseAnimation ? 1 - (1 - _labelIn) * (1 - _labelIn) : 1;
                y -= (1 - show) * 9 * _scale; // gleitet unter dem Symbol hervor
                Color Fade(Color color) => Color.FromArgb((int)(255 * show), color);
                float x = Math.Max(-half + 1, Math.Min(half - w - 1, c.Pos.X - w / 2));
                var box = new RectangleF(x, y, w, h);
                if (hot || _labelPlates) // auf Hintergrundbildern braucht jede Beschriftung eine eigene Fläche
                    using (GraphicsPath path = RoundRect(box, 4 * _scale))
                    using (var brush = new SolidBrush(Fade(_colors.Control)))
                    using (var pen = new Pen(Fade(Contrast.Mix(_colors.Control, TextColor, 0.25f)), Math.Max(1, _scale)))
                    {
                        g.FillPath(brush, path);
                        g.DrawPath(pen, path);
                    }
                using (var brush = new SolidBrush(Fade(TextColor))) g.DrawString(text, font, brush, box, format);
            }
        }

        internal static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // ------------------------------------------------------------------ Maus

        private PointF PointToDock(Point screen) { return new PointF(screen.X - _center.X, screen.Y - _center.Y); }
        private static float Distance(PointF a, PointF b) { return (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)); }

        private Cell HitTest(PointF p, float radiusFactor = 0.6f)
        {
            if (IsFlow) return HitFlow(p);
            Cell best = null;
            float limit = _layout.Icon * radiusFactor;
            foreach (Cell c in _cells)
            {
                float d = Distance(c.Home, p);
                if (d <= limit) { limit = d; best = c; }
            }
            return best;
        }

        private bool OverHub(PointF p) { return Distance(p, PointF.Empty) <= _layout.HubRadius; }

        /// <summary>Erscheint das Dock unter dem Zeiger, meldet Windows dessen Verlassen nicht immer; dann bliebe die Mitte hervorgehoben.</summary>
        private void WatchPointer()
        {
            if (!Visible || _keyboardFocus || _menuOpen || _dragging || _gesture || _hot == null && !_hubHot) return;
            if (!Bounds.Contains(Cursor.Position)) UpdateHot(new PointF(float.MaxValue / 4, 0));
        }

        private void UpdateHot(PointF p, bool animate = true)
        {
            // Windows meldet Mausbewegungen auch, wenn sich nur das Fenster unter dem ruhenden Zeiger ändert.
            // Die Auswahl per Tastatur (Suche, Tab) darf dadurch nicht verloren gehen.
            if (animate && _keyboardFocus && Cursor.Position == _mouseAtKey) return;
            Cell hot = _gesture ? Nearest(p) : HitTest(p);
            bool hub = hot == null && OverHub(p);
            int media = hub ? MediaButtonAt(p) : -1;
            if (hot == _hot && hub == _hubHot && media == _mediaHot) return;
            _mediaHot = media;
            _hot = hot; _hubHot = hub; _keyboardFocus = false;
            if (S.HandCursor || Cursor == Cursors.Hand) Cursor = S.HandCursor && (hot != null || hub) ? Cursors.Hand : Cursors.Default;
            if (hot == null) _dwellOn = null;
            if (animate) { Dwell(hot); WatchFan(hot); }
            if (animate) { Render(); StartAnimation(); }
        }

        private bool _flick;
        private readonly System.Windows.Forms.Timer _dwell = new System.Windows.Forms.Timer();
        private DockItem _dwellOn;

        /// <summary>Symbol in Richtung der gezogenen rechten Maustaste; null, solange der Weg zu kurz ist.</summary>
        private Cell FlickTarget()
        {
            float x = Cursor.Position.X - _pressPoint.X, y = Cursor.Position.Y - _pressPoint.Y;
            if (x * x + y * y < 900 * _dpi * _dpi || _cells.Count == 0) return null;
            double way = Math.Atan2(y, x);
            return _cells.MinBy(c => Math.Abs(Math.IEEERemainder(Math.Atan2(c.Pos.Y, c.Pos.X) - way, Math.PI * 2)));
        }

        /// <summary>Verweilklick: Wer nicht klicken kann oder will, lässt die Maus einfach ruhen.</summary>
        private void Dwell(Cell hot)
        {
            _dwell.Stop();
            bool group = S.GroupHover && hot != null && (hot.Item.Kind == ItemKind.Group || hot.Item.Kind == ItemKind.LiveFolder) && !hot.Item.AsList && !Locks.Closed(hot.Item);
            if (S.DwellClick <= 0 && !group || hot == null || hot.Item == _dwellOn) return;
            _dwellOn = hot.Item;
            if (_dwell.Tag == null) { _dwell.Tag = true; _dwell.Tick += (s, e) => { _dwell.Stop(); if (Visible && _hot != null && _hot.Item == _dwellOn && !_menuOpen && !DialogOpen && MouseButtons == MouseButtons.None) ClickCell(_hot); }; }
            _dwell.Interval = (group ? Math.Min(6, S.DwellClick <= 0 ? 6 : Math.Max(3, S.DwellClick)) : Math.Max(3, S.DwellClick)) * 100;
            _dwell.Start();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            PointF p = PointToDock(Cursor.Position);
            if (e.Button == MouseButtons.Left)
            {
                _touch = FromTouch;
                _spinning = false;
                _pressed = HitTest(p);
                _pressedHub = _pressed == null && OverHub(p);
                _pressPoint = Cursor.Position;
                _pressCenter = _center;
                Capture = true;
                if (_pressed != null) StartAnimation();
                _longPress.Stop();
                if (_pressed != null && HasRecent(_pressed.Item)) _longPress.Start();
            }
            else if (e.Button == MouseButtons.Right && S.FlickLaunch && OverHub(p) && !Searching) { _flick = true; _pressPoint = Cursor.Position; Capture = true; }
            _dwell.Stop();
            base.OnMouseDown(e);
        }

        /// <summary>Wechsel zwischen Finger und Maus: Das Dock wird auf Wunsch größer oder wieder normal.</summary>
        private void UsedBy(bool finger)
        {
            if (_byFinger == finger) return;
            _byFinger = finger;
            if (S.TouchPercent <= 100 || !Visible || DialogOpen) return;
            Post(() => { if (!Visible || _dragging || _movingDock || _spinning) return; Rebuild(); StartAnimation(); });
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Point screen = Cursor.Position;
            if (e.Button == MouseButtons.None && _byFinger && !Touch.Finger && Math.Abs(screen.X - _pressPoint.X) + Math.Abs(screen.Y - _pressPoint.Y) > 40) UsedBy(false);
            PointF p = PointToDock(screen);
            if (e.Button == MouseButtons.Left && Capture)
            {
                bool moved = Math.Abs(screen.X - _pressPoint.X) > SystemInformation.DragSize.Width * 1.5
                          || Math.Abs(screen.Y - _pressPoint.Y) > SystemInformation.DragSize.Height * 1.5;
                // Im Cover Flow blättert Ziehen auch mit der Maus; verschoben wird dort mit gedrückter Umschalttaste.
                if (!_pressedHub && (moved || _spinning) && !_dragging && (_touch || IsFlow && (_spinning || _pressed != null && (ModifierKeys & Keys.Shift) == 0)))
                {
                    if (!_spinning) { _spinning = true; _longPress.Stop(); _pressed = null; _spinAngle = AngleOf(IsFlow ? PointToDock(_pressPoint) : p); _spinTime = _clock.ElapsedMilliseconds; _spinSpeed = 0; }
                    Spin(p);
                }
                else if (_pressed != null)
                {
                    if (moved && !_dragging && !_touch && FileOf(_pressed.Item) is string file) { DragOut(file); return; }
                    if (moved && !ReadOnlyView) { _dragging = true; FanForm.Shut(); }
                    if (_dragging && !_touch && !IsOverDock(screen) && OutgoingData(_pressed.Item) is DataObject data) { DragItemOut(_pressed, data); return; }
                    if (_dragging)
                    {
                        _ghost = p;
                        _hubHot = OverHub(p);
                        _dropTarget = FindGroupAt(p, _pressed);
                        Render();
                    }
                }
                else if ((moved || _movingDock) && !S.DockLocked)
                {
                    if (!_movingDock) { _movingDock = true; RefreshBackdrop(true); }
                    int before = _center.X;
                    _center = new Point(_pressCenter.X + screen.X - _pressPoint.X, _pressCenter.Y + screen.Y - _pressPoint.Y);
                    if (S.Swing && UseAnimation) { _swingSpeed = Math.Clamp(_swingSpeed - (_center.X - before) * 1.6 / _dpi, -60, 60); StartAnimation(); }
                    if (_backdrop != null) { _background?.Dispose(); _background = null; } // Glas zeigt die neue Stelle
                    Render();
                }
            }
            else if (_flick && e.Button == MouseButtons.Right) { Cell to = FlickTarget(); if (to != _hot) { _hot = to; _hubHot = to == null; Render(); StartAnimation(); } }
            else UpdateHot(p);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            PointF p = PointToDock(Cursor.Position);
            bool finger = Touch.Finger;
            Cell pressed = _pressed;
            bool hub = _pressedHub, dragged = _dragging, moved = _movingDock;
            if (e.Button == MouseButtons.Left)
            {
                Capture = false;
                if (dragged) FinishDrag(pressed, p);
                CancelDrag();
                StartAnimation(); // Symbol federt aus dem gedrückten Zustand zurück
                if (_spinning) { _spinning = false; EndSpin(); }
                else if (moved)
                {
                    // Nach dem Verschieben auf einen Monitor mit anderer Skalierung neu aufbauen
                    // und auf Wunsch wieder ganz auf den Bildschirm holen.
                    _anchor = _center;
                    Rebuild();
                    _anchor = _center;
                    RememberPosition();
                    _probeAt = DateTime.UtcNow.AddMilliseconds(200);
                }
                else if (!dragged)
                {
                    if (pressed != null && HitTest(p) == pressed) { if ((ModifierKeys & Keys.Control) != 0 && pressed.Item.CtrlTarget != null) StartOther(pressed.Item, pressed.Item.CtrlTarget); else ClickCell(pressed); }
                    else if (hub && MediaButtonAt(p) >= 0)
                    {
                        try { SystemActions.Run(MediaActions[MediaButtonAt(p)], null); }
                        catch (IOException ex) { ShowHint(ex.Message, 3); }
                    }
                    else if (hub && OverHub(p) && _offer != null && !Searching) AcceptOffer();
                    else if (hub && OverHub(p) && (Searching || _searchMode)) CloseSearch();
                    // Klick in die Mitte holt das Dock: Es bekommt den Fokus und öffnet die Suche.
                    else if (hub && OverHub(p) && _path.Count == 1 && S.HubClick != HubAction.Auto) ClickHub();
                    else if (hub && OverHub(p) && HubSearches) { BringToFront(); OpenSearch(); }
                    else if (hub && OverHub(p)) GoBack();
                }
            }
            else if (e.Button == MouseButtons.Right && _flick)
            {
                Cell to = FlickTarget();
                _flick = false; Capture = false;
                if (to != null) ClickCell(to); else ShowMenu(HitTest(p));
            }
            else if (e.Button == MouseButtons.Right && !dragged) ShowMenu(HitTest(p));
            else if (e.Button == MouseButtons.Middle && !dragged && HitTest(p) is Cell middle)
            {
                // Gruppe: alles darin starten. Programm: neues Fenster, wie in der Taskleiste.
                if (Locks.Closed(middle.Item)) ClickCell(middle);
                else if (middle.Item.MiddleTarget != null) StartOther(middle.Item, middle.Item.MiddleTarget);
                else if (middle.Item.Kind == ItemKind.Group) StartAll(middle.Item.Children, S.SwitchToWindow, middle.Item.Name);
                else if (middle.Item.Kind == ItemKind.Shortcut) Activate(middle.Item, false, true);
            }
            base.OnMouseUp(e);
            if (!finger) return;
            // Der Finger ist weg, der Zeiger bleibt aber liegen: Hervorhebung und Name wieder wegnehmen.
            if (!_menuOpen && !_keyboardFocus && Visible && !IsDisposed) UpdateHot(new PointF(100000, 100000));
            UsedBy(true);
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            // z. B. Fensterwechsel mitten im Ziehen
            if (!Capture && _dragging && Control.MouseButtons == MouseButtons.None) { CancelDrag(); Render(); }
            base.OnMouseCaptureChanged(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (!_menuOpen && !_dragging && Visible) UpdateHot(new PointF(float.MaxValue / 4, 0));
            base.OnMouseLeave(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if ((ModifierKeys & Keys.Control) != 0) ChangeTransparency(Math.Sign(e.Delta) * 5);
            else if (S.WheelSwitches && ManyDocks && !Searching && OverHub(PointToDock(Cursor.Position)))
            {
                // Präzisions-Touchpads liefern viele kleine Schritte: erst eine ganze Raste zählt.
                if (Math.Sign(e.Delta) != Math.Sign(_wheel)) _wheel = 0;
                _wheel += e.Delta;
                if (Math.Abs(_wheel) >= 120) { StepDock(_wheel > 0 ? -1 : 1); _wheel = 0; }
            }
            else if (S.HubWheel != HubWheel.Rotate && !Searching && OverHub(PointToDock(Cursor.Position))) TurnHub(e.Delta);
            else Rotate(e.Delta / 120.0);
            base.OnMouseWheel(e);
        }

        private void CancelDrag()
        {
            _longPress.Stop();
            _pressed = null; _dropTarget = null;
            _pressedHub = _dragging = _movingDock = false;
        }

        private Cell FindGroupAt(PointF p, Cell except)
        {
            Cell c = HitTest(p, 0.5f);
            return c != null && c.Item != except?.Item && c.Item.Kind == ItemKind.Group ? c : null;
        }

        private void FinishDrag(Cell cell, PointF p)
        {
            List<DockItem> list = Current.Children;
            Cell group = FindGroupAt(p, cell);
            if (group != null)
            {
                list.Remove(cell.Item);
                group.Item.Children.Add(cell.Item);
            }
            else if (OverHub(p))
            {
                if (_path.Count < 2) { Render(); DockItem gone = cell.Item; BeginInvoke(new Action(() => { if (!IsDisposed) Remove(gone); })); return; } // Papierkorb
                list.Remove(cell.Item);
                _path[_path.Count - 2].Children.Add(cell.Item);
            }
            else if (IsOverDock(Cursor.Position))
            {
                int target = ListIndex(NearestIndex(p));
                list.Remove(cell.Item);
                list.Insert(Math.Min(target, list.Count), cell.Item);
            }
            else { Render(); return; }
            SaveConfig();
            Rebuild();
            StartAnimation();
        }

        private int NearestIndex(PointF p)
        {
            int best = _cells.Count;
            float distance = float.MaxValue;
            for (int i = 0; i < _cells.Count; i++)
            {
                float d = Distance(_cells[i].Pos, p);
                if (d < distance) { distance = d; best = i; }
            }
            return best;
        }

        // ------------------------------------------------------------------ Tastatur

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // In der Suche haben Esc und Rücktaste Vorrang.
            if ((Searching || _searchMode) && keyData == Keys.Escape) { CloseSearch(); return true; }
            // Autovervollständigung übernehmen
            if (Searching && (keyData == Keys.Right || keyData == Keys.End) && Completion.Length > _search.Length) { SetSearch(Completion); return true; }
            if (keyData == Keys.Apps || keyData == (Keys.Shift | Keys.F10)) { ShowMenuAtSelection(); return true; }
            if (_search.Length > 0 && keyData == Keys.Back) { SetSearch(_search.Substring(0, _search.Length - 1)); return true; }

            DockAction? action = _shortcuts.Find(keyData);
            if (action == null)
            {
                // Zweitbelegung, solange der Benutzer diese Tasten nicht selbst vergeben hat
                if (keyData == Keys.F1) { ManualForm.Open(); return true; }
                if (keyData == Keys.Up) action = DockAction.RotateLeft;
                else if (keyData == Keys.Down) action = DockAction.RotateRight;
                else if (keyData == Keys.Back && _path.Count > 1) action = DockAction.Back;
            }
            if (action != null) { Run(action.Value); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Run(DockAction action)
        {
            if (GuestMode.On && (action == DockAction.EditItem || action == DockAction.RemoveItem || action == DockAction.StartAsAdmin || action == DockAction.Search || action == DockAction.OpenSettings)) return;
            switch (action)
            {
                case DockAction.RotateLeft: Rotate(-1); break;
                case DockAction.RotateRight: Rotate(1); break;
                case DockAction.NextIcon: MoveSelection(1); break;
                case DockAction.PreviousIcon: MoveSelection(-1); break;
                case DockAction.Start: if (_hot != null) ClickCell(_hot); break;
                case DockAction.StartAsAdmin: if (_hot != null && _hot.Item.Kind == ItemKind.Shortcut) ClickCell(_hot, true); break;
                case DockAction.Back: GoBack(); break;
                case DockAction.EditItem: if (_hot != null && InDock(_hot.Item) && !IsManaged(_hot.Item)) Edit(_hot.Item); break;
                case DockAction.RemoveItem: if (_hot != null && InDock(_hot.Item) && !IsManaged(_hot.Item)) Remove(_hot.Item); break;
                case DockAction.NextDock: StepDock(1); break;
                case DockAction.PreviousDock: StepDock(-1); break;
                case DockAction.Search: OpenSearch(); break;
                case DockAction.OpenSettings: SettingsRequested?.Invoke(); break;
            }
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (_searchMode && !char.IsControl(e.KeyChar) && !(e.KeyChar == ' ' && _search.Length == 0))
            {
                SetSearch(_search + e.KeyChar);
                e.Handled = true;
            }
            base.OnKeyPress(e);
        }

        private void OpenSearch()
        {
            if (GuestMode.On) return;
            _searchMode = true;
            _searchTime = DateTime.UtcNow;
            Announce(L.T("TypeToSearch"));
            Render();
        }

        private void CloseSearch()
        {
            _searchMode = false;
            if (Searching) SetSearch(""); else Render();
        }

        private void SetSearch(string text)
        {
            _search = text;
            if (text.Length == 0) { _foundFor = null; _found = null; }
            _searchTime = DateTime.UtcNow;
            _rotation = _targetRotation = _turnSpeed = 0;
            Rebuild();
            if (Searching) Announce(_cells.Count == 0 ? L.T("NothingFound") : _cells[0].Item.Name);
            if (Searching) Turn(_cells.FirstOrDefault(), true);
            if (Searching) { _hot = _cells.FirstOrDefault(); _hubHot = false; _keyboardFocus = true; _mouseAtKey = Cursor.Position; }
            Render();
            StartAnimation();
        }

        private void MoveSelection(int step)
        {
            if (_cells.Count == 0) return;
            int i = _hot == null ? (step > 0 ? -1 : 0) : _cells.IndexOf(_hot);
            _keyboardFocus = true;
            _mouseAtKey = Cursor.Position;
            _hot = _cells[(i + step + _cells.Count) % _cells.Count];
            Turn(_hot);
            AnnounceSelection();
            Render();
            StartAnimation();
        }

        // ------------------------------------------------------------------ Drag & Drop von außen

        protected override void OnDragEnter(DragEventArgs e) { OnDragOver(e); }

        protected override void OnDragOver(DragEventArgs e)
        {
            if (_outgoing != null) // eigenes Symbol, wieder über dem Dock: gewöhnlich ordnen
            {
                e.Effect = (e.AllowedEffect & DragDropEffects.Link) != 0 ? DragDropEffects.Link : e.AllowedEffect & DragDropEffects.Copy;
                PointF at = PointToDock(new Point(e.X, e.Y));
                _pressed = _outgoing; _dragging = IsOverDock(new Point(e.X, e.Y));
                _ghost = at; _hubHot = OverHub(at); _dropTarget = _dragging ? FindGroupAt(at, _outgoing) : null;
                Render();
                return;
            }
            bool usable = !ReadOnlyView && (e.Data.GetDataPresent(DataFormats.FileDrop) || DroppedUrl(e.Data) != null);
            // Nie "Verschieben" anbieten: die Originaldateien bleiben, wo sie sind.
            e.Effect = !usable ? DragDropEffects.None
                : (e.AllowedEffect & DragDropEffects.Link) != 0 ? DragDropEffects.Link
                : e.AllowedEffect & DragDropEffects.Copy;
            Cell target = usable ? FindGroupAt(PointToDock(new Point(e.X, e.Y)), null) : null;
            Cell taker = FileTaker(e);
            if (taker != null)
            {
                target = taker;
                e.Effect = (e.AllowedEffect & DragDropEffects.Copy) != 0 ? DragDropEffects.Copy : e.AllowedEffect & DragDropEffects.Link;
            }
            if (target != _dropTarget) { _dropTarget = target; Render(); }
        }

        /// <summary>Programm oder Ordner unter dem Zeiger, auf das sich Dateien ablegen lassen.</summary>
        private Cell FileTaker(DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return null;
            Cell c = HitTest(PointToDock(new Point(e.X, e.Y)), 0.46f);
            return c != null && Takes(c.Item) ? c : null;
        }
        internal bool Takes(DockItem item) { return item.OpenWith == null && (TakesFilesHere(item) || FileActions.TakesFiles(item) || Drives.Of(item) is Volume v && v.Ready && v.Kind != VolumeKind.Optical); }

        private void GiveFiles(DockItem taker, string[] files)
        {
            if (GiveToFileTool(taker, files)) return;
            if (Drives.Of(taker) is Volume v) taker = new DockItem { Kind = ItemKind.LiveFolder, Name = taker.Name, Target = v.Root };
            if (taker.Kind != ItemKind.LiveFolder) { FileActions.OpenWith(taker, files, ShowError); AfterLaunch(null); return; }
            int answer = -1;
            RunDialog(() => answer = ChoiceForm.Ask(Visible ? this : null, taker.Name, files.Length == 1 ? L.T("PutOne", Path.GetFileName(files[0]), taker.Name) : L.T("PutMany", files.Length, taker.Name), L.T("PutCopy"), L.T("PutMove"), L.T("Cancel")));
            if (answer == 0 || answer == 1) FileActions.PutInto(taker.ExpandedTarget, files, answer == 1, ShowError);
        }

        protected override void OnDragLeave(EventArgs e) { _dropTarget = null; if (_outgoing != null) { _dragging = _hubHot = false; } Render(); }

        protected override void OnDragDrop(DragEventArgs e)
        {
            PointF p = PointToDock(new Point(e.X, e.Y));
            if (_outgoing != null)
            {
                Cell back = _outgoing;
                bool over = IsOverDock(new Point(e.X, e.Y));
                _outgoing = null; CancelDrag(); Render();
                if (over) BeginInvoke(new Action(() => { if (!IsDisposed && _cells.Contains(back)) FinishDrag(back, p); }));
                e.Effect = DragDropEffects.None;
                return;
            }
            Cell group = FindGroupAt(p, null);
            _dropTarget = null;
            if (FileTaker(e) is Cell taker && e.Data.GetData(DataFormats.FileDrop) is string[] given)
            {
                Render();
                BeginInvoke(new Action(() => GiveFiles(taker.Item, given))); // erst nach dem Drop, sonst wartet das Quellprogramm
                return;
            }
            if (e.Data.GetData(DataFormats.FileDrop) is string[] one && one.Length == 1 && DockFile.Extension.Equals(Path.GetExtension(one[0]), StringComparison.OrdinalIgnoreCase) && Policy.Current.OwnDocks && !Policy.Current.IsOff(Policy.CustomItems) && !Policy.Current.IsOff(Policy.Import))
            {
                BeginInvoke(new Action(() => ImportDock(one[0])));
                return;
            }
            var added = new List<DockItem>();
            if (e.Data.GetData(DataFormats.FileDrop) is string[] files) AddFiles(files, added);
            else if (DroppedUrl(e.Data) is string url) added.Add(ItemFactory.FromUrl(url));
            if (added.Count > 0) AddItems(added, group?.Item, group == null ? ListIndex(NearestIndex(p)) : -1);
        }

        private static string DroppedUrl(IDataObject data)
        {
            string text = data.GetDataPresent(DataFormats.UnicodeText) ? data.GetData(DataFormats.UnicodeText) as string : null;
            if (text == null) return null;
            text = text.Split('\r', '\n')[0].Trim();
            return DockItem.IsWebAddress(text) ? text : null;
        }

        private void AddFiles(IEnumerable<string> files, List<DockItem> added)
        {
            foreach (string file in files)
            {
                try { added.Add(ItemFactory.FromFile(file)); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    // Erst nach dem Drop melden, sonst wartet das Quellprogramm auf den Dialog.
                    BeginInvoke(new Action(() => RunDialog(() => Dialogs.Error(this, L.T("AddFailed", file) + "\n\n" + ex.Message))));
                }
            }
        }

        private void AddItems(List<DockItem> items, DockItem group = null, int index = -1)
        {
            if (items.Count == 0) return;
            List<DockItem> list = (group ?? Current).Children;
            list.InsertRange(index < 0 ? list.Count : Math.Min(index, list.Count), items);
            SaveConfig();
            Rebuild();
            StartAnimation();
            BeginInvoke(new Action(CheckIfFull));
        }

        /// <summary>Drei Ringe oder verkleinerte Symbole: Zeit, etwas zu ändern. Fragt erst nach sechs weiteren Einträgen erneut.</summary>
        private void CheckIfFull()
        {
            int count = Current.Children.Count;
            if (ReadOnlyView || DialogOpen || !Visible || count < S.FullHintAt || count < 10 || _layout.Rings < 3 && _scale > _dpi * 0.99f) return;
            S.FullHintAt = count + 6;
            SaveConfig();
            int radius = LargerRadius();
            int answer = -1;
            string[] choices = radius > 0 ? new[] { L.T("FullGroup"), L.T("FullLeave"), L.T("FullEnlarge") } : new[] { L.T("FullGroup"), L.T("FullLeave") };
            RunDialog(() => answer = ChoiceForm.Ask(this, L.T("FullTitle"), L.T("FullText", count), choices));
            if (answer == 2) { S.InnerRadius = radius; SaveConfig(); Rebuild(); StartAnimation(); }
            else if (answer == 0) MakeGroup();
        }

        /// <summary>Kleinster Radius, mit dem ein Ring weniger reicht und noch alles auf den Bildschirm passt; 0 = keiner.</summary>
        private int LargerRadius()
        {
            if (S.Shape == DockShape.Spiral || _layout.Rings < 2) return 0;
            Rectangle area = Screen.FromPoint(_center).WorkingArea;
            Settings test = S.Clone();
            for (int radius = S.InnerRadius + 10; radius <= 500; radius += 10)
            {
                test.InnerRadius = radius;
                var layout = new DockLayout(_cells.Count, test, _dpi);
                if ((layout.Extent.Height + 34 * _dpi) * 2 > area.Height || (layout.Extent.Width + 34 * _dpi) * 2 > area.Width) return 0;
                if (layout.Rings < _layout.Rings) return radius;
            }
            return 0;
        }

        private void MakeGroup()
        {
            List<DockItem> list = Current.Children, chosen = null;
            string name = "";
            RunDialog(() =>
            {
                using (var form = new GroupForm(list))
                    if (form.ShowDialog(this) == DialogResult.OK) { chosen = form.Chosen; name = form.GroupName; }
            });
            if (chosen == null) return;
            var group = new DockItem { Kind = ItemKind.Group, Name = name.Length > 0 ? name : L.T("Group") };
            int at = list.IndexOf(chosen[0]);
            foreach (DockItem item in chosen) { list.Remove(item); group.Children.Add(item); }
            list.Insert(Math.Min(at, list.Count), group);
            SaveConfig();
            Rebuild();
            StartAnimation();
        }

        // ------------------------------------------------------------------ Kontextmenü und Bearbeiten

        /// <summary>Oberstes Fenster, nur eigene Fenster dürfen darüber liegen: Auf kleinen Bildschirmen verdeckt das Dock sonst ihre Knöpfe.</summary>
        private void StayOnTop()
        {
            _mayRise = true;
            List<IntPtr> own = Application.OpenForms.Cast<Form>().Where(f => f != this && f.Visible && f.TopMost && (f.FormBorderStyle != FormBorderStyle.None || Modern.Has(f)) && f.Bounds.IntersectsWith(Bounds)).Select(f => f.Handle).ToList();
            IntPtr lowest = IntPtr.Zero;
            if (own.Count > 0)
            {
                int left = 5000; // die Reihenfolge kann sich währenddessen ändern
                for (IntPtr h = Native.GetWindow(Handle, 0); h != IntPtr.Zero && left-- > 0; h = Native.GetWindow(h, 2)) if (own.Contains(h)) lowest = h;
            }
            if (lowest == IntPtr.Zero) Native.KeepOnTop(Handle); else Native.PlaceBelow(Handle, lowest);
        }

        /// <summary>Stellt einen Dialog neben das Dock, damit die Vorschau sichtbar bleibt.</summary>
        public void PlaceBeside(Form form)
        {
            if (!Visible) return;
            Rectangle area = Screen.FromPoint(_center).WorkingArea;
            int gap = (int)(12 * _dpi), reach = (int)_layout.Extent.Width + gap;
            int x;
            if (S.LeftHanded && _center.X - reach - form.Width >= area.Left) x = _center.X - reach - form.Width;
            else if (_center.X + reach + form.Width <= area.Right) x = _center.X + reach;
            else if (_center.X - reach - form.Width >= area.Left) x = _center.X - reach - form.Width;
            else x = Math.Max(area.Left, area.Right - form.Width); // wenig Platz: an den Rand, damit möglichst viel Dock frei bleibt
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(x, Math.Max(area.Top, Math.Min(area.Bottom - form.Height, _center.Y - form.Height / 2)));
        }

        /// <summary>Menütaste, Umschalt+F10 oder Gamepad: Menü beim gewählten Eintrag.</summary>
        private void ShowMenuAtSelection()
        {
            Cell cell = _hot;
            ShowMenu(cell, cell == null ? _center : new Point(_center.X + (int)cell.Pos.X, _center.Y + (int)cell.Pos.Y));
        }

        private void ShowMenu(Cell cell, Point? at = null)
        {
            Point place = at ?? Cursor.Position;
            _menu.Items.Clear();
            if (GuestMode.On) AddEntry(L.T("GuestLeave"), () => PresentTools.GuestRequested());
            else if (cell != null && cell.Item.Kind == ItemKind.Answer) { ClickCell(cell); return; }
            else if (cell != null) { AddRecentEntries(cell.Item); AddItemEntries(cell.Item); }
            else AddDockEntries();
            if (!GuestMode.On) OwnMenu(cell == null, () => ShowMenu(cell != null && _cells.Find(c => c.Item == cell.Item) is Cell now ? now : cell, place));
            _menuOpen = true;
            // Ein Menü braucht den Fokus, sonst schließt es beim Klick daneben nicht. Danach bekommt ihn das vorige Fenster zurück.
            IntPtr front = Native.GetForegroundWindow();
            _giveBack = front == Handle ? IntPtr.Zero : front;
            if (front != Handle) TakeFocus();
            ThemedControls.ShowAt(_menu, place);
        }

        private void AddEntry(string text, Action action, bool isChecked = false, bool enabled = true)
        {
            _menu.Items.Add(Entry(text, action, isChecked, enabled));
        }

        private ToolStripMenuItem Entry(string text, Action action, bool isChecked = false, bool enabled = true)
        {
            return new ToolStripMenuItem(text.Replace("&", "&&"), null, (s, e) => { if (!_tweak) BeginInvoke(action); }) { Checked = isChecked, Enabled = enabled };
        }

        private ToolStripMenuItem AddSubmenu(string text)
        {
            var item = new ToolStripMenuItem(text);
            _menu.Items.Add(item);
            return item;
        }

        /// <summary>Oben im Menü wie in der Sprungliste. Dauert das Lesen zu lange, erscheint das Menü ohne sie.</summary>
        private void AddRecentEntries(DockItem item)
        {
            if (!HasRecent(item)) return;
            List<string> files = null;
            RecentFiles.Read(item, f => files = f).Join(450);
            if (files == null || files.Count == 0) return;
            foreach (string file in files)
            {
                string name = Path.GetFileName(file.TrimEnd('\\'));
                ToolStripMenuItem entry = Entry(name.Length > 48 ? name.Substring(0, 32) + "…" + name.Substring(name.Length - 14) : name, () => { FileActions.OpenWith(item, new[] { file }, ShowError); AfterLaunch(null); });
                entry.ToolTipText = file;
                _menu.Items.Add(entry);
            }
            _menu.Items.Add(new ToolStripSeparator());
        }

        private void AddItemEntries(DockItem item)
        {
            string target = item.ExpandedTarget;
            bool isFile = item.Kind == ItemKind.Shortcut && !item.IsUrl;
            if (Drives.Is(item)) { AddDriveEntries(item); return; }
            AddEntry(L.T("Open"), () => Activate(item));
            if (item.Kind == ItemKind.Window) { AddMoveEntries(item.Window); return; }
            if (item.Kind == ItemKind.Info) return;
            if (item.Kind == ItemKind.System && item.Target == Helpers.Tasks) AddEntry(S.AgendaRing ? L.T("AgendaAsWindow") : L.T("AgendaAsRing"), () => OpenTasks(!S.AgendaRing));
            if (item.Kind == ItemKind.System && (item.Target == Helpers.Weather || item.Target == Helpers.Calendar))
            {
                AddEntry(S.AgendaRing ? L.T("AgendaAsWindow") : L.T("AgendaAsRing"), () => OpenAgenda(item.Target, !S.AgendaRing));
                AddEntry(L.T("PageAgendaMenu"), () => SettingsPageRequested?.Invoke(L.T("PageAgenda")));
            }
            if (item.Kind == ItemKind.Group && item.Children.Count > 0 && !Locks.Closed(item)) AddEntry(L.T("StartAll"), () => StartAll(item.Children, S.SwitchToWindow, item.Name));
            if (item.Kind == ItemKind.Sequence && !GuestMode.On && Sequences.Contains(item)) AddEntry(L.T("SequenceTimed"), () => EditAutoRules(item));
            if (item.Kind == ItemKind.System && item.Target == SystemActions.RecycleBin) AddEntry(L.T("SysEmptyBin"), () => SystemActions.EmptyRecycleBin(Handle));
            if (isFile) AddEntry(L.T("NewWindow"), () => Activate(item, false, true));
            if (isFile) AddEntry(L.T("RunAsAdmin"), () => Activate(item, true));
            if (_running.TryGetValue(item, out RunInfo open) && open.Windows.Count > 0) AddMoveEntries(open.Windows[0]); // das zuletzt benutzte
            if ((item.Kind == ItemKind.Shortcut || item.Kind == ItemKind.LiveFolder) && Paths.ExistsOrNetwork(target))
                AddEntry(L.T("ShowInExplorer"), () => { System.Threading.Tasks.Task.Run(() => Launcher.ShowInExplorer(target)); if (S.HideAfterLaunch) HideDock(); });
            AddFileToolEntries(item);
            AddRingEntries(item);
            if (item.ForceNew || item.OpenWith != null) return;
            if (IsManaged(item)) return;
            if (!InDock(item))
            {
                if (isFile && !Managed) AddEntry(L.T("AddToDock"), () => { SetSearch(""); _path.RemoveRange(1, _path.Count - 1); AddItems(new List<DockItem> { File.Exists(target) ? ItemFactory.FromFile(target) : new DockItem { Name = item.Name, Target = item.Target } }); });
                return;
            }
            _menu.Items.Add(new ToolStripSeparator());
            if (ManyDocks)
            {
                ToolStripMenuItem move = AddSubmenu(L.T("MoveToDock"));
                foreach (string id in _config.DockIds().Where(d => d != _dockId && !Policy.Current.Docks.Any(m => m.Id == d)))
                    move.DropDownItems.Add(Entry(_config.NameOf(id), () => { ParentOf(item)?.Children.Remove(item); _config.RootOf(id).Children.Add(item); SaveConfig(); Rebuild(); StartAnimation(); }));
            }
            if (item.Kind == ItemKind.Shortcut && FileActions.TakesFiles(item)) AddEntry(L.T("RecentShow"), () => { item.HideRecent = !item.HideRecent; SaveConfig(); }, !item.HideRecent);
            if (isFile && _running.TryGetValue(item, out RunInfo run) && run.Windows.Count > 0) AddEntry(L.T("PlaceRemember"), () => { WindowPlace place = run.Windows.Select(WindowPlacer.Read).FirstOrDefault(w => w != null); if (place == null) return; item.Place = place; SaveConfig(); });
            if (item.Place != null) AddEntry(L.T("PlaceForget"), () => { item.Place = null; SaveConfig(); });
            if (Servers.CanCheck(item)) AddEntry(L.T("ServerCheck"), () => { item.Check = item.Check == null ? Servers.CheckFor(item) : null; SaveConfig(); Render(); }, item.Check != null);
            if (item.Check != null) AddEntry(L.T("ServerPause"), () => { ServerWatch.Pause(item.Check, ServerWatch.Paused(item.Check) ? (DateTime?)null : DateTime.UtcNow.AddHours(4)); Render(); }, ServerWatch.Paused(item.Check));
            if (string.Equals(item.Target, Servers.Rdp, StringComparison.OrdinalIgnoreCase) && (item.Arguments ?? "").Contains("/v:")) AddRdpEntries(item);
            AddEntry(L.T("ItemRulesMenu"), () => EditItemRules(item), ItemRules.HasRules(item));
            if (ParentOf(item) is DockItem home && _config.Roots.Contains(home)) AddEntry(L.T("GuestAllow"), () => { item.ForGuests = !item.ForGuests; SaveConfig(); }, item.ForGuests);
            if (MiniDock.Wanted && item.Kind != ItemKind.Gap && _config.Roots.Any(r => r.Children.Contains(item))) AddEntry(L.T("MiniShow"), () => { if (MiniDock.Toggle(_config, item)) SaveConfig(); else ShowHint(L.T("MiniFull", MiniDock.Most), 4); }, MiniDock.ItemsOf(_config).Contains(item));
            if (item.Kind == ItemKind.Group) AddEntry(L.T("LockGroup"), () => { if (item.Locked) Verify.Ask(this, L.T("LockOpen", item.Name), () => { item.Locked = false; SaveConfig(); Render(); }); else { item.Locked = true; SaveConfig(); Render(); } }, item.Locked);
            AddEntry(L.T("ChangeIcon"), () => ChangeIcon(item));
            if (item.Kind != ItemKind.Gap) AddEntry(L.T("IconMakerMenu"), () => RunDialog(() => { using (var form = new IconMakerForm(item.Name)) if (form.ShowDialog(Visible ? this : null) == DialogResult.OK && form.Result != null) { item.IconPath = form.Result; SaveConfig(); Rebuild(); StartAnimation(); } }));
            if (item.Kind != ItemKind.Gap) AddEntry(L.T("ItemMoreMenu"), () => RunDialog(() => { using (var form = new ItemMoreForm(item)) if (form.ShowDialog(Visible ? this : null) == DialogResult.OK) { SaveConfig(); Rebuild(); StartAnimation(); } }));
            else AddEntry(L.T("GapLine"), () => { item.Name = item.Name == "|" ? "" : "|"; SaveConfig(); Render(); }, item.Name == "|");
            AddEntry(L.T("PropertiesMenu"), () => Edit(item), false, item.Kind != ItemKind.Gap);
            AddEntry(L.T("Remove"), () => Remove(item));
        }

        /// <summary>Fenster auf einen anderen Monitor schieben.</summary>
        private void AddMoveEntries(IntPtr window)
        {
            if (Native.IsWindowVisible(window))
            {
                AddEntry(L.T("AsidePut"), () => { string said = Aside.Put(window); if (said != null) ShowHint(said, 3); RefreshRing(); });
                AddEntry(L.T("PipMenu"), () => { string said = Pip.Open(window); if (said != null) ShowHint(said, 4); });
            }
            if (Screen.AllScreens.Length < 2 || !Native.IsWindowVisible(window)) return;
            string now = Screen.FromHandle(window).DeviceName;
            ToolStripMenuItem move = AddSubmenu(L.T("MoveWindow"));
            foreach (Screen s in WindowPlacer.Screens()) { int to = Monitors.NumberOf(s); move.DropDownItems.Add(Entry(Monitors.Describe(s), () => WindowPlacer.MoveTo(window, to), s.DeviceName == now, s.DeviceName != now)); }
        }

        private void AddLayoutEntries()
        {
            ToolStripItemCollection layouts = AddSubmenu(L.T("LayoutsMenu")).DropDownItems;
            foreach (WindowLayout l in Layouts.All)
            {
                var entry = Entry(l.Name, () => ApplyLayout(l));
                if (!l.Shortcut.IsEmpty) entry.ShortcutKeyDisplayString = l.Shortcut.ToString();
                layouts.Add(entry);
            }
            if (layouts.Count > 0) layouts.Add(new ToolStripSeparator());
            layouts.Add(Entry(L.T("LayoutSaveMenu"), () => EditLayouts(true)));
            if (Layouts.All.Count > 0) layouts.Add(Entry(L.T("LayoutEditMenu"), () => EditLayouts(false)));
        }

        private void AddDockEntries()
        {
            if (!ReadOnlyView)
            {
                ToolStripItemCollection add = AddSubmenu(L.T("AddMenu")).DropDownItems;
                add.Add(Entry(L.T("AddAppMenu"), AddInstalledApps));
                add.Add(Entry(L.T("AddFileMenu"), AddFileDialog));
                add.Add(Entry(L.T("AddFolderMenu"), AddFolderDialog));
                add.Add(Entry(L.T("AddUrlMenu"), () => AddNew(new DockItem { Target = "https://" }, L.T("AddUrl"))));
                if (Features.On(Features.Servers)) add.Add(Entry(L.T("ServerMenu"), AddServers));
                if (DrivesOn) add.Add(Entry(L.T("DrivesMenu"), () => SettingsPageRequested?.Invoke(L.T("Drives"))));
                add.Add(new ToolStripSeparator());
                add.Add(Entry(L.T("NewGroupMenu"), () => AddNew(new DockItem { Kind = ItemKind.Group, Name = L.T("NewGroup") }, L.T("NewGroup"))));
                add.Add(Entry(L.T("SequenceMenu"), () => AddNew(new DockItem { Kind = ItemKind.Sequence, Name = L.T("Sequence") }, "")));
                add.Add(Entry(L.T("RecordMenu"), () => RecorderForm.Begin(this)));
                add.Add(Entry(L.T("SystemMenu"), () => AddSystemActions(false)));
                add.Add(Entry(L.T("HelpersMenu"), () => AddSystemActions(true)));
                var ready = new ToolStripMenuItem(L.T("TemplateMenu"));
                foreach ((string name, DockItem[] items) in DockTemplates.All()) ready.DropDownItems.Add(Entry(name, () => AddTemplate(name, items)));
                add.Add(Entry(L.T("GapMenu"), () => AddItems(new List<DockItem> { new DockItem { Kind = ItemKind.Gap, Name = "|" } })));
                add.Add(ready);
                add.Add(Entry(L.T("AdoptMenu"), Adopt));
                if (Current.Children.Count > 2) AddEntry(L.T("GroupMenu"), MakeGroup);
                if (Current.Kind == ItemKind.Group && _path.Count > 1 && Current.Children.Count > 0) { DockItem group = Current; AddEntry(L.T("StartAll"), () => StartAll(group.Children, S.SwitchToWindow, group.Name)); }
                _menu.Items.Add(new ToolStripSeparator());
            }
            if (Updates.Available != null)
            {
                _menu.Items.Insert(0, new ToolStripMenuItem(L.T("UpdateAvailable", Updates.Available), null, (s, e) => BeginInvoke(new Action(ShowUpdate))) { Font = new Font(_menu.Font, FontStyle.Bold) });
                _menu.Items.Insert(1, new ToolStripSeparator());
            }
            ToolStripItemCollection docks = AddSubmenu(L.T("DocksMenu")).DropDownItems;
            foreach (string id in _config.DockIds()) docks.Add(Entry(_config.NameOf(id), () => SwitchDock(id), id == _dockId && (Slot == null || Slot.Dock != null)));
            if (Slot != null) docks.Insert(0, Entry(L.T("MonitorAuto"), () => { Slot.Dock = null; Local.Save(); _nextDock = Local.ActiveDock ?? ""; TrySwitch(); }, Slot.Dock == null));
            if (Screen.AllScreens.Length > 1) docks.Add(Entry(L.T("MonitorsMenu"), () => SettingsPageRequested?.Invoke(L.T("PageMonitors"))));
            List<MonitorProfile> profiles = Monitors.ProfilesFor(Local, Local.MonitorsSeen);
            if (profiles.Count > 1 && Group != null)
            {
                ToolStripMenuItem choose = AddSubmenu(L.T("MonitorProfileMenu"));
                foreach (MonitorProfile p in profiles) choose.DropDownItems.Add(Entry(p.Name, () => Group?.UseProfile(p), p.Active));
            }
            AddProfileEntries();
            if (Features.On(Features.Layouts)) AddLayoutEntries();
            if (Policy.Current.OwnDocks && !Policy.Current.IsOff(Policy.CustomItems))
            {
                docks.Add(new ToolStripSeparator());
                docks.Add(Entry(L.T("DockNewMenu"), () => EditDocks(true)));
                docks.Add(Entry(L.T("DocksEdit"), () => EditDocks(false)));
                docks.Add(Entry(L.T("AutoRules") + "…", EditAutoRules));
                if (Profiles.Offered) docks.Add(Entry(L.T("ProfilesEdit"), EditProfiles));
                docks.Add(new ToolStripSeparator());
                if (!Managed) docks.Add(Entry(L.T("DockShare"), ShareDock));
                if (!Policy.Current.IsOff(Policy.Import)) docks.Add(Entry(L.T("DockImportMenu"), () => ImportDock(null)));
            }
            if (!Policy.Current.IsLocked("Layer") && !Policy.Current.IsLocked("HideOnFocusLoss"))
            {
            AddEntry(L.T("KeepInFront"), () => SetLayer(DockLayer.Front), S.AlwaysOpen && S.Layer == DockLayer.Front);
            AddEntry(L.T("KeepBehind"), () => SetLayer(DockLayer.Desktop), OnDesktop);
            }
            AddEntry(L.T("SettingsMenu"), () => SettingsRequested?.Invoke());
            AddEntry(L.T("DataMenu"), () => RunDialog(() => { using (var form = new DataForm(_config, ReplaceWith)) form.ShowDialog(this); }));
            if (!Managed) AddEntry(L.T("HistoryMenu"), ShowHistory);
            AddHiddenItemEntries();
            ToolStripItemCollection help = AddSubmenu(L.T("HelpMenu")).DropDownItems;
            help.Add(Entry(L.T("ManualMenu"), () => ManualForm.Open()));
            help.Add(Entry(L.T("AboutMenu"), () => ShowAbout(false)));
            help.Add(Entry(L.T("ReportMenu"), () => RunDialog(() => { using (var form = new ReportForm(S)) form.ShowDialog(this); })));
            help.Add(Entry(L.T("NewsMenu"), () => ShowAbout(true)));
            help.Add(Entry(L.T("TourMenu"), ShowTour));
            help.Add(Entry(L.T("SelfTest") + "…", () => MiniForm.Open<SelfTestForm>()));
            help.Add(Entry(L.T("TopicTour") + "…", () => AskFeatures(true)));
            help.Add(Entry(L.T("WhatTitle"), () => WhatForm.Open(this)));
            _menu.Items.Add(new ToolStripSeparator());
            AddEntry(L.T("Hide"), HideDock);
            AddEntry(L.T("ExitApp"), () => ExitRequested?.Invoke());
        }

        /// <summary>Ebene wählen; ein Klick auf die aktive schaltet zurück auf automatisches Ausblenden.</summary>
        private void SetLayer(DockLayer layer)
        {
            bool off = S.AlwaysOpen && S.Layer == layer;
            S.AlwaysOpen = !off;
            S.Layer = layer;
            SaveConfig();
            if (!Visible) return;
            if (OnDesktop) SendBehind(); else StayOnTop();
        }

        private void AddInstalledApps()
        {
            var items = new List<DockItem>();
            RunDialog(() =>
            {
                using (var form = new AppPickerForm(_icons))
                    if (form.ShowDialog(this) == DialogResult.OK) items.AddRange(form.SelectedItems);
            });
            AddItems(items);
        }

        private void AddSystemActions(bool helpers)
        {
            var items = new List<DockItem>();
            RunDialog(() =>
            {
                using (var form = new SystemActionsForm(AllItems(Root).Where(i => i.Kind == ItemKind.System).Select(i => i.Target).ToList(), helpers))
                    if (form.ShowDialog(this) == DialogResult.OK) items = form.Chosen;
            });
            AddItems(items);
        }

        private bool ShowProperties(DockItem item, string title)
        {
            if (item.Kind == ItemKind.Sequence)
                using (var form = new SequenceForm(item, Everything, _icons)) return form.ShowDialog(this) == DialogResult.OK;
            using (var form = new ItemForm(item, title, _icons)) return form.ShowDialog(this) == DialogResult.OK;
        }

        private void AddFileDialog()
        {
            var items = new List<DockItem>();
            RunDialog(() =>
            {
                using (var dialog = new OpenFileDialog { Title = L.T("AddFile"), Multiselect = true, DereferenceLinks = false, Filter = L.T("FilterAll") + "|*.*|" + L.T("FilterPrograms") + "|*.exe;*.lnk;*.bat;*.cmd;*.msc" })
                    if (dialog.ShowDialog(this) == DialogResult.OK) items = dialog.FileNames.Select(f => new DockItem { Target = f }).ToList();
            });
            var added = new List<DockItem>();
            AddFiles(items.Select(i => i.Target), added);
            AddItems(added);
        }

        private void Adopt()
        {
            var items = new List<DockItem>();
            RunDialog(() => { using (var form = new AdoptForm()) if (form.ShowDialog(this) == DialogResult.OK) items = form.Picked; });
            AddItems(items.Where(i => !Current.Children.Any(c => string.Equals(c.Name, i.Name, StringComparison.CurrentCultureIgnoreCase))).ToList());
        }

        /// <summary>Eintrag aller Docks nach seinem Namen, für Befehle von außen; nichts aus gesperrten Gruppen.</summary>
        internal DockItem FindByName(string name)
        {
            IEnumerable<DockItem> Open(DockItem root) => root.Kind == ItemKind.Sequence || Locks.Closed(root) ? Enumerable.Empty<DockItem>() : root.Children.SelectMany(c => new[] { c }.Concat(Open(c)));
            return name.Length == 0 ? null : _config.VisibleRoots.SelectMany(Open).FirstOrDefault(i => !Locks.Closed(i) && (i.Kind == ItemKind.Shortcut || i.Kind == ItemKind.System || i.Kind == ItemKind.Sequence) && string.Equals(i.Name, name, StringComparison.CurrentCultureIgnoreCase) && !Features.Hides(i));
        }

        internal void SearchFor(string text) { if (GuestMode.On || !Visible) return; OpenSearch(); if (text.Length > 0) SetSearch(text); }

        private void AddFolderDialog()
        {
            string path = null;
            RunDialog(() =>
            {
                using (var dialog = new FolderBrowserDialog { Description = L.T("LiveFolderHint") })
                    if (dialog.ShowDialog(this) == DialogResult.OK) path = dialog.SelectedPath;
            });
            if (path != null) AddItems(new List<DockItem> { ItemFactory.FromFile(path) });
        }

        private void AddNew(DockItem item, string title)
        {
            bool ok = false;
            RunDialog(() => ok = ShowProperties(item, title));
            if (ok) AddItems(new List<DockItem> { item });
        }

        private void AddServers()
        {
            List<DockItem> items = null;
            bool inGroup = false;
            RunDialog(() => { using (var form = new ServerForm()) if (form.ShowDialog(this) == DialogResult.OK) { items = form.Items; inGroup = form.InGroup; } });
            if (items == null || items.Count == 0) return;
            string name = L.T("Servers");
            if (!inGroup || Current.Kind == ItemKind.Group && Current.Name == name) { AddItems(items); return; }
            DockItem group = Current.Children.Find(i => i.Kind == ItemKind.Group && i.Name == name);
            if (group != null) { AddItems(items, group); return; }
            AddItems(new List<DockItem> { new DockItem { Kind = ItemKind.Group, Name = name, Children = items } });
        }

        private void Edit(DockItem item)
        {
            bool ok = false;
            RunDialog(() => ok = ShowProperties(item, L.T("Properties")));
            if (ok) { SaveConfig(); Rebuild(); }
        }

        private void ChangeIcon(DockItem item)
        {
            string icon = null;
            RunDialog(() => icon = Dialogs.PickIcon(this, item));
            if (icon == null) return;
            item.IconPath = icon;
            SaveConfig();
            Rebuild();
        }

        private void Remove(DockItem item)
        {
            bool ok = false;
            string question = item.Kind == ItemKind.Group && item.Children.Count > 0
                ? L.T("RemoveGroupQuestion", item.Name, item.Children.Count)
                : L.T("RemoveQuestion", item.Name);
            RunDialog(() => ok = MessageForm.Ask(this, L.T("Remove"), question + "\n\n" + L.T("RemoveNote"), true));
            if (!ok) return;
            ParentOf(item)?.Children.Remove(item);
            // Kopierte Verknüpfungen nur löschen, wenn kein Ablauf und kein anderes Dock sie noch benutzt.
            if (!_config.Roots.Any(r => UsesLink(r, item))) ItemFactory.DeleteCopiedLinks(item);
            SaveConfig();
            Rebuild();
        }

        // ------------------------------------------------------------------ Screenreader

        protected override AccessibleObject CreateAccessibilityInstance() { return new DockAccessible(this); }

        private UiaDock _automation;
        private UiaDock Automation => _automation ?? (_automation = new UiaDock(this, i => i == 0 ? this : (object)_cells[i - 1].Item));

        private void AccessibilityChanged() { if (IsHandleCreated && Visible) AccessibilityNotifyClients(AccessibleEvents.Reorder, -1); }

        private void AnnounceSelection()
        {
            int i = _cells.IndexOf(_hot);
            if (i < 0) return;
            AccessibilityNotifyClients(AccessibleEvents.Focus, i + 1);
            AccessibilityNotifyClients(AccessibleEvents.Selection, i + 1);
            Automation.FocusChanged(i + 1);
        }

        private void Announce(string text)
        {
            if (Visible && !string.IsNullOrEmpty(text)) Automation.Say(text);
        }

        private Rectangle ScreenBox(PointF at, float half) { return new Rectangle((int)(_center.X + at.X - half), (int)(_center.Y + at.Y - half), (int)(half * 2), (int)(half * 2)); }

        /// <summary>Das Dock ist gezeichnet, nicht aus Steuerelementen gebaut; hier steht, was ein Screenreader davon wissen muss.</summary>
        private sealed class DockAccessible : ControlAccessibleObject
        {
            private readonly DockForm _dock;
            public DockAccessible(DockForm dock) : base(dock) { _dock = dock; }
            public override AccessibleRole Role => AccessibleRole.List;
            public override string Name { get => "GirAncora, " + (_dock._path.Count > 1 ? _dock.Current.Name : _dock._config.NameOf(_dock._dockId)); set { } }
            public override string Description => L.T("AccessHelp", _dock._shortcuts[DockAction.Search]);
            public override int GetChildCount() { return _dock._cells.Count + 1; }
            public override AccessibleObject GetChild(int index)
            {
                if (index == 0) return new HubAccessible(_dock, this);
                return index <= _dock._cells.Count ? new CellAccessible(_dock, this, _dock._cells[index - 1], index) : null;
            }
            public override AccessibleObject GetFocused() { int i = _dock._cells.IndexOf(_dock._hot); return i < 0 ? GetChild(0) : GetChild(i + 1); }
            public override AccessibleObject GetSelected() { int i = _dock._cells.IndexOf(_dock._hot); return i < 0 ? null : GetChild(i + 1); }
            public override AccessibleObject HitTest(int x, int y)
            {
                PointF p = _dock.PointToDock(new Point(x, y));
                Cell c = _dock.HitTest(p);
                return c != null ? GetChild(_dock._cells.IndexOf(c) + 1) : _dock.OverHub(p) ? GetChild(0) : this;
            }
        }

        /// <summary>Mitte: zurück, suchen oder schließen, dazu Uhr und Status.</summary>
        private sealed class HubAccessible : AccessibleObject
        {
            private readonly DockForm _dock;
            private readonly AccessibleObject _parent;
            public HubAccessible(DockForm dock, AccessibleObject parent) { _dock = dock; _parent = parent; }
            public override AccessibleObject Parent => _parent;
            public override AccessibleRole Role => AccessibleRole.PushButton;
            public override AccessibleStates State => AccessibleStates.Focusable;
            public override string Name { get => _dock._path.Count > 1 ? L.T("ActionBack") : _dock.HubSearches ? L.T("ActionSearch") : L.T("Hide"); set { } }
            public override string Value
            {
                get
                {
                    Settings s = _dock.S;
                    MediaInfo media = _dock.MediaShown;
                    return string.Join(", ", new[] { media == null ? "" : media.Title, media == null ? "" : media.Artist, s.HubClock ? DateTime.Now.ToString("t") : "", s.HubDate ? DateTime.Now.ToString("D", L.Culture) : "", _dock._status.Describe(s) }.Where(t => t.Length > 0));
                }
                set { }
            }
            public override string DefaultAction => Name;
            public override Rectangle Bounds { get { return _dock.ScreenBox(PointF.Empty, _dock._layout.HubRadius); } }
            public override void DoDefaultAction() { _dock.BeginInvoke(new Action(() => { if (_dock.HubSearches) { _dock.BringToFront(); _dock.OpenSearch(); } else _dock.GoBack(); })); }
            public override AccessibleObject Navigate(AccessibleNavigation to) { return to == AccessibleNavigation.Next || to == AccessibleNavigation.Right || to == AccessibleNavigation.Down ? _parent.GetChild(1) : null; }
        }

        private sealed class CellAccessible : AccessibleObject
        {
            private readonly DockForm _dock;
            private readonly AccessibleObject _parent;
            private readonly Cell _cell;
            private readonly int _index;
            public CellAccessible(DockForm dock, AccessibleObject parent, Cell cell, int index) { _dock = dock; _parent = parent; _cell = cell; _index = index; }
            public override AccessibleObject Parent => _parent;
            public override AccessibleRole Role => AccessibleRole.ListItem;
            public override string Name { get => _cell.Item.Name; set { } }
            public override string Description
            {
                get
                {
                    if (_cell.Item.Kind == ItemKind.Group || _cell.Item.Kind == ItemKind.LiveFolder) return L.T("Group") + (_cell.Item.Kind == ItemKind.Group ? ", " + _cell.Item.Children.Count : "");
                    if (DisplayLabel(_cell.Item) is string live) return live.Replace("\n", ", ");
                    Reach reach = ReachOf(_cell.Item);
                    string server = reach == Reach.Unknown ? "" : reach == Reach.Up ? L.T("ServerUp") : L.T("ServerDown");
                    if (Drives.Is(_cell.Item)) return Drives.State(Drives.Of(_cell.Item));
                    if (!_dock._running.TryGetValue(_cell.Item, out RunInfo run)) return server;
                    return L.T("AccessRunning") + (run.Unread > 0 && _dock.S.BadgeUnread ? ", " + L.T("AccessUnread", run.Unread) : "") + (_dock.Flashes(_cell.Item) ? ", " + L.T("AccessAttention") : "");
                }
            }
            public override AccessibleStates State
            {
                get
                {
                    AccessibleStates s = AccessibleStates.Focusable | AccessibleStates.Selectable;
                    if (_dock._hot == _cell) s |= AccessibleStates.Selected | (_dock.HasFocus ? AccessibleStates.Focused : 0);
                    return s;
                }
            }
            public override Rectangle Bounds { get { return _dock.ScreenBox(_cell.Pos, _dock._layout.Icon / 2); } }
            public override string DefaultAction => L.T("Open");
            public override void DoDefaultAction() { _dock.BeginInvoke(new Action(() => { if (_dock._cells.Contains(_cell)) _dock.ClickCell(_cell); })); }
            public override void Select(AccessibleSelection flags) { _dock.BeginInvoke(new Action(() => { if (!_dock._cells.Contains(_cell)) return; _dock._hot = _cell; _dock._keyboardFocus = true; _dock._mouseAtKey = Cursor.Position; _dock.Render(); })); }
            public override AccessibleObject Navigate(AccessibleNavigation to)
            {
                if (to == AccessibleNavigation.Next || to == AccessibleNavigation.Right || to == AccessibleNavigation.Down) return _parent.GetChild(_index + 1);
                if (to == AccessibleNavigation.Previous || to == AccessibleNavigation.Left || to == AccessibleNavigation.Up) return _parent.GetChild(_index - 1);
                return null;
            }
        }
    }
}
