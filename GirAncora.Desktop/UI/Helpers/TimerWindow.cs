using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using GirAncora.Desktop.Models;

namespace GirAncora.Desktop.UI.Helpers
{
    public sealed class TimerWindow : Window
    {
        public TimerWindow(App app, string alertBanner = null)
        {
            Title = "GirAncora — " + L.T("HelperTimer");
            Width = 440;
            Height = 360;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Icon = App.LoadEmbeddedIcon();

            var list = new ListBox { Height = 180 };
            void Refresh()
            {
                list.ItemsSource = LocalState.Current.Alarms.Select(a =>
                    $"{(a.Enabled ? "⏰" : "✓")} {a.TriggerAt:HH:mm:ss} — {a.Label}").ToList();
            }

            var minsBox = new NumericUpDown { Minimum = 1, Maximum = 1440, Value = 10, Width = 110 };
            var labelBox = new TextBox { Watermark = "Timer label...", Width = 180 };
            var startBtn = new Button { Content = "Start Timer" };
            startBtn.Click += (_, _) =>
            {
                int mins = (int)(minsBox.Value ?? 10);
                LocalState.Current.Alarms.Add(new AlarmEntry
                {
                    Label = string.IsNullOrWhiteSpace(labelBox.Text) ? $"{mins} min" : labelBox.Text.Trim(),
                    TriggerAt = DateTime.Now.AddMinutes(mins),
                    IsCountdown = true,
                    Enabled = true
                });
                LocalState.Current.Save();
                labelBox.Text = "";
                Refresh();
            };

            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            row.Children.Add(minsBox);
            row.Children.Add(labelBox);
            row.Children.Add(startBtn);

            var panel = new StackPanel { Spacing = 10, Margin = new Thickness(14) };
            if (!string.IsNullOrEmpty(alertBanner))
                panel.Children.Add(new TextBlock { Text = "⏰ " + alertBanner, FontSize = 18, FontWeight = Avalonia.Media.FontWeight.Bold });
            panel.Children.Add(row);
            panel.Children.Add(list);
            Content = panel;
            Refresh();
        }
    }
}
