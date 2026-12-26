using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using GirAncora.Desktop.Services;

namespace GirAncora.Desktop.UI.Dialogs
{
    public sealed class AboutWindow : Window
    {
        public AboutWindow(App app)
        {
            Title = "GirAncora — " + L.T("AboutTitle");
            Width = 520;
            Height = 420;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Icon = App.LoadEmbeddedIcon();

            string changelog = "";
            using (Stream s = typeof(AboutWindow).Assembly.GetManifestResourceStream("CHANGELOG.md"))
                if (s != null) using (var r = new StreamReader(s)) changelog = r.ReadToEnd();

            var box = new TextBox
            {
                Text = changelog,
                IsReadOnly = true,
                AcceptsReturn = true,
                Height = 230,
                TextWrapping = Avalonia.Media.TextWrapping.Wrap
            };

            var releasesBtn = new Button { Content = "GitHub Releases" };
            releasesBtn.Click += (_, _) => app.Platform.OpenUrl(UpdateService.ReleasesPage);

            var closeBtn = new Button { Content = "OK" };
            closeBtn.Click += (_, _) => Close();

            var btns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
            btns.Children.Add(releasesBtn);
            btns.Children.Add(closeBtn);

            var panel = new StackPanel { Spacing = 10, Margin = new Thickness(16) };
            panel.Children.Add(new TextBlock { Text = $"GirAncora {AppInfo.Version} ({app.Platform.PlatformName})", FontSize = 18, FontWeight = Avalonia.Media.FontWeight.Bold });
            panel.Children.Add(new TextBlock { Text = "Copyright © 2026 Thomas Müller (itm) — MIT License — Avalonia UI Edition (Linux & macOS)" });
            panel.Children.Add(box);
            panel.Children.Add(btns);
            Content = panel;
        }
    }
}
