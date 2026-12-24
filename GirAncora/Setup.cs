using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Einrichtung beim ersten Start: vier Fragen, ein Fenster, alles vorbelegt.</summary>
    internal sealed class SetupForm : Form
    {
        private readonly RadioButton _front, _desktop;
        private readonly CheckBox _autostart, _updates, _backup;
        private readonly TextBox _folder = new TextBox { Width = 380 };
        private readonly Settings _settings;
        private readonly ComboBox _design = new ComboBox { Width = 260, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 2, 0, 0) };
        /// <summary>Für die Vorschau am Dock daneben.</summary>
        public event Action<DockDesign> DesignChanged;

        public SetupForm(Settings settings, bool newUser)
        {
            _settings = settings;
            Dialogs.Setup(this, L.T("SetupTitle"));
            ShowInTaskbar = true;
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Padding = new Padding(18, 14, 18, 6);
            t.Controls.Add(new Label { Text = L.T("SetupHeading"), AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 15f, FontStyle.Bold), Margin = new Padding(0, 0, 0, 2) });
            t.Controls.Add(Hint(L.T("SetupIntro")));

            t.Controls.Add(Question(L.T("SetupDesign")));
            foreach (DockDesign d in Enum.GetValues(typeof(DockDesign))) _design.Items.Add(Designs.Name(d));
            // Vorschlag passend zu Windows; wer das Dock schon länger nutzt, behält seines.
            _design.SelectedIndex = (int)(newUser && Backdrop.Live && Backdrop.Possible ? DockDesign.Windows11 : settings.Design);
            _design.SelectedIndexChanged += (s, e) => DesignChanged?.Invoke((DockDesign)_design.SelectedIndex);
            Shown += (s, e) => { if (_design.SelectedIndex != (int)settings.Design) DesignChanged?.Invoke((DockDesign)_design.SelectedIndex); };
            t.Controls.Add(_design);

            t.Controls.Add(Question(L.T("SetupLayer")));
            var layer = new Panel { AutoSize = true, Margin = new Padding(0) };
            _front = new RadioButton { Text = L.T("SetupFront"), AutoSize = true, Location = new Point(2, 0), Checked = settings.Layer == DockLayer.Front };
            _desktop = new RadioButton { Text = L.T("SetupDesktop"), AutoSize = true, Location = new Point(2, 24), Checked = settings.Layer == DockLayer.Desktop };
            layer.Controls.Add(_front); layer.Controls.Add(_desktop);
            t.Controls.Add(layer);

            t.Controls.Add(Question(L.T("SetupStart")));
            _autostart = new CheckBox { Text = L.T("StartWithWindows"), AutoSize = true, Checked = Autostart.Enabled || newUser && !Autostart.AskedByInstaller };
            t.Controls.Add(_autostart);

            t.Controls.Add(Question(L.T("SetupUpdates")));
            _updates = new CheckBox { Text = L.T("UpdateCheck"), AutoSize = true, Checked = LocalState.Current.CheckUpdates == true };
            t.Controls.Add(_updates);
            t.Controls.Add(Hint(L.T("SetupUpdatesHint")));

            t.Controls.Add(Question(L.T("SetupBackup")));
            _backup = new CheckBox { Text = L.T("SetupBackupYes"), AutoSize = true, Checked = true };
            t.Controls.Add(_backup);
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            _folder.Text = !string.IsNullOrEmpty(LocalState.Current.BackupFolder) ? LocalState.Current.BackupFolder : documents.Length > 0 ? Path.Combine(documents, "GirAncora") : Backups.Folder;
            var pick = new Button { Text = L.T("ChangeFolder"), AutoSize = true, MinimumSize = new Size(90, 26), Margin = new Padding(6, 0, 0, 0) };
            pick.Click += (s, e) => { string f = DataForm.PickFolder(this, _folder.Text); if (f != null) _folder.Text = f; };
            _backup.CheckedChanged += (s, e) => _folder.Enabled = pick.Enabled = _backup.Checked;
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(18, 2, 0, 0) };
            row.Controls.Add(_folder); row.Controls.Add(pick);
            t.Controls.Add(row);
            t.Controls.Add(Hint(L.T("BackupHint")));

            var bottom = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(14, 6, 14, 12) };
            var ok = new Button { Text = L.T("SetupDone"), DialogResult = DialogResult.OK, AutoSize = true, MinimumSize = new Size(130, 32) };
            bottom.Controls.Add(ok);
            AcceptButton = ok;
            Controls.Add(t);
            Controls.Add(bottom);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            ActiveControl = ok;
        }

        private static Label Question(string text) { return new Label { Text = text, AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold), Margin = new Padding(0, 14, 0, 3) }; }
        private static Label Hint(string text) { return new Label { Text = text, AutoSize = true, Tag = "hinweis", MaximumSize = new Size(500, 0), Margin = new Padding(0, 2, 0, 0) }; }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            string folder = _folder.Text.Trim().Trim('"');
            if (_backup.Checked && !DataForm.IsWritable(folder))
            {
                Dialogs.Error(this, L.T("FolderNotWritable", folder));
                e.Cancel = true;
                return;
            }
            LocalState local = LocalState.Current;
            local.BackupFolder = _backup.Checked ? folder : null;
            local.CheckUpdates = _updates.Checked;
            local.Save();
            var chosen = (DockDesign)_design.SelectedIndex;
            if (chosen != _settings.Design) { _settings.Design = chosen; _settings.BackOpacity = 100 - Designs.Transparency(chosen); }
            _settings.Layer = _desktop.Checked ? DockLayer.Desktop : DockLayer.Front;
            try { if (_autostart.Checked != Autostart.Enabled) Autostart.Enabled = _autostart.Checked; }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.Security.SecurityException || ex is IOException)
            {
                Dialogs.Error(this, L.T("AutostartFailed") + "\n" + ex.Message);
            }
        }
    }
}
