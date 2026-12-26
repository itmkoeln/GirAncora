using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using GirAncora.Desktop.Models;
using GirAncora.Desktop.Services;

namespace GirAncora.Desktop.UI.Dialogs
{
    public sealed class LayoutsWindow : Window
    {
        public LayoutsWindow(App app)
        {
            Title = "GirAncora — " + L.T("LayoutsTitle");
            Width = 520;
            Height = 400;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Icon = App.LoadEmbeddedIcon();

            var list = new ListBox { Height = 240 };
            void Refresh() => list.ItemsSource = LocalState.Current.Layouts.Select(l => $"{l.Name} ({l.Entries.Count} windows)").ToList();

            var nameBox = new TextBox { Watermark = "Layout name...", Width = 200 };
            var captureBtn = new Button { Content = "Save Current" };
            captureBtn.Click += (_, _) =>
            {
                string n = string.IsNullOrWhiteSpace(nameBox.Text) ? "Layout " + (LocalState.Current.Layouts.Count + 1) : nameBox.Text.Trim();
                LayoutManagerService.CaptureCurrent(n, app.Platform);
                nameBox.Text = "";
                Refresh();
            };

            var applyBtn = new Button { Content = "Apply" };
            applyBtn.Click += (_, _) =>
            {
                if (list.SelectedIndex >= 0 && list.SelectedIndex < LocalState.Current.Layouts.Count)
                    _ = LayoutManagerService.ApplyAsync(LocalState.Current.Layouts[list.SelectedIndex], app.Platform);
            };

            var delBtn = new Button { Content = "Delete" };
            delBtn.Click += (_, _) =>
            {
                if (list.SelectedIndex >= 0 && list.SelectedIndex < LocalState.Current.Layouts.Count)
                {
                    LocalState.Current.Layouts.RemoveAt(list.SelectedIndex);
                    LocalState.Current.Save();
                    Refresh();
                }
            };

            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            row.Children.Add(nameBox);
            row.Children.Add(captureBtn);
            row.Children.Add(applyBtn);
            row.Children.Add(delBtn);

            var panel = new StackPanel { Spacing = 10, Margin = new Thickness(14) };
            if (app.Platform.IsWayland)
                panel.Children.Add(new TextBlock { Text = "Note: On Wayland, window positioning is restricted by the compositor.", TextWrapping = Avalonia.Media.TextWrapping.Wrap });
            panel.Children.Add(list);
            panel.Children.Add(row);
            Content = panel;
            Refresh();
        }
    }
}
