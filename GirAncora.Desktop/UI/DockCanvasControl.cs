using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Threading;
using GirAncora.Desktop.Models;
using GirAncora.Desktop.Services;
using GirAncora.Platform;
using SkiaSharp;

namespace GirAncora.Desktop.UI
{
    /// <summary>SkiaSharp-Zeichenfläche für das runde, ovale oder spiralförmige Dock mit allen 24 Designs und Feder-Animationen.</summary>
    public sealed class DockCanvasControl : Control
    {
        private sealed class Cell
        {
            public DockItem Item;
            public PointF Pos, Home;
            public Spring Zoom;
            public long ClickedMs = -1;
        }

        private readonly App _app;
        private readonly List<Cell> _cells = new List<Cell>();
        private readonly ConcurrentDictionary<string, SKBitmap> _bitmaps = new ConcurrentDictionary<string, SKBitmap>(StringComparer.Ordinal);
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly DispatcherTimer _frameTimer;

        private DockLayoutEngine _layout;
        private DockDesign _design;
        private DockPalette _palette;
        private double _rotation, _targetRotation;
        private float _open = 1f;
        private long _lastMs;
        private Cell _hot;
        private bool _hubHot;
        private int _keyboardIndex = -1;
        private IReadOnlyList<AppWindowInfo> _windows = Array.Empty<AppWindowInfo>();
        private SystemStatusInfo _status = new SystemStatusInfo();
        private MediaInfo _media = new MediaInfo();

        public string ActiveDockId { get; private set; } = "";
        public List<DockItem> NavigationPath { get; } = new List<DockItem>();
        public DockItem CurrentGroup => NavigationPath.Count > 0 ? NavigationPath[^1] : _app.Config.RootOf(ActiveDockId);

        public event Action<DockItem, bool> ItemActivated;
        public event Action HubClicked;
        public event Action<int> HubWheelDockSwitch;
        public event Action<DockItem, Avalonia.Point> ItemContextMenuRequested;
        public event Action<Avalonia.Point> HubContextMenuRequested;
        public event Action<Avalonia.Point> DragMoveRequested;

        private bool _draggingWindow;
        private Avalonia.Point _dragStart;

        public DockCanvasControl(App app)
        {
            _app = app;
            Focusable = true;
            _frameTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            _frameTimer.Tick += (_, _) => StepAnimation();
            _frameTimer.Start();
            Rebuild();
        }

        public void SetActiveDock(string dockId)
        {
            ActiveDockId = dockId ?? "";
            NavigationPath.Clear();
            _rotation = _targetRotation = 0;
            Rebuild();
        }

        public void EnterGroup(DockItem group)
        {
            NavigationPath.Add(group);
            _rotation = _targetRotation = 0;
            Rebuild();
        }

        public bool NavigateUp()
        {
            if (NavigationPath.Count == 0) return false;
            NavigationPath.RemoveAt(NavigationPath.Count - 1);
            _rotation = _targetRotation = 0;
            Rebuild();
            return true;
        }

        public void UpdateLiveState(IReadOnlyList<AppWindowInfo> windows, SystemStatusInfo status, MediaInfo media)
        {
            _windows = windows ?? Array.Empty<AppWindowInfo>();
            _status = status ?? new SystemStatusInfo();
            _media = media ?? new MediaInfo();
            InvalidateVisual();
        }

        public void Rebuild()
        {
            Settings s = _app.Config.Settings;
            DockPage page = _app.Config.Pages.FirstOrDefault(p => p.Id == ActiveDockId);
            _design = page?.Design ?? s.Design;
            _palette = DesignEngine.Resolve(s, _design, _app.Platform.IsDarkTheme(), _app.Platform.GetAccentColorRgb());

            List<DockItem> items = ResolveDisplayedItems();
            _cells.Clear();
            foreach (DockItem item in items)
                _cells.Add(new Cell { Item = item });

            _layout = new DockLayoutEngine(Math.Max(1, _cells.Count), s, 1f);
            float margin = DesignEngine.Margin(_design) + 40;
            Width = Math.Max(280, (_layout.Extent.Width + margin) * 2);
            Height = Math.Max(280, (_layout.Extent.Height + margin) * 2);
            UpdatePositions(0.016f);
            InvalidateVisual();
        }

