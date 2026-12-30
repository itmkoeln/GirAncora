using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Windows.Forms;
using static GirAncora.Gadgets;
using Timer = System.Windows.Forms.Timer;

namespace GirAncora
{
    /// <summary>Kleine Spiele für zwischendurch, Würfel und Glücksrad. Bestwerte bleiben auf diesem PC.</summary>
    internal static class PlayTools
    {
        public const string Snake = "Snake", Mines = "Mines", Pairs = "Pairs", Cards = "Solitaire", Dice = "Dice", Wheel = "LuckyWheel";
        private static Gadget New(string action, Func<string> name, int rgb, Action open, Action<GlyphInk, Pen, SolidBrush> draw) { return new Gadget { Action = action, Feature = Features.Play, Name = name, Rgb = rgb, Group = 6, Open = open, Draw = draw }; }
        internal static readonly Gadget[] Gadgets =
        {
            New(Snake, () => L.T("Snake"), 0x3E8E41, () => MiniForm.Open<SnakeForm>(), (g, pen, brush) => { g.DrawEllipse(pen, -28, -28, 56, 56); g.DrawLines(pen, new[] { P(-16, 10), P(-16, -8), P(0, -8), P(0, 8), P(12, 8) }); g.FillEllipse(brush, 10, -14, 8, 8); }),
            New(Mines, () => L.T("Mines"), 0x4C5A6B, () => MiniForm.Open<MinesForm>(), (g, pen, brush) => { g.FillEllipse(brush, -14, -14, 28, 28); for (int i = 0; i < 4; i++) { double a = i * Math.PI / 4; float x = (float)Math.Cos(a) * 25, y = (float)Math.Sin(a) * 25; g.DrawLine(pen, -x, -y, x, y); } }),
            New(Pairs, () => L.T("Pairs"), 0x8A4FA3, () => MiniForm.Open<PairsForm>(), (g, pen, brush) => { g.DrawRectangle(pen, -27, -22, 24, 34); g.DrawRectangle(pen, 3, -12, 24, 34); g.FillEllipse(brush, -20, -10, 10, 10); g.FillEllipse(brush, 10, 0, 10, 10); }),
            New(Cards, () => L.T("Solitaire"), 0x1F6E4A, () => MiniForm.Open<SolitaireForm>(), (g, pen, brush) => { g.DrawRectangle(pen, -22, -28, 36, 48); g.DrawLines(pen, new[] { P(14, -18), P(24, -16), P(18, 28), P(-10, 24) }); g.FillPolygon(brush, new[] { P(-4, -16), P(5, -4), P(-4, 8), P(-13, -4) }); }),
            New(Dice, () => L.T("Dice"), 0xB5533C, () => MiniForm.Open<DiceForm>(), (g, pen, brush) => { g.DrawRectangle(pen, -24, -24, 48, 48); foreach ((int x, int y) in new[] { (-12, -12), (12, -12), (0, 0), (-12, 12), (12, 12) }) g.FillEllipse(brush, x - 4, y - 4, 8, 8); }),
            New(Wheel, () => L.T("LuckyWheel"), 0xC08A1E, () => MiniForm.Open<WheelForm>(), (g, pen, brush) => { g.DrawEllipse(pen, -26, -22, 48, 48); for (int i = 0; i < 3; i++) { double a = i * Math.PI / 3; float x = (float)Math.Cos(a) * 24, y = (float)Math.Sin(a) * 24; g.DrawLine(pen, -2 - x, 2 - y, -2 + x, 2 + y); } g.FillPolygon(brush, new[] { P(-9, -30), P(5, -30), P(-2, -17) }); })
        };

        internal static int Best(string key) { return int.TryParse(ToolBox.Read("Best" + key), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : 0; }
        /// <summary>Merkt sich einen neuen Bestwert; low: kleiner ist besser.</summary>
        internal static bool Record(string key, int value, bool low = false)
        {
            int best = Best(key); if (value <= 0 || best > 0 && (low ? value >= best : value <= best)) return false;
            ToolBox.Write("Best" + key, value.ToString(CultureInfo.InvariantCulture)); return true;
        }
        internal static void Shuffle<X>(IList<X> list) { for (int i = list.Count - 1; i > 0; i--) { int j = RandomNumberGenerator.GetInt32(i + 1); (list[i], list[j]) = (list[j], list[i]); } }
        internal static string Clock(int seconds) { return seconds / 60 + ":" + (seconds % 60).ToString("00"); }
        internal static GraphicsPath Round(RectangleF r, float d) { var p = new GraphicsPath(); p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
    }

    // ---------------------------------------------------------------------- Schlange im Kreis

    /// <summary>Spielregeln ohne Oberfläche, damit sie sich prüfen lassen.</summary>
    internal sealed class SnakeGame
    {
        public const int Size = 25;
        public readonly List<Point> Body = new List<Point>(); // vorn der Kopf
        public Point Food { get; private set; }
        public bool Over { get; private set; }
        public int Score => Body.Count - 3;
        private readonly Queue<Point> _turns = new Queue<Point>(); private Point _way = new Point(1, 0);

        public SnakeGame() { int m = Size / 2; for (int i = 0; i < 3; i++) Body.Add(new Point(m - i, m)); Feed(); }
        public static bool Inside(Point p) { int m = Size / 2, x = p.X - m, y = p.Y - m; return x * x + y * y <= (m + .3) * (m + .3); }
        /// <summary>Schnelle Folgen zählen einzeln; umkehren geht nicht.</summary>
        public void Turn(int x, int y) { Point last = _turns.Count > 0 ? _turns.Last() : _way; if (_turns.Count < 3 && (x != -last.X || y != -last.Y) && (x != last.X || y != last.Y)) _turns.Enqueue(new Point(x, y)); }
        public void Step()
        {
            if (Over) return;
            if (_turns.Count > 0) _way = _turns.Dequeue();
            var head = new Point(Body[0].X + _way.X, Body[0].Y + _way.Y); bool eats = head == Food;
            if (!Inside(head) || Body.Take(eats ? Body.Count : Body.Count - 1).Contains(head)) { Over = true; return; } // das Ende rückt im selben Schritt weg
            Body.Insert(0, head); if (eats) Feed(); else Body.RemoveAt(Body.Count - 1);
        }
        private void Feed()
        {
            var free = new List<Point>(); for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++) { var p = new Point(x, y); if (Inside(p) && !Body.Contains(p)) free.Add(p); }
            if (free.Count == 0) { Over = true; return; }
            Food = free[RandomNumberGenerator.GetInt32(free.Count)];
        }
    }

