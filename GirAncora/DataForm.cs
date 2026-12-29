using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Frage mit wenigen großen Schaltflächen; Answer = Nummer der Antwort, -1 = geschlossen.</summary>
    internal sealed class ChoiceForm : Form
    {
        public int Answer { get; private set; } = -1;

        public ChoiceForm(string title, string text, params string[] choices)
        {
            Dialogs.Setup(this, title);
            SuspendLayout();
            TableLayoutPanel table = Dialogs.Table(1);
            table.Controls.Add(new Label { Text = text, AutoSize = true, MaximumSize = new Size(440, 0), Margin = new Padding(3, 4, 3, 12) });
            for (int i = 0; i < choices.Length; i++)
            {
                int index = i;
                var button = new Button { Text = choices[i], Width = 440, Height = 38, Margin = new Padding(3, 0, 3, 8), DialogResult = i == 0 ? DialogResult.OK : DialogResult.Yes };
                button.Click += (s, e) => { Answer = index; Close(); };
                table.Controls.Add(button);
                if (i == 0) AcceptButton = button;
            }
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Controls.Add(table);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
        }

        public static int Ask(IWin32Window owner, string title, string text, params string[] choices)
        {
            using (var form = new ChoiceForm(title, text, choices)) { form.ShowDialog(owner); return form.Answer; }
        }
    }

    /// <summary>Datenordner, Sicherung, Export und Import. Alles wirkt sofort.</summary>
    internal sealed class DataForm : Form
    {
        private readonly DockConfig _config;
        private readonly Action<DockConfig> _replace;
        private readonly TextBox _data = new TextBox { Width = 400, ReadOnly = true }, _backup = new TextBox { Width = 400, ReadOnly = true };

        /// <summary>replace: Dock durch ein anderes ersetzen und alles neu anzeigen.</summary>
        public DataForm(DockConfig config, Action<DockConfig> replace)
        {
            _config = config;
            _replace = replace;
            Dialogs.Setup(this, L.T("DataTitle"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(2);

            Head(t, L.T("DataFolder"), LocalState.Portable ? L.T("DataFolderPortable") : L.T("DataFolderHint"));
            t.Controls.Add(_data, 0, t.RowCount);
            Button change = SmallButton(L.T("ChangeFolder"), ChangeData);
            change.Enabled = Profiles.Current.Secret == null && !LocalState.Portable && !Policy.Current.IsOff(Policy.DataFolder) && !Policy.Current.IsLocked("DataFolder");
            t.Controls.Add(change, 1, t.RowCount++);

            Head(t, L.T("Backup"), L.T("BackupHint"));
            t.Controls.Add(_backup, 0, t.RowCount);
            Button backup = SmallButton(L.T("ChangeFolder"), ChangeBackup), restore = SmallButton(L.T("Restore"), Restore);
            backup.Enabled = Profiles.Current.Secret == null && !Policy.Current.IsLocked("BackupFolder");
            t.Controls.Add(backup, 1, t.RowCount++);
            Wide(t, restore);

            Head(t, L.T("Transfer"), L.T("TransferHint"));
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            row.Controls.Add(SmallButton(L.T("Export"), Export));
            row.Controls.Add(SmallButton(L.T("Import"), () => Import(null)));
            Wide(t, row);
            row.Enabled = restore.Enabled = !Policy.Current.IsOff(Policy.Import);
            if (Policy.Current.Active) Wide(t, new Label { Text = L.T("Managed"), AutoSize = true, Tag = "hinweis", Margin = new Padding(3, 12, 3, 0) });

            var bottom = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8) };
            var close = new Button { Text = L.T("Close"), DialogResult = DialogResult.OK, AutoSize = true, MinimumSize = new Size(90, 28) };
            bottom.Controls.Add(close);
            AcceptButton = CancelButton = close;
            Controls.Add(t);
            Controls.Add(bottom);
            ShowPaths();
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            ActiveControl = close;
        }

        private static void Head(TableLayoutPanel t, string title, string hint)
        {
            Wide(t, new Label { Text = title, AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold), Margin = new Padding(3, t.RowCount == 0 ? 2 : 18, 3, 2) });
            Wide(t, new Label { Text = hint, AutoSize = true, Tag = "hinweis", MaximumSize = new Size(520, 0), Margin = new Padding(3, 0, 3, 6) });
        }

        private static void Wide(TableLayoutPanel t, Control c) { t.Controls.Add(c, 0, t.RowCount); t.SetColumnSpan(c, 2); t.RowCount++; }

        private static Button SmallButton(string text, Action click)
        {
            var button = new Button { Text = text, AutoSize = true, MinimumSize = new Size(110, 28), Margin = new Padding(3, 1, 6, 3) };
            button.Click += (s, e) => click();
            return button;
        }

        private void ShowPaths() { _data.Text = ConfigStore.DataDir; _backup.Text = Backups.Folder; }

        public static string PickFolder(IWin32Window owner, string start)
        {
            using (var dialog = new FolderBrowserDialog { SelectedPath = Directory.Exists(start) ? start : "" })
                return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.SelectedPath : null;
        }

        /// <summary>Lässt sich hier schreiben?</summary>
        public static bool IsWritable(string folder)
        {
            try
            {
                Directory.CreateDirectory(folder);
                string probe = Path.Combine(folder, "GirAncora-" + Guid.NewGuid().ToString("N") + ".tmp");
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException) { return false; }
        }

        private void ChangeData()
        {
            string folder = PickFolder(this, ConfigStore.DataDir);
            if (folder == null || Path.GetFullPath(folder).TrimEnd('\\').Equals(ConfigStore.DataDir, StringComparison.OrdinalIgnoreCase)) return;
            if (!IsWritable(folder)) { Dialogs.Error(this, L.T("FolderNotWritable", folder)); return; }
            bool existing = false;
            if (ConfigStore.HasDock(folder))
            {
                int answer = ChoiceForm.Ask(this, L.T("DataFolder"), L.T("FolderHasDock"), L.T("UseThatDock"), L.T("ReplaceWithMine"), L.T("Cancel"));
                if (answer < 0 || answer == 2) return;
                existing = answer == 0;
            }
            Try(() =>
            {
                DockConfig moved = ConfigStore.MoveTo(folder, _config, existing);
                if (moved != null) _replace(moved);
            });
            ShowPaths();
        }

        private void ChangeBackup()
        {
            string folder = PickFolder(this, Backups.Folder);
            if (folder == null) return;
            if (!IsWritable(folder)) { Dialogs.Error(this, L.T("FolderNotWritable", folder)); return; }
            LocalState.Current.BackupFolder = folder;
            LocalState.Current.Save();
            Try(() => Backups.Store(ConfigStore.Serialize(_config), true)); // gleich ein erster Stand
            ShowPaths();
        }

        private void Export()
        {
            using (var dialog = new SaveFileDialog { FileName = "GirAncora" + Transfer.Extension, Filter = "GirAncora|*" + Transfer.Extension })
                if (dialog.ShowDialog(this) == DialogResult.OK) Try(() => Transfer.Write(dialog.FileName, ConfigStore.Serialize(_config)));
        }

        private void Restore()
        {
            if (!Backups.List(Backups.Folder).Any()) { Dialogs.Error(this, L.T("NoBackups")); return; }
            Import(Backups.Folder);
        }

        private void Import(string folder)
        {
            using (var dialog = new OpenFileDialog { Filter = "GirAncora|*" + Transfer.Extension, InitialDirectory = folder ?? "" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                DockConfig other = Transfer.Read(dialog.FileName);
                if (other == null) { Dialogs.Error(this, L.T("NotADock", Path.GetFileName(dialog.FileName))); return; }
                // Eigene Sicherungen dieses PCs kommen unverändert zurück, alles andere gilt als fremd.
                bool own = other.SavedBy == Environment.MachineName && string.Equals(Path.GetDirectoryName(dialog.FileName), Path.GetFullPath(Backups.Folder).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
                if (!own) Paths.Clean(other, _config.Settings);
                string from = string.IsNullOrEmpty(other.SavedBy) ? "" : other.SavedBy + ", " + other.SavedAtLocal;
                if (ChoiceForm.Ask(this, L.T("Import"), L.T("ImportQuestion", other.Roots.Sum(CountItems), from), L.T("ImportYes"), L.T("Cancel")) != 0) return;
                Try(() =>
                {
                    Backups.Store(ConfigStore.Serialize(_config), true); // Rückweg
                    Transfer.ExtractFiles(dialog.FileName);
                    _replace(other);
                    ConfigStore.Save(_config, true);
                });
            }
        }

        private static int CountItems(DockItem root) { return root.Children.Sum(c => 1 + CountItems(c)); }

        private void Try(Action action)
        {
            try { action(); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException) { Dialogs.Error(this, ex.Message); }
        }
    }
}