        private List<DockItem> ResolveDisplayedItems()
        {
            DockItem current = CurrentGroup;
            if (current.Kind == ItemKind.LiveFolder && System.IO.Directory.Exists(current.ExpandedTarget))
            {
                var list = new List<DockItem>();
                try
                {
                    foreach (string dir in System.IO.Directory.EnumerateDirectories(current.ExpandedTarget).Take(24))
                        list.Add(new DockItem { Kind = ItemKind.LiveFolder, Name = System.IO.Path.GetFileName(dir), Target = dir });
                    foreach (string file in System.IO.Directory.EnumerateFiles(current.ExpandedTarget).Take(36))
                        list.Add(new DockItem { Kind = ItemKind.Shortcut, Name = System.IO.Path.GetFileNameWithoutExtension(file), Target = file });
                }
                catch { }
                return list;
            }
            return current.Children ?? new List<DockItem>();
        }

        public void RotateBy(int steps)
        {
            if (_layout == null) return;
            _targetRotation += steps * _layout.Step;
            if (!_app.Config.Settings.Animations || !_app.Config.Settings.AnimateTurn)
                _rotation = _targetRotation;
            InvalidateVisual();
        }

        public void MoveSelection(int delta)
        {
            if (_cells.Count == 0) return;
            _keyboardIndex = (_keyboardIndex + delta + _cells.Count) % _cells.Count;
            _hot = _cells[_keyboardIndex];
            _hubHot = false;
            InvalidateVisual();
        }

        public void ActivateSelected(bool middleClick = false)
        {
            if (_hot != null)
            {
                _hot.ClickedMs = _clock.ElapsedMilliseconds;
                ItemActivated?.Invoke(_hot.Item, middleClick);
            }
            else if (_hubHot)
            {
                HubClicked?.Invoke();
            }
        }

        private void StepAnimation()
        {
            long now = _clock.ElapsedMilliseconds;
            float dt = _lastMs == 0 ? 0.016f : Math.Clamp((now - _lastMs) / 1000f, 0.004f, 0.05f);
            _lastMs = now;

            bool dirty = false;
            if (Math.Abs(_targetRotation - _rotation) > 0.0005)
            {
                _rotation += (_targetRotation - _rotation) * Math.Min(1.0, dt * 14.0);
                dirty = true;
            }

            if (_open < 1f)
            {
                _open = Math.Min(1f, _open + dt * 5f);
                dirty = true;
            }

            if (UpdatePositions(dt)) dirty = true;
            if (dirty) InvalidateVisual();
        }

        private bool UpdatePositions(float dt)
        {
            if (_layout == null || _cells.Count == 0) return false;
            Settings s = _app.Config.Settings;
            PointF[] homes = _layout.Positions(_rotation, _open);
            bool moving = false;

            for (int i = 0; i < _cells.Count && i < homes.Length; i++)
            {
                Cell c = _cells[i];
                c.Home = homes[i];
                float targetZoom = (c == _hot && s.AnimateHover) ? (s.HoverShrinks ? 0.15f : 1f) : 0f;
                if (c.Zoom.Move(targetZoom, 18.0, 0.72, dt)) moving = true;

                float dx = 0, dy = 0;
                if (_hot != null && _hot != c && s.AnimateRoom)
                {
                    float vx = c.Home.X - _hot.Home.X;
                    float vy = c.Home.Y - _hot.Home.Y;
                    float dist = MathF.Sqrt(vx * vx + vy * vy);
                    float range = _layout.Icon * 2.1f;
                    if (dist > 1f && dist < range)
                    {
                        float push = (1f - dist / range) * _layout.Icon * 0.18f * Math.Max(0, _hot.Zoom.Value);
                        dx = vx / dist * push;
                        dy = vy / dist * push;
                    }
                }
                c.Pos = new PointF(c.Home.X + dx, c.Home.Y + dy);
            }
            return moving;
        }

