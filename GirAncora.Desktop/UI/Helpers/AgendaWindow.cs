using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using GirAncora.Desktop.Services;

namespace GirAncora.Desktop.UI.Helpers
{
    public sealed class AgendaWindow : Window
    {
        public AgendaWindow(App app)
        {
            Title = "GirAncora — " + L.T("HelperCalendar");
            Width = 520;
            Height = 400;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Icon = App.LoadEmbeddedIcon();

            var list = new ListBox { Height = 270 };
            void Refresh()
            {
                list.ItemsSource = CalendarService.Events.Select(e =>
                    $"{(e.AllDay ? e.Start.ToString("ddd dd.MM") : e.Start.ToString("ddd dd.MM HH:mm"))} — {e.Title}" +
                    (string.IsNullOrEmpty(e.Join) ? "" : " [Join Meeting]")).ToList();
            }

            var joinBtn = new Button { Content = "Join Meeting" };
            joinBtn.Click += (_, _) =>
            {
                if (list.SelectedIndex >= 0 && list.SelectedIndex < CalendarService.Events.Count)
                {
                    string url = CalendarService.Events[list.SelectedIndex].Join;
                    if (!string.IsNullOrEmpty(url)) app.Platform.OpenUrl(url);
                }
            };

            var refreshBtn = new Button { Content = "Refresh CalDAV" };
            refreshBtn.Click += async (_, _) => { await CalendarService.RefreshAsync(app.Platform, app.Config.Settings.CalendarDays); Refresh(); };

            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            row.Children.Add(joinBtn);
            row.Children.Add(refreshBtn);

            var panel = new StackPanel { Spacing = 10, Margin = new Thickness(14) };
            panel.Children.Add(list);
            panel.Children.Add(row);
            Content = panel;
            Refresh();
        }
    }
}
