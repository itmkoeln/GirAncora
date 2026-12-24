using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace GirAncora
{
    internal static class Dialogs
    {
        public static void Error(IWin32Window owner, string text)
        {
            MessageBox.Show(owner, text, "GirAncora", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        /// <summary>Bilddatei oder Symbol aus EXE/DLL wählen. null = abgebrochen.</summary>
        public static string PickIcon(IWin32Window owner, DockItem item)
        {
            string file;
            using (var dialog = new OpenFileDialog
            {
                Title = "Symbol für \"" + item.Name + "\" wählen",
                Filter = "Symbole, Bilder und Programme|*.png;*.ico;*.jpg;*.jpeg;*.bmp;*.gif;*.exe;*.dll;*.icl|Alle Dateien|*.*"
            })
            {
                if (dialog.ShowDialog(owner) != DialogResult.OK) return null;
                file = dialog.FileName;
            }
            string ext = Path.GetExtension(file).ToLowerInvariant();
            if (ext != ".exe" && ext != ".dll" && ext != ".icl") return file;

            var buffer = new StringBuilder(file, 1024);
            int index = 0;
            if (Native.PickIconDlg(owner.Handle, buffer, buffer.Capacity, ref index) == 0) return null;
            return buffer + "," + index;
        }

        public static TableLayoutPanel Table(int columns)
        {
            return new TableLayoutPanel
            {
                ColumnCount = columns, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill, Padding = new Padding(10)
            };
        }

        public static Label Caption(string text)
        {
            return new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 12, 6) };
        }

        public static FlowLayoutPanel OkCancel(Form form, string okText = "OK")
        {
            var panel = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8) };
            var cancel = new Button { Text = "Abbrechen", DialogResult = DialogResult.Cancel, AutoSize = true, MinimumSize = new Size(90, 28) };
            var ok = new Button { Text = okText, DialogResult = DialogResult.OK, AutoSize = true, MinimumSize = new Size(90, 28) };
            panel.Controls.Add(cancel);
            panel.Controls.Add(ok);
            form.AcceptButton = ok;
            form.CancelButton = cancel;
            return panel;
        }

        public static void Setup(Form form, string title)
        {
            form.Text = title;
            form.Font = SystemFonts.MessageBoxFont;
            form.Icon = TrayApp.AppIcon;
            form.AutoScaleMode = AutoScaleMode.Font;
            form.AutoScaleDimensions = new SizeF(7, 15);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.MaximizeBox = form.MinimizeBox = false;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.ShowInTaskbar = false;
            form.TopMost = true;
        }
    }

    /// <summary>Eigenschaften eines Eintrags.</summary>
    internal sealed class ItemForm : Form
    {
        private readonly DockItem _item;
        private readonly TextBox _name = new TextBox { Width = 340 }, _target = new TextBox { Width = 340 },
            _args = new TextBox { Width = 340 }, _dir = new TextBox { Width = 340 }, _icon = new TextBox { Width = 340 };
        private readonly CheckBox _admin = new CheckBox { Text = "Immer als Administrator ausführen", AutoSize = true };

        public ItemForm(DockItem item, string title, IconLoader icons)
        {
            _item = item;
            Dialogs.Setup(this, title);
            SuspendLayout();
            TableLayoutPanel table = Dialogs.Table(3);
            AddRow(table, "Name", _name, null);
            if (item.Kind != ItemKind.Group)
                AddRow(table, item.Kind == ItemKind.LiveFolder ? "Ordner" : "Ziel", _target, item.IsUrl ? (Action)null : BrowseTarget);
            if (item.Kind == ItemKind.Shortcut && !item.IsUrl)
            {
                AddRow(table, "Argumente", _args, null);
                AddRow(table, "Arbeitsordner", _dir, null);
            }
            AddRow(table, "Eigenes Symbol", _icon, () => { string icon = Dialogs.PickIcon(this, _item); if (icon != null) _icon.Text = icon; });
            if (item.Kind == ItemKind.Shortcut && !item.IsUrl)
            {
                table.Controls.Add(_admin, 1, table.RowCount);
                table.RowCount++;
            }
            table.Controls.Add(new Label { Text = "Ohne eigenes Symbol wird das größte Programmsymbol verwendet.", AutoSize = true, Tag = "hinweis", Margin = new Padding(3, 6, 3, 3) }, 1, table.RowCount);

            _name.Text = item.Name; _target.Text = item.Target; _args.Text = item.Arguments;
            _dir.Text = item.WorkingDirectory; _icon.Text = item.IconPath; _admin.Checked = item.RunAsAdmin;
            Controls.Add(table);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
        }

        private static void AddRow(TableLayoutPanel table, string caption, Control input, Action browse)
        {
            int row = table.RowCount;
            table.Controls.Add(Dialogs.Caption(caption), 0, row);
            table.Controls.Add(input, 1, row);
            if (browse != null)
            {
                var button = new Button { Text = "…", Width = 36, Height = input.PreferredSize.Height + 2 };
                button.Click += (s, e) => browse();
                table.Controls.Add(button, 2, row);
            }
            table.RowCount++;
        }

        private void BrowseTarget()
        {
            if (_item.Kind == ItemKind.LiveFolder)
            {
                using (var dialog = new FolderBrowserDialog { SelectedPath = _target.Text })
                    if (dialog.ShowDialog(this) == DialogResult.OK) _target.Text = dialog.SelectedPath;
                return;
            }
            using (var dialog = new OpenFileDialog { Filter = "Alle Dateien|*.*" })
                if (dialog.ShowDialog(this) == DialogResult.OK) _target.Text = dialog.FileName;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            string target = _target.Text.Trim().Trim('"');
            if (_item.Kind != ItemKind.Group && (target.Length == 0 || target == "https://"))
            {
                Dialogs.Error(this, "Bitte ein Ziel eingeben.");
                e.Cancel = true;
                return;
            }
            string name = _name.Text.Trim();
            if (name.Length == 0) name = DockItem.IsWebAddress(target) ? ItemFactory.FromUrl(target).Name : _item.Kind == ItemKind.Group ? "Gruppe" : Path.GetFileNameWithoutExtension(target);
            _item.Name = name;
            _item.Target = target.Length == 0 ? null : target;
            _item.Arguments = NullIfEmpty(_args.Text);
            _item.WorkingDirectory = NullIfEmpty(_dir.Text);
            _item.IconPath = NullIfEmpty(_icon.Text);
            _item.RunAsAdmin = _admin.Checked;
        }

        private static string NullIfEmpty(string text) { return string.IsNullOrWhiteSpace(text) ? null : text.Trim(); }
    }

    /// <summary>Alle installierten Programme einschließlich Store-Apps, mit großen Symbolen.</summary>
    internal sealed class AppPickerForm : Form
    {
        private readonly IconLoader _icons;
        private readonly TextBox _filter = new TextBox { Dock = DockStyle.Top };
        private readonly ListView _list = new ListView { Dock = DockStyle.Fill, View = View.Tile, MultiSelect = true, HideSelection = false, ShowItemToolTips = true };
        private readonly List<DockItem> _apps;
        private readonly int _iconSize;
        private readonly HashSet<DockItem> _iconDone = new HashSet<DockItem>();
        private readonly Timer _iconTimer = new Timer { Interval = 150 };

        public List<DockItem> SelectedItems => _list.SelectedItems.Cast<ListViewItem>().Select(i => (DockItem)i.Tag).ToList();

        public AppPickerForm(IconLoader icons)
        {
            _icons = icons;
            Dialogs.Setup(this, "Installierte App hinzufügen");
            FormBorderStyle = FormBorderStyle.Sizable;
            ClientSize = new Size(640, 520);
            _apps = ReadApps();
            _iconSize = LogicalToDeviceUnits(40);
            _list.LargeImageList = new ImageList { ImageSize = new Size(_iconSize, _iconSize), ColorDepth = ColorDepth.Depth32Bit };
            _list.LargeImageList.Images.Add(new Bitmap(_iconSize, _iconSize));
            _list.TileSize = LogicalToDeviceUnits(new Size(290, 48));
            _list.DoubleClick += (s, e) => { if (_list.SelectedItems.Count > 0) DialogResult = DialogResult.OK; };
            _filter.TextChanged += (s, e) => Fill();
            _iconTimer.Tick += (s, e) => UpdateIcons();

            var hint = new Label { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(2, 6, 0, 6), Text = _apps.Count > 0 ? "Suchen, dann eine oder mehrere Apps wählen (Strg+Klick):" : "Windows hat keine App-Liste geliefert. Bitte \"Datei oder Programm hinzufügen\" benutzen." };
            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 4, 10, 0) };
            body.Controls.Add(_list);
            body.Controls.Add(_filter);
            body.Controls.Add(hint);
            Controls.Add(body);
            Controls.Add(Dialogs.OkCancel(this, "Hinzufügen"));
            ThemedControls.Apply(this);
            Fill();
            _iconTimer.Start();
        }

        private static List<DockItem> ReadApps()
        {
            var result = new List<DockItem>();
            object shell = null;
            try
            {
                shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true));
                object folder = IconLoader.ComGet(shell, "NameSpace", BindingFlags.InvokeMethod, "shell:AppsFolder");
                if (folder == null) return result;
                object items = IconLoader.ComGet(folder, "Items", BindingFlags.InvokeMethod);
                int count = (int)IconLoader.ComGet(items, "Count");
                for (int i = 0; i < count; i++)
                {
                    object app = IconLoader.ComGet(items, "Item", BindingFlags.InvokeMethod, i);
                    if (app == null) continue;
                    var name = (string)IconLoader.ComGet(app, "Name");
                    var id = (string)IconLoader.ComGet(app, "Path");
                    if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(id))
                        result.Add(new DockItem { Name = name, Target = DockItem.IsWebAddress(id) ? id : @"shell:AppsFolder\" + id });
                    Marshal.ReleaseComObject(app);
                }
            }
            catch (Exception ex) when (ex is TargetInvocationException || ex is COMException || ex is TypeLoadException || ex is MissingMethodException)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
            finally { if (shell != null) Marshal.ReleaseComObject(shell); }
            return result.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        private void Fill()
        {
            string text = _filter.Text.Trim();
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (DockItem app in _apps.Where(a => a.Name.IndexOf(text, StringComparison.CurrentCultureIgnoreCase) >= 0))
                _list.Items.Add(new ListViewItem(app.Name) { Tag = app, ToolTipText = app.Name, ImageIndex = Math.Max(0, _list.LargeImageList.Images.IndexOfKey(app.Target)) });
            _list.EndUpdate();
        }

        /// <summary>Übernimmt nach und nach die im Hintergrund geladenen Symbole.</summary>
        private void UpdateIcons()
        {
            _iconTimer.Interval = 300;
            foreach (ListViewItem row in _list.Items)
            {
                var app = (DockItem)row.Tag;
                if (_iconDone.Contains(app)) continue;
                Bitmap bmp = _icons.Get(app).Source;
                if (bmp == null) continue;
                var tile = new Bitmap(_iconSize, _iconSize);
                using (Graphics g = Graphics.FromImage(tile)) IconImage.Draw(g, bmp, new RectangleF(0, 0, _iconSize, _iconSize));
                _list.LargeImageList.Images.Add(app.Target, tile);
                row.ImageIndex = _list.LargeImageList.Images.Count - 1;
                _iconDone.Add(app);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _iconTimer.Dispose(); _list.LargeImageList?.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