        // -------------------- Input --------------------

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            Avalonia.Point pt = e.GetPosition(this);
            if (_draggingWindow)
            {
                DragMoveRequested?.Invoke(pt - _dragStart);
                return;
            }
            HitTest(pt);
        }

        protected override void OnPointerExited(PointerEventArgs e)
        {
            base.OnPointerExited(e);
            _hot = null;
            _hubHot = false;
            InvalidateVisual();
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            Avalonia.Point pt = e.GetPosition(this);
            HitTest(pt);
            PointerPointProperties props = e.GetCurrentPoint(this).Properties;

            if (props.IsRightButtonPressed)
            {
                if (_hot != null) ItemContextMenuRequested?.Invoke(_hot.Item, pt);
                else HubContextMenuRequested?.Invoke(pt);
                return;
            }

            if (props.IsMiddleButtonPressed)
            {
                if (_hot != null) { _hot.ClickedMs = _clock.ElapsedMilliseconds; ItemActivated?.Invoke(_hot.Item, true); }
                return;
            }

            if (props.IsLeftButtonPressed)
            {
                if (_hot != null)
                {
                    _hot.ClickedMs = _clock.ElapsedMilliseconds;
                    ItemActivated?.Invoke(_hot.Item, false);
                }
                else if (_hubHot)
                {
                    if (NavigationPath.Count > 0) NavigateUp();
                    else HubClicked?.Invoke();
                }
                else
                {
                    _draggingWindow = true;
                    _dragStart = pt;
                }
            }
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            _draggingWindow = false;
        }

        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            base.OnPointerWheelChanged(e);
            int delta = e.Delta.Y > 0 ? -1 : 1;

            if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
            {
                _app.Config.Settings.BackOpacity = Math.Clamp(_app.Config.Settings.BackOpacity - delta * 5, 0, 100);
                _app.SaveConfig();
                InvalidateVisual();
                return;
            }

            if (_hubHot && _app.Config.Settings.WheelSwitches)
            {
                HubWheelDockSwitch?.Invoke(delta);
                return;
            }

