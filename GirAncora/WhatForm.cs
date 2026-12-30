using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>"Was kann GirAncora?": jede Funktion mit Bild, zum Ausprobieren und mit einem Klick im Dock. Nach Themen und mit Suche.</summary>
    internal sealed class WhatForm : Form
    {
        /// <summary>Eine Zeile: entweder ein Symbol fürs Dock (Action) oder etwas am Dock selbst (Title, Text, Try).</summary>
        private sealed class Thing
        {
            public string Action, Title, Text, Icon;
            public Action Try;
            public Panel Row;
            public Button Add;
        }

        private sealed class Topic
        {
            public string Feature, Title, Text;
            public List<Thing> Things = new List<Thing>();
            public Button Nav;
            public Control Head;
            public CheckBox On;
        }

        private static WhatForm _open;
        private readonly DockForm _dock;
        private readonly List<Topic> _topics;
        private readonly Panel _page = new Panel { AutoScroll = true, Dock = DockStyle.Fill };
        private readonly FlowLayoutPanel _rows = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Location = Point.Empty, Padding = new Padding(8, 0, 0, 12) };
        private readonly TextBox _find = new TextBox { Width = 184, Margin = new Padding(0, 0, 0, 8), PlaceholderText = L.T("SettingsFind") };
        private readonly Label _none = new Label { Text = L.T("WhatNone"), AutoSize = true, Tag = "hinweis", Margin = new Padding(3, 8, 3, 8), Visible = false };
        private const int Wide = 540, NavWide = 216;
        private bool _filling;
        private Color _quiet;

        public static void Open(DockForm dock)
        {
            if (_open == null)
            {
                _open = new WhatForm(dock);
                _open.FormClosed += (s, e) => _open = null;
                Helpers.Place(_open);
                _open.Show();
            }
            _open.Activate();
        }

        private WhatForm(DockForm dock)
        {
            _dock = dock;
            _topics = Topics(dock);
            Dialogs.Setup(this, L.T("WhatTitle"));
            SuspendLayout();
            var nav = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Dock = DockStyle.Left, Width = NavWide, Padding = new Padding(10, 12, 0, 4) };
            nav.Controls.Add(_find);
            foreach (Topic topic in _topics)
            {
                Topic to = topic;
                topic.Nav = new Button { Text = topic.Title.Replace("&", "&&"), Size = new Size(184, 31), TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 0, 0, 3), Tag = Modern.Nav };
                topic.Nav.Click += (s, e) => { _find.Text = ""; Show(to); };
                nav.Controls.Add(topic.Nav);
                topic.Head = Head(topic);
                _rows.Controls.Add(topic.Head);
                foreach (Thing x in topic.Things) { x.Row = Row(topic, x); _rows.Controls.Add(x.Row); }
            }
            _rows.Controls.Add(_none);
            _page.Controls.Add(_rows);
            _page.Padding = new Padding(0, 12, 0, 0);
            Controls.Add(_page);
            Controls.Add(nav);
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            ClientSize = new Size(NavWide + Wide + 40, Math.Min(640, area.Height * 96 / DeviceDpi - 110));
            ThemedControls.Apply(this);
            _quiet = _topics[0].Nav.ForeColor;
            Show(_topics[0]);
            ResumeLayout(true);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode != Keys.Escape) return; if (_find.TextLength > 0) _find.Text = ""; else Close(); };
            _find.TextChanged += (s, e) => { if (_find.Text.Trim().Length > 0) Find(_find.Text.Trim()); else Show(_topics[0]); };
            ActiveControl = _find;
        }

        // ------------------------------------------------------------------ Inhalt

        private static List<Topic> Topics(DockForm dock)
        {
            Settings s = dock.Config.Settings;
            bool own = Policy.Current.OwnDocks && !Policy.Current.IsOff(Policy.CustomItems);
            var here = new Topic { Title = L.T("WhatDock"), Text = L.T("WhatDockText") };
            void Add(string icon, string title, string text, Action go) => here.Things.Add(new Thing { Icon = icon, Title = title, Text = text, Try = go });
            Add("App:Browser", L.T("TopicSearch"), L.T("TopicSearchText"), () => dock.TrySearch());
            if (!Policy.Current.IsLocked("Design")) Add("App:Image", L.T("TopicLooks"), L.T("TopicLooksText"), () => dock.OpenSettingsPage(L.T("PageLook")));
            Add("App:Settings", L.T("MenuTitle"), L.T("MenuHint"), Policy.Current.IsLocked("ItemMenu") || Policy.Current.IsLocked("DockMenu") ? null : () => dock.EditMenus(true));
            Add("App:Folder", L.T("TopicFan"), L.T("TopicFanText"), Policy.Current.IsLocked("HoverFan") ? null : () => dock.TurnOnFan());
            Add("App:Remote", L.T("TopicMini"), L.T("TopicMiniText"), () => dock.TurnOnMini());
            if (Profiles.Offered && own) Add("App:Key", L.T("TopicProfiles"), L.T("TopicProfilesText"), dock.EditProfiles);
            Add("App:Table", L.T("TopicWindows"), L.T("TopicWindowsText", new ShortcutMap(s.Shortcuts)[DockAction.PutAside], new ShortcutMap(s.Shortcuts)[DockAction.PictureInPicture]), null);
            if (own) Add("App:Terminal", L.T("TopicFlow"), L.T("TopicFlowText"), () => RecorderForm.Begin(dock));
            if (Features.Offered(Features.Layouts)) Add("App:Table", L.T("LayoutsTitle"), L.T("WhatLayouts"), () => { Ensure(dock, Features.Layouts); dock.TryLayouts(); });

            // Mini-Helfer und Ringe: nach Thema, wie in der Tour; alles andere nach Aufgabe
            var topics = new List<Topic> { here };
            Topic New(string feature, string title, string text) { var t = new Topic { Feature = feature, Title = title, Text = text }; topics.Add(t); return t; }
            Topic[] tasks = { New(null, L.T("GroupTime"), null), New(null, L.T("GroupFiles"), null), New(null, L.T("GroupScreen"), null), New(null, L.T("GroupDisplays"), null) };
            var by = new Dictionary<string, Topic>
            {
                [Features.Tools] = New(Features.Tools, L.T("TopicTools"), L.T("TopicToolsText")), [Features.Sound] = New(Features.Sound, L.T("TopicSound"), L.T("TopicSoundText")), [Features.Day] = New(Features.Day, L.T("TopicDay"), L.T("TopicDayText")),
                [Features.Rings] = New(Features.Rings, L.T("TopicRings"), L.T("TopicRingsText")), [Features.Media] = New(Features.Media, L.T("TopicMedia"), L.T("TopicMediaText")), [Features.Desk] = New(Features.Desk, L.T("TopicDesk"), L.T("TopicDeskText")),
                [Features.Present] = New(Features.Present, L.T("TopicPresent"), L.T("TopicPresentText")), [Features.Tech] = New(Features.Tech, L.T("TopicTech"), L.T("TopicTechText")), [Features.Safety] = New(Features.Safety, L.T("TopicSafety"), L.T("TopicSafetyText")),
                [Features.Places] = New(Features.Places, L.T("TopicPlaces"), L.T("TopicPlacesText")), [Features.Play] = New(Features.Play, L.T("TopicPlay"), L.T("TopicPlayText"))
            };
            by[Features.Desktops] = by[Features.Sound];
            Topic system = New(null, L.T("SystemTitle"), null);
            string[] time = { Helpers.Timer, Helpers.Calendar, Helpers.Tasks, Countdown.Empty, WorldClock.Action, Pomodoro.Action, Quiet.Action }, files = { Helpers.Notes, Shelf.Action, DownloadList.Action, Printers.Default, Helpers.Drives }, screen = { Helpers.Picker, Helpers.Ruler, WindowSwap.Action, ScreenDimmer.Action, Brightness.Action };
            foreach (string action in Helpers.All.Concat(SystemActions.All).Distinct())
            {
                if (Policy.Current.IsOff(Policy.SystemPrefix + action) || action == Helpers.Weather && !Weather.Allowed) continue;
                string feature = Features.Of(SystemActions.Item(action));
                if (feature != null && !Features.Offered(feature)) continue;
                Gadget g = Gadgets.Of(action);
                Topic to = feature != null && by.TryGetValue(feature, out Topic topic) ? topic : SystemActions.All.Contains(action) ? system : g != null ? g.Group < 4 ? tasks[g.Group] : by[Features.Tools]
                    : time.Contains(action) ? tasks[0] : files.Contains(action) ? tasks[1] : screen.Contains(action) ? tasks[2] : tasks[3];
                to.Things.Add(new Thing { Action = action, Icon = action, Title = SystemActions.Name(action), Try = action == SystemActions.Lock || SystemActions.NeedsQuestion(action) ? null : () => { if (feature != null) Ensure(dock, feature); dock.TryOut(SystemActions.Item(action)); } });
            }
            topics.RemoveAll(t => t.Things.Count == 0);
            foreach (Topic t in topics.Skip(1)) t.Things = t.Things.OrderBy(x => x.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
            return topics;
        }

        /// <summary>Wer etwas ausprobiert, will es auch benutzen: Das Thema geht dabei an.</summary>
        private static void Ensure(DockForm dock, string feature)
        {
            if (Features.On(feature) || Policy.Current.IsLocked("FeaturesOff")) return;
            Features.Set(dock.Config.Settings, feature, true);
            dock.FeaturesChanged();
            _open?.Sync();
        }

        // ------------------------------------------------------------------ Aufbau

        private Control Head(Topic topic)
        {
            var box = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Margin = new Padding(0, 0, 0, 8), Visible = false };
            box.Controls.Add(new Label { Text = topic.Title.Replace("&", "&&"), AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 13f, FontStyle.Bold), Margin = new Padding(3, 0, 3, 4) });
            if (topic.Text != null) box.Controls.Add(new Label { Text = topic.Text.Replace("&", "&&"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(Wide - 20, 0), Margin = new Padding(3, 0, 3, 4) });
            if (topic.Feature != null)
            {
                topic.On = new Toggle { Text = L.T("TopicOn"), AutoSize = true, Checked = Features.On(topic.Feature), Enabled = !Policy.Current.IsLocked("FeaturesOff") };
                topic.On.CheckedChanged += (s, e) =>
                {
                    if (_filling) return;
                    Features.Set(_dock.Config.Settings, topic.Feature, topic.On.Checked);
                    if (topic.Feature == Features.Sound) Features.Set(_dock.Config.Settings, Features.Desktops, topic.On.Checked);
                    _dock.FeaturesChanged();
                };
                box.Controls.Add(topic.On);
            }
            return box;
        }

        private Panel Row(Topic topic, Thing x)
        {
            var row = new TableLayoutPanel { ColumnCount = 4, RowCount = 1, AutoSize = true, Margin = new Padding(0, 0, 0, 4), Visible = false };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 52)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Wide - 52 - 236)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
            row.Controls.Add(new Canvas(40, 40, "", (g, size) => SystemIcons.Draw(g, x.Icon, SystemIcons.StyleFor(_dock.Config.Settings, _dock.Config.Settings.Design), new RectangleF(1, 1, size.Width - 2, size.Height - 2), ThemedControls.Current?.Accent ?? SystemColors.Highlight, 1)) { Anchor = x.Text == null ? AnchorStyles.Left : AnchorStyles.Left | AnchorStyles.Top }, 0, 0);
            var words = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Anchor = AnchorStyles.Left, Margin = Padding.Empty };
            int width = x.Text == null ? Wide - 52 - 236 : Wide - 52 - 124;
            if (x.Text != null) row.SetColumnSpan(words, 2);
            words.Controls.Add(new Label { Text = x.Title.Replace("&", "&&"), AutoSize = true, MaximumSize = new Size(width - 6, 0), Font = x.Text == null ? null : new Font(SystemFonts.MessageBoxFont, FontStyle.Bold), Margin = new Padding(3, 2, 3, 2) });
            if (x.Text != null) words.Controls.Add(new Label { Text = x.Text.Replace("&", "&&"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(width - 6, 0), Margin = new Padding(3, 0, 3, 6) });
            row.Controls.Add(words, 1, 0);
            Button Make(string text, Action click)
            {
                var b = new Button { Text = text, Size = new Size(112, 30), Anchor = x.Text == null ? AnchorStyles.Left : AnchorStyles.Left | AnchorStyles.Top, AccessibleName = text + ": " + x.Title, UseMnemonic = false };
                b.Click += (s, e) => click();
                return b;
            }
            if (x.Action != null)
            {
                x.Add = Make("", () => { _dock.PutIntoDock(x.Action); Sync(); });
                row.Controls.Add(x.Add, 2, 0);
            }
            if (x.Try != null) row.Controls.Add(Make(L.T("WhatTry"), x.Try), 3, 0);
            return row;
        }

        /// <summary>Schalter und Knöpfe auf den Stand des Docks bringen.</summary>
        private void Sync()
        {
            _filling = true;
            bool may = Policy.Current.OwnDocks && !Policy.Current.IsOff(Policy.CustomItems);
            foreach (Topic t in _topics)
            {
                if (t.On != null) t.On.Checked = Features.On(t.Feature);
                foreach (Thing x in t.Things.Where(x => x.Add != null))
                {
                    bool there = Features.IsIn(_dock.Config, x.Action);
                    x.Add.Text = there ? L.T("WhatThere") : L.T("WhatAdd");
                    x.Add.AccessibleName = x.Add.Text + ": " + x.Title;
                    x.Add.Enabled = may && !there;
                }
            }
            _filling = false;
        }

        // ------------------------------------------------------------------ Anzeigen

        private void Show(Topic topic) { Fill(topic, null); }
        private void Find(string text) { Fill(null, text); }

        private void Fill(Topic only, string text)
        {
            Sync();
            _rows.SuspendLayout();
            bool any = false;
            foreach (Topic t in _topics)
            {
                t.Head.Visible = t == only;
                t.Nav.Tag = t == only ? Modern.NavOn : Modern.Nav;
                t.Nav.ForeColor = t == only ? ThemedControls.Current?.Accent ?? ForeColor : _quiet;
                t.Nav.Refresh();
                foreach (Thing x in t.Things)
                {
                    bool show = t == only || text != null && (x.Title.Contains(text, StringComparison.CurrentCultureIgnoreCase) || (x.Text ?? "").Contains(text, StringComparison.CurrentCultureIgnoreCase) || t.Title.Contains(text, StringComparison.CurrentCultureIgnoreCase));
                    x.Row.Visible = show;
                    any |= show;
                }
            }
            _none.Visible = !any;
            _rows.ResumeLayout(true);
            _page.AutoScrollPosition = Point.Empty;
            _page.Invalidate(true);
        }
    }

    internal sealed partial class DockForm
    {
        internal DockConfig Config => _config;

        /// <summary>Startet etwas, als läge es im Dock; Ringe brauchen es dafür offen.</summary>
        internal void TryOut(DockItem item)
        {
            if (!Visible) ShowDock();
            if (!Visible) return;
            Activate(item);
        }

        internal void TrySearch() { if (!Visible) ShowDock(); if (Visible) { BringToFront(); OpenSearch(); } }
        internal void TryLayouts() { EditLayouts(true); }

        internal void TurnOnFan()
        {
            S.HoverFan = true; SaveConfig();
            if (!Visible) ShowDock();
            ShowHint(L.T("WhatFanOn"), 5);
        }

        internal void TurnOnMini()
        {
            if (!MiniDock.Wanted) { MiniDock.Turn(S, EdgeMode.Right); SaveConfig(); }
            else ShowHint(L.T("WhatMiniOn"), 4);
        }

        internal void FeaturesChanged() { SaveConfig(); if (Visible) { Rebuild(); Render(); } }

        /// <summary>Legt ein Symbol in das gerade gezeigte Dock.</summary>
        internal void PutIntoDock(string action)
        {
            if (Features.IsIn(_config, action)) return;
            string feature = Features.Of(SystemActions.Item(action));
            if (feature != null && !Features.On(feature) && !Policy.Current.IsLocked("FeaturesOff")) Features.Set(S, feature, true);
            (Managed ? _config.Root : Root).Children.Add(SystemActions.Item(action));
            SaveConfig();
            if (Visible) { Rebuild(); StartAnimation(); }
        }
    }
}
