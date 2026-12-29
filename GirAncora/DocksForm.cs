using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Docks anlegen, sortieren, umbenennen; je Dock Taste und Bedingungen.</summary>
    internal sealed class DocksForm : Form
    {
        private readonly DockConfig _config;
        private readonly List<DockPage> _pages; // [0] = Standard-Dock
        private readonly ListBox _list = new ListBox { Width = 170, Height = 300, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
        private readonly TextBox _name = new TextBox { Width = 250 };
        private readonly ShortcutBox _key = new ShortcutBox(true) { Width = 200 };
        private readonly ComboBox _mode = new ComboBox { Width = 330, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ListBox _rules = new ListBox { Width = 330, Height = 116, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
        private readonly CheckBox _auto = new Toggle { Text = L.T("DocksAuto"), AutoSize = true }, _wheel = new Toggle { Text = L.T("DocksWheel"), AutoSize = true };
        private readonly Label _ruleHint = new Label { AutoSize = true, Tag = "hinweis", MaximumSize = new Size(330, 0), Margin = new Padding(3, 4, 3, 4) };
        private readonly Button _remove, _up, _down, _editRule, _removeRule;
        private readonly FlowLayoutPanel _rulePanel, _lookPanel;
        private readonly DesignBox _look = new DesignBox(L.T("DockLookSame")) { Width = 250 };
        private bool _loading;

        private DockPage Page => _pages[Math.Max(0, _list.SelectedIndex)];
        private bool IsMain => _list.SelectedIndex <= 0;

        public DocksForm(DockConfig config, string active, bool addNew)
        {
            _config = config;
            // Arbeitskopien: Abbrechen verwirft alles. Die Einträge selbst (Root.Children) bleiben dieselben Listen.
            // Firmen-Docks stehen hier nicht: Sie lassen sich nur in der Vorgabedatei ändern.
            _pages = new[] { new DockPage { Id = "", Shortcut = config.MainShortcut, Root = new DockItem { Kind = ItemKind.Group, Name = config.MainName } } }
                .Concat(config.Docks.Select(p => new DockPage { Id = p.Id, Shortcut = p.Shortcut, All = p.All, Design = p.Design, Opacity = p.Opacity, Rules = p.Rules.Select(r => r.Clone()).ToList(), Root = new DockItem { Kind = ItemKind.Group, Name = p.Name, Children = p.Root.Children } })).ToList();

            Dialogs.Setup(this, L.T("DocksTitle"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(2);
            var left = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0, 0, 14, 0) };
            left.Controls.Add(_list);
            var row = Row();
            row.Controls.Add(Small(L.T("DockNew"), 84, AddPage));
            row.Controls.Add(_up = Small("↑", 26, () => MoveBy(-1)));
            row.Controls.Add(_down = Small("↓", 26, () => MoveBy(1)));
            row.Controls.Add(_remove = Small("✕", 26, RemovePage));
            left.Controls.Add(row);
            t.Controls.Add(left, 0, 0);

            var right = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = Padding.Empty };
            right.Controls.Add(Head(L.T("Name")));
            right.Controls.Add(_name);
            right.Controls.Add(Head(L.T("DockKey")));
            row = Row();
            row.Controls.Add(_key);
            row.Controls.Add(Small("✕", 30, () => _key.SetShortcut(default(Shortcut))));
            right.Controls.Add(row);
            _lookPanel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = Padding.Empty };
            _lookPanel.Controls.Add(Head(L.T("Design")));
            _lookPanel.Controls.Add(_look);
            right.Controls.Add(_lookPanel);
            right.Controls.Add(Head(L.T("DockWhen")));
            right.Controls.Add(_ruleHint);
            _mode.Items.AddRange(new object[] { L.T("RulesAny"), L.T("RulesAll") });
            // Eigene Fläche: Ein- und Ausblenden einzelner Elemente würde deren Reihenfolge verändern.
            _rulePanel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = Padding.Empty };
            _rulePanel.Controls.Add(_mode);
            _rulePanel.Controls.Add(_rules);
            row = Row();
            row.Controls.Add(Small(L.T("RuleAdd"), 110, () => EditRule(null)));
            row.Controls.Add(_editRule = Small(L.T("ChangeFolder"), 90, () => EditRule(_rules.SelectedIndex < 0 ? null : Page.Rules[_rules.SelectedIndex])));
            row.Controls.Add(_removeRule = Small("✕", 30, () => { if (_rules.SelectedIndex >= 0) { Page.Rules.RemoveAt(_rules.SelectedIndex); ShowRules(); } }));
            _rulePanel.Controls.Add(row);
            right.Controls.Add(_rulePanel);
            t.Controls.Add(right, 1, 0);

            _wheel.Checked = config.Settings.WheelSwitches; _auto.Checked = config.Settings.AutoSwitch;
            _wheel.Margin = new Padding(3, 14, 3, 0);
            t.Controls.Add(_wheel, 0, 1); t.SetColumnSpan(_wheel, 2);
            t.Controls.Add(_auto, 0, 2); t.SetColumnSpan(_auto, 2);

            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);

            _name.TextChanged += (s, e) => { if (_loading) return; Page.Root.Name = _name.Text; _loading = true; _list.Items[Math.Max(0, _list.SelectedIndex)] = Title(Page); _loading = false; };
            _key.TextChanged += (s, e) => { if (!_loading) Page.Shortcut = _key.GetShortcut(); };
            _mode.SelectedIndexChanged += (s, e) => { if (!_loading) Page.All = _mode.SelectedIndex == 1; };
            int? kept = null;
            _look.Opening += () => kept = Page.Opacity;
            _look.SelectedIndexChanged += (s, e) => { if (_loading) return; Page.Design = _look.SelectedIndex <= 0 ? (DockDesign?)null : (DockDesign)(_look.SelectedIndex - 1); Page.Opacity = _look.Restoring ? kept : null; };
            _rules.DoubleClick += (s, e) => { if (_rules.SelectedIndex >= 0) EditRule(Page.Rules[_rules.SelectedIndex]); };
            _rules.SelectedIndexChanged += (s, e) => EnableButtons();
            _list.SelectedIndexChanged += (s, e) => { if (!_loading) ShowPage(); };
            Fill(Math.Max(0, _pages.FindIndex(p => p.Id == active)));
            if (addNew) Shown += (s, e) => AddPage();
        }

        private static FlowLayoutPanel Row() { return new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty }; }
        private static Label Head(string text) { return new Label { Text = text, AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold), Margin = new Padding(3, 8, 3, 2) }; }
        private static string Title(DockPage p) { return string.IsNullOrWhiteSpace(p.Name) ? "–" : p.Name; }

        private static Button Small(string text, int width, Action click)
        {
            var button = new Button { Text = text, AutoSize = width > 40, MinimumSize = new Size(width, 27), Size = new Size(width, 27), Margin = new Padding(3, 3, 1, 3) };
            button.Click += (s, e) => click();
            return button;
        }

        private void Fill(int select)
        {
            _loading = true;
            _list.Items.Clear();
            _list.Items.AddRange(_pages.Select(p => (object)Title(p)).ToArray());
            _list.SelectedIndex = Math.Min(select, _pages.Count - 1);
            _loading = false;
            ShowPage();
        }

        private void ShowPage()
        {
            _loading = true;
            _name.Text = Page.Name;
            _key.SetShortcut(Page.Shortcut);
            _mode.SelectedIndex = Page.All ? 1 : 0;
            _look.SelectedIndex = Page.Design == null ? 0 : (int)Page.Design.Value + 1;
            _loading = false;
            ShowRules();
        }

        private void ShowRules()
        {
            _rules.Items.Clear();
            _rules.Items.AddRange(Page.Rules.Select(r => (object)RuleForm.Describe(r)).ToArray());
            _ruleHint.Text = IsMain ? L.T("DockMainHint") : L.T("DockRulesHint");
            _rulePanel.Visible = _lookPanel.Visible = !IsMain;
            EnableButtons();
        }

        private void EnableButtons()
        {
            int i = _list.SelectedIndex;
            _remove.Enabled = i > 0;
            _up.Enabled = i > 1;
            _down.Enabled = i > 0 && i < _pages.Count - 1;
            _editRule.Enabled = _removeRule.Enabled = _rules.SelectedIndex >= 0;
        }

        private void AddPage()
        {
            _pages.Add(new DockPage { Root = new DockItem { Kind = ItemKind.Group, Name = L.T("DockNewName", _pages.Count + 1) } });
            Fill(_pages.Count - 1);
            _name.Focus();
            _name.SelectAll();
        }

        private void RemovePage()
        {
            if (IsMain) return;
            int count = Page.Root.Children.Count;
            if (count > 0 && ChoiceForm.Ask(this, L.T("DocksTitle"), L.T("DockRemoveQuestion", Page.Name, count), L.T("Remove"), L.T("Cancel")) != 0) return;
            int at = _list.SelectedIndex;
            _pages.RemoveAt(at);
            Fill(at);
        }

        private void MoveBy(int step)
        {
            int from = _list.SelectedIndex, to = from + step;
            if (from < 1 || to < 1 || to >= _pages.Count) return;
            DockPage page = _pages[from];
            _pages.RemoveAt(from);
            _pages.Insert(to, page);
            Fill(to);
        }

        private void EditRule(DockRule rule)
        {
            bool isNew = rule == null;
            DockRule work = isNew ? new DockRule { Value = "08:00-17:00", Days = 0x3E } : rule.Clone();
            using (var form = new RuleForm(work))
                if (form.ShowDialog(this) != DialogResult.OK) return;
            if (isNew) Page.Rules.Add(work); else Page.Rules[Page.Rules.IndexOf(rule)] = work;
            ShowRules();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            string problem = Check();
            if (problem != null) { Dialogs.Error(this, problem); e.Cancel = true; return; }
            string main = _pages[0].Name.Trim();
            // Unveränderter Vorgabename bleibt der interne, damit er der Sprache folgt.
            if (main != _config.MainName) _config.Root.Name = main;
            _config.MainShortcut = _pages[0].Shortcut;
            foreach (DockPage p in _pages) p.Root.Name = string.IsNullOrWhiteSpace(p.Name) ? "Dock" : p.Name.Trim();
            _config.Docks = _pages.Skip(1).ToList();
            _config.Settings.WheelSwitches = _wheel.Checked;
            _config.Settings.AutoSwitch = _auto.Checked;
        }

        private string Check()
        {
            Shortcut toggle = new ShortcutMap(_config.Settings.Shortcuts)[DockAction.ToggleDock];
            for (int i = 0; i < _pages.Count; i++)
            {
                Shortcut key = _pages[i].Shortcut;
                if (key.IsEmpty) continue;
                bool functionKey = key.Key >= Keys.F1 && key.Key <= Keys.F24;
                if (!key.HasModifier && !functionKey || (key.Keys & Keys.Modifiers) == Keys.Shift && !key.Win && key.TypesText) return L.T("HotkeyNeedsModifier");
                if (key.Equals(toggle)) return L.T("ShortcutTwice", key, ShortcutMap.Name(DockAction.ToggleDock), Title(_pages[i]));
                for (int k = i + 1; k < _pages.Count; k++)
                    if (_pages[k].Shortcut.Equals(key)) return L.T("ShortcutTwice", key, Title(_pages[i]), Title(_pages[k]));
            }
            return null;
        }
    }

    /// <summary>Eine Bedingung bearbeiten.</summary>
    internal sealed class RuleForm : Form
    {
        private static readonly RuleKind[] Kinds = (RuleKind[])Enum.GetValues(typeof(RuleKind));
        private readonly DockRule _rule;
        private readonly ComboBox _kind = new ComboBox { Width = 340, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly CheckBox _not = new Toggle { Text = L.T("RuleNot"), AutoSize = true, Margin = new Padding(3, 10, 3, 3) };
        private readonly FlowLayoutPanel _time = Panel(), _text = Panel(), _monitors = Panel();
        private readonly MaskedTextBox _from = new MaskedTextBox("00:00") { Width = 56 }, _to = new MaskedTextBox("00:00") { Width = 56 };
        private readonly CheckBox[] _days = new CheckBox[7];
        private readonly TextBox _value = new TextBox { Width = 292 };
        private readonly Button _pick = new Button { Text = "…", Width = 36, Height = 25 };
        private readonly NumericUpDown _count = new NumericUpDown { Minimum = 1, Maximum = 12, Value = 2, Width = 60 };
        private readonly Label _hint = new Label { AutoSize = true, Tag = "hinweis", MaximumSize = new Size(340, 0), Margin = new Padding(3, 4, 3, 2) };

        private static FlowLayoutPanel Panel() { return new FlowLayoutPanel { AutoSize = true, MaximumSize = new Size(350, 0), Margin = new Padding(0, 6, 0, 0) }; }

        public RuleForm(DockRule rule)
        {
            _rule = rule;
            Dialogs.Setup(this, L.T("RuleTitle"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            _kind.Items.AddRange(Kinds.Select(k => (object)KindName(k)).ToArray());
            t.Controls.Add(_kind, 0, 0);

            _time.Controls.Add(Dialogs.Caption(L.T("RuleFrom"))); _time.Controls.Add(_from);
            _time.Controls.Add(Dialogs.Caption(L.T("RuleTo"))); _time.Controls.Add(_to);
            _time.SetFlowBreak(_to, true);
            for (int i = 0; i < 7; i++)
            {
                int day = (i + 1) % 7; // Woche beginnt mit Montag
                _days[day] = new Toggle { Text = L.Culture.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)day), AutoSize = true, Checked = (rule.Days & (1 << day)) != 0, Margin = new Padding(3, 4, 6, 0) };
                _time.Controls.Add(_days[day]);
            }
            _text.Controls.Add(_value); _text.Controls.Add(_pick);
            _monitors.Controls.Add(Dialogs.Caption(L.T("RuleMonitorCount"))); _monitors.Controls.Add(_count);
            t.Controls.Add(_time, 0, 1); t.Controls.Add(_text, 0, 2); t.Controls.Add(_monitors, 0, 3); t.Controls.Add(_hint, 0, 4); t.Controls.Add(_not, 0, 5);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);

            bool time = DockRule.TryPeriod(rule.Value, out TimeSpan from, out TimeSpan to) && rule.Kind == RuleKind.Time;
            _from.Text = time ? from.ToString(@"hh\:mm") : "08:00";
            _to.Text = time ? to.ToString(@"hh\:mm") : "17:00";
            if (rule.Kind == RuleKind.Monitors && int.TryParse(rule.Value, out int n)) _count.Value = Math.Max(1, Math.Min(12, n));
            else if (rule.Kind != RuleKind.Time) _value.Text = rule.Value;
            _not.Checked = rule.Not;
            _pick.Click += (s, e) => Pick();
            _kind.SelectedIndexChanged += (s, e) => ShowKind();
            _kind.SelectedIndex = Array.IndexOf(Kinds, rule.Kind);
        }

        private RuleKind Kind => Kinds[Math.Max(0, _kind.SelectedIndex)];

        private void ShowKind()
        {
            _time.Visible = Kind == RuleKind.Time;
            _text.Visible = Kind == RuleKind.Desktop || Kind == RuleKind.Program || Kind == RuleKind.Network || Kind == RuleKind.FileExists;
            _monitors.Visible = Kind == RuleKind.Monitors;
            _pick.Visible = Kind != RuleKind.Desktop;
            _hint.Text = Kind == RuleKind.Desktop ? L.T("RuleDesktopHint", string.Join(", ", VirtualDesktops.All().Select(d => d.Name))) : Kind == RuleKind.Program ? L.T("RuleProgramHint") : Kind == RuleKind.Network ? L.T("RuleNetworkHint", Connected()) : Kind == RuleKind.FileExists ? L.T("RuleFileHint") : "";
            _hint.Visible = _hint.Text.Length > 0;
        }

        private static string Connected() { string[] names = Networks.Connected(); return names.Length == 0 ? "–" : string.Join(", ", names); }

        private void Pick()
        {
            if (Kind == RuleKind.Network) { _value.Text = string.Join("; ", Networks.Connected()); return; }
            using (var dialog = new OpenFileDialog { Filter = Kind == RuleKind.Program ? L.T("FilterPrograms") + "|*.exe" : L.T("FilterAll") + "|*.*" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (Kind == RuleKind.FileExists) _value.Text = dialog.FileName;
                else _value.Text = (_value.Text.Trim().Length > 0 ? _value.Text.Trim().TrimEnd(';') + "; " : "") + System.IO.Path.GetFileName(dialog.FileName);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            string value = "";
            int days = Enumerable.Range(0, 7).Sum(d => _days[d].Checked ? 1 << d : 0);
            bool ok = true;
            switch (Kind)
            {
                case RuleKind.Time: value = _from.Text + "-" + _to.Text; ok = days != 0 && DockRule.TryPeriod(value, out TimeSpan _, out TimeSpan _); break;
                case RuleKind.Monitors: value = _count.Value.ToString(CultureInfo.InvariantCulture); break;
                case RuleKind.Desktop: case RuleKind.Program: case RuleKind.Network: case RuleKind.FileExists: value = _value.Text.Trim(); ok = value.Length > 0; break;
            }
            if (!ok) { Dialogs.Error(this, L.T("RuleIncomplete")); e.Cancel = true; return; }
            _rule.Kind = Kind; _rule.Value = value; _rule.Not = _not.Checked;
            _rule.Days = Kind == RuleKind.Time ? days : 0x7F;
        }

        private static string KindName(RuleKind kind)
        {
            switch (kind)
            {
                case RuleKind.Time: return L.T("RuleTime");
                case RuleKind.Program: return L.T("RuleProgram");
                case RuleKind.Network: return L.T("RuleNetwork");
                case RuleKind.Monitors: return L.T("RuleMonitors");
                case RuleKind.RemoteDesktop: return L.T("RuleRemote");
                case RuleKind.Battery: return L.T("RuleBattery");
                case RuleKind.Desktop: return L.T("RuleDesktop");
                default: return L.T("RuleFile");
            }
        }

        public static string Describe(DockRule r)
        {
            string text = KindName(r.Kind);
            if (r.Kind == RuleKind.Time)
            {
                string[] names = L.Culture.DateTimeFormat.AbbreviatedDayNames;
                string days = r.Days == 0x7F ? "" : string.Join(" ", Enumerable.Range(1, 7).Select(i => i % 7).Where(d => (r.Days & (1 << d)) != 0).Select(d => names[d])) + " ";
                text = days + r.Value.Replace("-", " – ");
            }
            else if (r.Value.Length > 0) text += ": " + r.Value;
            return r.Not ? L.T("RuleNotShort", text) : text;
        }
    }

    /// <summary>Ablauf bearbeiten: Schritte, Reihenfolge und Pausen.</summary>
    internal sealed class SequenceForm : Form
    {
        private readonly DockItem _item;
        private readonly List<DockItem> _steps;
        private readonly TextBox _name = new TextBox { Width = 330 };
        private readonly ListView _list = new ListView { Width = 430, Height = 210, View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false, HeaderStyle = ColumnHeaderStyle.None };
        private readonly NumericUpDown _delay = new NumericUpDown { Minimum = 0, Maximum = 600, Width = 64, Enabled = false };
        private readonly CheckBox _skip = new Toggle { Text = L.T("SeqSkipRunning"), AutoSize = true };
        private readonly TextBox _icon = new TextBox { Width = 330 };
        private readonly IconLoader _icons;
        private readonly PlaceBox _place = new PlaceBox { Enabled = false };
        private bool _loading;

        public SequenceForm(DockItem item, IEnumerable<DockItem> dock, IconLoader icons)
        {
            _item = item;
            _icons = icons;
            _steps = item.Children.Select(c => c.Copy()).ToList();
            Dialogs.Setup(this, L.T("SequenceTitle"));
            SuspendLayout();
            _name.Text = item.Name; _skip.Checked = !item.StartAgain; _icon.Text = item.IconPath;
            _list.Columns.Add("", 180);
            _list.Columns.Add("", 160);
            _list.Columns.Add("", 70, HorizontalAlignment.Right);
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(Labeled(L.T("Name"), _name));
            t.Controls.Add(new Label { Text = L.T("SequenceHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(430, 0), Margin = new Padding(3, 6, 3, 6) });
            t.Controls.Add(_list);

            var row = Labeled(L.T("SeqPauseBefore"), _delay);
            row.Controls.Add(Small("↑", () => MoveBy(-1))); row.Controls.Add(Small("↓", () => MoveBy(1))); row.Controls.Add(Small("✕", Delete));
            t.Controls.Add(row);
            t.Controls.Add(Labeled(L.T("WindowPlace"), _place));

            row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            List<DockItem> from = dock.Where(d => d.Kind == ItemKind.Shortcut || d.Kind == ItemKind.LiveFolder || d.Kind == ItemKind.System && !SystemActions.NeedsQuestion(d.Target)).ToList();
            var fromDock = Wide(L.T("SeqFromDock"), null);
            var menu = new ContextMenuStrip();
            ThemedControls.Style(menu);
            foreach (DockItem d in from) menu.Items.Add(d.Name.Replace("&", "&&"), null, (s, e) => Add(d.Copy()));
            fromDock.Enabled = from.Count > 0;
            fromDock.Click += (s, e) => menu.Show(fromDock, new Point(0, fromDock.Height));
            Disposed += (s, e) => menu.Dispose();
            row.Controls.Add(fromDock);
            row.Controls.Add(Wide(L.T("SeqApp"), AddApps));
            row.Controls.Add(Wide(L.T("SeqFile"), AddFiles));
            t.Controls.Add(row);
            t.Controls.Add(Wide(L.T("SeqCapture"), CaptureWindows));
            _skip.Margin = new Padding(3, 10, 3, 4);
            t.Controls.Add(_skip);
            row = Labeled(L.T("CustomIcon"), _icon); _icon.Width = 260;
            row.Controls.Add(Small("…", () => { string icon = Dialogs.PickIcon(this, _item); if (icon != null) _icon.Text = icon; }));
            t.Controls.Add(row);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            _list.SelectedIndexChanged += (s, e) => { _loading = true; _delay.Enabled = Index >= 0; if (Index >= 0) _delay.Value = Math.Clamp(_steps[Index].Delay, 0, 600); _place.Enabled = Index >= 0 && CanPlace(_steps[Index]); _place.Place = Index >= 0 ? _steps[Index].Place : null; _loading = false; };
            _place.Changed += () => { if (_loading || Index < 0) return; _steps[Index].Place = _place.Place; _list.Items[Index].SubItems[1].Text = PlaceOf(_steps[Index]); };
            _delay.ValueChanged += (s, e) => { if (_loading || Index < 0) return; _steps[Index].Delay = (int)_delay.Value; _list.Items[Index].SubItems[2].Text = Pause(_steps[Index]); };
            Fill(-1);
        }

        private int Index => _list.SelectedIndices.Count == 0 ? -1 : _list.SelectedIndices[0];
        private static bool CanPlace(DockItem step) { return step.Kind == ItemKind.Shortcut && !step.IsUrl; }
        private static string PlaceOf(DockItem step) { return step.Place == null ? "" : step.Place.Describe(); }

        /// <summary>Den ganzen Arbeitsplatz übernehmen: alles, was gerade offen ist, mit seinem Platz.</summary>
        private void CaptureWindows()
        {
            foreach (DockItem step in WindowPlacer.Capture())
            {
                DockItem same = _steps.FirstOrDefault(s => string.Equals(s.ExpandedTarget, step.ExpandedTarget, StringComparison.OrdinalIgnoreCase));
                if (same != null) same.Place = step.Place; else _steps.Add(step);
            }
            Fill(_steps.Count - 1);
        }

        private static string Pause(DockItem step) { return step.Delay == 0 ? "–" : L.T("SeqSeconds", step.Delay); }

        private static FlowLayoutPanel Labeled(string caption, Control input)
        {
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 3, 0, 3) };
            row.Controls.Add(Dialogs.Caption(caption)); row.Controls.Add(input);
            return row;
        }

        private static Button Small(string text, Action click) { var b = new Button { Text = text, Width = 34, Height = 27, Margin = new Padding(6, 1, 0, 0) }; b.Click += (s, e) => click(); return b; }
        private static Button Wide(string text, Action click) { var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(120, 28), Margin = new Padding(3, 3, 4, 3) }; if (click != null) b.Click += (s, e) => click(); return b; }

        private void Fill(int select)
        {
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (DockItem s in _steps) _list.Items.Add(new ListViewItem(new[] { s.Name, PlaceOf(s), Pause(s) }));
            _list.EndUpdate();
            if (select >= 0 && select < _steps.Count) { _list.Items[select].Selected = true; _list.EnsureVisible(select); }
            else _delay.Enabled = _place.Enabled = false;
        }

        private void Add(DockItem step) { _steps.Add(step); Fill(_steps.Count - 1); }

        private void AddApps()
        {
            using (var form = new AppPickerForm(_icons))
                if (form.ShowDialog(this) == DialogResult.OK) foreach (DockItem app in form.SelectedItems) Add(app.Copy());
        }

        private void AddFiles()
        {
            using (var dialog = new OpenFileDialog { Title = L.T("AddFile"), Multiselect = true, DereferenceLinks = false, Filter = L.T("FilterAll") + "|*.*" })
                if (dialog.ShowDialog(this) == DialogResult.OK) foreach (string file in dialog.FileNames) Add(ItemFactory.FromFile(file));
        }

        private void MoveBy(int step)
        {
            int from = Index, to = from + step;
            if (from < 0 || to < 0 || to >= _steps.Count) return;
            DockItem s = _steps[from];
            _steps.RemoveAt(from); _steps.Insert(to, s);
            Fill(to);
        }

        private void Delete() { int i = Index; if (i < 0) return; _steps.RemoveAt(i); Fill(Math.Min(i, _steps.Count - 1)); }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            if (_steps.Count == 0) { Dialogs.Error(this, L.T("SeqEmpty")); e.Cancel = true; return; }
            _item.Name = _name.Text.Trim().Length == 0 ? L.T("Sequence") : _name.Text.Trim();
            _item.Children = _steps;
            _item.StartAgain = !_skip.Checked;
            _item.IconPath = _icon.Text.Trim().Length == 0 ? null : _icon.Text.Trim();
        }
    }
}
