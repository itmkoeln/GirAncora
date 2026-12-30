using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Womit eine Bedingung an die vorige anschließt. Auto: wie unter "eine" oder "alle" gewählt.</summary>
    public enum RuleJoin { Auto, And, Or }
    public enum RuleDo { Quiet, Sequence, Layout }

    /// <summary>"Wenn … dann …" für diesen PC: Nicht stören gilt, solange es zutrifft; Abläufe und Layouts werden nur vorgeschlagen.</summary>
    public class AutoRule
    {
        [XmlAttribute] public string Name { get; set; } = "";
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool Off { get; set; }
        /// <summary>true: alle Bedingungen müssen zutreffen; gilt nur für Bedingungen ohne eigene Verbindung.</summary>
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool All { get; set; }
        [XmlAttribute] public RuleDo Do { get; set; }
        /// <summary>Uid des Ablaufs oder Id des Layouts.</summary>
        [XmlAttribute] public string What { get; set; }
        [XmlElement("When")] public List<DockRule> Rules { get; set; } = new List<DockRule>();

        internal AutoRule Copy() { var c = (AutoRule)MemberwiseClone(); c.Rules = Rules.Select(r => r.Clone()).ToList(); return c; }
    }

    internal static class AutoRules
    {
        private sealed class State { public bool On; public int Steady; public DateTime Offered; }
        private static readonly Dictionary<AutoRule, State> States = new Dictionary<AutoRule, State>();
        private static volatile string _quiet;

        public static List<AutoRule> All => LocalState.Current.AutoRules;
        /// <summary>Name der Regel, die gerade für Ruhe sorgt; sonst null.</summary>
        public static string QuietBy => _quiet;
        /// <summary>Kommt aus einem Hintergrund-Thread.</summary>
        public static Action<AutoRule> Offer;

        public static AutoRule[] Active() { return All.ToArray().Where(r => !r.Off && r.Rules.Count > 0).ToArray(); }

        /// <summary>
        /// Im Takt des DockSwitchers. Eine Regel zählt erst, wenn sie zweimal nacheinander zutrifft, und schlägt frühestens nach zehn Minuten
        /// erneut etwas vor; sonst käme bei wackeligem WLAN ein Hinweis nach dem anderen.
        /// </summary>
        public static void Decide(AutoRule[] rules, Surroundings now)
        {
            foreach (AutoRule gone in States.Keys.Where(k => !rules.Contains(k)).ToList()) States.Remove(gone);
            string quiet = null;
            foreach (AutoRule r in rules)
            {
                if (!States.TryGetValue(r, out State s)) States[r] = s = new State();
                bool holds = DockRule.Hold(r.Rules.ToArray(), r.All, now);
                s.Steady = holds == s.On ? 0 : s.Steady + 1;
                if (s.Steady >= 2)
                {
                    s.On = holds; s.Steady = 0;
                    if (holds && r.Do != RuleDo.Quiet && DateTime.UtcNow - s.Offered > TimeSpan.FromMinutes(10)) { s.Offered = DateTime.UtcNow; Offer?.Invoke(r); }
                }
                if (s.On && r.Do == RuleDo.Quiet) quiet = quiet ?? (r.Name.Length > 0 ? r.Name : L.T("AutoRules"));
            }
            _quiet = quiet;
        }
    }

    /// <summary>Bedingungen samt Verbindung; dieselbe Bedienung für Docks, Symbole und Regeln.</summary>
    internal sealed class RulesBox : FlowLayoutPanel
    {
        private readonly ComboBox _mode;
        private readonly ListBox _list;
        private readonly Button _edit, _remove, _join;
        private List<DockRule> _rules = new List<DockRule>();
        private Action<bool> _setAll = all => { };
        private bool _loading;
        private readonly RuleKind[] _kinds;

        public RulesBox(int width, RuleKind[] kinds = null)
        {
            _kinds = kinds;
            AutoSize = true; FlowDirection = FlowDirection.TopDown; WrapContents = false; Margin = Padding.Empty;
            _mode = new ComboBox { Width = width, DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = L.T("DockWhen") };
            _mode.Items.AddRange(new object[] { L.T("RulesAny"), L.T("RulesAll"), L.T("RulesMixed") });
            _list = new ListBox { Width = width, Height = 116, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle, HorizontalScrollbar = true, AccessibleName = L.T("DockWhen") };
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            Button Small(string text, int least, Action click) { var b = new Button { Text = text, AutoSize = least > 40, MinimumSize = new Size(least, 27), Size = new Size(least, 27), Margin = new Padding(3, 3, 1, 3) }; b.Click += (s, e) => click(); row.Controls.Add(b); return b; }
            Small(L.T("RuleAdd"), 100, () => Edit(null));
            _edit = Small(L.T("ChangeFolder"), 80, () => { if (_list.SelectedIndex >= 0) Edit(_rules[_list.SelectedIndex]); });
            _join = Small(L.T("RuleAnd") + " / " + L.T("RuleOr"), 80, Switch);
            _remove = Small("✕", 30, () => { int i = _list.SelectedIndex; if (i < 0) return; _rules.RemoveAt(i); Fill(Math.Min(i, _rules.Count - 1)); });
            _remove.AccessibleName = L.T("Remove");
            Controls.Add(_mode); Controls.Add(_list); Controls.Add(row);
            _mode.SelectedIndexChanged += (s, e) => { if (!_loading) ChooseMode(); };
            _list.SelectedIndexChanged += (s, e) => Enable();
            _list.DoubleClick += (s, e) => { if (_list.SelectedIndex >= 0) Edit(_rules[_list.SelectedIndex]); };
        }

        private bool Mixed => _mode.SelectedIndex == 2;

        /// <summary>Die Liste wird unmittelbar geändert.</summary>
        public void Bind(List<DockRule> rules, bool all, Action<bool> setAll)
        {
            _rules = rules; _setAll = setAll;
            _loading = true;
            _mode.SelectedIndex = rules.Any(r => r.Join != RuleJoin.Auto) ? 2 : all ? 1 : 0;
            _loading = false;
            Fill(rules.Count - 1);
        }

        private void ChooseMode()
        {
            if (Mixed) foreach (DockRule r in _rules) { if (r.Join == RuleJoin.Auto) r.Join = RuleJoin.And; }
            else { foreach (DockRule r in _rules) r.Join = RuleJoin.Auto; _setAll(_mode.SelectedIndex == 1); }
            Fill(_list.SelectedIndex);
        }

        private void Switch()
        {
            int i = _list.SelectedIndex;
            if (i < 1) return;
            _rules[i].Join = _rules[i].Join == RuleJoin.Or ? RuleJoin.And : RuleJoin.Or;
            Fill(i);
        }

        private void Fill(int select)
        {
            _list.Items.Clear();
            for (int i = 0; i < _rules.Count; i++)
            {
                string text = RuleForm.Describe(_rules[i]);
                // Und bindet stärker: Was zusammengehört, steht eingerückt untereinander.
                if (Mixed && i > 0) text = _rules[i].Join == RuleJoin.Or ? L.T("RuleOr") + "  " + text : "      " + L.T("RuleAnd") + "  " + text;
                _list.Items.Add(text);
            }
            _list.SelectedIndex = Math.Min(select, _rules.Count - 1);
            Enable();
        }

        private void Enable() { _edit.Enabled = _remove.Enabled = _list.SelectedIndex >= 0; _join.Visible = Mixed; _join.Enabled = _list.SelectedIndex > 0; }

        private void Edit(DockRule rule)
        {
            DockRule work = rule == null ? new DockRule { Value = "08:00-17:00", Days = 0x3E, Join = Mixed ? RuleJoin.And : RuleJoin.Auto } : rule.Clone();
            using (var form = new RuleForm(work, _kinds)) if (form.ShowDialog(FindForm()) != DialogResult.OK) return;
            int at = rule == null ? _rules.Count : _rules.IndexOf(rule);
            if (rule == null) _rules.Add(work); else _rules[at] = work;
            Fill(at);
        }
    }

    /// <summary>Regeln anlegen und ändern: links die Liste, rechts "wenn" und "dann".</summary>
    internal sealed class AutoRulesForm : Form
    {
        private sealed class Target { public RuleDo Do; public string What, Text; public DockItem Item; public override string ToString() { return Text; } }

        private readonly List<AutoRule> _rules = AutoRules.All.Select(r => r.Copy()).ToList();
        private readonly ListBox _list = new ListBox { Width = 170, Height = 300, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle, AccessibleName = L.T("AutoRules") };
        private readonly TextBox _name = new TextBox { Width = 330 };
        private readonly RulesBox _when = new RulesBox(330);
        private readonly ComboBox _then = new ComboBox { Width = 330, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly CheckBox _on = new Toggle { Text = L.T("AutoRuleOn"), AutoSize = true, Margin = new Padding(3, 10, 3, 3) };
        private readonly FlowLayoutPanel _right;
        private readonly Button _remove;
        private bool _loading;

        private AutoRule Rule => _list.SelectedIndex < 0 ? null : _rules[_list.SelectedIndex];

        public AutoRulesForm(IEnumerable<DockItem> sequences, DockItem timed = null)
        {
            Dialogs.Setup(this, L.T("AutoRules"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(2);
            var left = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0, 0, 14, 0) };
            left.Controls.Add(_list);
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            Button Small(string text, int least, Action click) { var b = new Button { Text = text, AutoSize = least > 40, MinimumSize = new Size(least, 27), Size = new Size(least, 27), Margin = new Padding(3, 3, 1, 3) }; b.Click += (s, e) => click(); row.Controls.Add(b); return b; }
            Small(L.T("AutoRuleNew"), 100, Add);
            _remove = Small("✕", 30, () => { int i = _list.SelectedIndex; if (i < 0) return; _rules.RemoveAt(i); Fill(Math.Min(i, _rules.Count - 1)); });
            _remove.AccessibleName = L.T("Remove");
            left.Controls.Add(row);
            t.Controls.Add(left, 0, 0);

            _right = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = Padding.Empty, MinimumSize = new Size(340, 320) };
            Label Head(string text) => new Label { Text = text, AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold), Margin = new Padding(3, 8, 3, 2) };
            _right.Controls.Add(Head(L.T("Name"))); _right.Controls.Add(_name);
            _right.Controls.Add(Head(L.T("AutoRuleWhen"))); _right.Controls.Add(_when);
            _right.Controls.Add(Head(L.T("AutoRuleThen"))); _right.Controls.Add(_then);
            _right.Controls.Add(_on);
            t.Controls.Add(_right, 1, 0);
            var hint = new Label { Text = L.T("AutoRulesHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(530, 0), Margin = new Padding(3, 10, 3, 2) };
            t.Controls.Add(hint, 0, 1); t.SetColumnSpan(hint, 2);

            if (Quiet.Offered) _then.Items.Add(new Target { Do = RuleDo.Quiet, Text = L.T("AutoDoQuiet") });
            foreach (DockItem s in sequences) _then.Items.Add(new Target { Do = RuleDo.Sequence, What = s.Uid, Item = s, Text = L.T("Sequence") + ": " + s.Name });
            foreach (WindowLayout l in Layouts.Active) _then.Items.Add(new Target { Do = RuleDo.Layout, What = l.Id, Text = L.T("AutoDoLayout") + ": " + l.Name });

            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);

            _name.TextChanged += (s, e) => { if (_loading || Rule == null) return; Rule.Name = _name.Text; _loading = true; _list.Items[_list.SelectedIndex] = Title(Rule); _loading = false; };
            _then.SelectedIndexChanged += (s, e) => { if (_loading || Rule == null || !(_then.SelectedItem is Target to)) return; if (to.Item != null) to.What = to.Item.Uid = to.Item.Uid ?? Guid.NewGuid().ToString("N").Substring(0, 10); Rule.Do = to.Do; Rule.What = to.What; };
            _on.CheckedChanged += (s, e) => { if (_loading || Rule == null) return; Rule.Off = !_on.Checked; };
            _list.SelectedIndexChanged += (s, e) => { if (!_loading) ShowRule(); };
            FormClosing += Closing;
            if (timed != null)
            {
                // Vorbereitet: werktags um acht; Uhrzeit und Tage lassen sich gleich ändern
                timed.Uid = timed.Uid ?? Guid.NewGuid().ToString("N").Substring(0, 12);
                int there = _rules.FindIndex(r => r.Do == RuleDo.Sequence && r.What == timed.Uid && r.Rules.Any(x => x.Kind == RuleKind.Time));
                if (there < 0) { _rules.Add(new AutoRule { Name = timed.Name, All = true, Do = RuleDo.Sequence, What = timed.Uid, Rules = { new DockRule { Kind = RuleKind.Time, Value = "08:00-08:15", Days = 0x3E } } }); there = _rules.Count - 1; }
                Fill(there);
                return;
            }
            Fill(_rules.Count > 0 ? 0 : -1);
        }

        private static string Title(AutoRule r) { return r.Name.Trim().Length > 0 ? r.Name : "–"; }

        private void Fill(int select)
        {
            _loading = true;
            _list.Items.Clear();
            _list.Items.AddRange(_rules.Select(r => (object)Title(r)).ToArray());
            _list.SelectedIndex = select;
            _loading = false;
            ShowRule();
        }

        private void Add()
        {
            var rule = new AutoRule { Name = L.T("AutoRuleName", _rules.Count + 1), All = true };
            if (_then.Items.Count > 0 && _then.Items[0] is Target first && first.Item == null) { rule.Do = first.Do; rule.What = first.What; }
            else rule.Do = RuleDo.Sequence;
            _rules.Add(rule);
            Fill(_rules.Count - 1);
            _name.Focus(); _name.SelectAll();
        }

        private void ShowRule()
        {
            _right.Visible = _remove.Enabled = Rule != null;
            if (Rule == null) return;
            _loading = true;
            AutoRule rule = Rule;
            _name.Text = rule.Name; _on.Checked = !rule.Off;
            _when.Bind(rule.Rules, rule.All, all => rule.All = all);
            _then.SelectedIndex = _then.Items.Cast<Target>().ToList().FindIndex(x => x.Do == rule.Do && (rule.Do == RuleDo.Quiet || x.What != null && x.What == rule.What));
            _loading = false;
        }

        private new void Closing(object sender, FormClosingEventArgs e)
        {
            if (DialogResult != DialogResult.OK) return;
            AutoRule bad = _rules.Find(r => !r.Off && (r.Rules.Count == 0 || r.Do != RuleDo.Quiet && r.What == null));
            if (bad != null) { _list.SelectedIndex = _rules.IndexOf(bad); Dialogs.Error(this, L.T("AutoRuleIncomplete", Title(bad))); e.Cancel = true; return; }
            LocalState.Current.AutoRules = _rules;
            LocalState.Current.Save();
        }
    }

    /// <summary>
    /// Ablauf vormachen: merkt sich, welche Programme der Reihe nach aufgehen und wo ihre Fenster am Ende liegen.
    /// Tasten, Klicks, Dateien und Webseiten werden nicht aufgezeichnet.
    /// </summary>
    internal sealed class RecorderForm : MiniForm
    {
        private sealed class Step { public DockItem Item; public IntPtr Window; public DateTime At; }

        private static DockForm _for;
        private readonly HashSet<IntPtr> _known;
        private readonly List<Step> _steps = new List<Step>();
        private readonly ListBox _list = new ListBox { Width = 330, Height = 130, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle, AccessibleName = L.T("RecordTitle") };
        private readonly System.Windows.Forms.Timer _look = new System.Windows.Forms.Timer { Interval = 700 };
        private readonly Button _done;
        private bool _missed;

        public static void Begin(DockForm dock) { _for = dock; Open<RecorderForm>(); }

        public RecorderForm() : base(L.T("RecordTitle"))
        {
            TopMost = true;
            _known = new HashSet<IntPtr>(AppWindows.All().Select(w => w.Handle));
            T.Controls.Add(Hint(L.T("RecordHint"), 330));
            T.Controls.Add(_list);
            T.Controls.Add(Row(_done = Btn(L.T("RecordDone"), Done), Btn(L.T("Cancel"), Close)));
            _done.Enabled = false;
            Finish();
            _look.Tick += (s, e) => Look();
            _look.Start();
            FormClosed += (s, e) => _look.Dispose();
        }

        private void Look()
        {
            var open = new HashSet<IntPtr>();
            foreach (AppWindow w in AppWindows.All())
            {
                open.Add(w.Handle);
                if (!_known.Add(w.Handle)) continue;
                DockItem item = null;
                try { item = AppWindows.ItemOf(w.Handle); }
                catch (Exception ex) { ErrorLog.Write(ex); } // Programm schon wieder beendet
                if (item == null) { _missed = true; continue; }
                Step same = _steps.Find(s => string.Equals(s.Item.ExpandedTarget, item.ExpandedTarget, StringComparison.OrdinalIgnoreCase));
                // Startbild und Hauptfenster sind dasselbe Programm: der erste Zeitpunkt, das letzte Fenster
                if (same != null) same.Window = w.Handle; else _steps.Add(new Step { Item = item, Window = w.Handle, At = DateTime.UtcNow });
            }
            _known.RemoveWhere(h => !open.Contains(h)); // Windows vergibt Nummern neu
            string[] now = _steps.Where(s => open.Contains(s.Window)).Select((s, i) => (i + 1) + ".  " + s.Item.Name).Concat(_missed ? new[] { "(" + L.T("RecordMissed") + ")" } : new string[0]).ToArray();
            if (!now.SequenceEqual(_list.Items.Cast<string>())) { _list.Items.Clear(); _list.Items.AddRange(now); }
            _done.Enabled = _steps.Any(s => open.Contains(s.Window));
        }

        /// <summary>Ganze Sekunden zwischen den Programmen; vor dem ersten keine.</summary>
        internal static int[] Pauses(IReadOnlyList<DateTime> at) { return at.Select((t, i) => i == 0 ? 0 : (int)Math.Max(0, Math.Min(600, Math.Round((t - at[i - 1]).TotalSeconds)))).ToArray(); }

        private void Done()
        {
            _look.Stop();
            Look();
            var open = new HashSet<IntPtr>(AppWindows.All().Select(w => w.Handle));
            List<Step> steps = _steps.Where(s => open.Contains(s.Window)).ToList();
            if (steps.Count == 0) { _look.Start(); return; }
            int[] pauses = Pauses(steps.Select(s => s.At).ToList());
            if (pauses.Any(p => p >= 2))
            {
                int answer = ChoiceForm.Ask(this, L.T("RecordTitle"), L.T("RecordPauses"), L.T("RecordNoPauses"), L.T("RecordWithPauses"), L.T("Cancel"));
                if (answer < 0 || answer == 2) { _look.Start(); return; }
                if (answer == 1) for (int i = 0; i < steps.Count; i++) steps[i].Item.Delay = pauses[i];
            }
            foreach (Step s in steps) s.Item.Place = WindowPlacer.Read(s.Window);
            DockForm dock = _for;
            Close();
            if (dock != null && !dock.IsDisposed) dock.TakeRecorded(new DockItem { Kind = ItemKind.Sequence, Name = L.T("Sequence"), Children = steps.Select(s => s.Item).ToList() });
        }
    }

    internal sealed partial class DockForm
    {
        internal void TakeRecorded(DockItem sequence) { AddNew(sequence, ""); }

        private List<DockItem> Sequences => _config.Roots.SelectMany(AllItems).Where(i => i.Kind == ItemKind.Sequence).ToList();

        private void EditAutoRules() { EditAutoRules(null); }
        /// <summary>timed: Ablauf, der zu einer Uhrzeit vorgeschlagen werden soll.</summary>
        private void EditAutoRules(DockItem timed)
        {
            bool ok = false;
            RunDialog(() => { using (var form = new AutoRulesForm(Sequences, timed)) ok = form.ShowDialog(Visible ? this : null) == DialogResult.OK; });
            if (!ok) return;
            SaveConfig(); // Abläufe haben vielleicht erst jetzt eine Kennung bekommen
            DocksChanged?.Invoke();
        }

        /// <summary>Eine Regel trifft zu: vorschlagen, erst der Klick auf den Hinweis fängt an.</summary>
        internal void OfferRule(AutoRule rule)
        {
            if (GuestMode.On || rule.Off) return;
            WindowLayout layout = rule.Do == RuleDo.Layout ? Layouts.Active.Find(l => l.Id == rule.What) : null;
            DockItem Ablauf() => Sequences.FirstOrDefault(i => i.Uid == rule.What);
            string name = layout?.Name ?? (rule.Do == RuleDo.Sequence ? Ablauf()?.Name : null);
            if (name == null) return; // inzwischen gelöscht
            Quiet.Notice(rule.Name.Length > 0 ? rule.Name : L.T("AutoRules"), layout != null ? L.T("AutoOfferLayout", name) : L.T("AutoOfferSequence", name), () =>
            {
                if (IsDisposed || GuestMode.On) return;
                if (layout != null) ApplyLayout(layout);
                else if (Ablauf() is DockItem now) Activate(now);
            });
        }
    }
}
