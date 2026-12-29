using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Symbole, die nur unter bestimmten Bedingungen erscheinen. Ausgewertet wird im Hintergrund zusammen mit den Bedingungen der Docks.</summary>
    internal static class ItemRules
    {
        private static volatile HashSet<DockItem> _hidden = new HashSet<DockItem>();
        /// <summary>Kommt aus einem Hintergrund-Thread.</summary>
        public static event Action Changed;
        /// <summary>Gesetzt von TrayApp: gleich neu auswerten.</summary>
        public static Action Refresh;

        public static bool Hides(DockItem item) { return _hidden.Contains(item); }
        public static bool HasRules(DockItem item) { return item.Rules != null && item.Rules.Count > 0; }

        public static List<DockItem> With(DockConfig config)
        {
            var found = new List<DockItem>();
            void Walk(DockItem i) { if (HasRules(i)) found.Add(i); foreach (DockItem c in i.Children.ToArray()) Walk(c); }
            foreach (DockItem root in config.Roots.ToArray()) Walk(root);
            return found;
        }

        public static void Decide(List<DockItem> items, Surroundings now)
        {
            var hidden = new HashSet<DockItem>(items.Where(i => !Matches(i, now)));
            if (hidden.SetEquals(_hidden)) return;
            _hidden = hidden;
            Changed?.Invoke();
        }

        internal static bool Matches(DockItem i, Surroundings now) { DockRule[] rules = i.Rules.ToArray(); return rules.Length == 0 || (i.RulesAll ? rules.All(r => r.Matches(now)) : rules.Any(r => r.Matches(now))); }
    }

    /// <summary>Wann ein Symbol erscheint.</summary>
    internal sealed class ItemRulesForm : Form
    {
        private readonly List<DockRule> _rules;
        private readonly ListBox _list = new ListBox { Width = 360, Height = 120, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
        private readonly ComboBox _mode = new ComboBox { Width = 360, DropDownStyle = ComboBoxStyle.DropDownList };

        public ItemRulesForm(DockItem item)
        {
            _rules = (item.Rules ?? new List<DockRule>()).Select(r => r.Clone()).ToList();
            Dialogs.Setup(this, L.T("ItemRulesTitle", item.Name));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = L.T("ItemRulesHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(360, 0), Margin = new Padding(3, 2, 3, 8) });
            _mode.Items.AddRange(new object[] { L.T("RulesAny"), L.T("RulesAll") });
            _mode.SelectedIndex = item.RulesAll ? 1 : 0;
            t.Controls.Add(_mode);
            t.Controls.Add(_list);
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            Button Small(string text, Action click) { var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(100, 28) }; b.Click += (s, e) => click(); row.Controls.Add(b); return b; }
            Small(L.T("RuleAdd"), () => Edit(null));
            Button edit = Small(L.T("ChangeFolder"), () => Edit(_rules[_list.SelectedIndex])), remove = Small(L.T("Remove"), () => { _rules.RemoveAt(_list.SelectedIndex); Fill(); });
            t.Controls.Add(row);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            _list.SelectedIndexChanged += (s, e) => edit.Enabled = remove.Enabled = _list.SelectedIndex >= 0;
            _list.DoubleClick += (s, e) => { if (_list.SelectedIndex >= 0) Edit(_rules[_list.SelectedIndex]); };
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Fill();
            edit.Enabled = remove.Enabled = _list.SelectedIndex >= 0;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            FormClosing += (s, e) => { if (DialogResult == DialogResult.OK) { item.Rules = _rules; item.RulesAll = _mode.SelectedIndex == 1; } };
        }

        private void Fill()
        {
            _list.Items.Clear();
            _list.Items.AddRange(_rules.Select(r => (object)RuleForm.Describe(r)).ToArray());
            if (_list.Items.Count > 0) _list.SelectedIndex = _list.Items.Count - 1;
        }

        private void Edit(DockRule rule)
        {
            DockRule work = rule == null ? new DockRule { Value = "08:00-17:00", Days = 0x3E } : rule.Clone();
            using (var form = new RuleForm(work)) if (form.ShowDialog(this) != DialogResult.OK) return;
            if (rule == null) _rules.Add(work); else _rules[_rules.IndexOf(rule)] = work;
            Fill();
        }
    }
}