    internal sealed class SnakeForm : MiniForm
    {
        private readonly Canvas _view; private readonly Label _state = Hint(" ", 420); private readonly Timer _tick = new Timer { Interval = 150 };
        private SnakeGame _game = new SnakeGame(); private bool _running; private Point _press;

        public SnakeForm() : base(L.T("Snake"))
        {
            _view = new Canvas(420, 420, L.T("Snake"), Draw); T.Controls.Add(_view); T.Controls.Add(_state); T.Controls.Add(Hint(L.T("SnakeHint"), 420));
            Finish();
            _view.MouseDown += (s, e) => { _press = e.Location; if (!_running) Go(); };
            _view.MouseUp += (s, e) => { int x = e.X - _press.X, y = e.Y - _press.Y; if (Math.Abs(x) + Math.Abs(y) > 24) { if (Math.Abs(x) > Math.Abs(y)) _game.Turn(Math.Sign(x), 0); else _game.Turn(0, Math.Sign(y)); } };
            _tick.Tick += (s, e) => Step(); Deactivate += (s, e) => Pause(); FormClosed += (s, e) => _tick.Dispose(); Tell();
        }
        private void Go() { if (_game.Over) _game = new SnakeGame(); _running = true; _tick.Start(); Tell(); _view.Invalidate(); }
        private void Pause() { if (!_running) return; _running = false; _tick.Stop(); Tell(); _view.Invalidate(); }
        private void Step()
        {
            _game.Step(); _tick.Interval = Math.Max(70, 150 - _game.Score * 3);
            if (_game.Over) { Pause(); if (PlayTools.Record(PlayTools.Snake, _game.Score)) _state.Text = L.T("PlayRecord", _game.Score); else Tell(); } else Tell();
            _view.Invalidate();
        }
        private void Tell() { _state.Text = L.T("PlayPoints", _game.Score, PlayTools.Best(PlayTools.Snake)); }

        protected override bool ProcessCmdKey(ref Message m, Keys key)
        {
            Point way = key switch { Keys.Left or Keys.A => new Point(-1, 0), Keys.Right or Keys.D => new Point(1, 0), Keys.Up or Keys.W => new Point(0, -1), Keys.Down or Keys.S => new Point(0, 1), _ => Point.Empty };
            if (way != Point.Empty) { if (!_running) Go(); _game.Turn(way.X, way.Y); return true; }
            if (key == Keys.Space || key == Keys.P) { if (_running) Pause(); else Go(); return true; }
            return base.ProcessCmdKey(ref m, key);
        }

        private void Draw(Graphics g, Size size)
        {
            float cell = size.Width / (float)(SnakeGame.Size + 1), off = cell / 2; Color ink = ForeColor;
            using (var ground = new SolidBrush(Color.FromArgb(18, ink))) using (var rim = new Pen(Color.FromArgb(120, ink), 2)) { g.FillEllipse(ground, 1, 1, size.Width - 3, size.Height - 3); g.DrawEllipse(rim, 1, 1, size.Width - 3, size.Height - 3); }
            RectangleF At(Point p, float grow) { return new RectangleF(off + p.X * cell - grow, off + p.Y * cell - grow, cell + 2 * grow, cell + 2 * grow); }
            using (var food = new SolidBrush(Color.FromArgb(230, 80, 60))) g.FillEllipse(food, At(_game.Food, -2));
            for (int i = _game.Body.Count - 1; i >= 0; i--)
            {
                RectangleF r = At(_game.Body[i], i == 0 ? .5f : -1);
                using (var skin = new SolidBrush(_game.Over ? Color.Gray : i == 0 ? Color.FromArgb(120, 210, 110) : Color.FromArgb(70, 165 - i % 2 * 18, 85))) using (GraphicsPath p = PlayTools.Round(r, cell * .7f)) g.FillPath(skin, p);
            }
            if (_running) return;
            using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) using (var veil = new SolidBrush(Color.FromArgb(150, BackColor))) using (var b = new SolidBrush(ink)) using (var big = new Font(Font.FontFamily, 13, FontStyle.Bold))
            { g.FillEllipse(veil, 2, 2, size.Width - 5, size.Height - 5); g.DrawString(_game.Over ? L.T("PlayOver") : L.T("PlayStart"), big, b, new RectangleF(40, 0, size.Width - 80, size.Height * .8f), f); }
        }
    }

    // ---------------------------------------------------------------------- Minenfeld

    internal sealed class MineField
    {
        public readonly int Wide, High, Mines; public readonly bool[] Mine, Open, Flag; public bool Over, Won, Laid;
        public MineField(int wide, int high, int mines) { Wide = wide; High = high; Mines = mines; Mine = new bool[wide * high]; Open = new bool[wide * high]; Flag = new bool[wide * high]; }
        public IEnumerable<int> Around(int i) { int x = i % Wide, y = i / Wide; for (int b = Math.Max(0, y - 1); b <= Math.Min(High - 1, y + 1); b++) for (int a = Math.Max(0, x - 1); a <= Math.Min(Wide - 1, x + 1); a++) if (a != x || b != y) yield return b * Wide + a; }
        public int Count(int i) { return Around(i).Count(n => Mine[n]); }
        public int Left => Mines - Flag.Count(f => f);

        /// <summary>Das erste Feld und seine Nachbarn sind immer frei.</summary>
        private void Lay(int first)
        {
            var safe = new HashSet<int>(Around(first)) { first }; List<int> all = Enumerable.Range(0, Mine.Length).Where(i => !safe.Contains(i)).ToList(); PlayTools.Shuffle(all);
            foreach (int i in all.Take(Mines)) Mine[i] = true; Laid = true;
        }
        public void Dig(int i)
        {
            if (Over || Flag[i]) return;
            if (!Laid) Lay(i);
            if (Open[i]) { if (Count(i) > 0 && Around(i).Count(n => Flag[n]) == Count(i)) foreach (int n in Around(i).Where(n => !Open[n] && !Flag[n]).ToList()) Reveal(n); }
            else Reveal(i);
            if (!Over && Enumerable.Range(0, Mine.Length).All(n => Mine[n] || Open[n])) { Over = Won = true; for (int n = 0; n < Mine.Length; n++) Flag[n] = Mine[n]; }
        }
        private void Reveal(int start)
        {
            if (Mine[start]) { Open[start] = true; Over = true; return; }
            var todo = new Stack<int>(); todo.Push(start);
            while (todo.Count > 0) { int i = todo.Pop(); if (Open[i] || Flag[i]) continue; Open[i] = true; if (Count(i) == 0) foreach (int n in Around(i)) if (!Open[n]) todo.Push(n); }
        }
        public void Mark(int i) { if (!Over && !Open[i]) Flag[i] = !Flag[i]; }
    }

