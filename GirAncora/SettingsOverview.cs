using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Seite "Übersicht" (Favoriten, zuletzt geändert, vom Standard abweichend), Kontextmenü je Einstellung und Vorschau am Dock.</summary>
    internal sealed partial class SettingsForm
    {
        /// <summary>Eine einfache Einstellung samt Eingabe.</summary>
        private sealed class Entry
        {
            public PropertyInfo Property; public string Caption; public Control Input; public int Page;
            public Func<object> Get; public object Start; public Action Reset;
            public string Name => Property.Name;
            public bool Changed => !Equals(Get(), Property.GetValue(Defaults));
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private readonly Dictionary<Control, Entry> _entryOf = new Dictionary<Control, Entry>();
        private readonly Dictionary<string, (int Page, Control At)> _sections = new Dictionary<string, (int, Control)>();
        private readonly ContextMenuStrip _entryMenu = new ContextMenuStrip();
        private Panel _overview;
        private const int RecentMost = 8;

        /// <summary>Meldet die Werte aus dem Dialog für die Vorschau am Dock; null = wieder der gespeicherte Stand.</summary>
        public event Action<Settings> Previewed;

        /// <summary>Nur einfache Ausdrücke wie Result.Shape; gesperrte Einstellungen bleiben außen vor.</summary>
        private void Register(string expression, string caption, Control input, Control label, Func<object> get)
        {
            Match m = Regex.Match(expression, @"^Result\.(\w+)$");
            PropertyInfo property = m.Success ? typeof(Settings).GetProperty(m.Groups[1].Value) : null;
            if (property == null || Policy.Current.IsLocked(property.Name)) return;
            var e = new Entry { Property = property, Caption = caption.Trim(), Input = input, Page = _pages.Count, Get = get, Reset = _resets.LastOrDefault() };
            e.Start = get();
            _entries.Add(e);
            foreach (Control c in new[] { input, label }) if (c != null) { _entryOf[c] = e; c.ContextMenuStrip = _entryMenu; }
        }

        private void PrepareEntryMenu()
        {
            ThemedControls.Style(_entryMenu);
            _entryMenu.Items.Add("");
            _entryMenu.Opening += (s, a) =>
            {
                if (_entryMenu.SourceControl == null || !_entryOf.TryGetValue(_entryMenu.SourceControl, out Entry e)) { a.Cancel = true; return; }
                foreach (ToolStripItem old in _entryMenu.Items.Cast<ToolStripItem>().ToList()) old.Dispose();
                _entryMenu.Items.Clear();
                bool star = LocalState.Current.FavoriteSettings.Contains(e.Name);
                _entryMenu.Items.Add(star ? L.T("FavoriteRemove") : L.T("FavoriteAdd"), null, (x, y) => ToggleFavorite(e));
                _entryMenu.Items.Add(new ToolStripMenuItem(L.T("ResetOne"), null, (x, y) => e.Reset()) { Enabled = e.Reset != null && e.Changed });
                a.Cancel = false;
            };
            FormClosed += (s, a) => _entryMenu.Dispose();
        }

        private void ToggleFavorite(Entry e)
        {
            List<string> all = LocalState.Current.FavoriteSettings;
            if (!all.Remove(e.Name)) all.Add(e.Name);
            LocalState.Current.Save();
            if (_overview.Visible) FillOverview();
        }

        private static string TextOf(Entry e)
        {
            switch (e.Input)
            {
                case CheckBox box: return box.Checked ? L.T("ValueOn") : L.T("ValueOff");
                case Button b when b.Tag as string == "farbe": return ColorTranslator.ToHtml(Color.FromArgb(b.BackColor.ToArgb()));
                case TrackBar bar: return bar.Value + " %";
                default: return e.Input.Text;
            }
        }

        /// <summary>Bei jedem Anzeigen neu, weil sich die Werte auf den anderen Seiten ändern.</summary>
        private void FillOverview()
        {
            _overview.SuspendLayout();
            foreach (Control old in _overview.Controls.Cast<Control>().ToList()) old.Dispose();
            TableLayoutPanel t = Dialogs.Table(2);
            t.Dock = DockStyle.Top;
            void Rows(string title, List<Entry> list, string none)
            {
                Head(t, title);
                if (list.Count == 0) Hint(t, none);
                foreach (Entry e in list)
                {
                    var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
                    row.Controls.Add(new Label { Text = TextOf(e), AutoSize = true, UseMnemonic = false, Tag = "hinweis", MaximumSize = new Size(220, 40), Margin = new Padding(3, 8, 10, 0) });
                    var go = new Button { Text = L.T("OpenSetting"), AutoSize = true, MinimumSize = new Size(80, 26), AccessibleName = L.T("OpenSetting") + ": " + e.Caption };
                    go.Click += (s, a) => Jump(e);
                    row.Controls.Add(go);
                    Label caption = Row(t, e.Caption, row);
                    caption.MaximumSize = new Size(330, 0);
                    _entryOf[caption] = e; caption.ContextMenuStrip = _entryMenu;
                }
            }
            List<Entry> Named(IEnumerable<string> names) => names.Select(n => _entries.Find(e => e.Name == n)).Where(e => e != null).ToList();
            Hint(t, L.T("OverviewHint"));
            Rows(L.T("Favorites"), Named(LocalState.Current.FavoriteSettings), L.T("FavoritesNone"));
            Rows(L.T("RecentSettings"), Named(LocalState.Current.RecentSettings), L.T("RecentSettingsNone"));
            Rows(L.T("ChangedSettings"), _entries.Where(e => e.Changed).ToList(), L.T("ChangedSettingsNone"));
            Modern.Rows(t);
            _overview.Controls.Add(t);
            ThemedControls.Apply(this);
            _overview.ResumeLayout(true);
        }

        private void Jump(Entry e)
        {
            ShowPage(e.Page);
            if (!e.Input.Visible && _unfold.TryGetValue(_pages[e.Page], out Action unfold)) unfold();
            _pages[e.Page].ScrollControlIntoView(e.Input);
            e.Input.Focus();
        }

        private void AddOverview(Control nav)
        {
            _overview = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Visible = false };
            _body.Controls.Add(_overview);
            _pages.Add(_overview);
            AddNav(nav, L.T("PageOverview"), 0);
        }

        /// <summary>Merkt sich, was in diesem Dialog geändert wurde.</summary>
        private void RememberChanges()
        {
            List<string> changed = _entries.Where(e => !Equals(e.Start, e.Get())).Select(e => e.Name).Distinct().ToList();
            if (changed.Count == 0) return;
            List<string> all = LocalState.Current.RecentSettings;
            all.RemoveAll(changed.Contains);
            all.InsertRange(0, changed);
            if (all.Count > RecentMost) all.RemoveRange(RecentMost, all.Count - RecentMost);
            LocalState.Current.Save();
        }

        // ------------------------------------------------------------------ Vorher und nachher

        private Button PreviewButton()
        {
            var button = new Button { Text = L.T("PreviewStart"), AutoSize = true, MinimumSize = new Size(150, 28), Margin = new Padding(3, 3, 14, 3) };
            bool on = false;
            button.Click += (s, e) =>
            {
                on = !on;
                button.Text = on ? L.T("PreviewBefore") : L.T("PreviewAfter");
                Previewed?.Invoke(on ? Now() : null);
            };
            return button;
        }

        private Settings Now()
        {
            Settings s = Result.Clone();
            foreach (Entry e in _entries) e.Property.SetValue(s, e.Get());
            return s;
        }
    }
}
