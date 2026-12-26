using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using GirAncora.Desktop.Models;

namespace GirAncora.Desktop.UI.Dialogs
{
    public sealed class DataBackupWindow : Window
    {
        public DataBackupWindow(App app)
        {
            Title = "GirAncora — Data & Backups";
            Width = 540;
            Height = 400;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Icon = App.LoadEmbeddedIcon();

            var backups = ConfigStore.ListRollingBackups();
            var list = new ListBox { Height = 180, ItemsSource = backups.Select(Path.GetFileName).ToList() };

            var openFolderBtn = new Button { Content = "Open Data Folder" };
            openFolderBtn.Click += (_, _) => app.Platform.RevealInFileManager(ConfigStore.DataDir);

            var exportBtn = new Button { Content = "Export ZIP" };
            exportBtn.Click += (_, _) =>
            {
                string dest = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory), "GirAncora-Export.zip");
                ConfigStore.ExportZip(dest);
                app.Platform.RevealInFileManager(dest);
            };

            var restoreBtn = new Button { Content = "Restore Selected Backup" };
            restoreBtn.Click += (_, _) =>
            {
                if (list.SelectedIndex >= 0 && list.SelectedIndex < backups.Count)
                {
                    DockConfig cfg = ConfigStore.RestoreBackup(backups[list.SelectedIndex]);
                    if (cfg != null) { app.ReloadConfig(cfg); Close(); }
                }
            };

            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            row.Children.Add(openFolderBtn);
            row.Children.Add(exportBtn);
            row.Children.Add(restoreBtn);

            var panel = new StackPanel { Spacing = 10, Margin = new Thickness(14) };
            panel.Children.Add(new TextBlock { Text = "Data Folder: " + ConfigStore.DataDir, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
            panel.Children.Add(new TextBlock { Text = "Automatic Backups (last 5):" });
            panel.Children.Add(list);
            panel.Children.Add(row);
            Content = panel;
        }
    }
}