    internal sealed class MinesForm : MiniForm
    {
        private static readonly (int W, int H, int M)[] Levels = { (9, 9, 10), (16, 16, 40), (26, 16, 80) };
        private readonly ComboBox _level; private readonly Label _state = Hint(" ", 400); private readonly Timer _tick = new Timer { Interval = 500 }; private readonly Canvas _view;
        private MineField _field; private DateTime _since; private int _at; private bool _keys; private float _cell;

        public MinesForm() : base(L.T("Mines"))
        {
            _level = Combo(190, Math.Clamp(PlayTools.Best("MinesLevel") - 1, 0, 2), L.T("PlayEasy"), L.T("PlayMedium"), L.T("PlayHard")); _level.AccessibleName = L.T("Mines");
            _view = new Canvas(360, 360, L.T("Mines"), Draw);
            T.Controls.Add(Row(_level, Btn(L.T("PlayNew"), Begin))); T.Controls.Add(_state); T.Controls.Add(_view); T.Controls.Add(Hint(L.T("MinesHint"), 400));
            Finish(); _cell = _view.Width / 9f * .72f;
            _level.SelectedIndexChanged += (s, e) => { ToolBox.Write("BestMinesLevel", (_level.SelectedIndex + 1).ToString()); Begin(); };
            _view.MouseDown += (s, e) => { int x = (int)(e.X / _cell), y = (int)(e.Y / _cell); if (x < 0 || y < 0 || x >= _field.Wide || y >= _field.High) return; _keys = false; _at = y * _field.Wide + x; if (e.Button == MouseButtons.Left && ModifierKeys == Keys.None) Dig(); else Mark(); };
            _tick.Tick += (s, e) => Tell(); Shown += (s, e) => ActiveControl = null; FormClosed += (s, e) => _tick.Dispose(); Begin();
        }
        private int Seconds => _field.Laid ? (int)(DateTime.UtcNow - _since).TotalSeconds : 0;
        private void Begin() { var l = Levels[Math.Max(0, _level.SelectedIndex)]; _field = new MineField(l.W, l.H, l.M); _at = 0; _tick.Stop(); _view.Size = new Size((int)(l.W * _cell) + 1, (int)(l.H * _cell) + 1); Tell(); _view.Invalidate(); ActiveControl = null; }
        private void Dig()
        {
            bool first = !_field.Laid, was = _field.Over; _field.Dig(_at); if (first && _field.Laid) { _since = DateTime.UtcNow; _tick.Start(); }
            if (_field.Over && !was) { _tick.Stop(); int s = Math.Max(1, Seconds); _state.Text = !_field.Won ? L.T("PlayOver") : PlayTools.Record("Mines" + _level.SelectedIndex, s, true) ? L.T("PlayRecord", PlayTools.Clock(s)) : L.T("PlayWon") + "  " + PlayTools.Clock(s); } else if (!_field.Over) Tell();
            _view.Invalidate();
        }
        private void Mark() { _field.Mark(_at); if (!_field.Over) Tell(); _view.Invalidate(); }
        private void Tell() { int best = PlayTools.Best("Mines" + Math.Max(0, _level.SelectedIndex)); _state.Text = L.T("MinesLeft", _field.Left) + "   ·   " + PlayTools.Clock(Seconds) + (best > 0 ? "   ·   " + L.T("PlayBest", PlayTools.Clock(best)) : ""); }

        protected override bool ProcessCmdKey(ref Message m, Keys key)
        {
            if (ActiveControl == null || ActiveControl == _view)
            {
                int x = _at % _field.Wide, y = _at / _field.Wide;
                switch (key)
                {
                    case Keys.Left: x = Math.Max(0, x - 1); break; case Keys.Right: x = Math.Min(_field.Wide - 1, x + 1); break;
                    case Keys.Up: y = Math.Max(0, y - 1); break; case Keys.Down: y = Math.Min(_field.High - 1, y + 1); break;
                    case Keys.Space: case Keys.Enter: _keys = true; Dig(); return true;
                    case Keys.F: _keys = true; Mark(); return true;
                    default: return base.ProcessCmdKey(ref m, key);
                }
                _keys = true; _at = y * _field.Wide + x; _view.Invalidate(); return true;
            }
            return base.ProcessCmdKey(ref m, key);
        }

