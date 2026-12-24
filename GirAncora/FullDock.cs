using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>"Dein Dock wird voll": gruppieren, Kreis vergrößern oder so lassen.</summary>
    internal sealed class FullDockForm : Form
    {
        public enum Answer { Leave, Group, Enlarge }
        public Answer Result { get; private set; } = Answer.Leave;

        public FullDockForm(int count, bool canEnlarge)
        {
            Dialogs.Setup(this, L.T("FullTitle"));
            SuspendLayout();
            TableLayoutPanel table = Dialogs.Table(1);
            table.Controls.Add(new Label { Text = L.T("FullText", count), AutoSize = true, MaximumSize = new Size(400, 0), Margin = new Padding(3, 4, 3, 12) });
            AddChoice(table, L.T("FullGroup"), Answer.Group, true);
            if (canEnlarge) AddChoice(table, L.T("FullEnlarge"), Answer.Enlarge, false);
            Button leave = AddChoice(table, L.T("FullLeave"), Answer.Leave, false);
            CancelButton = leave;
            Controls.Add(table);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
        }

        private Button AddChoice(TableLayoutPanel table, string text, Answer answer, bool primary)
        {
            var button = new Button { Text = text, Width = 400, Height = 36, Margin = new Padding(3, 0, 3, 8), DialogResult = primary ? DialogResult.OK : DialogResult.Cancel };
            button.Click += (s, e) => { Result = answer; Close(); };
            table.Controls.Add(button);
            if (primary) AcceptButton = button;
            return button;
        }
    }

    /// <summary>Einträge auswählen, die in eine neue Gruppe wandern; zusammengehörige sind schon angekreuzt.</summary>
    internal sealed class GroupForm : Form
    {
        private readonly TextBox _name = new TextBox { Width = 300 };
        private readonly CheckedListBox _list = new CheckedListBox { Width = 400, Height = 300, CheckOnClick = true, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
        private readonly List<DockItem> _items;

        public string GroupName => _name.Text.Trim();
        public List<DockItem> Chosen => _list.CheckedIndices.Cast<int>().Select(i => _items[i]).ToList();

        public GroupForm(List<DockItem> items)
        {
            _items = items;
            Dialogs.Setup(this, L.T("GroupTitle"));
            SuspendLayout();
            KeyValuePair<string, List<DockItem>> idea = Suggest(items);
            _name.Text = idea.Key;
            foreach (DockItem item in items) _list.Items.Add(item.Name, idea.Value.Contains(item));
            TableLayoutPanel table = Dialogs.Table(1);
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            row.Controls.Add(Dialogs.Caption(L.T("Name"))); row.Controls.Add(_name);
            table.Controls.Add(row);
            table.Controls.Add(new Label { Text = L.T("GroupHint"), AutoSize = true, Margin = new Padding(3, 8, 3, 4) });
            table.Controls.Add(_list);
            Controls.Add(table);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK || Chosen.Count >= 2) return;
            Dialogs.Error(this, L.T("GroupNeedsTwo"));
            e.Cancel = true;
        }

        /// <summary>Größte Sorte, die noch etwas im Dock übrig lässt.</summary>
        private static KeyValuePair<string, List<DockItem>> Suggest(List<DockItem> items)
        {
            string[] tools = { "regedit.exe", "control.exe", "mmc.exe", "servermanager.exe", "taskmgr.exe", "cmd.exe", "powershell.exe", "mstsc.exe" };
            string Sort(DockItem i)
            {
                string target = i.ExpandedTarget, file = target.Substring(target.LastIndexOf('\\') + 1).ToLowerInvariant(), ext = Path.GetExtension(file);
                if (i.Kind == ItemKind.Group) return "";
                if (i.Kind == ItemKind.LiveFolder) return L.T("SortFolders");
                if (i.IsUrl || ext == ".url") return L.T("SortWeb");
                if (ext == ".msc" || ext == ".cpl" || tools.Contains(file) || target.IndexOf("WindowsTerminal", StringComparison.OrdinalIgnoreCase) >= 0) return L.T("SortTools");
                if (ext == ".exe" || ext == ".lnk" || target.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)) return "";
                return L.T("SortDocuments");
            }
            IGrouping<string, DockItem> best = items.GroupBy(Sort).Where(g => g.Key.Length > 0 && g.Count() >= 2 && g.Count() < items.Count).OrderByDescending(g => g.Count()).FirstOrDefault();
            return best == null ? KeyValuePair.Create(L.T("NewGroup"), new List<DockItem>()) : KeyValuePair.Create(best.Key, best.ToList());
        }
    }
}
