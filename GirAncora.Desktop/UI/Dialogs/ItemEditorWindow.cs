using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using GirAncora.Desktop.Models;

namespace GirAncora.Desktop.UI.Dialogs
{
    public sealed class ItemEditorWindow : Window
    {
        public ItemEditorWindow(App app, DockItem item, Action<DockItem> onSaved)
        {
            Title = "GirAncora — " + (string.IsNullOrEmpty(item.Name) ? "Item" : item.Name);
            Width = 480;
            Height = 420;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Icon = App.LoadEmbeddedIcon();

            var kindBox = new ComboBox
            {
                ItemsSource = new[] { ItemKind.Shortcut, ItemKind.Group, ItemKind.LiveFolder, ItemKind.Sequence, ItemKind.System },
                SelectedItem = item.Kind,
                Width = 260
            };
            var nameBox = new TextBox { Text = item.Name ?? "", Width = 260 };
            var targetBox = new TextBox { Text = item.Target ?? "", Width = 260 };
            var argsBox = new TextBox { Text = item.Arguments ?? "", Width = 260 };
            var workDirBox = new TextBox { Text = item.WorkingDirectory ?? "", Width = 260 };
            var iconBox = new TextBox { Text = item.IconPath ?? "", Width = 260 };
            var checkBox = new TextBox { Text = item.Check ?? "", Watermark = "host:port", Width = 260 };
            var adminCheck = new CheckBox { Content = "Run as admin / elevated", IsChecked = item.RunAsAdmin };

            var saveBtn = new Button { Content = "Save", Width = 90 };
            saveBtn.Click += (_, _) =>
            {
                if (kindBox.SelectedItem is ItemKind k) item.Kind = k;
                item.Name = nameBox.Text?.Trim() ?? "";
                item.Target = targetBox.Text?.Trim();
                item.Arguments = argsBox.Text?.Trim();
                item.WorkingDirectory = workDirBox.Text?.Trim();
                item.IconPath = iconBox.Text?.Trim();
                item.Check = checkBox.Text?.Trim();
                item.RunAsAdmin = adminCheck.IsChecked == true;
                onSaved?.Invoke(item);
                Close();
            };

            var cancelBtn = new Button { Content = "Cancel", Width = 90 };
            cancelBtn.Click += (_, _) => Close();

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
            buttons.Children.Add(cancelBtn);
            buttons.Children.Add(saveBtn);

            var panel = new StackPanel { Spacing = 10, Margin = new Thickness(16) };
            panel.Children.Add(Row("Type", kindBox));
            panel.Children.Add(Row("Name", nameBox));
            panel.Children.Add(Row("Target / URL", targetBox));
            panel.Children.Add(Row("Arguments", argsBox));
            panel.Children.Add(Row("Working Dir", workDirBox));
            panel.Children.Add(Row("Custom Icon", iconBox));
            panel.Children.Add(Row("Server Check", checkBox));
            panel.Children.Add(adminCheck);
            panel.Children.Add(buttons);
            Content = panel;
        }

        private static StackPanel Row(string label, Control ctrl)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            sp.Children.Add(new TextBlock { Text = label, Width = 120, VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(ctrl);
            return sp;
        }
    }
}