        private static readonly Color[] Numbers = { Color.Empty, Color.FromArgb(70, 140, 235), Color.FromArgb(60, 165, 90), Color.FromArgb(225, 75, 65), Color.FromArgb(150, 95, 215), Color.FromArgb(200, 120, 40), Color.FromArgb(45, 165, 170), Color.FromArgb(200, 80, 150), Color.Gray };
        private void Draw(Graphics g, Size size)
        {
            Color ink = ForeColor; float c = _cell;
            using (var closed = new SolidBrush(Color.FromArgb(60, ink))) using (var open = new SolidBrush(Color.FromArgb(14, ink))) using (var hit = new SolidBrush(Color.FromArgb(200, 60, 50))) using (var dark = new SolidBrush(ink)) using (var flag = new SolidBrush(Color.FromArgb(230, 90, 60))) using (var frame = new Pen(Color.FromArgb(90, 190, 255), 2))
            using (var font = new Font(Font.FontFamily, c * .56f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                for (int i = 0; i < _field.Mine.Length; i++)
                {
                    var r = new RectangleF(i % _field.Wide * c + 1, i / _field.Wide * c + 1, c - 2, c - 2); bool shows = _field.Open[i] || _field.Over && _field.Mine[i] && !_field.Flag[i];
                    g.FillRectangle(_field.Open[i] ? _field.Mine[i] ? hit : open : closed, r);
                    if (shows && _field.Mine[i]) g.FillEllipse(dark, r.X + c * .24f, r.Y + c * .24f, c * .44f, c * .44f);
                    else if (_field.Open[i] && _field.Count(i) is int n && n > 0) using (var b = new SolidBrush(Numbers[n])) g.DrawString(n.ToString(), font, b, r, f);
                    else if (_field.Flag[i])
                    {
                        g.FillPolygon(flag, new[] { new PointF(r.X + c * .34f, r.Y + c * .16f), new PointF(r.X + c * .74f, r.Y + c * .32f), new PointF(r.X + c * .34f, r.Y + c * .48f) }); g.FillRectangle(dark, r.X + c * .28f, r.Y + c * .16f, c * .07f, c * .62f);
                        if (_field.Over && !_field.Mine[i]) using (var no = new Pen(ink, 2)) g.DrawLine(no, r.X + 3, r.Y + 3, r.Right - 3, r.Bottom - 3);
                    }
                    if (_keys && i == _at) g.DrawRectangle(frame, r.X, r.Y, r.Width, r.Height);
                }
        }
    }

    // ---------------------------------------------------------------------- Paare finden

    internal sealed class PairsForm : MiniForm
    {
        private static readonly (int W, int H)[] Levels = { (4, 3), (4, 4), (6, 4), (6, 6) };
        private readonly ComboBox _size; private readonly Label _state = Hint(" ", 420); private readonly Canvas _view; private readonly Timer _back = new Timer { Interval = 900 };
        private readonly List<Bitmap> _pictures = new List<Bitmap>();
        private int[] _cards = Array.Empty<int>(); private bool[] _found = Array.Empty<bool>(); private int _one = -1, _two = -1, _tries, _at; private bool _keys;

        public PairsForm() : base(L.T("Pairs"))
        {
            _size = Combo(130, Math.Clamp(PlayTools.Best("PairsLevel") - 1, 0, 3) is int n && PlayTools.Best("PairsLevel") > 0 ? n : 1, Levels.Select(l => l.W + " × " + l.H).ToArray()); _size.AccessibleName = L.T("Pairs");
            _view = new Canvas(420, 420, L.T("Pairs"), Draw);
            T.Controls.Add(Row(_size, Btn(L.T("PlayNew"), Begin))); T.Controls.Add(_state); T.Controls.Add(_view); T.Controls.Add(Hint(L.T("PairsHint"), 420)); Finish();
            Pictures();
            _size.SelectedIndexChanged += (s, e) => { ToolBox.Write("BestPairsLevel", (_size.SelectedIndex + 1).ToString()); Begin(); };
            _view.MouseDown += (s, e) => { int i = Array.FindIndex(Enumerable.Range(0, _cards.Length).ToArray(), n => At(n).Contains(e.Location)); if (i >= 0) { _keys = false; _at = i; Turn(i); } };
            _back.Tick += (s, e) => Cover(); Shown += (s, e) => ActiveControl = null; FormClosed += (s, e) => { _back.Dispose(); foreach (Bitmap b in _pictures) b.Dispose(); }; Begin();
        }

        /// <summary>Zuerst die eigenen Symbole aus dem Dock, der Rest sind Zeichen von GirAncora.</summary>
        private void Pictures()
        {
            DockForm dock = SafeTools.Dock?.Invoke(); if (dock == null) return;
            IEnumerable<DockItem> Flat(DockItem i) { return i.Children.SelectMany(c => c.Kind == ItemKind.Group ? Flat(c) : new[] { c }); }
            var own = dock.Config.Roots.SelectMany(Flat).Where(i => (i.Kind == ItemKind.Shortcut || i.Kind == ItemKind.System) && !i.Locked).GroupBy(i => (i.Target ?? "") + "|" + i.IconPath, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList(); PlayTools.Shuffle(own);
            var used = new HashSet<string>(own.Where(i => i.Kind == ItemKind.System).Select(i => i.Target));
            var rest = Gadgets.All.Where(g => !used.Contains(g.Action)).Select(g => SystemActions.Item(g.Action)).ToList(); PlayTools.Shuffle(rest);
            foreach (DockItem i in own.Concat(rest).Take(18)) if (dock.IconOf(i, 96) is Bitmap b) _pictures.Add(b);
        }

        private (int W, int H) Now => Levels[Math.Max(0, _size.SelectedIndex)];
        private RectangleF At(int i) { float c = Math.Min(_view.Width / (float)Now.W, _view.Height / (float)Now.H), x0 = (_view.Width - c * Now.W) / 2, y0 = (_view.Height - c * Now.H) / 2; return new RectangleF(x0 + i % Now.W * c + 4, y0 + i / Now.W * c + 4, c - 8, c - 8); }
        private void Begin()
        {
            _back.Stop(); int pairs = Now.W * Now.H / 2; var faces = Enumerable.Range(0, _pictures.Count).ToList(); PlayTools.Shuffle(faces); var cards = faces.Take(pairs).SelectMany(f => new[] { f, f }).ToList(); PlayTools.Shuffle(cards);
            _cards = cards.ToArray(); _found = new bool[_cards.Length]; _one = _two = -1; _tries = _at = 0; Tell(); _view.Invalidate(); ActiveControl = null;
        }
        private void Turn(int i)
        {
            if (_two >= 0) Cover();
            if (_found[i] || i == _one) return;
            if (_one < 0) { _one = i; _view.Invalidate(); return; }
            _two = i; _tries++;
            if (_cards[_one] == _cards[_two]) { _found[_one] = _found[_two] = true; _one = _two = -1; } else _back.Start();
            Tell(); if (_found.All(f => f)) _state.Text = PlayTools.Record("Pairs" + _size.SelectedIndex, _tries, true) ? L.T("PlayRecord", _tries) : L.T("PlayWon") + "  " + L.T("PairsTries", _tries);
            _view.Invalidate();
        }
        private void Cover() { _back.Stop(); _one = _two = -1; _view.Invalidate(); }
        private void Tell() { int best = PlayTools.Best("Pairs" + Math.Max(0, _size.SelectedIndex)); _state.Text = L.T("PairsTries", _tries) + (best > 0 ? "   ·   " + L.T("PlayBest", best) : ""); }

        protected override bool ProcessCmdKey(ref Message m, Keys key)
        {
            if (_cards.Length > 0 && (ActiveControl == null || ActiveControl == _view))
            {
                int x = _at % Now.W, y = _at / Now.W;
                switch (key)
                {
                    case Keys.Left: x = Math.Max(0, x - 1); break; case Keys.Right: x = Math.Min(Now.W - 1, x + 1); break;
                    case Keys.Up: y = Math.Max(0, y - 1); break; case Keys.Down: y = Math.Min(Now.H - 1, y + 1); break;
                    case Keys.Space: case Keys.Enter: _keys = true; Turn(_at); return true;
                    default: return base.ProcessCmdKey(ref m, key);
                }
                _keys = true; _at = y * Now.W + x; _view.Invalidate(); return true;
            }
            return base.ProcessCmdKey(ref m, key);
        }

        private void Draw(Graphics g, Size size)
        {
            Color ink = ForeColor; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            using (var back = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(1, size.Width), Math.Max(1, size.Height)), Color.FromArgb(70, 95, 190), Color.FromArgb(125, 70, 170), 45f)) using (var front = new SolidBrush(Color.FromArgb(24, ink))) using (var frame = new Pen(Color.FromArgb(90, 190, 255), 2.5f)) using (var sign = new Pen(Color.FromArgb(120, 255, 255, 255), 2))
                for (int i = 0; i < _cards.Length; i++)
                {
                    RectangleF r = At(i); bool open = _found[i] || i == _one || i == _two;
                    using (GraphicsPath p = PlayTools.Round(r, r.Width * .18f))
                    {
                        g.FillPath(open ? front : back, p);
                        if (open) { float d = r.Width * (_found[i] ? .5f : .7f); g.DrawImage(_pictures[_cards[i]], r.X + (r.Width - d) / 2, r.Y + (r.Height - d) / 2, d, d); } else g.DrawEllipse(sign, r.X + r.Width * .32f, r.Y + r.Height * .32f, r.Width * .36f, r.Height * .36f);
                        if (_keys && i == _at) g.DrawPath(frame, p);
                    }
                }
        }
    }