            RotateBy(delta);
        }

        private void HitTest(Avalonia.Point pt)
        {
            float cx = (float)(Bounds.Width / 2);
            float cy = (float)(Bounds.Height / 2);
            float rx = (float)pt.X - cx;
            float ry = (float)pt.Y - cy;

            Cell best = null;
            float hitR = (_layout?.Icon ?? 56) * 0.62f;
            float bestDist = hitR * hitR;

            foreach (Cell c in _cells)
            {
                float dx = rx - c.Home.X;
                float dy = ry - c.Home.Y;
                float d2 = dx * dx + dy * dy;
                if (d2 < bestDist) { bestDist = d2; best = c; }
            }

            bool hub = best == null && _layout != null && (rx * rx + ry * ry) <= _layout.HubRadius * _layout.HubRadius;
            if (best != _hot || hub != _hubHot)
            {
                _hot = best;
                _hubHot = hub;
                InvalidateVisual();
            }
        }

        // -------------------- SkiaSharp Rendering --------------------

        public override void Render(DrawingContext context)
        {
            if (_layout == null || _palette == null) return;
            context.Custom(new DockDrawOp(new Rect(0, 0, Bounds.Width, Bounds.Height), this));
        }

        private SKBitmap GetIconBitmap(DockItem item, int size)
        {
            string key = !string.IsNullOrEmpty(item.IconPath) ? item.IconPath : item.ExpandedTarget;
            if (string.IsNullOrWhiteSpace(key)) return null;
            return _bitmaps.GetOrAdd(key, k =>
            {
                byte[] png = _app.Platform.LoadIconPng(k, size);
                return png != null && png.Length > 0 ? SKBitmap.Decode(png) : null;
            });
        }

        private void DrawSkia(SKCanvas canvas, float w, float h)
        {
            Settings s = _app.Config.Settings;
            DockPalette p = _palette;
            float cx = w / 2f, cy = h / 2f;
            byte alpha = (byte)Math.Clamp(s.BackOpacity * 255 / 100, 0, 255);
            float rx = _layout.Extent.Width * _open;
            float ry = _layout.Extent.Height * _open;

            // 1. Outer Glow / Drop Shadow
            if (_design == DockDesign.Glow)
            {
                using var glowPaint = new SKPaint
                {
                    Color = p.Accent.WithAlpha(110),
                    MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Outer, 16),
                    IsAntialias = true
                };
                canvas.DrawOval(cx, cy, rx, ry, glowPaint);
            }
            else if (_design != DockDesign.Flat)
            {
                using var shadowPaint = new SKPaint
                {
                    Color = new SKColor(0, 0, 0, 90),
                    MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 12),
                    IsAntialias = true
                };
                canvas.DrawOval(cx, cy + 4, rx, ry, shadowPaint);
            }

            // 2. Main Dock Surface
            using (var bgPaint = new SKPaint { IsAntialias = true })
            {
                bgPaint.Shader = SKShader.CreateLinearGradient(
                    new SKPoint(cx, cy - ry),
                    new SKPoint(cx, cy + ry),
                    new[] { p.Surface.WithAlpha(alpha), p.Surface2.WithAlpha(alpha) },
                    SKShaderTileMode.Clamp);
                canvas.DrawOval(cx, cy, rx, ry, bgPaint);
            }

            // 3. Glass Sheen for Glass/Aero/Aqua/Liquid
            if (p.IsGlass || _design == DockDesign.Aqua)
            {
                canvas.Save();
                using var clipPath = new SKPath();
                clipPath.AddOval(new SKRect(cx - rx, cy - ry, cx + rx, cy + ry));
                canvas.ClipPath(clipPath);
                using var sheen = new SKPaint { IsAntialias = true };
                sheen.Shader = SKShader.CreateLinearGradient(
                    new SKPoint(cx, cy - ry),
                    new SKPoint(cx, cy),
                    new[] { new SKColor(255, 255, 255, 75), new SKColor(255, 255, 255, 0) },
                    SKShaderTileMode.Clamp);
                canvas.DrawOval(cx, cy - ry * 0.45f, rx * 0.92f, ry * 0.65f, sheen);
                canvas.Restore();
            }

            // 4. Border Ring
            using (var borderPaint = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                StrokeWidth = p.IsRetro ? 2.5f : 1.5f,
                Color = p.Border,
                IsAntialias = true
            })
            {
                canvas.DrawOval(cx, cy, rx, ry, borderPaint);
            }

            // 5. Center Hub
            DrawHub(canvas, cx, cy, _layout.HubRadius * _open, p, s);

            // 6. Icons & Badges
            float zoomAmt = DesignEngine.Zoom(_design);
            foreach (Cell c in _cells)
            {
                float ix = cx + c.Pos.X;
                float iy = cy + c.Pos.Y;
                float scale = 1f + c.Zoom.Value * zoomAmt;
                float sz = _layout.Icon * scale;
                DrawCell(canvas, c, ix, iy, sz, p, s);
            }

            // 7. Hover Label Pill
            if (_hot != null && s.Labels == LabelMode.Hover)
                DrawLabel(canvas, _hot.Item.Name, cx + _hot.Pos.X, cy + _hot.Pos.Y + _layout.Icon * 0.68f, p);
        }

        private void DrawHub(SKCanvas canvas, float cx, float cy, float r, DockPalette p, Settings s)
        {
            using var hubPaint = new SKPaint
            {
                Color = p.Hub.WithAlpha((byte)Math.Max(180, s.BackOpacity * 255 / 100)),
                IsAntialias = true
            };
            canvas.DrawCircle(cx, cy, r, hubPaint);

            using var hubBorder = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                StrokeWidth = _hubHot ? 2.5f : 1.5f,
                Color = _hubHot ? p.Accent : p.HubBorder,
                IsAntialias = true
            };
            canvas.DrawCircle(cx, cy, r, hubBorder);

            var lines = new List<string>();
            if (NavigationPath.Count > 0)
            {
                lines.Add("← " + CurrentGroup.Name);
            }
            else
            {
                if (s.HubClock) lines.Add(DateTime.Now.ToString("HH:mm"));
                if (s.HubDate) lines.Add(DateTime.Now.ToString("ddd dd.MM"));
                if (s.HubWeather && WeatherService.Current != null)
                    lines.Add($"{Math.Round(WeatherService.Current.Temperature)}°C");
                if (s.HubEvent)
                {
                    CalendarEvent next = CalendarService.NextUpcoming();
                    if (next != null) lines.Add(next.Start.ToString("HH:mm") + " " + Truncate(next.Title, 10));
                }
                if (s.HubMedia && _media.HasSession && _media.IsPlaying)
                    lines.Add("♪ " + Truncate(_media.Title, 11));
                if (s.HubBattery && _status.HasBattery)
                    lines.Add((_status.IsCharging ? "⚡" : "🔋") + _status.BatteryPercent + "%");
                if (s.HubVolume)
                    lines.Add((_status.IsMuted ? "🔇" : "🔊") + _status.VolumePercent + "%");
                if (lines.Count == 0)
                    lines.Add(Truncate(_app.Config.NameOf(ActiveDockId), 12));
            }

            using var textPaint = new SKPaint
            {
                Color = p.Text,
                TextSize = lines.Count == 1 ? 14f : 11.5f,
                TextAlign = SKTextAlign.Center,
                IsAntialias = true,
                FakeBoldText = true
            };
            float lineH = textPaint.TextSize + 3f;
            float startY = cy - (lines.Count - 1) * lineH / 2f + textPaint.TextSize * 0.35f;
            for (int i = 0; i < Math.Min(lines.Count, 3); i++)
                canvas.DrawText(lines[i], cx, startY + i * lineH, textPaint);
        }

        private void DrawCell(SKCanvas canvas, Cell c, float x, float y, float size, DockPalette p, Settings s)
        {
            float half = size / 2f;

            // Hover plate (non-magnify designs)
            if (c == _hot && !p.Magnifies)
            {
                using var platePaint = new SKPaint { Color = p.Accent.WithAlpha(55), IsAntialias = true };
                canvas.DrawRoundRect(new SKRoundRect(new SKRect(x - half - 5, y - half - 5, x + half + 5, y + half + 5), 12, 12), platePaint);
            }

            // Icon bitmap or styled badge
            SKBitmap bmp = GetIconBitmap(c.Item, 64);
            if (bmp != null)
            {
                canvas.DrawBitmap(bmp, new SKRect(x - half, y - half, x + half, y + half));
            }
            else
            {
                SKColor badgeCol = c.Item.Kind switch
                {
                    ItemKind.Group => new SKColor(235, 168, 42),
                    ItemKind.LiveFolder => new SKColor(68, 152, 232),
                    ItemKind.Sequence => new SKColor(156, 98, 224),
                    ItemKind.System => new SKColor(82, 178, 132),
                    _ => p.Accent
                };
                using var fill = new SKPaint { Color = badgeCol, IsAntialias = true };
                canvas.DrawRoundRect(new SKRoundRect(new SKRect(x - half, y - half, x + half, y + half), 12, 12), fill);

                string glyph = c.Item.Kind switch
                {
                    ItemKind.Group => "◉",
                    ItemKind.LiveFolder => "📁",
                    ItemKind.Sequence => "▶",
                    ItemKind.System => "⚙",
                    _ => (c.Item.Name?.Length > 0 ? c.Item.Name[..1].ToUpperInvariant() : "?")
                };
                using var txt = new SKPaint { Color = SKColors.White, TextSize = size * 0.44f, TextAlign = SKTextAlign.Center, IsAntialias = true, FakeBoldText = true };
                canvas.DrawText(glyph, x, y + txt.TextSize * 0.35f, txt);
            }

            // Running indicator dot + window count / unread badge
            if (s.ShowRunning && c.Item.Kind == ItemKind.Shortcut)
            {
                var matching = _windows.Where(w =>
                    !string.IsNullOrEmpty(w.ProcessName) &&
                    (c.Item.Name.Contains(w.ProcessName, StringComparison.OrdinalIgnoreCase) ||
                     (c.Item.Target ?? "").Contains(w.ProcessName, StringComparison.OrdinalIgnoreCase))).ToList();
                if (matching.Count > 0)
                {
                    using var dot = new SKPaint { Color = p.Accent, IsAntialias = true };
                    canvas.DrawCircle(x, y + half + 5, 3.5f, dot);
                    int unread = matching.Sum(m => m.UnreadCount);
                    if (s.BadgeUnread && unread > 0)
                        DrawBadge(canvas, unread.ToString(), x + half - 2, y - half + 2, new SKColor(232, 62, 62));
                    else if (s.BadgeWindows && matching.Count > 1)
                        DrawBadge(canvas, matching.Count.ToString(), x + half - 2, y - half + 2, p.Accent);
                }
            }

            // Tasks due today badge
            if (c.Item.Kind == ItemKind.System && c.Item.Target == "Helper.Tasks")
            {
                int due = TaskService.DueTodayCount();
                if (due > 0) DrawBadge(canvas, due.ToString(), x + half - 2, y - half + 2, new SKColor(232, 92, 52));
            }

            // Server check dot
            if (!string.IsNullOrWhiteSpace(c.Item.Check))
            {
                bool? up = ServerCheckService.GetStatus(c.Item.Check);
                if (up.HasValue)
                {
                    using var sp = new SKPaint { Color = up.Value ? new SKColor(52, 200, 92) : new SKColor(232, 62, 62), IsAntialias = true };
                    canvas.DrawCircle(x - half + 4, y - half + 4, 4.5f, sp);
                }
            }

            // Always-on labels
            if (s.Labels == LabelMode.Always)
                DrawLabel(canvas, Truncate(c.Item.Name, 14), x, y + half + 15, p);
        }

        private static void DrawBadge(SKCanvas canvas, string text, float x, float y, SKColor bg)
        {
            using var bp = new SKPaint { Color = bg, IsAntialias = true };
            canvas.DrawCircle(x, y, 9f, bp);
            using var tp = new SKPaint { Color = SKColors.White, TextSize = 10f, TextAlign = SKTextAlign.Center, IsAntialias = true, FakeBoldText = true };
            canvas.DrawText(text, x, y + 3.5f, tp);
        }

        private static void DrawLabel(SKCanvas canvas, string text, float x, float y, DockPalette p)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            using var tp = new SKPaint { Color = SKColors.White, TextSize = 11.5f, TextAlign = SKTextAlign.Center, IsAntialias = true };
            float tw = tp.MeasureText(text) + 14;
            using var bg = new SKPaint { Color = new SKColor(16, 20, 28, 215), IsAntialias = true };
            canvas.DrawRoundRect(new SKRoundRect(new SKRect(x - tw / 2, y - 12, x + tw / 2, y + 6), 6, 6), bg);
            canvas.DrawText(text, x, y + 1, tp);
        }

        private static string Truncate(string s, int max) =>
            string.IsNullOrEmpty(s) ? "" : s.Length <= max ? s : s[..(max - 1)] + "…";

        private sealed class DockDrawOp : ICustomDrawOperation
        {
            private readonly DockCanvasControl _owner;
            public Rect Bounds { get; }

            public DockDrawOp(Rect bounds, DockCanvasControl owner) { Bounds = bounds; _owner = owner; }
            public void Dispose() { }
            public bool HitTest(Avalonia.Point p) => Bounds.Contains(p);
            public bool Equals(ICustomDrawOperation other) => false;

            public void Render(ImmediateDrawingContext context)
            {
                ISkiaSharpApiLeaseFeature leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
                if (leaseFeature == null) return;
                using var lease = leaseFeature.Lease();
                _owner.DrawSkia(lease.SkCanvas, (float)Bounds.Width, (float)Bounds.Height);
            }
        }
    }
}
