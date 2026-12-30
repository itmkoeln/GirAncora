using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Tour nach einem Update: ein Schritt je Thema, mit Schalter zum Einschalten und auf Wunsch einer fertigen Gruppe im Dock.</summary>
    internal sealed class ThemeTour : Form
    {
        private sealed class Step
        {
            public string Title, Text, Feature;
            /// <summary>Zeichen für das Bild; Helfer davon kommen auf Wunsch als Gruppe ins Dock.</summary>
            public string[] Icons = new string[0];
            public string OnText;
            public bool On, Add, Extra;
            /// <summary>Seit der vorigen Auswahl dazugekommen.</summary>
            public int Fresh; // 1 seit 1.57, 2 seit 1.69
            public Func<bool> Read;
            public Action<bool> Write;
        }

        private readonly List<Step> _steps;
        private readonly Label _title = new Label { AutoSize = false, Size = new Size(440, 34), Location = new Point(24, 196), TextAlign = ContentAlignment.MiddleCenter };
        private readonly Label _text = new Label { AutoSize = false, Size = new Size(440, 88), Location = new Point(24, 232), TextAlign = ContentAlignment.TopCenter };
        private readonly Toggle _on = new Toggle { AutoSize = true, Location = new Point(60, 326) }, _add = new Toggle { AutoSize = true, Location = new Point(60, 354), Text = L.T("TopicAdd") };
        private readonly Label _count = new Label { AutoSize = false, Size = new Size(120, 32), Location = new Point(134, 396), TextAlign = ContentAlignment.MiddleCenter, Tag = "hinweis" };
        private readonly Button _next, _back, _skip;
        private readonly Panel _picture = new Pane { Size = new Size(180, 180), Location = new Point(154, 12) };
        private int _at;
        private bool _filling;

        private sealed class Pane : Panel { public Pane() { DoubleBuffered = true; TabStop = false; AccessibleRole = AccessibleRole.Graphic; } }

        /// <param name="first">Nach der Einrichtung: Alles ist noch aus, gefragt wird, was dazukommen soll.</param>
        public ThemeTour(DockConfig config, bool first = false)
        {
            Settings s = config.Settings;
            bool mayAdd = Policy.Current.OwnDocks && !Policy.Current.IsOff(Policy.CustomItems);
            _steps = Steps(s).Where(x => x.Feature == null || Features.Offered(x.Feature)).ToList();
            if (!first && (LocalState.Current.FeaturesSeen == "1.55" || LocalState.Current.FeaturesSeen == "1.60")) _steps.RemoveAll(x => x.Fresh == 0); // der Rest ist bekannt
            if (first) _steps.RemoveAll(x => x.Fresh == 2); // beim ersten Start genügt, was sich einschalten lässt; der Rest steht unter „Was kann GirAncora?“
            if (!first && LocalState.Current.FeaturesSeen == "1.67") _steps.RemoveAll(x => x.Fresh < 2 && x.Feature != Features.Play);
            foreach (Step x in _steps.Where(x => x.Feature == null)) x.Icons = x.Icons.Where(a => !Policy.Current.IsOff(Policy.SystemPrefix + a) && (Features.Of(SystemActions.Item(a)) is not string f || Features.Offered(f))).ToArray();
            foreach (Step x in _steps)
            {
                x.On = x.Read == null ? x.Feature != null && !Features.IsOff(s, x.Feature) : x.Read();
                x.Extra = mayAdd && x.Feature != null && x.Icons.Length > 0;
            }
            Dialogs.Setup(this, first ? L.T("TopicFirst") : L.T("TopicTour"));
            ShowInTaskbar = true;
            SuspendLayout();
            ClientSize = new Size(488, 444);
            _title.Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 14f, FontStyle.Bold);
            _skip = Make(L.T("TourSkip"), 16, () => { DialogResult = DialogResult.Cancel; Close(); });
            _back = Make(L.T("TourBack"), 256, () => Show(_at - 1));
            _next = Make(L.T("TourNext"), 366, () => { if (_at + 1 < _steps.Count) Show(_at + 1); else { DialogResult = DialogResult.OK; Close(); } });
            _next.DialogResult = DialogResult.OK; // Akzentfarbe
            AcceptButton = _next;
            CancelButton = _skip;
            Controls.AddRange(new Control[] { _picture, _title, _text, _on, _add, _skip, _count, _back, _next });
            ThemedControls.Apply(this);
            _next.DialogResult = _skip.DialogResult = DialogResult.None;
            ResumeLayout(true);
            ActiveControl = _next;
            _picture.Paint += (o, e) => Draw(e.Graphics, _steps[_at], _picture.Width, s);
            _on.CheckedChanged += (o, e) => { if (_filling) return; _steps[_at].On = _on.Checked; _add.Enabled = _on.Checked; };
            _add.CheckedChanged += (o, e) => { if (!_filling) _steps[_at].Add = _add.Checked; };
            FormClosing += (o, e) => { if (DialogResult == DialogResult.OK) Take(config); };
            Show(0);
        }

        private Button Make(string text, int x, Action click)
        {
            var b = new Button { Text = text, Size = new Size(106, 32), Location = new Point(x, 396) };
            b.Click += (s, e) => click();
            return b;
        }

        private static List<Step> Steps(Settings s)
        {
            string[] Of(string feature) => Gadgets.All.Where(g => g.Feature == feature && !Policy.Current.IsOff(Policy.SystemPrefix + g.Action)).Select(g => g.Action).Take(8).ToArray();
            Step New(string feature, string title, string text) => new Step { Feature = feature, Title = title, Text = text, Icons = Of(feature), OnText = L.T("TopicOn") };
            Step With(Step x, IEnumerable<Gadget> more) { x.Icons = x.Icons.Concat(more.Select(g => g.Action).Where(a => !Policy.Current.IsOff(Policy.SystemPrefix + a))).Distinct().Take(8).ToArray(); return x; }
            return new List<Step>
            {
                new Step { Title = L.T("TopicLooks"), Text = L.T("TopicLooksText"), OnText = L.T("PlainWindows"), Read = () => s.PlainWindows, Write = on => s.PlainWindows = on },
                new Step { Title = L.T("TopicSearch"), Text = L.T("TopicSearchText"), Icons = new[] { Helpers.Timer, Helpers.Notes, Helpers.Tasks, Helpers.Calendar }, OnText = L.T("TopicOn"), Read = () => s.SearchCommands, Write = on => s.SearchCommands = s.SearchWeb = on },
                With(New(Features.Sound, L.T("TopicSound"), L.T("TopicSoundText")), DesktopTools.Gadgets),
                New(Features.Tools, L.T("TopicTools"), L.T("TopicToolsText")),
                New(Features.Day, L.T("TopicDay"), L.T("TopicDayText")),
                New(Features.Rings, L.T("TopicRings"), L.T("TopicRingsText")),
                New(Features.Media, L.T("TopicMedia"), L.T("TopicMediaText")),
                New(Features.Desk, L.T("TopicDesk"), L.T("TopicDeskText")),
                New(Features.Present, L.T("TopicPresent"), L.T("TopicPresentText")),
                New(Features.Tech, L.T("TopicTech"), L.T("TopicTechText")),
                New(Features.Safety, L.T("TopicSafety"), L.T("TopicSafetyText")),
                New(Features.Places, L.T("TopicPlaces"), L.T("TopicPlacesText")),
                New(Features.Play, L.T("TopicPlay"), L.T("TopicPlayText")),
                new Step { Fresh = 2, Title = L.T("TopicShot"), Text = L.T("TopicShotText", new ShortcutMap(s.Shortcuts)[DockAction.Snapshot]), Icons = new[] { Snapshot.Action, Snapshot.ReadQr } },
                new Step { Fresh = 2, Title = L.T("TopicWork"), Text = L.T("TopicWorkText"), Icons = new[] { Times.Action, PlanTools.Vacation, PlanTools.Month, PlanTools.Meeting } },
                new Step { Fresh = 2, Title = L.T("TopicPaper"), Text = L.T("TopicPaperText"), Icons = new[] { PaperTools.Scan, PaperTools.Fill, PaperTools.Jobs } },
                new Step { Fresh = 2, Title = L.T("TopicWatch"), Text = L.T("TopicWatchText"), Icons = new[] { Disks.Action, TechTools.NetProbe, NewsTools.News, NewsTools.River, NewsTools.Nina } },
                new Step { Fresh = 2, Title = L.T("TopicCare"), Text = L.T("TopicCareText"), Icons = new[] { CareTools.Talk, CareTools.Wall, CareTools.Eyes, CareTools.Test, CareTools.Clean } },
                new Step { Fresh = 2, Title = L.T("TopicMotion"), Text = L.T("TopicMotionText") },
                new Step { Fresh = 1, Title = L.T("TopicMini"), Text = L.T("TopicMiniText"), Icons = new[] { Helpers.Timer, Helpers.Notes, Helpers.Tasks, "QrCode" }, OnText = L.T("TopicMiniOn"), Read = () => MiniDock.Wanted, Write = on => MiniDock.Turn(s, on ? EdgeMode.Right : EdgeMode.Off) },
                new Step { Fresh = 1, Title = L.T("TopicFlow"), Text = L.T("TopicFlowText") },
                Profiles.Offered ? new Step { Fresh = 1, Title = L.T("TopicProfiles"), Text = L.T("TopicProfilesText") } : null,
                new Step { Fresh = 1, Title = L.T("TopicFan"), Text = L.T("TopicFanText"), OnText = L.T("TopicOn"), Read = () => s.HoverFan, Write = on => s.HoverFan = on },
                new Step { Fresh = 1, Title = L.T("TopicWindows"), Text = L.T("TopicWindowsText", new ShortcutMap(s.Shortcuts)[DockAction.PutAside], new ShortcutMap(s.Shortcuts)[DockAction.PictureInPicture]) },
                new Step { Fresh = 1, Title = L.T("TopicCapture"), Text = L.T("TopicCaptureText") },
                new Step { Title = L.T("TopicLinks"), Text = L.T("TopicLinksText"), OnText = L.T("OpenLinks"), Read = () => s.OpenLinks, Write = on => s.OpenLinks = on }
            }.Where(x => x != null).ToList();
        }

        private void Show(int step)
        {
            _at = Math.Max(0, Math.Min(_steps.Count - 1, step));
            Step x = _steps[_at];
            _filling = true;
            _title.Text = x.Title;
            _text.Text = x.Text;
            _on.Visible = x.OnText != null; // nur zum Lesen
            _on.Text = x.OnText ?? "";
            _on.Checked = x.On;
            _on.Enabled = x.Feature == null || !Policy.Current.IsLocked("FeaturesOff");
            _add.Visible = x.Extra;
            _add.Enabled = x.On;
            _add.Checked = x.Add;
            _filling = false;
            _count.Text = (_at + 1) + " / " + _steps.Count;
            _picture.Invalidate();
            _back.Enabled = _at > 0;
            _next.Text = _at == _steps.Count - 1 ? L.T("SetupDone") : L.T("TourNext");
        }

        private void Take(DockConfig config)
        {
            foreach (Step x in _steps)
            {
                if (x.Write != null) { if (x.On != x.Read()) x.Write(x.On); }
                else if (x.Feature != null && !Policy.Current.IsLocked("FeaturesOff"))
                {
                    Features.Set(config.Settings, x.Feature, x.On);
                    if (x.Feature == Features.Sound && x.On) Features.Set(config.Settings, Features.Desktops, true); // dieselbe Seite der Tour
                }
                if (x.Extra && x.On && x.Add) config.Root.Children.Add(new DockItem { Kind = ItemKind.Group, Name = x.Title, Children = x.Icons.Select(SystemActions.Item).ToList() });
            }
        }

        private static void Draw(Graphics g, Step x, int size, Settings s)
        {
            Palette p = ThemedControls.Current;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = size / 180f;
            g.ScaleTransform(u, u);
            g.TranslateTransform(90, 90);
            using (var b = new SolidBrush(Contrast.Mix(p.Back, p.Text, 0.10f))) g.FillEllipse(b, -88, -88, 176, 176);
            using (var b = new SolidBrush(Contrast.Mix(p.Back, p.Text, 0.04f))) g.FillEllipse(b, -32, -32, 64, 64);
            int n = x.Icons.Length;
            for (int i = 0; i < n; i++)
            {
                double a = Math.PI * 2 * i / n - Math.PI / 2;
                SystemIcons.Draw(g, x.Icons[i], SystemIcons.StyleFor(s, s.Design), new RectangleF((float)Math.Cos(a) * 60 - 17, (float)Math.Sin(a) * 60 - 17, 34, 34), p.Accent, 1);
            }
            if (n > 0) return;
            int[] colors = { 0x2B6CC4, 0x8A3FC0, 0xC22F78, 0xC4312B, 0xD86A0A, 0xB08200, 0x1F865A, 0x4C7F8C };
            for (int i = 0; i < 8; i++)
            {
                double a = Math.PI * 2 * i / 8 - Math.PI / 2;
                using (var b = new SolidBrush(Palette.Rgb(colors[i]))) g.FillEllipse(b, (float)Math.Cos(a) * 60 - 14, (float)Math.Sin(a) * 60 - 14, 28, 28);
            }
        }
    }
}