    // ---------------------------------------------------------------------- Solitär

    /// <summary>Klondike mit einer Karte vom Stapel. Karten 0 bis 51: Farbe = Zahl / 13 (Kreuz, Karo, Herz, Pik), Wert = Zahl % 13.</summary>
    internal sealed class SolitaireGame
    {
        /// <summary>0 bis 6 Reihen, 7 bis 10 Ablagen, 11 Stapel, 12 offene Karten.</summary>
        public readonly List<int>[] Piles = Enumerable.Range(0, 13).Select(_ => new List<int>()).ToArray();
        public readonly int[] Hidden = new int[7]; // verdeckte Karten je Reihe
        public const int Stock = 11, Waste = 12;
        private readonly Stack<(List<int>[] Piles, int[] Hidden)> _past = new Stack<(List<int>[], int[])>();
        public int Moves { get; private set; }

        public SolitaireGame(IList<int> deck = null)
        {
            if (deck == null) { deck = Enumerable.Range(0, 52).ToList(); PlayTools.Shuffle(deck); }
            int at = 0; for (int i = 0; i < 7; i++) { for (int n = 0; n <= i; n++) Piles[i].Add(deck[at++]); Hidden[i] = i; }
            Piles[Stock].AddRange(deck.Skip(at));
        }
        public static bool Red(int card) { return card / 13 == 1 || card / 13 == 2; }
        public bool Won => Enumerable.Range(7, 4).All(p => Piles[p].Count == 13);
        public bool CanUndo => _past.Count > 0;

        private void Save() { _past.Push((Piles.Select(p => p.ToList()).ToArray(), (int[])Hidden.Clone())); Moves++; }
        public void Undo() { if (_past.Count == 0) return; var was = _past.Pop(); for (int i = 0; i < 13; i++) { Piles[i].Clear(); Piles[i].AddRange(was.Piles[i]); } Array.Copy(was.Hidden, Hidden, 7); Moves++; }

        public void Deal()
        {
            if (Piles[Stock].Count == 0 && Piles[Waste].Count == 0) return;
            Save();
            if (Piles[Stock].Count == 0) { Piles[Stock].AddRange(Enumerable.Reverse(Piles[Waste])); Piles[Waste].Clear(); return; }
            Piles[Waste].Add(Piles[Stock][^1]); Piles[Stock].RemoveAt(Piles[Stock].Count - 1);
        }
        /// <summary>Darf man ab dieser Karte ziehen?</summary>
        public bool Free(int pile, int index)
        {
            List<int> p = Piles[pile]; if (index < 0 || index >= p.Count || pile == Stock) return false;
            return pile < 7 ? index >= Hidden[pile] : index == p.Count - 1;
        }
        public bool Fits(int from, int index, int to)
        {
            if (from == to || to > 10 || !Free(from, index)) return false;
            int card = Piles[from][index], count = Piles[from].Count - index; List<int> p = Piles[to];
            if (to >= 7) return count == 1 && (p.Count == 0 ? card % 13 == 0 : p[^1] / 13 == card / 13 && p[^1] % 13 == card % 13 - 1);
            return p.Count == 0 ? card % 13 == 12 : Red(p[^1]) != Red(card) && p[^1] % 13 == card % 13 + 1;
        }
        public bool Move(int from, int index, int to)
        {
            if (!Fits(from, index, to)) return false;
            Save(); List<int> p = Piles[from]; Piles[to].AddRange(p.Skip(index)); p.RemoveRange(index, p.Count - index);
            if (from < 7 && Hidden[from] > 0 && Hidden[from] == p.Count) Hidden[from]--;
            return true;
        }
        /// <summary>Oberste Karte auf eine Ablage, wenn eine passt.</summary>
        public bool Home(int from) { int i = Piles[from].Count - 1; return Enumerable.Range(7, 4).Any(to => Move(from, i, to)); }
        /// <summary>Nichts Verdecktes mehr und Stapel leer: Der Rest geht von allein.</summary>
        public bool Clear => Hidden.All(h => h == 0) && Piles[Stock].Count == 0 && Piles[Waste].Count == 0 && !Won;
    }

    internal sealed class SolitaireForm : MiniForm
    {
        private readonly Canvas _view; private readonly Label _state = Hint(" ", 620); private readonly Button _undo; private readonly Timer _auto = new Timer { Interval = 110 };
        private SolitaireGame _game = new SolitaireGame(); private int _pile = -1, _index; private Point _press, _now; private bool _drag; private bool _counted;
        private const float Wide = 78, High = 108, Gap = 10;

        public SolitaireForm() : base(L.T("Solitaire"))
        {
            _view = new Canvas((int)(7 * Wide + 8 * Gap), 560, L.T("Solitaire"), Draw);
            _undo = Btn(L.T("PlayUndo"), () => { _game.Undo(); Tell(); ActiveControl = null; });
            T.Controls.Add(_view); T.Controls.Add(Row(Btn(L.T("PlayNew"), () => { _game = new SolitaireGame(); _counted = false; _auto.Stop(); Tell(); ActiveControl = null; }), _undo, _state)); T.Controls.Add(Hint(L.T("SolitaireHint"), 620)); _state.Margin = new Padding(10, 14, 3, 3);
            Finish();
            _view.MouseDown += (s, e) => { if (e.Button != MouseButtons.Left) return; (int p, int i) = Hit(e.Location); if (p == SolitaireGame.Stock) { _game.Deal(); Tell(); } else if (p >= 0 && _game.Free(p, i)) { _pile = p; _index = i; _press = _now = e.Location; _drag = false; } };
            _view.MouseMove += (s, e) => { if (_pile < 0) return; _now = e.Location; if (Math.Abs(_now.X - _press.X) + Math.Abs(_now.Y - _press.Y) > 6) _drag = true; if (_drag) _view.Invalidate(); };
            _view.MouseUp += (s, e) => Drop(e.Location);
            _view.MouseDoubleClick += (s, e) => { (int p, int i) = Hit(e.Location); _pile = -1; if (p >= 0 && p != SolitaireGame.Stock && i == _game.Piles[p].Count - 1) { _game.Home(p); Tell(); } };
            _view.MouseCaptureChanged += (s, e) => { if (_pile >= 0 && !_view.Capture) { _pile = -1; _view.Invalidate(); } };
            _auto.Tick += (s, e) => { if (!Enumerable.Range(0, 7).Any(p => _game.Piles[p].Count > 0 && _game.Home(p))) _auto.Stop(); Tell(); };
            Shown += (s, e) => ActiveControl = null; FormClosed += (s, e) => _auto.Dispose(); Tell();
        }
        private float K => _view.Width / (7 * Wide + 8 * Gap);

