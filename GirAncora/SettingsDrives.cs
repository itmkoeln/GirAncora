using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Seiten "Funktionen" und "Laufwerke", dazu "Erweitert" und "Zurücksetzen" für alle Seiten.</summary>
    internal sealed partial class SettingsForm
    {
        // ------------------------------------------------------------------ Erweitert und Zurücksetzen

        private static readonly Settings Defaults = new Settings();
        private List<Action> _resets = new List<Action>();
        private int _advancedAt = -1;
        private readonly Dictionary<Panel, Action> _unfold = new Dictionary<Panel, Action>();

        /// <summary>Alles, was danach auf die Seite kommt, ist zugeklappt.</summary>
        private void Advanced(TableLayoutPanel t) { _advancedAt = t.RowCount; Wide(t, new Button { AutoSize = true, MinimumSize = new Size(150, 28), Margin = new Padding(3, 8, 3, 6), Tag = "erweitert" }); }

        /// <summary>Merkt sich, wie eine Eingabe auf den Wert ab Werk zurückgeht. Nur für einfache Ausdrücke wie Result.Shape.</summary>
        private void CanReset(string expression, Control input, Action<object> put)
        {
            Match m = Regex.Match(expression, @"^Result\.(\w+)$");
            if (!m.Success || Policy.Current.IsLocked(m.Groups[1].Value)) return;
            object value = typeof(Settings).GetProperty(m.Groups[1].Value)?.GetValue(Defaults);
            _resets.Add(() => put(value));
        }

        private void FinishTable(Panel page, TableLayoutPanel t)
        {
            if (_advancedAt >= 0)
            {
                var button = t.Controls.Cast<Control>().First(c => c.Tag as string == "erweitert");
                List<Control> rest = t.Controls.Cast<Control>().Where(c => t.GetRow(c) > t.GetRow(button)).ToList();
                bool open = true;
                void Fold(bool show)
                {
                    if (open == show) return;
                    open = show;
                    t.SuspendLayout();
                    foreach (Control c in rest) c.Visible = show;
                    button.Text = L.T("Advanced") + (show ? "  ▴" : "  ▾");
                    button.AccessibleDescription = show ? L.T("AdvancedOpen") : null;
                    t.ResumeLayout(true);
                }
                Fold(false);
                button.Click += (s, e) => Fold(!open);
                _unfold.TryGetValue(page, out Action others);
                _unfold[page] = () => { others?.Invoke(); Fold(true); };
            }
            _advancedAt = -1;
        }

        private void FinishPage(Panel page)
        {
            if (_resets.Count > 0)
            {
                List<Action> resets = _resets;
                var reset = new Button { Text = L.T("ResetPage"), AutoSize = true, MinimumSize = new Size(150, 28), Margin = new Padding(3, 10, 3, 6) };
                reset.Click += (s, e) => { foreach (Action a in resets) a(); };
                var foot = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
                foot.Controls.Add(reset);
                page.Controls.Add(foot);
            }
            _resets = new List<Action>();
        }

        // ------------------------------------------------------------------ Funktionen

        private readonly Dictionary<string, CheckBox> _features = new Dictionary<string, CheckBox>();

        private void FillFeatures(TableLayoutPanel t)
        {
            Wide(t, new Label { Text = L.T("FeaturesHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(440, 0), Margin = new Padding(3, 2, 3, 6) });
            foreach (string f in Features.All.Where(Features.Offered))
            {
                var box = new Toggle { Text = Features.Name(f), AutoSize = true, Checked = !Features.IsOff(Result, f) };
                _features[f] = box;
                if (Allow("FeaturesOff", box)) Wide(t, box);
                _apply.Add(() => Features.Set(Result, f, box.Checked));
            }
        }

        // ------------------------------------------------------------------ Laufwerke

        private sealed class DriveRow
        {
            public Volume Volume; public DriveRule Rule; public string Text;
            public override string ToString() { return Text; }
        }

        private void FillDrives(TableLayoutPanel t)
        {
            void Head(string text) => Wide(t, new Label { Text = text, AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold), Margin = new Padding(3, t.RowCount == 0 ? 2 : 14, 3, 2) });
            void Hint(string text) => Wide(t, new Label { Text = text, AutoSize = true, Tag = "hinweis", MaximumSize = new Size(440, 0), Margin = new Padding(3, 0, 3, 4) });
            if (_config != null && Policy.Current.OwnDocks && !Policy.Current.IsOff(Policy.CustomItems))
            {
                var ring = new Toggle { Text = L.T("DrivesRing"), AutoSize = true, Checked = Features.IsIn(_config, Drives.Ring) };
                bool before = ring.Checked;
                Wide(t, ring);
                _apply.Add(() => { if (ring.Checked != before) Features.Put(_config, Drives.Ring, ring.Checked); });
            }
            Check(t, L.T("DrivesUsb"), Result.UsbAppears, v => Result.UsbAppears = v);
            if (_config != null && _config.DockIds().Count > 1)
                Combo(t, L.T("DrivesUsbDock"), Result.UsbDock ?? "", v => Result.UsbDock = ((string)v).Length == 0 ? null : (string)v, _config.DockIds().Select(id => new Choice { Value = id, Text = _config.NameOf(id) }).ToArray());
            Hint(L.T("DrivesPinHint"));
            Combo(t, L.T("DriveClickText"), Result.DriveClick, v => Result.DriveClick = (DriveClick)v, new[] { new Choice { Value = DriveClick.Explorer, Text = L.T("DriveClickExplorer") }, new Choice { Value = DriveClick.Ring, Text = L.T("AgendaAsRing") } });
            Number(t, L.T("DriveWarnText"), Result.DriveWarn, 0, 90, v => Result.DriveWarn = v);

            Head(L.T("DrivesWhich"));
            var list = new CheckedListBox { Width = 430, Height = 150, IntegralHeight = false, CheckOnClick = true, BorderStyle = BorderStyle.FixedSingle, AccessibleName = L.T("DrivesWhich") };
            Wide(t, list);
            Hint(L.T("DrivesWhichHint"));
            var shares = new TextBox { Width = 430, Height = 58, Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, Text = string.Join(Environment.NewLine, Drives.SharesOf(Result.NetShares)), AccessibleName = L.T("DrivesShares") };
            Head(L.T("DrivesShares"));
            if (Allow("NetShares", shares)) Wide(t, shares);
            Hint(L.T("DrivesSharesHint"));
            _apply.Add(() => { List<string> all = Drives.SharesOf(shares.Text.Replace("\r", "")); Result.NetShares = all.Count == 0 ? null : string.Join(";", all); });

            Advanced(t);
            Head(L.T("DrivesAutoHide"));
            Check(t, L.T("HideFixed"), Result.HideFixedDrives, v => Result.HideFixedDrives = v);
            Check(t, L.T("HideCards"), Result.HideEmptyCards, v => Result.HideEmptyCards = v);
            Check(t, L.T("HideDiscs"), Result.HideEmptyDiscs, v => Result.HideEmptyDiscs = v);
            Check(t, L.T("HideFloppyText"), Result.HideFloppy, v => Result.HideFloppy = v);
            Check(t, L.T("HideOffline"), Result.HideDisconnected, v => Result.HideDisconnected = v);

            var first = new Dictionary<DriveRow, bool>();
            void Fill()
            {
                if (IsDisposed || list.IsDisposed) return;
                list.Items.Clear(); first.Clear();
                foreach (Volume v in DriveWatch.Now.Where(v => !Drives.Forbidden(v, Result)))
                {
                    string state = Drives.State(v);
                    var row = new DriveRow { Volume = v, Text = Drives.Name(v) + (state.Length > 0 ? "  –  " + state : "") };
                    first[row] = Drives.Shown(v, Result);
                    list.Items.Add(row, first[row]);
                }
                foreach (DriveRule r in Result.DriveRules.Where(r => DriveWatch.Find(r.Id) == null))
                {
                    var row = new DriveRow { Rule = r, Text = (r.Name ?? r.Seen ?? r.Id) + "  –  " + L.T("DriveAway") };
                    first[row] = r.Show != DriveShow.No;
                    list.Items.Add(row, first[row]);
                }
            }
            list.Items.Add(L.T("DrivesLooking"));
            Shown += (s, e) => Task.Run(() =>
            {
                try { DriveWatch.Look(); } catch (Exception ex) { ErrorLog.Write(ex); }
                try { if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(Fill)); } catch (InvalidOperationException) { } // Fenster schon zu
            });
            _apply.Add(() =>
            {
                for (int i = 0; i < list.Items.Count; i++)
                {
                    if (!(list.Items[i] is DriveRow row) || first[row] == list.GetItemChecked(i)) continue;
                    bool show = list.GetItemChecked(i);
                    // Entspricht der Wunsch dem, was für diese Art ohnehin gilt, braucht es keine eigene Regel.
                    if (row.Volume != null) Drives.Change(Result, row.Volume, r => r.Show = show == !Drives.HiddenByKind(row.Volume, Result) ? DriveShow.Auto : show ? DriveShow.Yes : DriveShow.No);
                    else { row.Rule.Show = show ? DriveShow.Auto : DriveShow.No; if (show && row.Rule.Name == null && row.Rule.Run == null && row.Rule.BackupDays == 0) Result.DriveRules.Remove(row.Rule); }
                }
            });
        }
    }
}
