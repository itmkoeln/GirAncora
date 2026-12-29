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

        internal static bool Matches(DockItem i, Surroundings now) { DockRule[] rules = i.Rules.ToArray(); return rules.Length == 0 || DockRule.Hold(rules, i.RulesAll, now); }
    }

    /// <summary>Wann ein Symbol erscheint.</summary>
    internal sealed class ItemRulesForm : Form
    {
        private readonly List<DockRule> _rules;

        public ItemRulesForm(DockItem item)
        {
            _rules = (item.Rules ?? new List<DockRule>()).Select(r => r.Clone()).ToList();
            Dialogs.Setup(this, L.T("ItemRulesTitle", item.Name));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = L.T("ItemRulesHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(360, 0), Margin = new Padding(3, 2, 3, 8) });
            bool all = item.RulesAll;
            var box = new RulesBox(360);
            box.Bind(_rules, all, v => all = v);
            t.Controls.Add(box);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            FormClosing += (s, e) => { if (DialogResult == DialogResult.OK) { item.Rules = _rules; item.RulesAll = all; } };
        }
    }
}