        /// <summary>Platz einer Karte; Reihen rücken zusammen, wenn sie lang werden.</summary>
        private RectangleF Place(int pile, int index)
        {
            float k = K; if (pile >= 7) { int col = pile == SolitaireGame.Stock ? 0 : pile == SolitaireGame.Waste ? 1 : pile - 4; return new RectangleF((Gap + col * (Wide + Gap)) * k, Gap * k, Wide * k, High * k); }
            int hidden = _game.Hidden[pile], open = Math.Max(0, _game.Piles[pile].Count - hidden - 1); float back = 9, face = 27, room = _view.Height / k - (High + 3 * Gap) - High - Gap;
            if (hidden * back + open * face > room) { float f = room / (hidden * back + open * face); back *= f; face *= f; }
            return new RectangleF((Gap + pile * (Wide + Gap)) * k, (High + 3 * Gap + Math.Min(index, hidden) * back + Math.Max(0, index - hidden) * face) * k, Wide * k, High * k);
        }
        private (int, int) Hit(Point at)
        {
            for (int p = 0; p < 13; p++)
            {
                int n = _game.Piles[p].Count; if (p >= 7) { if (Place(p, 0).Contains(at)) return (p, n - 1); continue; }
                for (int i = n - 1; i >= 0; i--) if (Place(p, i).Contains(at)) return (p, i);
                if (n == 0 && Place(p, 0).Contains(at)) return (p, -1);
            }
            return (-1, -1);
        }
        private void Drop(Point at)
        {
            if (_pile < 0) return; int from = _pile, index = _index; _pile = -1;
            if (_drag)
            {
                // Es zählt, womit sich die gezogene Karte am meisten deckt
                RectangleF card = Place(from, index); card.Offset(at.X - _press.X, at.Y - _press.Y);
                float Cover(int p) { RectangleF r = Place(p, Math.Max(0, _game.Piles[p].Count - 1)); r.Intersect(card); return r.IsEmpty ? 0 : r.Width * r.Height; }
                int to = Enumerable.Range(0, 11).Where(p => Cover(p) > 0 && _game.Fits(from, index, p)).OrderByDescending(Cover).DefaultIfEmpty(-1).First(); if (to >= 0) _game.Move(from, index, to);
            }
            _drag = false; Tell();
        }
        private void Tell()
        {
            _undo.Enabled = _game.CanUndo && !_game.Won; _state.Text = L.T("SolitaireMoves", _game.Moves);
            if (_game.Won) { _auto.Stop(); if (!_counted) { _counted = true; _state.Text = PlayTools.Record("Solitaire", _game.Moves, true) ? L.T("PlayRecord", _game.Moves) : L.T("PlayWon"); } else _state.Text = L.T("PlayWon"); }
            else if (_game.Clear && !_auto.Enabled) _auto.Start();
            _view.Invalidate();
        }
        protected override bool ProcessCmdKey(ref Message m, Keys key)
        {
            if (key == (Keys.Control | Keys.Z)) { if (!_auto.Enabled) { _game.Undo(); Tell(); } return true; }
            if (key == Keys.Space && !(ActiveControl is Button)) { _game.Deal(); Tell(); return true; }
            return base.ProcessCmdKey(ref m, key);
        }

        private void Draw(Graphics g, Size size)
        {
            using (var felt = new SolidBrush(Color.FromArgb(24, 92, 62))) g.FillRectangle(felt, 0, 0, size.Width, size.Height);
            float k = K;
            using (var spot = new Pen(Color.FromArgb(90, 255, 255, 255), 1.5f)) for (int p = 0; p < 13; p++) using (GraphicsPath path = PlayTools.Round(Place(p, 0), 12 * k)) g.DrawPath(spot, path);
            for (int p = 0; p < 13; p++)
            {
                List<int> cards = _game.Piles[p]; int n = cards.Count; if (_pile == p && _drag) n = _index;
                if (p >= 7) { if (n > 0) Card(g, Place(p, 0), cards[n - 1], p != SolitaireGame.Stock); continue; }
                for (int i = 0; i < n; i++) Card(g, Place(p, i), cards[i], i >= _game.Hidden[p]);
            }
            if (_game.Piles[SolitaireGame.Stock].Count == 0 && _game.Piles[SolitaireGame.Waste].Count > 0) { RectangleF r = Place(SolitaireGame.Stock, 0); using (var pen = new Pen(Color.FromArgb(150, 255, 255, 255), 4 * k)) g.DrawArc(pen, r.X + r.Width * .28f, r.Y + r.Height * .34f, r.Width * .44f, r.Width * .44f, -60, 300); }
            if (_pile >= 0 && _drag) { List<int> cards = _game.Piles[_pile]; for (int i = _index; i < cards.Count; i++) { RectangleF r = Place(_pile, i); r.Offset(_now.X - _press.X, _now.Y - _press.Y); Card(g, r, cards[i], true); } }
        }

