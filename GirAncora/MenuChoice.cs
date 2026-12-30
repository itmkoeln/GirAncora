using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>
    /// Selbst zusammengestelltes Rechtsklick-Menü: Reihenfolge und was unter "Mehr" wandert. Gespeichert als Liste der Einträge,
    /// ein Minus davor heißt "unter Mehr". Ohne Angabe bleibt das Menü, wie es ist. Nichts verschwindet ganz, und was eine neue
    /// Version ergänzt, erscheint an seiner gewohnten Stelle.
    /// </summary>
    internal static class MenuChoice
    {
        /// <summary>Einträge am Symbol, in der gewohnten Reihenfolge; die Namen sind die ihrer Texte.</summary>
        private static readonly string[] ItemKeys = { "Open", "AgendaAsRing", "PageAgendaMenu", "StartAll", "SysEmptyBin", "NewWindow", "RunAsAdmin", "AsidePut", "PipMenu", "MoveWindow", "ShowInExplorer", "SpaceMenu", "GadgetSetup", "AddToDock", "MoveToDock",
            "RecentShow", "PlaceRemember", "PlaceForget", "ServerCheck", "ServerPause", "RdpView", "ItemRulesMenu", "GuestAllow", "MiniShow", "LockGroup", "ChangeIcon", "IconMakerMenu", "ItemMoreMenu", "GapLine", "PropertiesMenu", "Remove" };
        private static readonly string[] DockKeys = { "AddMenu", "GroupMenu", "StartAll", "DocksMenu", "MonitorProfileMenu", "Profiles", "LayoutsMenu", "KeepInFront", "KeepBehind", "SettingsMenu", "DataMenu", "HistoryMenu", "HelpMenu", "Hide", "ExitApp" };
        /// <summary>Derselbe Eintrag mit anderem Text.</summary>
        private static readonly Dictionary<string, string> Twins = new Dictionary<string, string> { ["AgendaAsWindow"] = "AgendaAsRing" };

        public static string[] Keys(bool dock) { return dock ? DockKeys : ItemKeys; }
        public static string Of(Settings s, bool dock) { return dock ? s.DockMenu : s.ItemMenu; }
        public static void Set(Settings s, bool dock, string value) { if (dock) s.DockMenu = value; else s.ItemMenu = value; }
        public static string Name(string key) { return L.T(key).TrimEnd('…', '.'); }

        /// <summary>Alle Einträge in der gewählten Reihenfolge; Hidden = unter "Mehr".</summary>
        public static List<(string Key, bool Hidden)> Read(string saved, bool dock)
        {
            string[] all = Keys(dock);
            var list = new List<(string Key, bool Hidden)>();
            foreach (string part in (saved ?? "").Split(','))
            {
                bool hidden = part.StartsWith("-", StringComparison.Ordinal);
                string key = hidden ? part.Substring(1) : part;
                if (all.Contains(key) && !list.Any(x => x.Key == key)) list.Add((key, hidden));
            }
            for (int i = 0; i < all.Length; i++)
                if (!list.Any(x => x.Key == all[i])) list.Insert(i == 0 ? 0 : list.FindIndex(x => x.Key == all[i - 1]) + 1, (all[i], false));
            return list;
        }

        public static string Write(IEnumerable<(string Key, bool Hidden)> list, bool dock)
        {
            List<(string Key, bool Hidden)> all = list.ToList();
            return all.All(x => !x.Hidden) && all.Select(x => x.Key).SequenceEqual(Keys(dock)) ? null : string.Join(",", all.Select(x => (x.Hidden ? "-" : "") + x.Key));
        }

        /// <summary>Zu welchem Text ein Eintrag gehört; null = etwas Besonderes, das immer an seinem Platz bleibt.</summary>
        public static string KeyOf(ToolStripItem item, bool dock)
        {
            if (!(item is ToolStripMenuItem)) return null;
            string text = item.Text.Replace("&&", "&");
            return Keys(dock).FirstOrDefault(k => L.T(k) == text) ?? Twins.FirstOrDefault(t => L.T(t.Key) == text).Value;
        }

        /// <summary>Ordnet ein fertiges Menü um. Besondere Einträge folgen dem, hinter dem sie standen.</summary>
        public static void Arrange(ContextMenuStrip menu, Settings s, bool dock, Action edit)
        {
            string saved = Of(s, dock);
            if (string.IsNullOrEmpty(saved)) return;
            var before = new List<ToolStripItem>();
            var groups = new Dictionary<string, List<ToolStripItem>>();
            List<ToolStripItem> now = before;
            foreach (ToolStripItem item in menu.Items.Cast<ToolStripItem>().ToList())
            {
                if (KeyOf(item, dock) is string key && !groups.ContainsKey(key)) groups[key] = now = new List<ToolStripItem>();
                if (item is ToolStripSeparator && now != before) { menu.Items.Remove(item); item.Dispose(); continue; }
                now.Add(item);
            }
            var hidden = new List<ToolStripItem>();
            menu.SuspendLayout();
            menu.Items.Clear();
            foreach (ToolStripItem i in before) menu.Items.Add(i);
            foreach ((string key, bool under) in Read(saved, dock))
            {
                if (!groups.TryGetValue(key, out List<ToolStripItem> group)) continue;
                if (under) hidden.Add(group[0]);
                foreach (ToolStripItem i in under ? group.Skip(1) : group) menu.Items.Add(i);
            }
            if (menu.Items.Count > 0) menu.Items.Add(new ToolStripSeparator());
            var more = new ToolStripMenuItem(L.T("MenuMore"));
            foreach (ToolStripItem i in hidden) more.DropDownItems.Add(i);
            if (hidden.Count > 0) more.DropDownItems.Add(new ToolStripSeparator());
            more.DropDownItems.Add(new ToolStripMenuItem(L.T("MenuEdit"), null, (o, e) => edit()));
            menu.Items.Add(more);
            menu.ResumeLayout();
        }
    }

    internal sealed partial class DockForm
    {
        private bool _tweak; // Windows Forms löst einen Eintrag auch mit der rechten Taste aus

        /// <summary>Ordnet das Menü und lässt jeden Eintrag per Rechtsklick verschieben.</summary>
        private void OwnMenu(bool dock, Action again)
        {
            _tweak = false;
            if (Policy.Current.IsLocked(dock ? "DockMenu" : "ItemMenu")) { MenuChoice.Arrange(_menu, S, dock, () => { }); return; }
            MenuChoice.Arrange(_menu, S, dock, () => BeginInvoke(new Action(() => EditMenus(dock))));
            void Watch(ToolStripItemCollection items)
            {
                foreach (ToolStripMenuItem item in items.OfType<ToolStripMenuItem>())
                {
                    if (MenuChoice.KeyOf(item, dock) is string key)
                    {
                        item.MouseDown += (s, e) => _tweak = e.Button == MouseButtons.Right;
                        item.MouseLeave += (s, e) => _tweak = false;
                        item.MouseUp += (s, e) => { if (e.Button == MouseButtons.Right) BeginInvoke(new Action(() => TweakEntry(key, dock, again))); };
                    }
                    if (item.Text == L.T("MenuMore")) Watch(item.DropDownItems);
                }
            }
            Watch(_menu.Items);
        }

        private void TweakEntry(string key, bool dock, Action again)
        {
            _menu.Close();
            _tweak = false;
            Point at = Cursor.Position;
            List<(string Key, bool Hidden)> all = MenuChoice.Read(MenuChoice.Of(S, dock), dock);
            int i = all.FindIndex(x => x.Key == key);
            if (i < 0) return;
            void Save(int to, bool hidden)
            {
                all.RemoveAt(i);
                all.Insert(Math.Max(0, Math.Min(all.Count, to)), (key, hidden));
                MenuChoice.Set(S, dock, MenuChoice.Write(all, dock));
                SaveConfig();
                again();
            }
            _menu.Items.Clear();
            _menu.Items.Add(new ToolStripMenuItem(MenuChoice.Name(key).Replace("&", "&&")) { Enabled = false });
            _menu.Items.Add(new ToolStripSeparator());
            if (all[i].Hidden) AddEntry(L.T("MenuShow"), () => Save(i, false));
            else
            {
                AddEntry(L.T("MenuTop"), () => Save(0, false), false, i > 0);
                AddEntry(L.T("MenuUnder"), () => Save(i, true));
            }
            _menu.Items.Add(new ToolStripSeparator());
            AddEntry(L.T("MenuEdit"), () => EditMenus(dock));
            _menuOpen = true;
            ThemedControls.ShowAt(_menu, at);
        }

        internal void EditMenus(bool dock)
        {
            RunDialog(() => { using (var form = new MenuForm(S.ItemMenu, S.DockMenu, dock)) if (form.ShowDialog(Visible ? this : null) == DialogResult.OK) { S.ItemMenu = form.ItemMenu; S.DockMenu = form.DockMenu; SaveConfig(); } });
        }
    }

    /// <summary>Menüs zusammenstellen: Häkchen für oben, ziehen zum Ordnen.</summary>
    internal sealed class MenuForm : Form
    {
        private readonly List<(string Key, bool Hidden)>[] _menus;
        private readonly OrderList _list = new OrderList { Width = 380, Height = 360, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle, CheckOnClick = true, AccessibleName = L.T("MenuTitle") };
        private readonly ComboBox _which = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 380, AccessibleName = L.T("MenuTitle") };
        private bool _filling;

        public string ItemMenu => MenuChoice.Write(_menus[0], false);
        public string DockMenu => MenuChoice.Write(_menus[1], true);
        private List<(string Key, bool Hidden)> Now => _menus[Math.Max(0, _which.SelectedIndex)];

        public MenuForm(string item, string dock, bool showDock)
        {
            _menus = new[] { MenuChoice.Read(item, false), MenuChoice.Read(dock, true) };
            Dialogs.Setup(this, L.T("MenuTitle"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = L.T("MenuHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(380, 0), Margin = new Padding(3, 2, 3, 8) });
            _which.Items.AddRange(new object[] { L.T("MenuOfItem"), L.T("MenuOfDock") });
            t.Controls.Add(_which);
            t.Controls.Add(_list);
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            Button Make(string text, int width, Action click, string name = null) { var b = new Button { Text = text, AutoSize = width == 0, Size = new Size(Math.Max(width, 110), 30), Margin = new Padding(3, 6, 3, 3), AccessibleName = name ?? text }; b.Click += (s, e) => click(); row.Controls.Add(b); return b; }
            Make("▲", 40, () => Move(-1), L.T("MoveUp")); Make("▼", 40, () => Move(1), L.T("MoveDown"));
            Make(L.T("MenuReset"), 0, () => { _menus[_which.SelectedIndex] = MenuChoice.Read(null, _which.SelectedIndex == 1); Fill(0); });
            t.Controls.Add(row);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            _which.SelectedIndexChanged += (s, e) => Fill(0);
            _list.ItemCheck += (s, e) => { if (!_filling) Now[e.Index] = (Now[e.Index].Key, e.NewValue != CheckState.Checked); };
            _list.Moved += MoveTo;
            _which.SelectedIndex = showDock ? 1 : 0;
        }

        private void Fill(int select)
        {
            _filling = true;
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach ((string key, bool hidden) in Now) _list.Items.Add(MenuChoice.Name(key), !hidden);
            _list.EndUpdate();
            _filling = false;
            _list.SelectedIndex = Math.Max(0, Math.Min(_list.Items.Count - 1, select));
        }

        private void Move(int by) { int i = _list.SelectedIndex; if (i >= 0 && i + by >= 0 && i + by < Now.Count) MoveTo(i, i + by); _list.Focus(); }

        private void MoveTo(int from, int to)
        {
            (string, bool) x = Now[from];
            Now.RemoveAt(from);
            Now.Insert(to, x);
            Fill(to);
        }
    }

    /// <summary>Liste mit Häkchen, deren Zeilen sich ziehen lassen; Alt+Pfeil geht auch.</summary>
    internal sealed class OrderList : CheckedListBox
    {
        private int _from = -1, _to = -1;
        private Point _down;
        private bool _drag;
        private List<int> _checks; // Stand vor dem Klick: Ziehen soll kein Häkchen ändern
        public event Action<int, int> Moved;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x201) _checks = CheckedIndices.Cast<int>().ToList(); // linke Taste gedrückt
            base.WndProc(ref m);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _from = e.Button == MouseButtons.Left ? IndexFromPoint(e.Location) : -1; _down = e.Location; _drag = false; _to = -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_from < 0 || e.Button != MouseButtons.Left) return;
            if (!_drag && Math.Abs(e.Y - _down.Y) < SystemInformation.DragSize.Height * 2) return;
            _drag = true; Cursor = Cursors.SizeNS;
            if (e.Y < 0 && TopIndex > 0) TopIndex--; else if (e.Y > ClientSize.Height) TopIndex++;
            int to = IndexFromPoint(new Point(4, Math.Max(1, Math.Min(ClientSize.Height - 2, e.Y))));
            if (to < 0) to = Items.Count - 1;
            if (to != _to) { _to = to; SelectedIndex = to; }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int from = _from, to = _to; bool drag = _drag;
            _from = _to = -1; _drag = false; Cursor = Cursors.Default;
            if (!drag) return;
            BeginInvoke(new Action(() =>
            {
                for (int i = 0; i < Items.Count; i++) if (GetItemChecked(i) != _checks.Contains(i)) SetItemChecked(i, _checks.Contains(i));
                if (to >= 0 && to != from) Moved?.Invoke(from, to);
            }));
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            int to = SelectedIndex + (e.KeyCode == Keys.Up ? -1 : 1);
            if (e.Alt && (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)) { e.Handled = true; if (SelectedIndex >= 0 && to >= 0 && to < Items.Count) Moved?.Invoke(SelectedIndex, to); return; }
            base.OnKeyDown(e);
        }
    }
}
