using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using GirAncora.Desktop.Services;

namespace GirAncora.Desktop.UI.Helpers
{
    public sealed class TasksWindow : Window
    {
        public TasksWindow(App app)
        {
            Title = "GirAncora — " + L.T("HelperTasks");
            Width = 500;
            Height = 420;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Icon = App.LoadEmbeddedIcon();

            var list = new ListBox { Height = 280 };
            void Refresh()
            {
                list.ItemsSource = TaskService.Items.Select(t =>
                    $"{(t.Done ? "[✓]" : "[ ]")} {t.Title}" + (t.Due.HasValue ? $"  ({t.Due.Value:g})" : "")).ToList();
                app.MainDock?.RefreshVisuals();
            }

            var input = new TextBox { Watermark = "+ Dentist tomorrow 14:00", Width = 310 };
            void Add()
            {
                if (string.IsNullOrWhiteSpace(input.Text)) return;
                TaskService.QuickAdd(input.Text);
                input.Text = "";
                Refresh();
            }
            input.KeyDown += (_, e) => { if (e.Key == Key.Enter) Add(); };

            var addBtn = new Button { Content = "Add" };
            addBtn.Click += (_, _) => Add();

            var doneBtn = new Button { Content = "Toggle Done" };
            doneBtn.Click += (_, _) =>
            {
                if (list.SelectedIndex >= 0 && list.SelectedIndex < TaskService.Items.Count)
                {
                    TaskService.ToggleDone(TaskService.Items[list.SelectedIndex]);
                    Refresh();
                }
            };

            var delBtn = new Button { Content = "Delete" };
            delBtn.Click += (_, _) =>
            {
                if (list.SelectedIndex >= 0 && list.SelectedIndex < TaskService.Items.Count)
                {
                    TaskService.Remove(TaskService.Items[list.SelectedIndex]);
                    Refresh();
                }
            };

            var topRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            topRow.Children.Add(input);
            topRow.Children.Add(addBtn);

            var bottomRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            bottomRow.Children.Add(doneBtn);
            bottomRow.Children.Add(delBtn);

            var panel = new StackPanel { Spacing = 10, Margin = new Thickness(14) };
            panel.Children.Add(topRow);
            panel.Children.Add(list);
            panel.Children.Add(bottomRow);
            Content = panel;
            Refresh();
        }
    }
}