        private static readonly string[] Values = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
        private static string ValueOf(int v) { bool german = L.Culture.TwoLetterISOLanguageName == "de" || L.Culture.Name.StartsWith("ksh", StringComparison.OrdinalIgnoreCase); return german && v == 10 ? "B" : german && v == 11 ? "D" : Values[v]; }
        private void Card(Graphics g, RectangleF r, int card, bool open)
        {
            float k = K;
            using (GraphicsPath path = PlayTools.Round(r, 12 * k)) using (var edge = new Pen(Color.FromArgb(120, 0, 0, 0)))
            {
                if (!open) { using (var b = new LinearGradientBrush(r, Color.FromArgb(58, 96, 190), Color.FromArgb(38, 60, 130), 60f)) g.FillPath(b, path); using (var line = new Pen(Color.FromArgb(120, 255, 255, 255), 1.5f)) using (GraphicsPath inner = PlayTools.Round(RectangleF.Inflate(r, -6 * k, -6 * k), 8 * k)) g.DrawPath(line, inner); g.DrawPath(edge, path); return; }
                g.FillPath(Brushes.WhiteSmoke, path); g.DrawPath(edge, path);
            }
            Color ink = SolitaireGame.Red(card) ? Color.FromArgb(205, 40, 45) : Color.FromArgb(25, 28, 34);
            using (var b = new SolidBrush(ink)) using (var font = new Font(Font.FontFamily, 17 * k, FontStyle.Bold, GraphicsUnit.Pixel)) { g.DrawString(ValueOf(card % 13), font, b, r.X + 4 * k, r.Y + 3 * k); Suit(g, b, card / 13, r.Right - 22 * k, r.Y + 6 * k, 16 * k); Suit(g, b, card / 13, r.X + r.Width / 2 - 17 * k, r.Y + r.Height * .42f, 34 * k); }
        }
        /// <summary>Kreuz, Karo, Herz, Pik als Fläche, unabhängig von Schriftarten.</summary>
        private static void Suit(Graphics g, Brush b, int suit, float x, float y, float s)
        {
            PointF Q(float a, float c) { return new PointF(x + a * s, y + c * s); }
            using (var p = new GraphicsPath(FillMode.Winding))
            {
                void Stem() { p.AddPolygon(new[] { Q(.5f, .5f), Q(.66f, 1), Q(.34f, 1) }); }
                if (suit == 0) { p.AddEllipse(x + .27f * s, y, .46f * s, .46f * s); p.StartFigure(); p.AddEllipse(x, y + .36f * s, .46f * s, .46f * s); p.StartFigure(); p.AddEllipse(x + .54f * s, y + .36f * s, .46f * s, .46f * s); p.StartFigure(); p.AddEllipse(x + .36f * s, y + .34f * s, .28f * s, .28f * s); Stem(); }
                else if (suit == 1) p.AddPolygon(new[] { Q(.5f, 0), Q(.9f, .5f), Q(.5f, 1), Q(.1f, .5f) });
                else if (suit == 2) { p.AddBezier(Q(.5f, 1), Q(-.25f, .45f), Q(.05f, -.2f), Q(.5f, .22f)); p.AddBezier(Q(.5f, .22f), Q(.95f, -.2f), Q(1.25f, .45f), Q(.5f, 1)); }
                else { p.AddBezier(Q(.5f, 0), Q(-.25f, .5f), Q(.05f, 1.05f), Q(.5f, .68f)); p.AddBezier(Q(.5f, .68f), Q(.95f, 1.05f), Q(1.25f, .5f), Q(.5f, 0)); p.CloseFigure(); Stem(); }
                g.FillPath(b, p);
            }
        }
    }

    // ---------------------------------------------------------------------- Würfel und Glücksrad

    internal sealed class DiceForm : MiniForm
    {
        private static readonly int[] Sides = { 4, 6, 8, 10, 12, 20, 100 };
        private readonly ComboBox _count, _sides; private readonly Canvas _view; private readonly Label _sum = new Label { AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 18, FontStyle.Bold), Margin = new Padding(3, 4, 3, 0) }, _past = Hint(" ", 400);
        private readonly Timer _tick = new Timer { Interval = 60 }; private readonly List<string> _log = new List<string>(); private int[] _now = { 6 }; private int _left;

        public DiceForm() : base(L.T("Dice"))
        {
            _count = Combo(70, 1, Enumerable.Range(1, 6).Select(n => n.ToString()).ToArray()); _count.AccessibleName = L.T("DiceCount"); _sides = Combo(110, 1, Sides.Select(n => L.T("DiceSides", n)).ToArray()); _sides.AccessibleName = L.T("Dice");
            _view = new Canvas(400, 150, L.T("Dice"), Draw); _view.Click += (s, e) => Roll();
            T.Controls.Add(Row(_count, new Label { Text = "×", AutoSize = true, Margin = new Padding(3, 7, 3, 0) }, _sides)); T.Controls.Add(_view); T.Controls.Add(_sum); T.Controls.Add(_past); T.Controls.Add(Btn(L.T("DiceRoll"), Roll)); Finish();
            _tick.Tick += (s, e) => { Throw(); if (--_left <= 0) { _tick.Stop(); string line = _now.Length == 1 ? _now[0].ToString() : string.Join(" + ", _now) + " = " + _now.Sum(); _sum.Text = _now.Sum().ToString(); _view.AccessibleDescription = line; _log.Insert(0, line); if (_log.Count > 5) _log.RemoveAt(5); _past.Text = string.Join("      ", _log); } };
            FormClosed += (s, e) => _tick.Dispose(); _sum.Text = " "; Throw();
            _count.SelectedIndexChanged += (s, e) => Throw(); _sides.SelectedIndexChanged += (s, e) => Throw();
        }
        private int Most => Sides[Math.Max(0, _sides.SelectedIndex)];
        private void Throw() { _now = Enumerable.Range(0, _count.SelectedIndex + 1).Select(_ => RandomNumberGenerator.GetInt32(Most) + 1).ToArray(); _view.Invalidate(); }
        private void Roll() { if (_tick.Enabled) return; _sum.Text = " "; _left = SystemInformation.IsMenuAnimationEnabled ? 10 : 1; _tick.Start(); }

        private void Draw(Graphics g, Size size)
        {
            int n = _now.Length, most = Most; float d = Math.Min(size.Height * .72f, (size.Width - 10) / (float)n - 10), x = (size.Width - n * (d + 10) + 10) / 2, y = (size.Height - d) / 2;
            using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) using (var dark = new SolidBrush(Color.FromArgb(28, 30, 36))) using (var body = new SolidBrush(Color.FromArgb(245, 243, 236))) using (var red = new SolidBrush(Color.FromArgb(178, 48, 44))) using (var font = new Font(Font.FontFamily, Math.Max(8, d * (most > 20 ? .3f : .36f)), FontStyle.Bold, GraphicsUnit.Pixel))
                for (int i = 0; i < n; i++, x += d + 10)
                {
                    var r = new RectangleF(x, y, d, d);
                    if (most != 6)
                    {
                        int corners = most == 4 ? 3 : most == 8 ? 4 : most == 10 || most == 100 ? 4 : most == 12 ? 5 : 6; var p = Enumerable.Range(0, corners).Select(c => new PointF(x + d / 2 + (float)Math.Sin(c * 2 * Math.PI / corners) * d * .5f, y + d / 2 - (float)Math.Cos(c * 2 * Math.PI / corners) * d * .5f)).ToArray();
                        g.FillPolygon(red, p); if (most == 4) r.Offset(0, d * .06f); g.DrawString(_now[i].ToString(), font, Brushes.White, r, f); continue;
                    }
                    using (GraphicsPath p = PlayTools.Round(r, d * .28f)) g.FillPath(body, p);
                    void Eye(float a, float b) { float e = d * .18f; g.FillEllipse(dark, x + d * a - e / 2, y + d * b - e / 2, e, e); }
                    int v = _now[i]; if (v % 2 == 1) Eye(.5f, .5f); if (v > 1) { Eye(.26f, .26f); Eye(.74f, .74f); } if (v > 3) { Eye(.74f, .26f); Eye(.26f, .74f); } if (v == 6) { Eye(.26f, .5f); Eye(.74f, .5f); }
                }
        }
    }

    internal sealed class WheelForm : MiniForm
    {
        private readonly TextBox _names = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Width = 200, Height = 300, AccessibleName = L.T("WheelNames"), MaxLength = 4000 };
        private readonly Canvas _view; private readonly Label _won = new Label { AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 16, FontStyle.Bold), Margin = new Padding(3, 4, 3, 4), MaximumSize = new Size(520, 0) };
        private readonly Timer _tick = new Timer { Interval = 20 }; private readonly Button _drop;
        private string[] _all = Array.Empty<string>(); private double _angle, _from, _to; private DateTime _since; private int _winner = -1; private const double Length = 4.2;

        public WheelForm() : base(L.T("LuckyWheel"))
        {
            _view = new Canvas(320, 320, L.T("LuckyWheel"), Draw); _view.Click += (s, e) => Spin();
            T.Controls.Add(Hint(L.T("WheelHint"), 520)); T.Controls.Add(Row(_view, _names)); T.Controls.Add(_won);
            _drop = Btn(L.T("WheelDrop"), () => { if (_winner < 0 || _winner >= _all.Length) return; List<string> rest = _all.ToList(); rest.RemoveAt(_winner); _names.Text = string.Join("\r\n", rest); }); _drop.Enabled = false;
            T.Controls.Add(Row(Btn(L.T("WheelSpin"), Spin), _drop)); Finish();
            _names.TextChanged += (s, e) => Take(); _names.Text = (ToolBox.Read(PlayTools.Wheel) ?? L.T("WheelStart").Replace(",", "\n")).Replace("\n", "\r\n"); Take(); _won.Text = " "; Shown += (s, e) => { _names.Select(0, 0); ActiveControl = null; };
            _tick.Tick += (s, e) => { double t = Math.Min(1, (DateTime.UtcNow - _since).TotalSeconds / Length); _angle = _from + (_to - _from) * (1 - Math.Pow(1 - t, 4)); if (t >= 1) { _tick.Stop(); _names.ReadOnly = false; _won.Text = _all[_winner]; _drop.Enabled = _all.Length > 1; } _view.Invalidate(); };
            FormClosed += (s, e) => { _tick.Dispose(); ToolBox.Write(PlayTools.Wheel, string.Join("\n", _all)); };
        }
        private void Take() { _all = _names.Text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).Take(60).ToArray(); _winner = -1; if (_drop != null) _drop.Enabled = false; _won.Text = " "; _view.Invalidate(); }
        /// <summary>Erst wird gezogen, dann dreht sich das Rad dorthin: Jeder Eintrag hat genau dieselbe Aussicht.</summary>
        private void Spin()
        {
            if (_tick.Enabled || _all.Length < 2) return;
            _winner = RandomNumberGenerator.GetInt32(_all.Length); _drop.Enabled = false; _won.Text = " "; _names.ReadOnly = true;
            double part = 360.0 / _all.Length, inside = .1 + .8 * RandomNumberGenerator.GetInt32(1000) / 1000.0; _angle %= 360; _from = _angle;
            // Feld i liegt zwischen i und i+1 Teilen; oben ist -90 Grad
            _to = -(_winner + inside) * part; while (_to < _from + 360 * 5) _to += 360;
            _since = SystemInformation.IsMenuAnimationEnabled ? DateTime.UtcNow : DateTime.UtcNow.AddSeconds(-Length); _tick.Start();
        }

        private void Draw(Graphics g, Size size)
        {
            float r = Math.Min(size.Width, size.Height) / 2f - 14, cx = size.Width / 2f, cy = size.Height / 2f + 8; int n = _all.Length; Color ink = ForeColor;
            if (n == 0) { using (var p = new Pen(Color.FromArgb(90, ink), 2)) g.DrawEllipse(p, cx - r, cy - r, 2 * r, 2 * r); return; }
            float part = 360f / n;
            for (int i = 0; i < n; i++)
            {
                double hue = i * 360.0 / n; Color c = Hue(hue, i % 2 == 0 ? .62 : .5);
                using (var b = new SolidBrush(c)) if (n == 1) g.FillEllipse(b, cx - r, cy - r, 2 * r, 2 * r); else g.FillPie(b, cx - r, cy - r, 2 * r, 2 * r, (float)(_angle % 360) + i * part - 90, part);
            }
            using (var font = new Font(Font.FontFamily, Math.Clamp(r * .11f * 12 / Math.Max(12, n), 7, 15), FontStyle.Bold, GraphicsUnit.Pixel)) using (var f = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                for (int i = 0; i < n; i++)
                {
                    GraphicsState was = g.Save(); g.TranslateTransform(cx, cy); g.RotateTransform((float)(_angle % 360) + (i + .5f) * part - 90); g.DrawString(_all[i], font, Brushes.White, new RectangleF(r * .22f, -10, r * .72f, 20), f); g.Restore(was);
                }
            using (var hub = new SolidBrush(BackColor)) using (var edge = new Pen(Color.FromArgb(160, ink), 2)) using (var arrow = new SolidBrush(ink)) { g.FillEllipse(hub, cx - r * .14f, cy - r * .14f, r * .28f, r * .28f); g.DrawEllipse(edge, cx - r, cy - r, 2 * r, 2 * r); g.FillPolygon(arrow, new[] { new PointF(cx - 11, cy - r - 13), new PointF(cx + 11, cy - r - 13), new PointF(cx, cy - r + 11) }); }
        }
        private static Color Hue(double h, double v)
        {
            double c = v * .75, m = v - c * .5; double Part(double shift) { double t = (h / 60 + shift) % 6; return Math.Clamp(Math.Abs(t - 3) - 1, 0, 1); }
            int B(double p) { return (int)(255 * Math.Clamp(m - c * .25 + c * p, 0, 1)); }
            return Color.FromArgb(B(Part(0)), B(Part(4)), B(Part(2)));
        }
    }
}
